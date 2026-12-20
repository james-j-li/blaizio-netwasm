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
node tests/e2e/hydration.mjs artifacts/site                # every prerendered page hydrated, desktop and Pixel 7
node tests/e2e/example.mjs artifacts/site                  # the example app
node tests/e2e/erp.mjs artifacts/site                      # the ERP example, desktop and phones
node tests/e2e/scheduler.mjs artifacts/site                # the scheduler page and its chrome
node tests/e2e/scheduler-demos.mjs artifacts/site          # the scheduler's feature demos
node tests/e2e/scheduler-data.mjs artifacts/site           # /scheduler/data: sources, loading, Retry, Save
node tests/e2e/scheduler-calendar.mjs artifacts/site       # /scheduler/calendar, the Timeline / Calendar switch, List, Year, Print, Split
node tests/e2e/scheduler-event-dialog.mjs artifacts/site   # /scheduler/event-dialog: the full event editor
node tests/e2e/scheduler-assistant.mjs artifacts/site      # /scheduler/assistant: Ask the schedule, desktop and phones
node tests/e2e/scheduler-my.mjs artifacts/site             # /scheduler/my: My schedule and the requests inbox
node tests/e2e/pawtrace.mjs artifacts/site                 # the links to Pawtrace's demos, desktop and phones
```

`.github/workflows/ci.yml` builds and tests every pull request and `claude/*` branch, and keeps the
published gallery and site as artifacts to run these checks against.

**Example apps.** Two whole apps live under `/examples`, each with its own shell (no site header):
[`/examples/dashboard`](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard), a product
dashboard, and [`/examples/erp`](https://james-j-li.github.io/blaizio-netwasm/examples/erp), an ERP for a
made-up wholesaler, Northwind Trading AS, fiscal year 2026 (`site/Pages/Examples/Erp/`). The ERP has an
overview, the general ledger (50,000 postings in a `BzDataGrid` with the chart panel), profit and loss,
balance sheet, cash flow (`BzPlot`), invoices, budget vs actual (editable) and a statistics page that makes
100,000 to a million postings in the browser and keeps its charts in step with the grid's filters both ways.
Mail (`BzMailbox`, the thread in the URL), Notes (`BzRichTextEditor`, kept for the visit) and What's new
(`BzReleaseNotes`, `BzWhatsNew`) sit beside them, with a scripted assistant: `ErpAi` is one `ChatResponder`
that routes on words in the prompt to fixed workflows (guardrails, tool calls, an approval, chart views,
usage) with no model, and `ErpAssistant` shows it as a `BzChat` in a sheet that the top bar's Ask AI and the
pages' own buttons open. Its data is generated from fixed seeds as the pages open, so nothing is downloaded but code. Every page is
one record in `ErpExample.Pages`: add one there and it gets a sidebar row, a palette command, a breadcrumb
and a route (and a bottom-bar slot with `Bottom = true`; the phone bar's fifth slot is More, which lists
the rest). Its charts share one item type, `ErpPoint`, and its grids one row type, `LedgerRow`: each type
a generic component is made for adds a copy of that component's code to the download.

The site also hosts the family's **[scheduler](https://github.com/james-j-li/netwasm-scheduler)**
at `/scheduler`: its timeline component, live and in this theme. It is a git submodule in
`external/netwasm-scheduler`, so clone with `--recurse-submodules` (or run
`git submodule update --init` in an existing clone) before building the site or the solution.

**Feature demos.** [`/scheduler/demos`](https://james-j-li.github.io/blaizio-netwasm/scheduler/demos)
lists every demo of the scheduler's `Scheduling.Demos` catalog (122, in twenty groups: Editing, Look,
Links, Rules, Rich events, Work, Engine, Grid, Navigation, Touch, Callbacks, Limits, Sources, Drag in,
Import and export, Repeating, Time and language, Calendars, Assistant, My schedule; the calendar demos get
`BzSchedulerCalendarToolbar`, the assistant demos show their tool answers as Blaizio buttons under the chart
(`#demo-results`), and the My schedule demos run in a phone-wide frame on a desktop), and `/scheduler/demos/<id>` shows one: a small
schedule where the feature is in plain sight, the things to try (they tick themselves, from
`DemoInstance.IsDone`), the demo's controls as Blaizio components, its notes and log, the C# that
sets it up, and Reset, Previous and Next. The pages are `site/Pages/SchedulerDemosPage.cs` and
`SchedulerDemoPage.cs`; the controls are mapped in `SchedulerDemoControls.cs`. Each demo is started
with `new DemoContext(today, wrap)`, where `wrap` runs its options through `BzSchedulerChrome.Options`,
so it shows the toolbar, the menu, the editors and the toasts in the site's theme. How much chrome a
demo gets is one table, `SchedulerDemoChrome.Modes`: `Full` for most; `Overlays` (no toolbar) for
read-only and vetoes; `None` for the demos about the raw hooks, their own popup (`link-select`), raw
`--tl-*` theming and the card without a timeline, and two whose steps tick only through their own
popup (`conflict-prompts`, `row-menu`). The demos run with `ConflictPrompts = false`, so an edit there
does what the demo describes rather than asking first. A new demo in the catalog gets `Full` until it is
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

## Pawtrace

The AI category also lists the demos of **[Pawtrace](https://github.com/james-j-li/Pawtrace)**, the
family's AI agent UI kit (an agent flow view, a run inspector, views in chat, a usage dashboard):
Agent Flow, Ask Your Data and AI Usage. They run on
[Pawtrace's own site](https://james-j-li.github.io/Pawtrace/) and nothing of Pawtrace is built into
this one (no submodule, no project reference, none of its styles). Their entries in `site/Catalog.cs`
carry `Kit = "Pawtrace"` and `Live`, the live demo's address (`site/Shell/Links.cs`). Every list
renders such an entry as a link out, `<a target="_blank" rel="noopener">` with the external-link glyph
and "opens in a new tab" for screen readers (`site/Shell/External.cs`): the sidebar and the phone
menu (`ComponentNav`, 44px tall in the menu), the components index, search (a click follows the row's
link; Enter opens the tab from `SearchDialog`), the landing page and a page's previous and next
neighbours. The headline component counts (the landing page, the index) leave them out.

Their own routes, [`/components/agent-flow`](https://james-j-li.github.io/blaizio-netwasm/components/agent-flow),
[`/components/ask-your-data`](https://james-j-li.github.io/blaizio-netwasm/components/ask-your-data) and
[`/components/ai-usage`](https://james-j-li.github.io/blaizio-netwasm/components/ai-usage), stay for the
links people have: short pages (`site/Pages/PawtracePage.cs`) with the intro, "Open the live demo",
the guide, a picture of the demo (`site/wwwroot/img/pawtrace/*.webp`, 1280px wide, under 80 KB), things
to try and the code. Nothing opens by itself. `tests/e2e/pawtrace.mjs` checks every list, the three
pages, phones and themes, and that the published site holds no Pawtrace assembly.

A new component needs a gallery section (`samples/Gallery/Sections`) and an entry in
`site/Catalog.cs`. The pages are client-rendered for now; `site/BlaizioNw.Site.csproj` says what
stops NetWasm.UI's prerendering.

## Scheduler chrome

`src/BlaizioNw.Scheduler` (namespace `BlaizioNw.Scheduler`) puts BlaizioNw around the family's
[scheduler](https://github.com/james-j-li/netwasm-scheduler) timeline (0.7.0): a toolbar, a context
menu, a row menu, an event editor, a link editor, a conflict dialog, toasts with Undo, ready-made grid columns, a loading skeleton
and an empty state, made of Blaizio components and wired through the timeline's hooks. Live at
[`/scheduler`](https://james-j-li.github.io/blaizio-netwasm/scheduler) (`?loading=1` shows the
skeleton, `?empty=1` the empty state, `?group=0` starts ungrouped, `?select=report` asks for a name
and a resource after a drag on empty space), and as a read-only card on the
[example dashboard](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard). The opening week
of `/scheduler` holds one of each rule (a deadline, a pinned event, a start-to-start pair, an event on
two resources, a split event, a locked event and a holiday), with a legend under the timeline that
jumps to each.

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
    chrome.Overlays(model),                                   // menus, editors, conflict dialog, toasts
    new BzToastProvider());                                   // the toasts need one on the page
```

- **`BzSchedulerToolbar`**: Earlier / Today / Later (a page is 80% of the time on screen, at any
  scale), the zoom, find (Enter for the next match), **Filter rows**, Undo and Redo named after the
  edit, Level (a split button: the main half levels everything, the arrow opens its options), and a
  View popover.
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
  - **Level options** (`SchedulerLevelControl`): Events that start From / Until (empty: no limit on
    that side), Only the selected events, Resources (a multi-select; none picked means all), Respect
    priority, Allow splits, and Longest delay in hours; Cancel and Level. It calls
    `Level(LevelOptions)` and says what moved in a toast with Undo and Details; Details lists the
    moves (up to 200), and each brings its bar into view.
  - **Time** (0.7.0, each off until asked for): `ShowHideWeekends` adds View's "Hide weekends"
    (`SetHiddenDays`: Saturday and Sunday, keeping any other day the host hid) and `ShowWorkingHours`
    its "Working hours only" with From and To (`SetVisibleHours`, 08:00 to 18:00 at first). `/scheduler`
    turns both on; each starts off.
  - With two or more events selected an "N selected" badge with a clear button (`ShowSelection`).
    In selection mode (a long press, or Select several) a **selection bar** takes its place: "N
    selected", Delete, Copy and Done.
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
  (Ctrl+0), and Zoom to selection while something is selected (an event's menu has it too). An event's
  menu also has Pin here / Unpin, Split here (where the pointer is, a two-hour pause, while that is
  inside the event) and Add deadline here (while it has none). Edits go the keyboard's way, so
  `CanEdit` is asked (Cut excepted, as on the keyboard; Pin and Split as a move). After a long press
  (`ContextMenuArgs.Touch`) the items that would need a key or a modifier come from the timeline's
  `ContextMenuArgs.Actions`, each once, through `RunTouchAction`: Edit, Rename, Select several, Pin
  here (pins where the next drag drops it) or Unpin, Move all parts (a split event's next drag), Copy,
  Cut, Delete, and on empty space Paste and Make milestone. A mouse keeps the items above.
- **`BzSchedulerRowMenu`**: right-click, long-press or the Menu key on a grid row or a group header
  (`OnRowContextMenu`, `chrome.RowMenu`): Show / Hide histogram, Collapse / Expand (a group or a tree
  parent), and Level this row.
- **`BzSchedulerEventEditor`**: Shift+Enter, Enter twice, or Edit… in the menu. A popover at the bar
  (a bottom sheet on a phone, below), below it or, with more room there, above it, never over the top
  `chrome.TopInset` pixels (a sticky header) and never taller than the room it has (it scrolls).
  What the schedule made of it (dates and badges: Critical, Overlaps, Rule not met, Misses its
  deadline, Pinned, Waits for) stays above four tabs (`SchedulerEditorTabs`, values kept in a
  `SchedulerEventDraft` while you switch):
  - **General**: name, resource (a combobox that lists at most 50 matches, for thousands of
    resources), work in hours, Milestone, progress (a slider).
  - **Schedule**: Date rule (as soon or as late as possible, start or finish no earlier / no later
    than, must start or finish on) and its date and time, Deadline (with Clear), Pinned, Calendar
    (its resource's or one of `chrome.Calendars`), Priority, Buffer before and after. With
    `chrome.EditRules` (0.7.0, off by default) also **Locks** (Can move, Can resize, Can change row,
    May overlap: `SetEditFlags`, a switch left as the timeline's default saves null) and **Only
    between** two days (`SetConstrainTo`; Until counts the whole day; an event's resources and
    calendar in its area are kept).
  - **Resources**: every resource on the event with its units (percent of full time), Add a
    resource, Take it off, and Effort-driven.
  - **Links**: Waits for and Followed by, each link with its type, its lag (below 0: a lead), a Broken
    badge and Remove; add one by finding an event.

  Delete, Cancel, Save; the footer stays in view while the tab scrolls. Save asks `CanEdit` for each
  kind of change, then makes one undo step, animated, named after the event; a conflict the timeline
  finds when that step ends is not asked about (the editor has shown its rules already). The title
  says "Locked" or "Partly locked" for an event that cannot be changed in some way from the timeline.
- **`BzSchedulerLinkEditor`**: double-click a dependency line, or Enter on a selected one. A popover
  with the two events (each brings its bar into view), the type (finish to start, start to start,
  finish to finish, start to finish, with a line on what it means), the lag in working hours (below 0
  it is a lead, and the field says so), and Remove, Cancel, Save. A type and lag changed together are
  one undo step. `chrome.Link` holds the request.
- **`BzSchedulerConflictDialog`**: when an edit breaks a rule (`OnConflict`: an overlap, a link it
  breaks, a missed deadline, a loop), a popover under the bar (a dialog on a phone, or when the bar is
  off screen) names what happened and offers the timeline's fixes as radios, with Keep as it is,
  Take it back (Don’t link, for a loop) and Apply; Escape keeps it as it is. A fix applied says so in a toast with Undo.
  `chrome.Conflict` holds the request; `chrome.ConflictPrompts = false` turns it off. An edit inside a
  `History.Batch` is not asked about: the fixes cannot run until the batch ends.
- **`BzSchedulerToasts`**: a toast after a delete, Level, paste or unlink, with Undo for that edit
  (only while it is still the next undo), and an error toast when an edit is refused. Set
  `chrome.Toasts = false` to turn them off, or `chrome.ToastService` for your own provider.
- **`BzSchedulerQuickCreate`** (0.7.0): with `chrome.SelectMode = SelectMode.Report` a drag on empty
  space draws a range and nothing is made; a short "New event" form (name and resource) opens by it.
  Save makes the event over the range; Cancel, Escape or a press outside clears the range
  (`ClearSelectionRange`). `chrome.Range` holds the range. The chrome's `OnSelect` and `OnUnselect`
  run first, then the host's; with `SelectMode.Create` (the default) neither is set.
- **`BzSchedulerSkeleton`** (`Rows`, `Label`): grey rows to show while the schedule loads, without
  shimmer under reduced motion. `chrome.View` shows "Drag on a row to add the first event." over a
  schedule with no events.

Changing Group by takes the rows back to the top (their order changed). An event drawn with Quick New
event over time its calendar does not work starts at the next working time, and is brought into view
when that is off screen.

### Optional parts (Timeline 0.7.0 parts 2 and 3)

The base chrome references `Scheduling.Timeline` alone. Data in and out, repeating events and time zones
live in their own projects, each added with one `chrome.Use…` call before `chrome.Toolbar`, so an app that
uses none of them pulls in none of the scheduler's optional assemblies (`tests/js/scheduler-projects.test.mjs`
checks the references). A part adds its toolbar button (or a row in More on a phone), its settings in View,
its strip under the toolbar and its overlays through `SchedulerChromePart`.

| Project | Scheduler assemblies | Adds |
|---|---|---|
| `BlaizioNw.Scheduler` (base) | `Scheduling.Timeline` | everything above, plus the language picker (`chrome.UseLanguages()`) and the chrome's words in eleven languages |
| `BlaizioNw.Scheduler.Data` | `Scheduling.Sources`, `.Export`, `.Ics` | `UseSources`, `UseBacklog`, `UseExport` |
| `BlaizioNw.Scheduler.Repeat` | `Scheduling.Recurrence` | `UseRepeats` |
| `BlaizioNw.Scheduler.Zones` | `Scheduling.TimeZones` | `UseZones` |
| `BlaizioNw.Scheduler.Calendar` | `Scheduling.Calendar`, `.Export` (Print), `.Sources` (Split's drags) | `UseCalendar`, `BzSchedulerCalendar`, `BzSchedulerCalendarToolbar`, `UsePrint` |
| `BlaizioNw.Scheduler.EventDialog` | none beyond the base | `UseEventDialog`, `BzSchedulerEventDialog` |

```csharp
var sources = chrome.UseSources(loader, new SchedulerSourcesOptions { OnSave = SendChanges });
chrome.UseExport(new SchedulerExportOptions { FileName = "workshop-plan", Title = "Workshop plan" });
var backlog = chrome.UseBacklog(jobs, new SchedulerBacklogOptions { Refuse = (drop, job) => WhyNot(drop, job) });
var repeats = chrome.UseRepeats();          // then repeats.Series = new SeriesSet(schedule, model.History, ...)
chrome.UseZones();                          // a schedule of UTC instants (TimeKind.Utc)
TimelineLocales.RegisterAll();              // Scheduling.Locales: the ten languages besides English
chrome.UseLanguages();
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions { /* ... */ }));
```

- **Sources** (`BzSchedulerSources`, `UseSources(SourceLoader, SchedulerSourcesOptions)`): a Sources
  button opens a popover (a sheet on a phone) with a switch per source (`Names` names them), how many
  events each holds, Load again for one and Load all again (`Refetch`). A thin line under the toolbar
  shimmers while any stretch of time loads (still under reduced motion). A source that fails shows a
  toast with its reason and **Retry** (`FailureToasts`, on by default; `FailedSources` lists them). With
  `OnSave`, **Save changes** carries a badge of the unsaved edits (`Pending`), sends
  `SourceLoader.Changes()` and gives new events the ids the server returns (`SaveState`, `SaveError`, a
  toast with Retry when it fails). `SchedulerSourcesOptions.Hook` wires `OnSourceFailed` into your own
  `SourceLoaderOptions`. Live at [`/scheduler/data`](https://james-j-li.github.io/blaizio-netwasm/scheduler/data)
  (`site/Pages/SchedulerDataPage.cs`, checked by `tests/e2e/scheduler-data.mjs`).
- **Unplanned work** (`BzSchedulerBacklog`, `UseBacklog(items, SchedulerBacklogOptions)`): a list of
  `SchedulerBacklogItem(Key, Name, Work)` (with `Detail`, `Colour`, `Tag`) beside the chart on a wide screen
  (the toolbar's button with the count shows and hides it; `Open` holds that), a drawer from the foot of
  the screen on a phone. An item is dragged onto a row with the mouse, lifted by a long press
  (`LongPress`, 400 ms) and carried by a finger, or picked up with Enter, placed with the arrow keys and
  dropped with Enter. The row under it lights up (`--tl-drop`); `Refuse` returns why a place is refused,
  shown in a pill over the chart and said to screen readers (`--tl-drop-refused`). A planned item leaves
  the list (`OnPlanned`), one undo step puts it back. Search filters the list (`Search`).
- **Export and import** (`BzSchedulerExportMenu`, `UseExport(SchedulerExportOptions)`): an Export menu
  with Spreadsheet (CSV: the events or the rows as shown, with the count of lines it will hold),
  Picture (PNG: normal or double size, the whole plan or what is on screen, a preview), Print or PDF
  (paper, orientation, pages wide, a title and a preview of the pages; the browser's print dialog saves a
  PDF) and Calendar file (.ics). **Import a calendar file** takes a file or pasted text, then lists what it
  found and the warnings (what it left out) before Add puts them in as one undo step; `ImportRowOf` picks
  each event's row. `Csv`, `Png`, `Print`, `Ics` and `Import` turn the items off one by one.
- **Repeating events** (`BzSchedulerRepeats`, `UseRepeats(SeriesSet?)`): the editor's Schedule tab gets a
  **Repeat** section (none, daily, weekly on chosen days, monthly on a day or a weekday of the month,
  yearly; every N; ends never, on a date or after N times) with a one-line summary ("Every 2 weeks on Tuesday and Thursday until 7 February") in
  the chrome's language; no day picked says so and Save waits. An occurrence's menu has Edit series… and
  Detach from series, its editor a badge. Moving, changing, renaming or deleting an occurrence asks
  **This one / This and following / All of them / Cancel** (`BzSchedulerRecurringDialog`, a sheet on a
  phone); the choice is one undo step. Set `repeats.Series` to the `SeriesSet` (its
  `OnRecurringEdit = repeats.Ask`) and `SeriesTimeline.Attach` it to the model.
- **Time zones** (`SchedulerZonesPart`, `UseZones(secondZone, common)`): View's **Time zone** picker
  (`BzSchedulerZonePicker`: your zone and the common ones first, then a search over every IANA zone, each
  with its offset now) sets `DisplayTimeZone`; **Second zone** adds a row of another zone's hours to the
  header. The button names the place and offset ("Tokyo · UTC+09:00"). Daylight saving days are tagged in
  the header (`--tl-dst`, `--tl-dst-text`).
- **Languages** (`SchedulerLanguagesPart`, `UseLanguages(locales)`, in the base chrome): View's
  **Language** picker lists the registered `TimelineLocale`s by their own names and calls `SetLocale`; the
  chrome's own words follow (`SchedulerChromeText`: English, German, French, Spanish, Italian, Portuguese,
  Dutch, Swedish, Simplified Chinese, Japanese and Arabic; `SchedulerChromeTextTests` checks every key in
  each, the same placeholders as English and nothing unknown). A right-to-left locale mirrors the chrome
  (`dir="rtl"` on the toolbar, menus, sheets and the list; arrows and drawers flip). `/scheduler?lang=de`
  opens in one.

- **Calendar views** (`SchedulerCalendarPart`, `UseCalendar(SchedulerCalendarMode)`): the scheduler's
  day, week and month views (`Scheduling.Calendar`) in Blaizio's chrome. `UseCalendar()` (mode `Only`) is for
  a page that shows the calendar alone: `part.Create(schedule, calendarOptions, chrome.Options(...))` makes
  the `CalendarModel` (it owns its `TimelineModel`, so sources and series load as on a timeline) and
  `new BzSchedulerCalendar { Part = part }` shows it with its toolbar. `UseCalendar(SchedulerCalendarMode.Switch)`
  puts a **Timeline / Calendar** switch in the timeline's toolbar: `part.Create(model, calendarOptions)` builds a
  calendar over the timeline's own model, so the selection, Undo, the row and event filters, the menus, the
  editor (with Repeat), quick create, the conflict and recurring dialogs and the toasts are one; the
  calendar is built the first time it is shown, and switching keeps the date (the selected event's day,
  or the middle of what was in view). The timeline-only tools (navigation, zoom, find) step aside while the
  calendar shows. `BzSchedulerCalendarToolbar` (also usable alone) holds the title, Previous / Today / Next
  (Page Up, Home, Page Down in their tooltips), **Go to date** (a popover with Blaizio's `BzCalendar`, a sheet
  on a phone), the view switcher (segments; a select on a phone), a resource picker (`ShowResources`: which
  resources' events show) and **Hide weekends** (`ShowHideWeekends`), then Undo / Redo and the selection bar.
  "+n more" (`OnMoreClick`) lists the day in a popover by the cell, a sheet on a phone (where a month day's
  tap lists it), whose title opens the day. A finger's second tap on the selected event opens the editor, as
  on the timeline. An empty calendar shows a card (`Empty`), a loading one a skeleton (`Loading`). The
  `--cal-*` tokens are mapped from the theme's own colours in `bz-scheduler-calendar.css` (today's disc the
  primary, the drawn range a tint of it, the all-day strip and other months' days the muted surface), and
  Nova Calm's quieter `--tl-*` values apply to the calendar too. Live at
  [`/scheduler/calendar`](https://james-j-li.github.io/blaizio-netwasm/scheduler/calendar) (`?view=day|month`,
  `?lang=ar`, `?empty=1`, `?loading=1`) and as the switch on `/scheduler` (`?view=calendar`), checked by
  `tests/e2e/scheduler-calendar.mjs`.

- **The newer calendar views** (Timeline 0.8.0 part 2): `part.Views` lists what the switcher offers, now
  also `CalendarViewKind.List`, `.Year`, `.Days` ("4 days", `DayCount`) and `.Weeks` ("2 weeks", `WeekCount`).
  Their settings sit in a second toolbar row on a wide screen and in a **View** sheet on a phone
  (`SchedulerCalendarOptions`): the list's span (day, week, month) and **Show empty days**; the year's tint
  (hours booked or the number of events, `SetYearScale`) with a legend of the five steps (`--cal-load-1..5`,
  `--cal-load-ink`, mapped from the primary); **By person** (`part.ByPerson`: the day views a column per
  resource, `ResourceColumns`) with the resource picker. **Print** (`part.UsePrint(title)`, reached only
  through it, so `Scheduling.Export` is trimmed away otherwise) opens a dialog with paper, orientation, how
  many periods, the key and a preview of the pages (`CalendarPrint.Pages`). Empty list days say so
  (`NoEventsText`).
- **Split** (`part.AllowSplit = true`, with `AllowEventTransfer = true` in the timeline's options): the
  timeline and the calendar together, side by side on a wide screen and one over the other on a phone. With
  `SchedulerCalendarMode.Switch` it is the third choice of the Timeline / Calendar switch (`part.Split(true)`);
  with `Only` a **Split** toggle in the calendar's toolbar brings the calendar's own timeline onto the page at
  the hours. Both keep the same dates (`CalendarModel.Sync`), and an event is carried between them
  (`DragWithTimeline`, `ExternalDrag.Connect`: a mouse at once, a finger after a long press): a move says
  where it went in a toast with **Undo** (one step), a refusal says why. `/scheduler?view=split`,
  `/scheduler/calendar?split=1`.
- **The full event editor** (`BlaizioNw.Scheduler.EventDialog`, `chrome.UseEventDialog(options)`): the
  quick editor stays; its **More options**, the event menu's **Open in the full editor**, and the host
  (`BzSchedulerEventDialog.Open(eventId)`, `OpenNew(defaults)`) open a wide dialog with a section rail (a
  full-height sheet with a sticky header and Save bar on a phone, following the on-screen keyboard):
  **Details** (name, type, colour, status with percent done, priority, location, a `BzRichTextEditor`
  description, tags with create), **Time** (start and end, duration and effort kept in step with the
  working calendar and a line that says what moved and why, all day, the time zone through
  `TimeZoneField`, the date rule in plain words, Repeat when the Repeat part is there), **People** (avatars,
  units, a search to add, each one's load on those days, **Find a free time** for everyone), **Rules** (can
  move / resize / reassign, locked, keep within, no overlap, manual or automatic), **Links** (predecessors
  and successors with type and lag; a loop is refused), **Checklist** (reorder by drag and keys; it can drive
  the percent), **Files and notes** (`OnAttach`, `OnComment`), **Activity** (from the edits, `Who`) and
  custom **Fields** (`EventField`: text, number, select, date, switch, custom render; checked). Problems
  show inline, in a summary (`role=alert`) and as dots on the rail; Save (or Ctrl/Cmd+Enter) is one undo
  step, its conflicts go to the chrome's conflict dialog and a repeating event's to "which ones?"; Cancel or
  Escape with changes asks; Duplicate, Delete and Save as template in the footer's menu; templates
  (`Templates`, `SavedTemplates`, `OnSaveTemplate`) for New from template. `Hidden` leaves sections out
  (their data is kept), `PeopleLookup` and `AvatarOf` find people. Details beyond the engine's fields live
  in `SchedulerEventStore` (one undo step with the edit). Live at
  [`/scheduler/event-dialog`](https://james-j-li.github.io/blaizio-netwasm/scheduler/event-dialog) and behind
  More options on `/scheduler` and `/scheduler/calendar`, checked by `tests/e2e/scheduler-event-dialog.mjs`.
- **Ask the schedule** (`BlaizioNw.Scheduler.Assistant`, `chrome.UseAssistant(options)`, Scheduling.Assistant
  0.9.0): an **Ask** button in the toolbar (and Ctrl+/ or ⌘/) opens a panel beside the chart on a wide screen
  (dragged wider or narrower by its edge or the arrow keys, the width kept in `localStorage` under
  `StorageKey`) and a bottom sheet on a phone (`BzSchedulerSheet`, so the prompt stays above the keyboard).
  The panel is built from BlaizioNw.Ui's chat parts: the prompt (`BzPromptInput`, the up arrow brings back
  the last questions), ready questions from the schedule's own names (`QuickAsk.Suggestions`) as chips, a
  Clear button and a polite live region with each answer's summary. Every tool answer is drawn as a card
  (`SchedulerAnswer.FromTool` reads the tool's JSON, `SchedulerAnswerCards` draws it): **events** (a dot in
  the event's colour, name, time, person, status; a row selects and reveals the bar; **Select all**; **Show
  only these** filters the chart, `m.EventFilter`, with a chip under the toolbar to show all again), **free
  time** (each slot with **Use this slot** when an event is selected: a `propose_move` there), **load**
  (a `BzProgress` bar per person, over capacity marked), **conflicts** (grouped by kind, each with **Show**
  and **Propose a fix**: `propose_resolve`), the **critical path** (the chain with each step's slack),
  **what changed** (by event, before and after) and **why** (the facts, with links to the events they
  name). The tool each answer ran shows as a collapsed `BzToolCall` (its arguments and result inside). A
  change is a **proposal**: a card with its summary, each change's before and after, what it clears and
  what it makes (badges), and `BzApproval`'s Accept and Reject; while it is open its ghosts show on the
  timeline (`timeline.Preview`) or the calendar (`calendar.Preview`, through `Calendar`); the panel stays
  usable meanwhile. Accept is one undo step and says so in a toast with **Undo**; a long proposal shows
  "Working…" for a frame first. With no `Responder` the questions are read by rule (`QuickAsk`, English;
  a note in the welcome says so in another language) and the footer says no model is involved. A host's
  own model plugs in as `SchedulerAssistantOptions.Responder` (a `ChatResponder`), with the tools from
  `assistant.Tools` (`SchedulerAssistantTools`: `DescribeJson()` for the model, `Invoke(name, json)` or
  `Call(name, json, callId)` which yields the `ChatUpdate`s, cards included); `RequireHumanAccept` is on, so
  the model's `accept_proposal` becomes the approval card and waits for the person. The library has no
  model SDK, key or network call; the page's wiring snippet posts to "your model endpoint" with a plain
  `HttpClient`. Live at [`/scheduler/assistant`](https://james-j-li.github.io/blaizio-netwasm/scheduler/assistant)
  (`?open=0`, `?lang=de`, and `?model=demo` or its switch for a **scripted demo model**: a script, clearly
  labelled, that streams a thinking line, runs `list_conflicts`, `load_summary` and `propose_resolve` through
  `Call` and writes a summary; it lives in the site only) and as **Ask** on `/scheduler` and
  `/scheduler/calendar`, checked by `tests/e2e/scheduler-assistant.mjs`. Every word is in
  `SchedulerChromeText` (`Ask*` keys, eleven languages); the panel mirrors in Arabic.
- **My schedule** (`BlaizioNw.Scheduler.MySchedule`, Scheduling.MySchedule 0.9.0): `BzMySchedule` is the
  person's own schedule as a phone app, `MyScheduleView` inside a shell: an app bar (avatar, name, today's
  date, a **bell** that counts the changes since they last looked and lists them with **Got it** each),
  **tabs** at the bottom of a narrow shell and a **rail** at the side of a wide one (Today, Week, Month,
  Requests; the shell answers to its own width, a container query, so a phone-wide frame on a desktop is a
  phone), safe-area padding, and **pull to refresh** (`OnRefresh`). An event opens a sheet: how much is done
  (`BzSlider`), **Start** and **Done** (one undo step each, through the timeline), a **note** for the planner,
  **Got it** for a change, **Ask to swap** with a person or anyone, and **Add to calendar (.ics)** when the
  host gives `CalendarFile` (the site uses `Ics.ExportPerson`). **Time off** is asked in a sheet of its own
  (first and last day, a reason). The **Requests** tab lists what the person asked with its state (Waiting,
  Approved, Declined); reminders from `OnUpcoming` show as toasts. The planner's side is
  `BzSchedulerRequests`, an inbox of the requests (what waits first, with a count) with **Approve** and
  **Decline**; a swap asked of anyone picks the person there. Both share one `SchedulerRequests` (the
  requests and the notes; `Asked`, `Answered` and `NoteSaved` for a host that keeps them on a server).
  Approving a swap gives the event to the other person (`Reassign`, one undo step); approved time off is
  drawn as days off in My schedule. Live at [`/scheduler/my`](https://james-j-li.github.io/blaizio-netwasm/scheduler/my)
  (a phone frame on a desktop, the whole screen on a phone; a switcher for whose schedule, the inbox and the
  planner's timeline beside it; `?person=1`, `?tab=week`, `?lang=ar`), checked by `tests/e2e/scheduler-my.mjs`.
- **Everything together**: [`/scheduler/showcase`](https://james-j-li.github.io/blaizio-netwasm/scheduler/showcase)
  puts the planner's chrome (timeline and calendar, the full editor, Ask), My schedule in a phone frame and
  the requests inbox on one page, over one schedule.

The new tokens (`--tl-loading`, `--tl-drop`, `--tl-drop-refused`, `--tl-repeat`, `--tl-dst`,
`--tl-dst-text`) are mapped for Nova and Nova Calm, light and dark, in `styles/scheduler.css`.

### Rendered per request on a server

Since scheduler 0.10.0 the timeline, the calendar and the locales have a `net10.0` build beside the browser's
(`external/netwasm-scheduler/docs/server-rendering.md`), so an ASP.NET Core app can render them for each request with
NwUi.Server. `BlaizioNw.Scheduler` and `BlaizioNw.Scheduler.Calendar` follow the same pattern: two builds of the same
assembly, `net10.0-netwasm` (the browser's, unchanged: the same IL and size) and `net10.0` (a server's), with the same
public API but for the calendar's Print. On a server:

- the few lines that read the page (the scroll box's size, the screen height, the sheet's keyboard lift, the calendar's
  focus and anchor, all through `BrowserDom` and the chrome's scripts) are under `#if NETWASM` and do nothing;
- nothing static is shared between requests: the chrome's words (`SchedulerChromeText`, filled on first use, and a host's
  own words) and the calendar's date-picker cultures are read and written under a lock, the editor's "saving" depth is per
  thread, and the ids the chrome makes count per render (`RenderLocal`), as in the browser's first render;
- the calendar's Print (`SchedulerCalendarPrint`, on `Scheduling.Export`, which draws and prints in the page) is not in
  the server build, and Split shows both views without carrying a drag between them (`Scheduling.Sources` follows the
  pointer). Add Print in the client if a server-rendered page needs it.

The other parts stay browser-only, because the scheduler assemblies they are made of are: `.Data` (`Scheduling.Sources`
loads by the time on screen and `.Export` draws in the page), `.Zones` (`Scheduling.TimeZones` asks the browser's `Intl`),
`.Assistant` (`Scheduling.Assistant` previews proposals with its script), `.MySchedule` (`Scheduling.MySchedule`'s timer,
swipes and `localStorage`). `.Repeat` (`Scheduling.Recurrence`, plain .NET) and `.EventDialog` (the base alone, and one
script of its own) could follow the same pattern; the sample does not need them, so they have not. A server-rendered page
that uses one of these renders that part after mount.

[`samples/Ssr`](../samples/Ssr) has the page: `/schedule?team=N` is a team's jobs on the timeline with the chrome's
toolbar, menus, editors and toasts, and the week calendar under it, from the server's store for that request (a keyed
resource carries them into the page, so hydration asks nothing again); `/schedule/csr?team=N` is the same page rendered in
the browser only. Its smoke check (`samples/Ssr/smoke.mjs`, in CI) checks the HTML's bars, that hydration keeps all of
them with no warning, a drag after the start, and ten concurrent requests for ten teams.

### Phones

Below 640 px, and on a short touch screen in landscape (`(pointer: coarse) and (max-height: 520px)`,
`SchedulerSurface.SheetQuery`), every surface is a bottom sheet (`BzSchedulerSheet`): the event and
link editors, Level options and its Details, View, the conflict question, the event menu and the row
menu. A sheet has a drag handle, a title, a close button that takes the focus (no field does, so the
keyboard does not come up over half of it), a body that scrolls and a footer that stays in view above
the safe area. It closes by a swipe down, a tap on the backdrop, Escape or Back (one history entry
for any number of sheets opened one after another), and follows the on-screen keyboard through
`visualViewport` (`bz-scheduler.mjs`). Inputs are 16 px there (iOS zooms the page under that), and the
editor's tabs scroll sideways. On a wide screen the editor's, link editor's, conflict popover's and
Level's footers stick to the bottom of a popover that scrolls.

- **Toolbar**: one row that scrolls sideways with a fade at its end; Undo, Redo and Level first, and
  **More** after it, a sheet with find, Filter rows, Level options and View.
- **Under a finger** (`(pointer: coarse)`): 44 px toolbar controls, menu rows and sheet fields; small
  switches, radios and checkboxes keep their look and get a 44 px hit area.
- **Selection bar**: fixed at the bottom, above the safe area, while selection mode is on.
- **Unplanned work**: a pill at the foot of the screen opens the list as a drawer over the lower half;
  the chart is brought up and kept to the room above it, so lifting a job is not at the chart's edge
  (where it would scroll). The drawer slides away while a job is carried and comes back when it lands.
- **Export, import, Sources, the which-ones question**: sheets, with their previews scrolling inside.
- **Toasts**: one at a time, above the safe area and the selection bar; at the top while a sheet is
  open, so they never cover its footer.
- **Page**: `viewport-fit=cover` with the body padded by the safe areas; no sideways scroll at 360 px.
- **Demo pages**: a step with touch words (`DemoStep.Touch`) shows them under `(hover: none) and
  (pointer: coarse)`; the rail is a select below lg; controls and Reset / Previous / Next are 44 px and
  wrap; the code scrolls inside its box.

A chrome feature is not done until it passes on a phone by touch: `tests/e2e/lib/scheduler-phone.mjs`
(run by `scheduler.mjs`) and the phone pass of `scheduler-demos.mjs` play it on an iPhone 13 and a
Pixel 7 through CDP touch events. [scheduler-phone-audit.md](scheduler-phone-audit.md) has the audit
this came from, before and after.

The chrome's hooks only set five signals (`chrome.Menu`, `chrome.RowMenu`, `chrome.Editor`, `chrome.Link`,
`chrome.Conflict`); the components can be used
on their own with your own signals. It is packed as `BlaizioNw.Scheduler` (and its
parts as `BlaizioNw.Scheduler.*`) from the release after 0.2.0; each package depends on the
`NetWasmScheduler.*` packages it uses, at the submodule's version, so the scheduler's release goes to
nuget.org first. Until then, reference the project, with the scheduler as a submodule. It targets `net10.0-netwasm`, as the
timeline does. One snag: in code whose namespace is under `BlaizioNw` (say `BlaizioNw.MyApp`), the
namespace `BlaizioNw.Scheduler` hides NetWasm.UI's `Scheduler` class; write
`NetWasm.UI.Reactive.Scheduler` there.
