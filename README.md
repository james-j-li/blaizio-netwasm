<div align="center">

# BlaizioNw

**C# UI components for the browser, compiled to WebAssembly.**<br>
77 components, a chart for 10 million points, a data grid for 1 million rows and a scheduler.<br>
Built on [NetWasm.UI](https://github.com/matengo/NetWasm.UI): no Blazor, no Razor, no JavaScript to write.

[![CI](https://github.com/james-j-li/blaizio-netwasm/actions/workflows/ci.yml/badge.svg?branch=claude/charming-dirac-nf3ecn)](https://github.com/james-j-li/blaizio-netwasm/actions/workflows/ci.yml)
[![Version](https://img.shields.io/badge/version-0.2.0-8b5cf6.svg)](CHANGELOG.md)
[![NuGet](https://img.shields.io/nuget/v/BlaizioNw.Ui.svg?label=nuget)](https://www.nuget.org/packages/BlaizioNw.Ui)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
[![PRs welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](CONTRIBUTING.md)

[**Website**](https://james-j-li.github.io/blaizio-netwasm/) ·
[Components](https://james-j-li.github.io/blaizio-netwasm/components) ·
[Plot](https://james-j-li.github.io/blaizio-netwasm/plot) ·
[Data grid](https://james-j-li.github.io/blaizio-netwasm/grid) ·
[Scheduler](https://james-j-li.github.io/blaizio-netwasm/scheduler) ·
[Scheduler demos](https://james-j-li.github.io/blaizio-netwasm/scheduler/demos) ·
[Team calendar](https://james-j-li.github.io/blaizio-netwasm/scheduler/calendar) ·
[Full event editor](https://james-j-li.github.io/blaizio-netwasm/scheduler/event-dialog) ·
[Ask the schedule](https://james-j-li.github.io/blaizio-netwasm/scheduler/assistant) ·
[My schedule](https://james-j-li.github.io/blaizio-netwasm/scheduler/my) ·
[Everything together](https://james-j-li.github.io/blaizio-netwasm/scheduler/showcase) ·
[Example app](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard) ·
[ERP example](https://james-j-li.github.io/blaizio-netwasm/examples/erp)

</div>

## Quick start

BlaizioNw is on NuGet. You need the .NET SDK 10.0.303 or later, and `NetWasm.Sdk` in your
`global.json`. The scheduler has its own releases, prereleases for now, so it takes `--prerelease`.

```sh
dotnet add package BlaizioNw.Ui
dotnet add package BlaizioNw.Browser

# As you need them: BzPlot, BzDataGrid (and its charts), the scheduler
dotnet add package BlaizioNw.Plot.Browser
dotnet add package BlaizioNw.Grid.Browser
dotnet add package BlaizioNw.Grid.Charts
dotnet add package NetWasmScheduler.Timeline --prerelease
```

```json
// global.json
{
  "sdk": { "version": "10.0.303", "rollForward": "latestFeature" },
  "msbuild-sdks": { "NetWasm.Sdk": "0.17.0" }
}
```

```xml
<!-- MyApp.csproj -->
<Project Sdk="NetWasm.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-netwasm</TargetFramework>
    <OutputType>JsModule</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <!-- "*" is the newest stable version; pin one once your app depends on it. -->
    <PackageReference Include="BlaizioNw.Browser" Version="*" />
    <PackageReference Include="BlaizioNw.Ui" Version="*" />
  </ItemGroup>
</Project>
```

```csharp
// Program.cs
[JSExport("start")]
public static void Start() =>
    BrowserApp.Start(new App(), new Services().AddBlaizio(), "#app");

// App.cs (using NetWasm.UI.Reactive for Signal)
public sealed class App : Component
{
    protected override Node Build()
    {
        var count = new Signal<int>(0);
        return Div(
            new BzButton { OnClick = () => count.Value++, ChildContent = new Slot(() => "Click me") },
            P(Text(() => $"Clicked {count.Value} times")));
    }
}
```

The full setup (`global.json`, `index.html`, routing, publishing) is in
[docs/getting-started.md](docs/getting-started.md). Every component's live demo and source is on the
[website](https://james-j-li.github.io/blaizio-netwasm/components).

### Big data in a few lines

```csharp
new Services().AddBlaizio().AddBlaizioPlot().AddBlaizioGrid();

// A chart for millions of points
var plot = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Navigator = true };
plot.Add(new PlotSeries("Sensor")).SetData(times, values);
Div(Class("h-96"), new BzPlot { Model = plot }.Render());

// A grid for a million rows
var grid = new GridModel<Stock>(new GridListSource<Stock>(stocks),
[
    new(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)) { Pin = GridPin.Left },
    new(GridColumns.Currency<Stock>("price", "Price", s => s.Price)) { Aggregate = GridAggregate.Avg },
]);
Div(Class("h-[32rem]"), new BzDataGrid<Stock> { Model = grid }.Render());
```

## Performance

Same data, same browser (headless Chromium, 4-core Xeon, **no GPU**). Scripts and full results are in
[`bench/`](bench/results).

<table>
<tr>
<td width="33%"><a href="https://james-j-li.github.io/blaizio-netwasm/plot"><img src="docs/images/plot.png" alt="BzPlot with a million points"></a></td>
<td width="33%"><a href="https://james-j-li.github.io/blaizio-netwasm/grid"><img src="docs/images/grid.png" alt="BzDataGrid with 100,000 rows and the chart panel"></a></td>
<td width="33%"><a href="https://james-j-li.github.io/blaizio-netwasm/scheduler"><img src="docs/images/scheduler.png" alt="The scheduler timeline at Weeks zoom"></a></td>
</tr>
<tr><td align="center"><b>BzPlot</b></td><td align="center"><b>BzDataGrid</b></td><td align="center"><b>Scheduler</b></td></tr>
</table>

**BzPlot**, 10 million points, zoom and pan ([results](bench/results/plot-2026-12-08.md))

| | First draw | Mean frame | Frames over 33 ms |
|---|---|---|---|
| **BzPlot** | **140 ms** | **21.7 ms** | **16 / 180** |
| uPlot | 209 ms | 32.5 ms | 47 / 180 |
| ECharts | 1,564 ms | 127.8 ms | 180 / 180 |
| Chart.js | 447 ms | 463.2 ms | 123 / 180 |

**BzDataGrid**, 1 million rows × 16 columns ([results](bench/results/grid-2026-12-08.md), 7 grids)

| | First render | Sort | Filter | Memory |
|---|---|---|---|---|
| **BzDataGrid** | 382 ms | **118 ms** | **72 ms** | **158 MB** |
| Glide Data Grid | **143 ms** | 1,622 ms | 4,900 ms | 271 MB |
| RevoGrid | 234 ms | 1,068 ms | 1,037 ms | 279 MB |
| AG Grid Community | 1,333 ms | 4,940 ms | 2,600 ms | 480 MB |

**Scheduler**, 100,000 events on 5,000 resources ([results](https://github.com/james-j-li/netwasm-scheduler/tree/HEAD/bench/results))

| First bars on screen | Scroll frames over 33 ms | Drag and drop, to next frame | WebAssembly size |
|---|---|---|---|
| 445 ms | 0 / 239 | 14 ms | 938 KB |

Server rendering against client rendering for the scheduler on 4G: the website's pages rendered in the browser only
and prerendered ([results](bench/results/scheduler-rendering-2026-12-20-today.md)), and the
[Ssr sample](samples/Ssr)'s schedule rendered per request ([results](bench/results/ssr-schedule-2026-12-20.md)). The
timeline's HTML opens on today with its rows and bars (`TimelineViewport.Start`), and hydration keeps them where they
are. The sample's page downloads 2.1 MB against the site's 4.5 MB, so its own browser-only time is in brackets:

| | Browser only (site) | Prerendered (site) | Per request (Ssr sample) |
|---|---|---|---|
| First paint | 5.3 s | **0.5 s** | **0.4 s** (2.3 s) |
| Timeline's bars visible | 5.2 s | **0.5 s** | **0.3 s** (2.5 s) |
| Calendar's events visible | 5.2 s | **0.5 s** | not measured |
| Interactive | 5.2 to 5.3 s | 4.9 to 5.0 s | 2.4 s (2.5 s) |
| Phone (4x slower CPU): bars visible | 5.9 to 6.2 s | **0.5 to 0.6 s** | **0.4 s** (3.0 s) |
| Server time per page | none | none (at publish) | 7 ms, 33 ms with 10 at once |

How they get there: [docs/architecture.md](docs/architecture.md).

## Server rendering

BlaizioNw runs in both of NetWasm.UI 0.22's rendering modes, with the same components:

| | Client only (before) | Static prerender | Per-request SSR |
|---|---|---|---|
| First response | an empty `#app`; content after the Wasm runs | each listed route's first screen, made at publish time | the page for this request, with its data |
| Host | any static host | any static host (GitHub Pages, Netlify, ...) | a server: ASP.NET Core (`NwUi.AspNetCore`) or wasi:http |
| Data | loaded in the browser | initial/loading state (no `localStorage`, no API) | loaded on the server, sent with the page (keyed `Resource`) |
| Start-up | the app builds the DOM | the app hydrates the snapshot (`NetWasmUIHydrate`) | the app hydrates the server's DOM |
| Cost | free | free | a server |

- **Static prerender** is what [the website](https://james-j-li.github.io/blaizio-netwasm/) does:
  `NetWasmUIPrerender`, `NetWasmUIHydrate` and `NetWasmUIPrerenderShell=404.html` in
  [site/BlaizioNw.Site.csproj](site/BlaizioNw.Site.csproj), one `NetWasmUIPrerenderRoute` per page.
- **Per-request SSR** is shown by [samples/Ssr](samples/Ssr) (not hosted): an ASP.NET Core server with
  `MapNetWasmUI<AppRoot>()`, a dialog, a theme switch, a data grid whose orders travel with the page, and
  `/schedule`: the scheduler with its BlaizioNw chrome and a week calendar, each team's jobs from the server's
  store per request (`BlaizioNw.Scheduler` and `.Scheduler.Calendar` have a `net10.0` build for this).
  Run it with `dotnet run --project samples/Ssr/Ssr.Server` and open the printed URL.

What the library guarantees:

- **No DOM needed to render.** Theme, media query and cookie readings go through guarded functions that
  answer defaults without a page; scripts, the grid's and the plot's browser halves do nothing there and
  start when the app hydrates (in `OnMount`, which the server skips).
- **Nothing shared between renders.** State the library keeps behind the scenes (the default theme
  service, toasts, the hover card coordinator, generated ids) is a `RenderLocal`: one per app in the
  browser, one per render on a server, so concurrent renders never see each other's signals and ids
  start at 1 in each, as in the browser.
- **The first render matches the browser's.** The theme is applied on mount and by `index.html`'s inline
  script (no flash), not read while rendering. Where a page differs (live data, "now", a data grid's
  scroll window), hydration replaces those nodes and logs a console warning.

Limits of the NwUi.Server preview: every response is 200 (also for unknown routes); no streaming (the
page waits for its data, up to the render timeout); event handlers work only after the Wasm has loaded
and hydrated; only keyed resources are transferred. The scheduler's pages on the website are
prerendered at publish time, opened on today.

## What's included

| Package | What it holds |
|---|---|
| `BlaizioNw.Ui` | 77 styled components: buttons, forms, dialogs, menus, tables, calendar, charts, an app layer (app shell, command palette, stat cards), and AI building blocks (chat panel, prompt box, thinking indicator, streaming text). |
| `BlaizioNw.Base` | The same components headless: behaviour, ARIA and focus handling, no styles. |
| `BlaizioNw.Plot` | `BzPlot`: line, area, scatter and bar charts for millions of points, drawn with WebGL2. |
| `BlaizioNw.Grid` | `BzDataGrid`: sort, filter, group, edit, select and export a million rows. |
| `BlaizioNw.Grid.Charts` | Sparklines, header histograms and a chart panel for the grid. |
| `BlaizioNw.Scheduler` | The scheduler timeline's toolbar (zoom, row filter, grouping, layout, footer, Level with options), bar and row menus, a tabbed event editor, link editor, conflict dialog, toasts with Undo, grid columns and loading skeleton, from Blaizio components; on a phone every surface is a bottom sheet and the menu offers the timeline's touch actions; a language picker, and its words in eleven languages (right to left mirrored). Optional parts in their own projects, so the base pulls in none of their scheduler assemblies: `BlaizioNw.Scheduler.Data` (event sources with Save and Retry, an Unplanned-work list to drag in, Export to CSV, PNG, print and .ics, and calendar import), `BlaizioNw.Scheduler.Repeat` (repeating events), `BlaizioNw.Scheduler.Zones` (time zone pickers) `BlaizioNw.Scheduler.Calendar` (day, week, month, list, year and custom-span views with their own toolbar, Print, and a Timeline / Calendar / Split switch) `BlaizioNw.Scheduler.EventDialog` (the full event editor), `BlaizioNw.Scheduler.Assistant` (Ask the schedule: a panel or phone sheet that answers questions about the schedule as cards and previews proposed changes for the person to accept; rule-based with no model, or your own model through a `ChatResponder`) and `BlaizioNw.Scheduler.MySchedule` (My schedule as a phone app for the people on the schedule, and the planner's requests inbox). Packed from the next release, each depending on the `NetWasmScheduler.*` packages it uses (the scheduler's own release, published first). See [the scheduler chrome](docs/website-and-scheduler.md#scheduler-chrome); every scheduler feature has its own [demo page](https://james-j-li.github.io/blaizio-netwasm/scheduler/demos) with the chrome around it. |
| `BlaizioNw.Syntax` | Syntax highlighting for `CodeBlock`, 19 languages. |
| `BlaizioNw.Mcp` | An MCP server for coding assistants: the component reference, demo source and guides, offline (`dnx BlaizioNw.Mcp`). |
| [netwasm-scheduler](https://github.com/james-j-li/netwasm-scheduler) | A resource timeline and scheduling engine, in the same theme. |

Each `*.Browser` package is the browser half of the one above it. Theming is plain CSS variables, with
dark mode and two colour presets: [docs/theming.md](docs/theming.md).

## Documentation

- [Changelog](CHANGELOG.md): what changed in each version
- [Getting started](docs/getting-started.md): a new app, step by step
- [Theming and the app layer](docs/theming.md)
- [How the plot and the grid are built](docs/architecture.md)
- [The website and the scheduler](docs/website-and-scheduler.md)
- [AI components and the MCP server](docs/ai-components.md): a chat for any model, and docs for coding assistants
- [Pawtrace](https://github.com/james-j-li/Pawtrace), the family's AI agent UI kit on BlaizioNw: its agent flow, "Ask your data" and AI usage demos run on [its own site](https://james-j-li.github.io/Pawtrace/), linked from the site's AI category
- [Porting status](PORTING.md): every Blaizio family and its gaps

**Build with AI.** An MCP server gives Claude Code, Cursor, VS Code and other coding assistants the
real APIs and working demo source, offline: `claude mcp add blaizio -- dnx BlaizioNw.Mcp --yes`
(other assistants: [docs/ai-components.md](docs/ai-components.md#coding-assistants-the-mcp-server)).
A [Claude Code](https://claude.com/claude-code) plugin does the same with skills:
`/plugin marketplace add james-j-li/blaizio-netwasm`, then `/plugin install blaizio@blaizio-netwasm`.

## Contributing

Contributions from anyone are welcome: bugs, fixes, demos, benchmarks and new components. Read
[CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md). Report security
problems privately, as [SECURITY.md](SECURITY.md) describes.

## Thanks

- **[NetWasm.UI](https://github.com/matengo/NetWasm.UI)** by [matengo](https://github.com/matengo):
  the framework, its reactive model and its C#-to-WebAssembly toolchain.
- **[Blaizio](https://github.com/blaizio/blaizio)** and its contributors: the components, their design,
  behaviour, accessibility and styling, which this library ports.

## Licence

[MIT](LICENSE.md). Derived from Blaizio (MIT): see [upstream/LICENSE-blaizio.md](upstream/LICENSE-blaizio.md).
