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
```

`.github/workflows/ci.yml` builds and tests every pull request and `claude/*` branch, and keeps the
published gallery and site as artifacts to run these checks against.

The site also hosts the family's **[scheduler](https://github.com/james-j-li/netwasm-scheduler)**
at `/scheduler`: its timeline component, live and in this theme. It is a git submodule in
`external/netwasm-scheduler`, so clone with `--recurse-submodules` (or run
`git submodule update --init` in an existing clone) before building the site or the solution.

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
[scheduler](https://github.com/james-j-li/netwasm-scheduler) timeline: a toolbar, a context menu, an
event editor, a link editor, toasts with Undo, a loading skeleton and an empty state, made of Blaizio
components and wired through the timeline's hooks. Live at
[`/scheduler`](https://james-j-li.github.io/blaizio-netwasm/scheduler) (`?loading=1` shows the
skeleton, `?empty=1` the empty state).

```csharp
var chrome = new BzSchedulerChrome();
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions { ColourOf = e => e.Id % 4 }));

Div(chrome.Toolbar(model),                                   // BzSchedulerToolbar
    Div(Class("flex h-[34rem] flex-col"), chrome.View(model)), // the TimelineView and its empty state
    chrome.Overlays(model),                                   // menu, event editor, link editor, toasts
    new BzToastProvider());                                   // the toasts need one on the page
```

- **`BzSchedulerToolbar`**: Earlier / Today / Later, Hours | Days | Weeks, find (Enter for the next
  match), Undo and Redo named after the edit, Level, and a View popover (dependency lines Off / Focus /
  All, density, soft or solid bars, zebra rows, critical path, and, when the schedule has time ranges,
  a Time ranges switch with a checkbox per tone). `ToneLabels` names the tones (say Neutral as "Crews
  away"). With two or more events selected it shows an "N selected" badge with a clear button
  (`ShowSelection`). `Show*` hides a part, `Trailing` takes your own controls, `IdPrefix` gives the
  controls ids. Undo, Redo and Level hide while read-only.
- **`BzSchedulerMenu`**: right-click, long-press, the Menu key or Shift+F10. On an event: Edit…,
  Rename, Mark as done / not done, Copy, Cut, previous / next on its resource, Delete; on one of several
  selected events: Copy, Cut and Delete N events; on empty space: Paste here (when something is
  copied), New event here (four hours, then its name), New milestone here, Go to today. Edits go the
  keyboard's way, so `CanEdit` is asked (Cut excepted, as on the keyboard).
- **`BzSchedulerEventEditor`**: Shift+Enter, Enter twice, or Edit… in the menu. A popover at the bar
  (a dialog below 640 px): name, resource (a combobox that lists at most 50 matches, for thousands of
  resources), start no earlier than (empty means as soon as possible), work in hours, Milestone,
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
