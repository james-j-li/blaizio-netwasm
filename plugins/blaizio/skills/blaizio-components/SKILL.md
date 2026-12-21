---
name: blaizio-components
description: Write UI code with BlaizioNw components (BzButton, BzDialog, BzSelect, BzDataTable, BzToast, BzSidebar and 70 more) in a NetWasm.UI C# app. Use when building pages, forms, menus, overlays or tables with Blaizio, or when asked which Blaizio component fits.
---

# Building UI with BlaizioNw

BlaizioNw is Blaizio's component library ported to NetWasm.UI: C# components compiled to
WebAssembly, with no Blazor and no Razor. You write C#, not `.razor` markup.

## Before writing code

1. Find the component in [references/index.md](references/index.md) (every page, by category).
2. Read `references/components/<slug>.md`. It has the component's public API (generated from
   `src/BlaizioNw.Ui`) and the live demo's full source, which compiles and is checked in a browser.
   Copy from the demo: it is the most reliable example of the composition the component expects.
3. If you are inside the blaizio-netwasm repository, the source of truth is
   `src/BlaizioNw.Ui/Components/<Family>/` and `samples/Gallery/Sections/<Family>Section.cs`.

Do not invent parameters from Blazor/Blaizio docs or shadcn/ui. Only the properties listed in the
reference exist.

## The shape of the code

```csharp
using BlaizioNw;            // Base types, services (ThemeService), shared enums
using BlaizioNw.Ui;         // the styled Bz* components
using NetWasm.UI;           // Component, Node, Content, Slot
using NetWasm.UI.Reactive;  // Signal<T>, Computed<T>, Effect
using static NetWasm.UI.Html; // Div, P, Span, Text, Class, Attr, Id, Style, When, Each, OnClick...

public sealed class ProfilePage : Component
{
    protected override Node Build()
    {
        var open = new Signal<bool>(false);
        return Div(Class("row"),
            new BzDialog
            {
                Open = open,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogTrigger { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Edit profile") },
                    new BzDialogContent
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDialogHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDialogTitle { ChildContent = new Slot(() => "Edit profile") },
                                    new BzDialogDescription { ChildContent = new Slot(() => "Make changes here.") },
                                }),
                            },
                            new BzDialogFooter
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDialogClose { ChildContent = new Slot(() => "Cancel") },
                                    new BzButton { OnClick = () => open.Value = false, ChildContent = new Slot(() => "Save") },
                                }),
                            },
                        }),
                    },
                }),
            },
            P(Text(() => open.Value ? "open" : "closed")));
    }
}
```

`Build()` runs **once**. Nothing re-renders the whole component; only the reactive pieces
(lambdas that read a signal) update. Write it like a setup function, not like a Razor render.

## Rules that matter

**Children are slots.** `ChildContent = new Slot(() => "text")` for text,
`new Slot(() => new Content[] { a, b })` for several children, `new Slot(() => SomeNode)` for one.
Templated parts take `Slot<T>`, such as `ItemContent = new Slot<string>(s => Span(s))`.

**Components are content.** A component instance can go straight into `Div(...)` or a `Content[]`.
Where a `Node` is required (the branch of `When`, a method returning `Node`), call `.Render()`:
`When(() => show.Value, () => new BzBadge { ... }.Render())`.

**State is signals.** `new Signal<T>(initial)`; `.Value` reads and tracks, `.Value = x` writes,
`.Peek()` reads without tracking (use it in event handlers that toggle:
`flag.Value = !flag.Peek()`). Derived values: `new Computed<T>(() => ...)`.

**Reactive vs static.** `Text("x")`, `Class("x")`, `Attr("k", "v")` are fixed.
`Text(() => ...)`, `Class(() => ...)`, `Attr("k", () => valueOrNull)` update when the signals they
read change. Returning `null` from an `Attr` lambda removes the attribute.

**Controlled or uncontrolled state** (every stateful component uses the same three properties):
- `Signal<T>? Open` / `Value` / `Checked`: controlled; you own the signal and can read or write it.
- `T DefaultOpen` / `DefaultValue`: uncontrolled; the component keeps its own state.
- `Action<T>? OnOpenChange` / `OnValueChange`: called when the *user* changes it, in both modes.

**Props that take `Prop<T>`** (for example `BzButton.Disabled`, `BzButton.Loading`) accept a plain
value or a signal: `Disabled = true` or `Loading = loadingSignal`.

**Extra HTML attributes** go in `Attributes`, a collection expression of attribute content:
`Attributes = [Id("save"), Class("w-full"), Attr("data-test", "save"), Style("width:12rem")]`.
Classes you add are merged with the component's own.

**Events** are plain delegates: `OnClick = () => ...`, `OnValueChange = v => ...`. On raw elements
use the helpers: `Button(OnClick(() => ...), "Go")`, `Input(OnInput(e => query.Value = e.Value ?? ""))`,
`OnKeyDown(...)`. For a form field, prefer the Bz input components (BzInputText, BzField and the
rest), which bind a `Signal` through their `Value` property.

**Lists** use `Each(() => items.Value, item => item.Id, item => Row(item))`: a source lambda, a
stable key, and a render function. `Each` re-renders an item when its instance changes, even under
the same key, so keep item instances stable (cache by key) for large or frequently updated lists.

**Conditional content** uses `When(() => condition, () => node)`. Overlays animate out on their
own; do not remove them yourself.

**Services.** `ToastService.Current`, `ThemeService.Current`, `BzScripts.Current` resolve the
registered service. Call `.Current` while building (in `Build()`), keep the result in a local, and
use the local inside handlers.

**Toasts** need one `new BzToastProvider()` somewhere on the page, then
`ToastService.Current.Success("Saved")` / `.Error(...)` / `.Show(title, new ToastOptions { ... })`.

**Icons:** `new BzIcon { Icon = BzGlyphs.Check }`. `BzGlyphs` holds only the glyphs the components
use (Check, X, Chevron*, Plus, Minus, Search, Copy, Sun, Moon, Calendar, Clock, AlertCircle,
AlertTriangle, InfoCircle, Loader2, Dots, DotsVertical, GripVertical, Menu2 and a few more). For
another glyph, create `new Icon("<path d=\"...\" />", IconKind.Outline)` from a Tabler outline SVG body.

## Styling

Blaizio's look comes from `blaizio.css`, which NetWasm.UI links automatically. It contains only the
utility classes the components themselves use. **A Tailwind class you put in your own markup
(`mx-auto`, `max-w-7xl`, `grid-cols-3`) may not exist** unless your app builds its own Tailwind
sheet. Either use plain CSS in your own stylesheet, or compile Tailwind over your `.cs` files as
`styles/site.input.css` does for the site. See the `blaizio-theming` skill.

## Beyond the port: the app layer, BzPlot, BzDataGrid and presets

Some components have no Blaizio original; they are BlaizioNw's own and follow the same rules.

**App layer** (in `BlaizioNw.Ui`, pages in the reference like any other): the pieces an app is
assembled from. `BzAppShell` (sidebar, top bar, page, phone bar), `BzTopBar`, `BzPageHeader`;
navigation that reads the router (`BzSidebarNavItem`, `BzNavLink`, `BzNavTabs`,
`BzBreadcrumbTrail`, `BzBottomNav`, `BzStepper`); `BzCommandPalette` (Ctrl/Cmd+K, commands as data)
with `BzSearchTrigger` and `BzShortcutsDialog`; `BzScopeSwitcher`, `BzUserMenu`,
`BzNotificationCenter`; dashboard parts `BzStatCard`, `BzStatus` / `BzStatusDot`, `BzBanner`,
`BzDescriptionList`, `BzTimeline`, `BzSegmentedControl`, `BzFilterBar`. For a whole app, start from
the website's example (`site/Pages/Examples/DashboardExample.cs`, live at `/examples/dashboard`): a
routed dashboard on a desktop and a phone.

**BzPlot** (package `BlaizioNw.Plot`, drawn by `BlaizioNw.Plot.Browser`): a WebGL2 chart for big
data (line, area, scatter and bar series, millions of points, zoom and pan, a navigator, live
appends). It is not in the component reference; its API is `src/BlaizioNw.Plot` and its demo is
`site/Pages/PlotPage.cs` (`/plot` on the website). Use `BzChart` for a few thousand points or a pie
or radar chart; use `BzPlot` when the data is large or arrives live.

```csharp
new Services().AddBlaizio().AddBlaizioPlot();   // without AddBlaizioPlot nothing is drawn

var plot = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Navigator = true };
var s = plot.Add(new PlotSeries("Sensor", PlotKind.Line));
s.SetData(times, values);        // x ascending for Line, Area and Bar; Take(x, y) keeps your arrays
s.Append(newTimes, newValues);   // live data: only the new points are uploaded
Div(Class("h-96"), new BzPlot { Model = plot }.Render());   // the plot fills its parent's height
```

**BzDataGrid** (package `BlaizioNw.Grid`, run in the browser by `BlaizioNw.Grid.Browser`; the
graph add-on is `BlaizioNw.Grid.Charts`): a virtualized grid for up to a million rows and hundreds of
columns, with multi-column sort, typed filters and quick search, grouping with aggregates, pinned,
resizable and reorderable columns, row and range selection, editing with validation and undo, CSV
export and the ARIA grid keyboard model. Its page in the reference is `data-grid`; the full demo is
`site/Pages/GridPage.cs` (`/grid` on the website). Use `BzDataTable` for a small, read-only table;
use `BzDataGrid` when the data is large or the user edits it. State lives in a `GridModel<TRow>`
(signals: `Sorts`, `Filters`, `Search`, `GroupBy`, `Density`), never in the component.

```csharp
new Services().AddBlaizio().AddBlaizioGrid();   // without AddBlaizioGrid the grid does not scroll

var model = new GridModel<Order>(new GridListSource<Order>(orders),
[
    new(GridColumns.Number<Order>("id", "Order", o => o.Id, "0")) { Pin = GridPin.Left, Width = 90 },
    GridColumns.Text<Order>("customer", "Customer", o => o.Customer),
    new(GridColumns.Currency<Order>("total", "Total", o => o.Total)) { Aggregate = GridAggregate.Sum },
    new(GridColumns.Number<Order>("qty", "Qty", o => o.Quantity, "N0"))
    {
        Set = (o, v) => o.Quantity = Convert.ToInt32(v),           // a Set makes the column editable
        Validate = (_, v) => (double)v! < 1 ? "At least 1" : null,  // an error keeps the editor open
    },
    GridColumns.Status<Order>("status", "Status", o => o.Status, s => s == "Late" ? "negative" : null),
]);
Div(Class("h-[32rem]"), new BzDataGrid<Order> { Model = model }.Render());   // fills its parent's height
```

Columns are copied to change them (`new(GridColumns.X(...)) { Width = 90 }`), since their properties
are init-only. Sparklines and header histograms come from `BlaizioNw.Grid.Charts`:
`GridCharts.Sparkline(id, title, row => values)` is a column, `HeaderExtra = GridCharts.Histogram<T>()`
sits under a header, and `BzGridChartPanel<T>` in `SidePanel` with `GridCharts.ChartButton(panel)` in
`ToolbarExtra` charts the selection (it needs `AddBlaizioPlot()` as well).

**The scheduler chrome** (`BlaizioNw.Scheduler`, a package from the release after 0.2.0, a project in this repository before; it
targets `net10.0-netwasm` and references the scheduler's `Scheduling.Timeline`): Blaizio controls
around the family's scheduler timeline. Not in the component reference; its API is
`src/BlaizioNw.Scheduler` and its demo `site/Pages/SchedulerPage.cs` (`/scheduler` on the website).
Each scheduler feature also has its own page at `/scheduler/demos/<id>` (`site/Pages/SchedulerDemoPage.cs`),
built from the scheduler's `Scheduling.Demos` catalog with this chrome around it (`SchedulerDemoChrome.Modes`
says how much: `Full`, `Overlays` or `None`). Every scheduler feature has its own demo page; a new chrome
feature needs its demo wired on the site and a line in `tests/e2e/scheduler-demos.mjs`.
`BzSchedulerChrome` makes the timeline's hooks, which only set its five signals (`Menu`, `RowMenu`, `Editor`,
`Link`, `Conflict`), and
renders the rest:

```csharp
var chrome = new BzSchedulerChrome { TopInset = 57 };   // a sticky header the editors stay below
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions
{
    ColourOf = e => e.Id % 4,
    Columns = [SchedulerColumns.Avatar("Crew", r => ((Crew)r.Tag!).Role), SchedulerColumns.Load()],
    GroupBy = r => ((Crew)r.Tag!).Department, Minimap = true, Summary = SummaryMode.Events,
}));
var toolbar = chrome.Toolbar(model);   // a BzSchedulerToolbar: ShowFind, ShowFilter, GroupOptions, Trailing, IdPrefix ...
Div(toolbar,
    Div(Class("flex h-[34rem] flex-col"), chrome.View(model)),   // the TimelineView and its empty state
    chrome.Overlays(model),                                      // menus, editors, conflict dialog, toasts
    new BzToastProvider());                                      // the toasts need one on the page
```

- `BzSchedulerToolbar`: Earlier / Today / Later (80% of the visible time), zoom (− / a log `BzSlider`
  over `MinScale`..`MaxScale` that snaps near a preset / +, from 1024 px; then a menu button naming the
  preset or "Custom": Hours ... Quarters, Fit project (Ctrl+0), Fit selection), find, Filter rows
  (`ShowFilter`; `FilterResources` after `FilterDelay` = 120 ms, `CountText` while on; in View below
  768 px), Undo / Redo (named after the edit; hidden with Level while read-only), Level (a split
  button: its arrow opens `SchedulerLevelControl`'s options, From / Until, only the selected events,
  Resources, Respect priority, Allow splits, Longest delay, then a toast with Undo and Details listing
  the moves), and View
  (dependencies, time ranges per tone named by `ToneLabels`, filtered events Hide / Dim while an
  `EventFilter` is set, Rows: Group by from `GroupOptions` (`(string Label, Func<Resource,string>? By)`
  pairs) with collapse / expand all, Layout, Density, Zebra; Footer: Summary, Minimap, Histograms;
  Bars: Style, Critical path; with `ShowHideWeekends` / `ShowWorkingHours` also Hide weekends and
  Working hours only, From / To), and an "N selected" badge with a clear button for two or more selected
  events; in selection mode a selection bar ("N selected", Delete, Copy, Done) instead. Every part has a
  `Show*` bool. On a phone the toolbar is one row that scrolls sideways, and More holds find, the row
  filter, Level options and View.
- **Phones**: below 640 px (and on a short touch screen in landscape) every surface is a bottom sheet
  (`BzSchedulerSheet`: handle, title, close button with the focus, scrolling body, footer in view,
  closes by swipe, backdrop, Escape or Back); 44 px controls under `(pointer: coarse)`, 16 px inputs.
  **A chrome feature is not done until it passes on a phone by touch** (`tests/e2e/lib/scheduler-phone.mjs`,
  iPhone 13 and Pixel 7, CDP touch).
- `SchedulerColumns`: `Name`, `Text`, `Number` (sorts by the number), `Badge` (text and `RangeTone`),
  `Avatar` (name with initials and a detail line) and `Load`, each returning a `TimelineColumn`. On a
  phone use one narrow column.
- `BzSchedulerMenu` (`Model`, `Args`, `ReturnFocus`): a `BzContextMenu` opened at the request's point.
  Event: Edit, Rename, Mark as done, Copy, Cut, previous / next, Zoom to selection, Delete (Delete N
  events for a selection); empty space: Paste here, New event here, New milestone here, Go to today,
  Zoom to fit, Zoom to selection (with a selection). An event also gets Pin here / Unpin, Split here
  (a two-hour pause at the pointer) and Add deadline here (while it has none). After a long press
  (`Args.Touch`) the key-only items come from `Args.Actions` through `RunTouchAction`, once each:
  Edit, Rename, Select several, Pin here / Unpin, Move all parts, Make milestone, Paste, Copy, Cut,
  Delete.
- `BzSchedulerRowMenu` (`Model`, `Args`, `ReturnFocus`): on a grid row or group header
  (`OnRowContextMenu`): Show / Hide histogram, Collapse / Expand (groups and tree parents), Level this row.
- `BzSchedulerEventEditor` (`Model`, `Args`, `ReturnFocus`, `MaxResourceOptions` = 50): a popover at the
  bar (below or above it, whichever has more room, never under `chrome.TopInset`), a bottom sheet on a
  phone; its footer stays in view. Four tabs (`SchedulerEditorTabs`, values held in a `SchedulerEventDraft`): General (name,
  resource, work, Milestone, progress), Schedule (date rule and date, deadline, Pinned, calendar from
  `chrome.Calendars`, priority, buffers), Resources (resources with units, Effort-driven), Links (waits
  for / followed by, each with type, lag or lead, Remove). Save asks `CanEdit` for each kind of
  change, then makes one undo step; a refusal shows inline and keeps it open. `chrome.EditRules = true`
  adds Locks (`SetEditFlags`) and Only between (`SetConstrainTo`) to Schedule, and the title says
  Locked / Partly locked.
- `BzSchedulerQuickCreate`: with `chrome.SelectMode = SelectMode.Report` a drag on empty space reports a
  range (`chrome.Range`) and a short New event form (name, resource) opens by it; Cancel clears it.
- `BzSchedulerLinkEditor` (`Model`, `Args`, `ReturnFocus`): a popover for a dependency (double-click a
  line, or Enter on a selected one): its two events, the type (with a line on what it means), the lag
  in working hours (below 0 a lead), Remove, Cancel, Save; type and lag together are one undo step.
- `BzSchedulerConflictDialog` (`Model`, `Args`, `ReturnFocus`): when an edit breaks a rule
  (`OnConflict`), a popover under the bar (a sheet on a phone) with the timeline's fixes as radios,
  Keep as it is (Escape), Take it back and Apply; a fix says so in a toast with Undo.
  `chrome.ConflictPrompts = false` turns it off; edits inside `History.Batch` are not asked about.
- `BzSchedulerToasts` (`Model`, `Service`, `Duration` = 6 s): a toast with Undo after a delete, Level,
  paste or unlink, and an error toast for a refused edit. `chrome.Toasts = false` turns them off;
  `chrome.ToastService` picks the provider.
- `BzSchedulerSkeleton` (`Rows` = 10, `Label`): grey rows while the schedule loads.
- `chrome.Options(...)` copies every option and still calls a hook you set yourself, after its own.
- **Optional parts** (Timeline 0.7.0 parts 2 and 3), each a `SchedulerChromePart` added with a
  `chrome.Use…` call before `chrome.Toolbar`, in its own project so an app on the base chrome pulls in none
  of their scheduler assemblies (`tests/js/scheduler-projects.test.mjs`):
  - `BlaizioNw.Scheduler.Data` (`Scheduling.Sources`, `.Export`, `.Ics`): `UseSources(loader, new
    SchedulerSourcesOptions { Names, OnSave, FailureToasts })` gives a Sources popover (a switch, a count,
    Load again per source; Load all again), a loading line under the toolbar, a failed-load toast with
    Retry, and Save changes with an unsaved-count badge (`Pending`, `SaveState`); `UseBacklog(items, new
    SchedulerBacklogOptions { Title, Refuse, OnPlanned, LongPress, Search })` an Unplanned-work list of
    `SchedulerBacklogItem(Key, Name, Work)` beside the chart (a drawer on a phone) dragged in by mouse, a
    long press or the keyboard (Enter, the arrows, Enter), with `Refuse`'s reason in a pill and one undo
    that puts the item back; `UseExport(new SchedulerExportOptions { FileName, Title, Csv, Png, Print,
    Ics, Import, ImportRowOf })` an Export menu (CSV, picture with preview, Print or PDF with page
    preview, .ics) and Import a calendar file with a review before Add.
  - `BlaizioNw.Scheduler.Repeat` (`Scheduling.Recurrence`): `UseRepeats()` returns the part; set its
    `Series` to a `SeriesSet` made with `OnRecurringEdit = repeats.Ask` and `SeriesTimeline.Attach` it.
    The editor's Schedule tab gets a Repeat section with a one-line summary; the menu Edit series… and
    Detach from series; changing an occurrence asks This one / This and following / All of them / Cancel
    (a sheet on a phone).
  - `BlaizioNw.Scheduler.Zones` (`Scheduling.TimeZones`): `UseZones(secondZone, common)` adds View's Time
    zone and Second zone pickers (`BzSchedulerZonePicker`) for a schedule of UTC instants.
  - `BlaizioNw.Scheduler.Calendar` (`Scheduling.Calendar`): `UseCalendar()` for a calendar alone
    (`part.Create(schedule, new CalendarOptions { View = CalendarViewKind.Week }, chrome.Options(...))`, then
    `new BzSchedulerCalendar { Part = part, ShowResources = true, ShowHideWeekends = true }`), or
    `UseCalendar(SchedulerCalendarMode.Switch)` and `part.Create(timelineModel, calendarOptions)` for a
    Timeline / Calendar switch in the toolbar over one model (selection, undo, filters, dialogs shared; the
    date kept). `BzSchedulerCalendarToolbar` works alone too: title, Previous / Today / Next, Go to date, the
    view switcher, resources, Hide weekends. "+n more" lists a day (a sheet on a phone), a second tap by
    finger edits. Ui's date picker is `BzCalendar`; the scheduler's are `BzSchedulerCalendar*`.
    Timeline 0.8.0 part 2: `part.Views` may add `CalendarViewKind.List`, `.Year`, `.Days`, `.Weeks` (their
    settings in a second row or a View sheet: list span, Show empty days, the year's tint and legend);
    `part.ByPerson = true` for a column per resource; `part.UsePrint(title)` for Print with a page preview;
    `part.AllowSplit = true` (and `AllowEventTransfer = true` in the timeline's options) for **Split**: the
    timeline and the calendar together, kept on the same dates, events dragged between them, one Undo.
  - `BlaizioNw.Scheduler.EventDialog` (no scheduler assembly beyond the base): `chrome.UseEventDialog(new
    SchedulerEventDialogOptions { Fields, Templates, Hidden, PeopleLookup, OnAttach, OnComment, Who,
    TimeZoneField })` adds the full event editor behind the quick editor's More options and the event menu;
    `BzSchedulerEventDialog.Open(eventId)` / `OpenNew(new EventDefaults { ... })` open it from code. Sections:
    Details, Time, People, Rules, Links, Checklist, Files and notes, Activity, Fields; Save is one undo step;
    details beyond the engine's live in `options.Store` (`SchedulerEventStore`).
  - `BlaizioNw.Scheduler.Assistant` (Scheduling.Assistant): `chrome.UseAssistant(new SchedulerAssistantOptions
    { Calendar = () => part.Calendar, StartOpen, Width, StorageKey, Suggestions, Words, Responder, Footer })`
    adds **Ask** to the toolbar (Ctrl+/ too): a resizable panel beside the chart (`assistant.WrapView`), a
    bottom sheet on a phone. Answers are cards (`SchedulerAnswer.FromTool` + `SchedulerAnswerCards`): events
    (Select all, Show only these), free time (Use this slot), load, conflicts (Show, Propose a fix), critical
    path, what changed, why; a proposal is a `BzApproval` card with ghosts (`timeline.Preview` /
    `calendar.Preview`) until Accept (one undo step, a toast with Undo) or Reject. With no `Responder` it
    reads by rule (`QuickAsk`, no model); a model plugs in as a `ChatResponder` using `assistant.Tools`
    (`DescribeJson()`, `Invoke`, `Call(name, json, callId)` which yields the cards; `RequireHumanAccept` on).
    Never put a model SDK, key or network call in the library.
  - `BlaizioNw.Scheduler.MySchedule` (Scheduling.MySchedule): `new BzMySchedule { Timeline, Requests, Person,
    Now, CalendarFile, OnRefresh, Created, StartTab }` is the person's own schedule as an app (app bar with a
    bell of changes, bottom tabs or a side rail by its own width, Today / Week / Month / Requests, event and
    time off sheets, pull to refresh, reminders as toasts); `new BzSchedulerRequests { Requests }` is the
    planner's inbox (Approve, Decline). Both share one `SchedulerRequests(timeline)` (swaps, time off, notes;
    `Asked`, `Answered`, `NoteSaved` events).
  - In the base chrome: `UseLanguages(locales)` adds View's Language picker (register
    `Scheduling.Locales` with `TimelineLocales.RegisterAll()`); the chrome's words come in eleven languages
    (`SchedulerChromeText`) and a right-to-left locale mirrors it.
  - Live: `/scheduler` (all of them, with the Timeline / Calendar switch), `/scheduler/data` (sources from a
    slow, failing server), `/scheduler/calendar` (the calendar alone), `/scheduler/assistant` (Ask the
    schedule, with a scripted demo model), `/scheduler/my` (My schedule and the inbox) and
    `/scheduler/showcase` (everything together).
- In code whose namespace is under `BlaizioNw`, `Scheduler` now means this namespace: write
  `NetWasm.UI.Reactive.Scheduler.Batch(...)` there.

**Nova Calm** is an opt-in colour preset; Nova stays the default. `ThemePresets.Set("calm")` or a
`BzPresetSwitcher` switches it at runtime (see `references/components/theme-presets.md`); the
`blaizio-theming` skill covers the rest.

## Editable tables

`BzDataTable` edits in place (`EditMode` Cell, Row, Dialog or Drawer; `Editable`, `Setter` and
`Validate` on a `BzPropertyColumn`; `BzEditActionsColumn`), as upstream does with its API names. A
column writes through its `Setter`, and rules come from `Validate`, not DataAnnotations attributes;
see `references/components/table.md`. For a million rows, grouping or undo, use `BzDataGrid`.

## When something does not render

- Nothing shows at all: check that the app was started with `new Services().AddBlaizio()`.
- A popover, menu or dialog does not open or position: the browser scripts are missing, which is
  the same cause.
- Wrong look or missing spacing: a class in your markup is not in any loaded stylesheet.
