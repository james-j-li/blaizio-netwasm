# The website and the scheduler

`site/` is the project's website: a landing page with live demos, a searchable index of every
component, and one page per component with its live examples and the C# that renders them (the
gallery's sections, shown in a Code tab). It is itself a NetWasm.UI app built on BlaizioNw.

**Live: https://james-j-li.github.io/blaizio-netwasm/**

`.github/workflows/pages.yml` publishes it to GitHub Pages on every push. In the repository's
Settings > Pages, set the Source to "GitHub Actions" once.

```sh
dotnet publish site -c Release -o artifacts/site
cp artifacts/site/index.html artifacts/site/404.html     # deep links, as the workflow does
node tests/e2e/site.mjs artifacts/site                     # SITE_BASE=/blaizio-netwasm tests it under a path
node tests/e2e/example.mjs artifacts/site                  # the example app
node tests/e2e/scheduler.mjs artifacts/site                # the scheduler page and its chrome
node tests/e2e/scheduler-demos.mjs artifacts/site          # the scheduler's feature demos
```

`.github/workflows/ci.yml` builds and tests every pull request and `claude/*` branch, and keeps the
published gallery and site as artifacts to run these checks against.

The site also hosts the family's **[scheduler](https://github.com/james-j-li/netwasm-scheduler)**
at `/scheduler`: its timeline component, live and in this theme. It is a git submodule in
`external/netwasm-scheduler`, so clone with `--recurse-submodules` (or run
`git submodule update --init` in an existing clone) before building the site or the solution.

**Feature demos.** [`/scheduler/demos`](https://james-j-li.github.io/blaizio-netwasm/scheduler/demos)
lists every demo of the scheduler's `Scheduling.Demos` catalog (36, in seven groups: Editing, Look,
Links, Rich events, Engine, Grid, Navigation), and `/scheduler/demos/<id>` shows one: a small
schedule where the feature is in plain sight, the things to try (they tick themselves, from
`DemoInstance.IsDone`), the demo's controls as Blaizio components, its notes and log, the C# that
sets it up, and Reset, Previous and Next. The pages are `site/Pages/SchedulerDemosPage.cs` and
`SchedulerDemoPage.cs`; the controls are mapped in `SchedulerDemoControls.cs`. Each demo is started
with `new DemoContext(today, wrap)`, where `wrap` runs its options through `BzSchedulerChrome.Options`,
so it shows the toolbar, the menu, the editors and the toasts in the site's theme. How much chrome a
demo gets is one table, `SchedulerDemoChrome.Modes`: `Full` for most; `Overlays` (no toolbar) for
read-only and vetoes; `None` for the demos about the raw hooks, their own popup (`link-select`), raw
`--tl-*` theming and the card without a timeline. A new demo in the catalog gets `Full` until it is
listed. Every scheduler feature has its own demo page; a new chrome feature needs its demo wired on the site and a line in `tests/e2e/scheduler-demos.mjs`.

**The two are kept in step.** The scheduler's CI builds this site against every scheduler change,
so a change that would break it fails there first. After a push to the scheduler's default branch,
`.github/workflows/scheduler-sync.yml` here moves the submodule to it, checks that the site builds,
commits the new pin and redeploys the site. It runs at once when the scheduler has a
`FAMILY_SYNC_TOKEN` secret (a fine-grained token for this repository, Contents: read and write),
and every six hours regardless. Both repositories must use the same .NET SDK, NetWasm.Sdk and
NetWasm.UI: CI and the Pages build run `node tools/scheduler-sync.mjs check`, which names any that
differ, so upgrade them in both together. By hand:

```sh
node tools/scheduler-sync.mjs update        # the scheduler's latest commit (or: update <ref>)
git add external/netwasm-scheduler && git commit -m "Sync the scheduler"
```

A new component needs a gallery section (`samples/Gallery/Sections`) and an entry in
`site/Catalog.cs`. The pages are client-rendered for now; `site/BlaizioNw.Site.csproj` says what
stops NetWasm.UI's prerendering.

## Scheduler chrome

`src/BlaizioNw.Scheduler` (namespace `BlaizioNw.Scheduler`) puts BlaizioNw around the family's
[scheduler](https://github.com/james-j-li/netwasm-scheduler) timeline (0.5.0): a toolbar, a context
menu, an event editor, a link editor, toasts with Undo, ready-made grid columns, a loading skeleton
and an empty state, made of Blaizio components and wired through the timeline's hooks. Live at
[`/scheduler`](https://james-j-li.github.io/blaizio-netwasm/scheduler) (`?loading=1` shows the
skeleton, `?empty=1` the empty state, `?group=0` starts ungrouped), and as a read-only card on the
[example dashboard](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard).

```csharp
var chrome = new BzSchedulerChrome { TopInset = 57 };       // the page's sticky header, if any
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions
{
    ColourOf = e => e.Id % 4,
    Now = TimelineModel.LocalNow,
    Columns = [SchedulerColumns.Avatar("Crew", r => ((Crew)r.Tag!).Role), SchedulerColumns.Load()],
    GroupBy = byDepartment,
    Minimap = true,
    Summary = SummaryMode.Events,
}));
var toolbar = chrome.Toolbar(model);
toolbar.GroupOptions = [("Department", byDepartment), ("Role", byRole)];

Div(toolbar,                                                 // BzSchedulerToolbar
    Div(Class("flex h-[34rem] flex-col"), chrome.View(model)), // the TimelineView and its empty state
    chrome.Overlays(model),                                   // menu, event editor, link editor, toasts
    new BzToastProvider());                                   // the toasts need one on the page
```

- **`BzSchedulerToolbar`**: Earlier / Today / Later (a page is 80% of the time on screen, at any
  scale), the zoom, find (Enter for the next match), **Filter rows**, Undo and Redo named after the
  edit, Level, and a View popover.
  - **Zoom**: on a screen 1024 px or wider, −, a 120 px slider and +, then a button naming the preset
    ("Days", or "Custom" between presets) that opens the presets (Hours, Days, Weeks, Months,
    Quarters), **Fit project** (Ctrl+0) and **Fit selection**; narrower, that button alone. The slider
    is logarithmic over `MinScale`..`MaxScale` (`SchedulerFormat.SliderFromScale`, `ScaleFromSlider`),
    lands on a preset when close to one, follows Ctrl+wheel and pinch, and is spoken as the preset or
    "between Days and Weeks" (`aria-valuetext`).
  - **Filter rows** calls `FilterResources` 120 ms after the last key (at once when cleared; Escape
    clears) and shows the model's `CountText` ("38 of 300 rows") while a filter is on. Below 768 px it
    moves into the View popover. `ShowFilter = false` hides it.
  - **View**: Dependencies (Off / Focus / All); Time ranges (a switch, a checkbox per tone,
    `ToneLabels` names them); Filtered events (Hide / Dim, only while `EventFilter` is set); Rows:
    Group by (None and `GroupOptions`, with Collapse all and Expand all while grouped), Layout (Stack /
    Pack / Overlap, with a line on what it does), Density, Zebra rows; Footer: Summary (Off / Events /
    Hours), Minimap, Histograms (every row); Bars: Style (Soft / Solid), Critical path. It scrolls when
    taller than the screen.
  - With two or more events selected an "N selected" badge with a clear button (`ShowSelection`).
    `Show*` hides a part, `Trailing` takes your own controls, `IdPrefix` gives the controls ids. Undo,
    Redo and Level hide while read-only.
- **`SchedulerColumns`**: thin builders of the timeline's `TimelineColumn`: `Name(header, width)`,
  `Text(id, header, value, width)`, `Number(id, header, value, format, width)` (sorted as numbers),
  `Badge(id, header, r => (text, tone), width)`, `Avatar(header, detail, width)` and
  `Load(header, width)`. Keep the functions cheap reads of the resource (its `Tag`). Click a header to
  sort (ascending, descending, off); drag its edge to resize. On a phone, give the grid one narrow
  column: it does not shrink itself below the columns' widths.
- **`BzSchedulerMenu`**: right-click, long-press, the Menu key or Shift+F10. On an event: Edit…,
  Rename, Mark as done / not done, Copy, Cut, previous / next on its resource, Delete; on one of several
  selected events: Copy, Cut and Delete N events; on empty space: Paste here (when something is
  copied), New event here (four hours, then its name), New milestone here, Go to today, Zoom to fit
  (Ctrl+0), and Zoom to selection while something is selected (an event's menu has it too). Edits go
  the keyboard's way, so `CanEdit` is asked (Cut excepted, as on the keyboard). The timeline offers no
  right-click on grid rows or group headers, so the menu has no row items.
- **`BzSchedulerEventEditor`**: Shift+Enter, Enter twice, or Edit… in the menu. A popover at the bar
  (a dialog below 640 px), below it or, with more room there, above it, never over the top
  `chrome.TopInset` pixels (a sticky header) and never taller than the room it has (it scrolls):
  name, resource (a combobox that lists at most 50 matches, for thousands of resources), start no earlier than (empty means as soon as possible), work in hours, Milestone,
  progress (a slider), what the schedule made of it, and Delete, Cancel, Save. Save asks `CanEdit` for
  each kind of change, then makes one `Edit`: one undo step, animated.
- **`BzSchedulerLinkEditor`**: double-click a dependency line, or Enter on a selected one. A popover
  with the two events (each brings its bar into view), the lag in working hours, and Remove, Cancel,
  Save. `chrome.Link` holds the request.
- **`BzSchedulerToasts`**: a toast after a delete, Level, paste or unlink, with Undo for that edit
  (only while it is still the next undo), and an error toast when an edit is refused. Set
  `chrome.Toasts = false` to turn them off, or `chrome.ToastService` for your own provider.
- **`BzSchedulerSkeleton`** (`Rows`, `Label`): grey rows to show while the schedule loads, without
  shimmer under reduced motion. `chrome.View` shows "Drag on a row to add the first event." over a
  schedule with no events.

The chrome's hooks only set three signals (`chrome.Menu`, `chrome.Editor`, `chrome.Link`); the components can be used
on their own with your own signals. It is not on NuGet yet (`IsPackable=false`), because the scheduler
is not: reference the project, with the scheduler as a submodule. It targets `net10.0-netwasm`, as the
timeline does. One snag: in code whose namespace is under `BlaizioNw` (say `BlaizioNw.MyApp`), the
namespace `BlaizioNw.Scheduler` hides NetWasm.UI's `Scheduler` class; write
`NetWasm.UI.Reactive.Scheduler` there.
