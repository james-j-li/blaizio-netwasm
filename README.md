# BlaizioNw

A port of [Blaizio](https://github.com/blaizio/blaizio) (MIT), a Blazor component library, to
[NetWasm.UI](https://github.com/matengo/NetWasm.UI). C# components compiled to WebAssembly: no
Blazor, no Razor runtime.

| Package | Target | What it holds |
|---|---|---|
| `BlaizioNw.Base` | netstandard2.1 | Headless components: behaviour, ARIA, `data-state`, focus and dismiss handling. No styles. |
| `BlaizioNw.Browser` | net10.0-netwasm | The browser half: Blaizio's TypeScript behaviour modules (bundled to `wwwroot/dist`) and the `[JSImport]` bridge to them. |
| `BlaizioNw.Syntax` | netstandard2.1 | The syntax highlighter CodeBlock uses: 19 languages built in, more through `services.AddBlaizioSyntax(...)`. |
| `BlaizioNw.Ui` | netstandard2.1 | Styled components on top of Base, with `blaizio.css`: Blaizio's look as plain CSS on CSS variables. |
| `BlaizioNw.Plot` | netstandard2.1 | `BzPlot`, a chart for millions of points: the data, the levels of detail, hover and the legend. Not a port: new in this repository. |
| `BlaizioNw.Plot.Browser` | net10.0-netwasm | Draws `BzPlot` with WebGL2 (`plot.mjs`), with a Canvas 2D fallback. `services.AddBlaizioPlot()`. |
| `BlaizioNw.Grid` | netstandard2.1 | `BzDataGrid`, a virtualized data grid for a million rows: the model, sorting, filtering, grouping, selection, editing with undo, CSV, the keyboard model and the pooled DOM. New in this repository. |
| `BlaizioNw.Grid.Browser` | net10.0-netwasm | Runs `BzDataGrid` in the browser (`grid.mjs`): scrolling, column and range drags, the clipboard and downloads. `services.AddBlaizioGrid()`. |
| `BlaizioNw.Grid.Charts` | netstandard2.1 | The grid's graph add-on: sparkline columns, header histograms and a "Chart this" panel drawn with `BzChart` and `BzPlot`. |
| `BlaizioNw.Scheduler` | net10.0-netwasm | The scheduler timeline's toolbar, context menu and event editor, from Blaizio components. Not packed yet: the scheduler is not on NuGet. |

Base and Ui do not reference the browser. They call scripts through `IBzScripts`, so they run under
`NwUi.Testing` in a plain .NET test project.

## Use

```csharp
BrowserApp.Start(new App(), new Services().AddBlaizio(), "#app");
```

```csharp
new BzDialog
{
    ChildContent = new Slot(() => Fragment(
        new BzDialogTrigger { ChildContent = new Slot(() => Text("Edit profile")) },
        new BzDialogContent { ChildContent = new Slot(() => /* … */) })),
}
```

`blaizio.css` is linked into the page automatically. Its colours are CSS variables (`--primary`,
`--background`, `--radius`, …). To restyle, override them after it. Dark mode applies under
`.dark` or `[data-theme="dark"]` on `<html>`. There is no CSS reset: the host page's own
styles stay as they are.

Two colour presets ship in it. **Nova**, Blaizio's purple palette, is the default. **Nova Calm**
is opt-in: the same purple with near-neutral grays, a sidebar a step dimmer than the page and
softer borders, in the manner of today's product dashboards. Turn it on with
`class="preset-calm"` on `<html>`, or at runtime with `ThemePresets.Set("calm")` or a
`BzPresetSwitcher` (the choice is remembered; `site/wwwroot/index.html` shows the pre-paint line
that re-applies it).

## App layer

Beyond the ported families, BlaizioNw adds the pieces an app is assembled from, built on them and
styled the same way:

| Area | Components |
|---|---|
| Frame | `BzAppShell` (sidebar, top bar, page, phone bar), `BzTopBar`, `BzPageHeader` |
| Navigation | `BzSidebarNavItem` and `BzNavLink` (mark the open page from the router), `BzNavTabs` (tabs that are routes), `BzBreadcrumbTrail`, `BzBottomNav`, `BzStepper` |
| Commands | `BzCommandPalette` (Ctrl/Cmd+K, commands as data, recent first), `BzSearchTrigger`, `BzShortcutsDialog` (`?`) |
| Account | `BzScopeSwitcher` (workspace / team), `BzUserMenu`, `BzNotificationCenter` |
| Dashboard | `BzStatCard` (figure, change, sparkline), `BzStatus` / `BzStatusDot`, `BzBanner`, `BzDescriptionList`, `BzTimeline`, `BzSegmentedControl`, `BzFilterBar` |
| Theme | `BzPresetSwitcher`, `ThemePresets` |

The website's **[example app](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard)**
(`site/Pages/Examples`) puts them together: a routed dashboard with issues, projects, activity and
settings, on a desktop and on a phone.

## Status

All 77 of Blaizio's component families are ported, each with a gallery section and browser
checks; a few are marked partial. [PORTING.md](PORTING.md) tracks every family, names each gap,
and holds the porting recipe.

Scripts answer C# through `CallAsync` / `InvokeAsync` (`Interop/BzScripts.cs`).

## Plot

`BzPlot` (`src/BlaizioNw.Plot`) is a chart for big data: line, area, scatter and bar series with
smooth zoom and pan, a navigator, live appends and a tooltip, in the theme's colours. It is new
here, not a port; Blaizio's own `BzChart` (SVG, for a few thousand points) is unchanged.

```csharp
new Services().AddBlaizio().AddBlaizioPlot();

var plot = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Navigator = true };
plot.Add(new PlotSeries("Sensor")).SetData(times, values);   // or Take(x, y) to keep the arrays
Div(Class("h-96"), new BzPlot { Model = plot }.Render());
```

How it divides the work:

- **C# owns the data** as doubles, and a level-of-detail pyramid per sorted series: buckets of 4,
  16, 64… points, each kept as its lowest and highest point in x order. Drawn at a level whose
  bucket fits in a pixel, that is the line's envelope with every spike kept, at 2 to 8 vertices a
  pixel whatever the size of the data. It costs about a third more memory than the points, and an
  append only recomputes the buckets it touched.
- **The GPU gets float32 vertices once** (relative to each series' first x, so precision holds),
  passed as spans: a view of .NET's memory that `plot.mjs` copies straight into a buffer. Small
  levels go up at once; the big ones (the points themselves and the finest levels) go up a chunk at
  a time when a view first draws them, so the first frame of ten million points uploads about a
  megabyte. Appends upload only what changed.
- **The first frame doesn't wait for WebGL.** A WebGL canvas is slow to show its first frame (the
  browser compiles the shaders for the GPU and sets up the canvas), so until a fence says that work
  is done, the chart draws with Canvas 2D on top, then swaps.
- **`plot.mjs` does what runs per frame**: gestures, easing, axes, and the draw calls. When the view
  changes it tells C# once per frame; C# answers in the same call with the level and the vertex range
  for each series and the y range to fit, by binary search, so a frame costs microseconds of C# and
  never draws stale ranges.
- **Hover** is answered in C#: the nearest x by binary search for lines, a grid index for scatter.

`site/Pages/PlotPage.cs` is the demo (`/plot` on the website): 10 million points, a million scatter
points, a live stream and twenty years of bars. Tests: `tests/BlaizioNw.Tests/PlotTests.cs`,
`node --test tests/js/*.test.mjs`, and the `plot` step of `tests/e2e/site.mjs`.

`bench/plot.mjs` compares it with uPlot, ECharts, Chart.js and Plotly drawing the same data in the
same browser (`cd bench/plot && npm ci` first): two line series, zoomed in to 1/2000 of their range,
panned and zoomed back out, 180 view changes in all. Headless Chromium, 4-core Xeon, no GPU
([full results](bench/results/plot-2026-12-07.md)):

| 10,000,000 points | First draw | Mean frame | Frames over 33 ms |
|---|---|---|---|
| BzPlot | 226 ms | 17.9 ms | 4 of 180 |
| uPlot | 177 ms | 28.1 ms | 34 of 180 |
| ECharts | 871 ms | 98.8 ms | 180 of 180 |
| Chart.js | 295 ms | 378.7 ms | 115 of 180 |
| Plotly (scattergl) | did not finish in 3 minutes | | |

Up to a million points BzPlot, uPlot and ECharts all hold 60 fps. uPlot draws its first frame
soonest, with BzPlot 25 to 50 ms behind it (68 ms at 100,000 points, 80 ms at a million). At ten million,
BzPlot's frames cost what they did at a hundred thousand.

## Data Grid

`BzDataGrid` (`src/BlaizioNw.Grid`) is a data grid for large tables: a million rows by hundreds of
columns, with multi-column sort, typed filters (text, number, date, boolean, set) and quick search,
grouping with sum, average, min, max and count, pinned, resizable, reorderable and hidden columns, row
and range selection with TSV copy, editing with typed editors, validation and undo, CSV export,
pagination, three densities, and the ARIA grid keyboard model. It is new here; the ported `BzDataTable`
stays the small, read-only table.

```csharp
new Services().AddBlaizio().AddBlaizioGrid();

var model = new GridModel<Stock>(new GridListSource<Stock>(stocks),
[
    new(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)) { Pin = GridPin.Left },
    new(GridColumns.Currency<Stock>("price", "Price", s => s.Price)) { Aggregate = GridAggregate.Avg },
    GridColumns.Status<Stock>("status", "Status", s => s.Status, v => v == "Halted" ? "negative" : null),
    GridCharts.Sparkline<Stock>("trend", "30 days", s => s.History),      // BlaizioNw.Grid.Charts
]);
Div(Class("h-[32rem]"), new BzDataGrid<Stock> { Model = model }.Render());   // fills its parent's height
```

How it divides the work:

- **C# owns the data and the pipeline.** Columns are read once into typed caches (numbers as doubles,
  text with few distinct values as dictionary codes); sorts are radix and counting sorts over them,
  stable from the last key to the first; filters are one pass, and a search that extends the last one
  narrows the last result. Grouping, aggregates, selection (select-all is a flag, not a set), editing
  and undo are in the model, which is what the unit tests drive.
- **The DOM is a fixed pool.** Rows and cells are kept instances reused as the window moves in chunks;
  scrolling changes their text and position, and no element is created after the first paint. Past 8
  million pixels the scroll space is scaled, so a million rows scroll the same way as a thousand.
- **`grid.mjs` does what runs per frame**: the scroll window, column resize and reorder drags, the range
  drag with auto-scroll, FLIP on sort and filter (off with reduced motion), the clipboard and downloads.
- **The graph add-on** (`src/BlaizioNw.Grid.Charts`) draws sparklines as one SVG path per cell, a
  histogram under a header, and a panel that charts the selected range or chosen columns, with `BzChart`
  for small data and `BzPlot` for large; it follows every sort, filter and edit.

`site/Pages/GridPage.cs` is the demo (`/grid` on the website): a market of 100,000 rows (up to a
million) with sparklines, histograms, grouping and the chart panel, 2,000 editable orders, and 10,000
rows by 200 columns. Tests: `GridTests`, `GridPipelineTests` and `GridChartsTests`,
`node --test tests/js/*.test.mjs`, and `tests/e2e/grid.mjs` on the website.

### Benchmark

`bench/grid.mjs` runs the same seeded dataset through BzDataGrid and six other grids in headless
Chromium (no GPU, 4-core 2.1 GHz Xeon, 1200×600 box, median of 3 runs). One million rows by 16 columns:

| Library | First render | Scroll: mean / p95 frame | Sort price / name | Filter 1 / 2 | Memory | DOM elements |
|---|---|---|---|---|---|---|
| BzDataGrid | 382 ms | 18.8 / 27.9 ms | 118 / 706 ms | 72 / 85 ms | 158 MB | 2,013 |
| AG Grid Community 36.3 | 1,333 ms | 22.5 / 68.7 ms | 4,940 / 6,086 ms | 2,600 / 1,300 ms | 480 MB | 670 |
| Tabulator 6.7 | 684 ms | 43.6 / 82.3 ms | 7,736 / 7,814 ms | 2,015 / 1,208 ms | 424 MB | 2,505 |
| TanStack Table 9.3 + Virtual | 1,898 ms | 20.7 / 64.4 ms | 6,050 / 9,628 ms | 2,894 / 1,791 ms | 753 MB | 297 |
| RevoGrid 4.32 | 234 ms | 18.8 / 27.7 ms | 1,068 / 4,036 ms | 1,037 / 1,394 ms | 279 MB | 456 |
| Handsontable 18.1 | 249 ms | 17.4 / 35.4 ms | 6,099 / 10,424 ms | 784 / 879 ms | 300 MB | 361 |
| Glide Data Grid 6.0 (canvas) | 143 ms | 16.7 / 18.2 ms | 1,622 / 4,299 ms | 4,900 / 5,056 ms | 271 MB | 30 |

BzDataGrid sorts and filters a million rows fastest here and uses the least memory (the data included,
in WebAssembly memory); its first render is third, and it keeps more elements in the page than all but
Tabulator. At 10,000 rows its first render (251 ms) is the slowest of the seven; at 100,000 it is in
the middle. All sizes, the method
and the notes: [bench/results/grid-2026-12-08.md](bench/results/grid-2026-12-08.md). Run it with
`cd bench/grid && npm ci && npm run build`, publish the site to `artifacts/site`, then
`node bench/grid.mjs artifacts/site`.

## Scheduler chrome

`src/BlaizioNw.Scheduler` (namespace `BlaizioNw.Scheduler`) puts BlaizioNw around the family's
[scheduler](https://github.com/james-j-li/netwasm-scheduler) timeline: a toolbar, a context menu and an
event editor, made of Blaizio components and wired through the timeline's hooks. Live at
[`/scheduler`](https://james-j-li.github.io/blaizio-netwasm/scheduler).

```csharp
var chrome = new BzSchedulerChrome();
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions { ColourOf = e => e.Id % 4 }));

Div(chrome.Toolbar(model),                                   // BzSchedulerToolbar
    Div(Class("flex h-[34rem] flex-col"), chrome.View(model)), // the TimelineView; give it a height
    chrome.Overlays(model));                                  // BzSchedulerMenu + BzSchedulerEventEditor
```

- **`BzSchedulerToolbar`**: Earlier / Today / Later, Hours | Days | Weeks, find (Enter for the next
  match), Undo and Redo named after the edit, Level, and a View popover (dependency lines Off / Focus /
  All, density, soft or solid bars, zebra rows, critical path). `Show*` hides a part, `Trailing` takes
  your own controls, `IdPrefix` gives the controls ids. Undo, Redo and Level hide while read-only.
- **`BzSchedulerMenu`**: right-click, long-press, the Menu key or Shift+F10. On an event: Edit…,
  Rename, previous / next on its resource, Delete; on empty space: New event here (four hours, then its
  name), Go to today. Edits go the keyboard's way, so `CanEdit` is asked.
- **`BzSchedulerEventEditor`**: Shift+Enter, Enter twice, or Edit… in the menu. A popover at the bar
  (a dialog below 640 px): name, resource (a combobox that lists at most 50 matches, for thousands of
  resources), start no earlier than, work in hours, what the schedule made of it, and Delete, Cancel,
  Save. Save goes through the model's edit methods, so it animates and undoes; it takes one undo step
  per kind of change (place, work, name), since the model has no edit that changes several at once.

The chrome's hooks only set two signals (`chrome.Menu`, `chrome.Editor`); the components can be used
on their own with your own signals. It is not on NuGet yet (`IsPackable=false`), because the scheduler
is not: reference the project, with the scheduler as a submodule. It targets `net10.0-netwasm`, as the
timeline does. One snag: in code whose namespace is under `BlaizioNw` (say `BlaizioNw.MyApp`), the
namespace `BlaizioNw.Scheduler` hides NetWasm.UI's `Scheduler` class; write
`NetWasm.UI.Reactive.Scheduler` there.

## Website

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
at `/scheduler`: its timeline component, live and in this theme, with the chrome above. It is a git submodule in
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

## Build with AI

`plugins/` holds a [Claude Code](https://claude.com/claude-code) plugin marketplace, so an AI
assistant writes BlaizioNw code from this repository's real APIs instead of guessing from Blazor.

```sh
/plugin marketplace add james-j-li/blaizio-netwasm
/plugin install blaizio@blaizio-netwasm             # the components
/plugin install netwasm-scheduler@blaizio-netwasm   # the scheduler (its skills live in that repository)
```

Opening this repository in Claude Code offers both, from `.claude/settings.json`.

| Skill | For |
|---|---|
| `blaizio-app-setup` | A new app, or adding BlaizioNw to one: project file, `global.json`, start-up, routing, publishing. |
| `blaizio-components` | Writing UI. Its `references/` has one file per component page: the public API and the live demo's source. |
| `blaizio-theming` | Colours, dark mode, radius, per-instance styling, Tailwind classes in app markup. |
| `blaizio-testing` | Unit tests with NwUi.Testing and browser checks with Playwright. |
| `blaizio-contributing` | Changing this repository: the porting checklist around PORTING.md. |

The component reference is generated. After adding or changing a component, run
`node plugins/blaizio/scripts/gen-reference.mjs` and commit the result, which includes the website's
`site/wwwroot/llms.txt`. CI runs it with `--check` and fails when it is stale.

## Build

Requires .NET SDK 10.0.303 or later (NetWasm's minimum; pinned in `global.json`).

```sh
dotnet build && dotnet test
dotnet publish samples/Gallery -c Debug -o artifacts/gallery
for t in tests/e2e/*.mjs; do case "${t##*/}" in site.mjs|example.mjs|grid.mjs) ;; *) node $t artifacts/gallery || break ;; esac; done   # needs playwright
```

Node is a development-only dependency, used in two places:
- `src/BlaizioNw.Browser/lib`: `pnpm install && pnpm build` rebuilds the behaviour bundle.
- `styles/`: `pnpm install && pnpm build` regenerates `blaizio.css` after a ported component
  adds classes, and `site/wwwroot/site.tw.css` (the library sheet plus the site's own classes,
  built together so utilities keep Tailwind's order).

Both outputs are committed, so a consumer never needs Node.

## Special thanks

This repository is a port; the credit for what it ports belongs elsewhere.

- **[NetWasm.UI](https://github.com/matengo/NetWasm.UI)**, by its creator
  [matengo](https://github.com/matengo): the framework everything here runs on. The reactive
  model, the rendering and the C#-to-WebAssembly toolchain are theirs.
- **[Blaizio](https://github.com/blaizio/blaizio)** and its contributors: the components, their
  design, behaviour and accessibility, and the styling. This port translates their work to
  NetWasm.UI; the ideas are theirs.

## Licence

MIT, see [LICENSE.md](LICENSE.md). It is derived from Blaizio (MIT): its licence is in
[upstream/LICENSE-blaizio.md](upstream/LICENSE-blaizio.md), and the commit it was taken from is in
`upstream/BLAIZIO_COMMIT`.
