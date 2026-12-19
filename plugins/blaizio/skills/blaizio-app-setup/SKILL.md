---
name: blaizio-app-setup
description: Create a new NetWasm.UI app that uses BlaizioNw, or add BlaizioNw (and optionally the NetWasm Scheduler) to an existing one: project file, global.json, Program.cs, index.html, routing, build and publish. Use when starting a Blaizio app or when an app fails to build or start.
---

# Setting up an app with BlaizioNw

BlaizioNw runs on NetWasm.UI: C# compiled to WebAssembly by the NetWasm SDK. There is no Blazor
runtime. The working references for everything below are `samples/Gallery/` (the smallest app) and
`site/` (an app with routing, its own Tailwind sheet and the scheduler) in
https://github.com/james-j-li/blaizio-netwasm.

## Requirements

- .NET SDK **10.0.303** or later.
- `NetWasm.Sdk` **0.17.0** (an MSBuild SDK, pinned in `global.json`).
- `NwUi` / `NwUi.Browser` **0.22.x**, brought by the BlaizioNw packages. NetWasm.UI is 0.x, so a
  minor release may change APIs: if you reference it yourself, keep the range `[0.22.0, 0.23.0)`
  that BlaizioNw is built against.
- Node is not needed to use the library. `blaizio.css` and the browser scripts are committed.

Check what the repository pins today before copying versions: `global.json` and
`Directory.Packages.props` at its root.

## Getting the library

The packages are on [nuget.org](https://www.nuget.org/packages?q=BlaizioNw):

```sh
dotnet add package BlaizioNw.Ui
dotnet add package BlaizioNw.Browser
```

| Package | What it is |
| --- | --- |
| `BlaizioNw.Ui` | The styled components and `blaizio.css` (brings `BlaizioNw.Base` and `BlaizioNw.Syntax`). |
| `BlaizioNw.Browser` | The browser scripts behind `AddBlaizio()`: positioning, focus traps, dismiss, theme. |
| `BlaizioNw.Plot.Browser` | `BzPlot`, drawn with WebGL2 (brings `BlaizioNw.Plot`). |
| `BlaizioNw.Grid.Browser` | `BzDataGrid` in the browser (brings `BlaizioNw.Grid`). |
| `BlaizioNw.Grid.Charts` | Sparkline columns, header histograms and the grid's chart panel. |
| `NetWasmScheduler.Timeline` | The scheduler's timeline (brings `NetWasmScheduler.Engine`). |

`BlaizioNw.Browser` brings `NwUi.Browser`, so you do not reference NetWasm.UI yourself.

To work on the library itself, or to use a commit that is not released, reference the source
instead: add the repository as a submodule
(`git submodule add https://github.com/james-j-li/blaizio-netwasm external/blaizio-netwasm`, then
`git submodule update --init --recursive`) and replace each `PackageReference` below with a
`ProjectReference` to `external/blaizio-netwasm/src/<Package>/<Package>.csproj`.

## Files of a minimal app

`global.json`
```json
{
  "sdk": { "version": "10.0.303", "rollForward": "latestFeature" },
  "msbuild-sdks": { "NetWasm.Sdk": "0.17.0" }
}
```

`MyApp/MyApp.csproj`
```xml
<Project Sdk="NetWasm.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-netwasm</TargetFramework>
    <OutputType>JsModule</OutputType>
    <NetWasmJavaScriptHosts>page</NetWasmJavaScriptHosts>
    <NetWasmGarbageCollector>NetWasm</NetWasmGarbageCollector>
    <NetWasmTypeNames>false</NetWasmTypeNames>
    <RootNamespace>MyApp</RootNamespace>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <!-- "*" is the newest stable version; pin one once your app depends on it. -->
    <PackageReference Include="BlaizioNw.Browser" Version="*" />
    <PackageReference Include="BlaizioNw.Ui" Version="*" />
  </ItemGroup>
  <ItemGroup>
    <Content Include="wwwroot/**" CopyToPublishDirectory="PreserveNewest" Link="%(RecursiveDir)%(Filename)%(Extension)" />
  </ItemGroup>
</Project>
```
If your repository uses central package management, put the version in `Directory.Packages.props`
instead of on the `PackageReference`.

`MyApp/Program.cs`
```csharp
using System.Runtime.InteropServices.JavaScript;
using BlaizioNw.Browser;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace MyApp;

public static partial class Program
{
    public static void Main()
    {
    }

    [JSExport("start")]
    public static void Start() =>
        BrowserApp.Start(new App(), new Services().AddBlaizio(), "#app");
}
```
`AddBlaizio()` registers the browser scripts (positioning, focus traps, dismiss, scroll lock, theme).
Without it overlays never open and the theme does not follow the browser.

`MyApp/App.cs`
```csharp
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace MyApp;

public sealed class App : Component
{
    protected override Node Build()
    {
        ThemeService.Current.Follow();   // light/dark from the stored choice or the system
        return Div(
            new BzToastProvider(),
            Routes(
                NotFound,
                Route("/", HomePage.Build),
                Route("/items/{id}", p => ItemPage.Build(p.Get("id")))));
    }

    private static Node NotFound() => P("Not found");
}
```
Navigate from code with `Router.Current?.Navigate("/items/42")` (`using NetWasm.UI.Routing;`). Plain `<a href>` links work too.

`MyApp/wwwroot/index.html`
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <base href="/" />
  <title>My app</title>
  <link rel="stylesheet" href="app.css" />
  <script>
    // Apply the theme before first paint (same key the ThemeSwitcher stores).
    try {
      const t = localStorage.getItem("blaizio-theme");
      const dark = t === "dark" || ((!t || t === "system") && matchMedia("(prefers-color-scheme: dark)").matches);
      document.documentElement.classList.toggle("dark", dark);
    } catch {}
  </script>
</head>
<body>
  <div id="app"></div>
  <script type="module" src="app.mjs"></script>
</body>
</html>
```
`blaizio.css` is linked automatically from the package; do not add it yourself.

`MyApp/wwwroot/app.mjs` (the file name after `browser/` is your assembly name)
```js
import { open } from "./browser/MyApp.mjs";
const app = await open();
await app.start();
```

## Build, run, publish

```sh
dotnet build
dotnet publish MyApp -c Release -o artifacts/web
# serve artifacts/web with any static server
```
For a single-page app on GitHub Pages, copy `index.html` to `404.html` so deep links reach the
router, and set `<base href="/repo-name/">` if the site is served under a path. The blaizio-netwasm
site's `.github/workflows/pages.yml` does both.

Prerendering is off for BlaizioNw apps for now (`<NetWasmUIPrerender>false</NetWasmUIPrerender>`):
the theme bridge reads the DOM while the app starts, which the Node prerenderer does not have.

## Adding the scheduler

`dotnet add package NetWasmScheduler.Timeline --prerelease` (the scheduler has its own releases,
prereleases for now; source: https://github.com/james-j-li/netwasm-scheduler). Its stylesheet and script
are linked automatically, and its colours follow the Blaizio theme. See the `netwasm-scheduler`
plugin for the API. For a Blaizio toolbar, context menu, editors and toasts around it, also reference
the `BlaizioNw.Scheduler` package (from the release after 0.2.0; before that, the project
`external/blaizio-netwasm/src/BlaizioNw.Scheduler/BlaizioNw.Scheduler.csproj`) and
see "The scheduler chrome" in the `blaizio-components` skill (its toasts need a `BzToastProvider` on
the page). Its optional parts are separate projects next to it, referenced only when used:
`BlaizioNw.Scheduler.Data` (sources, Unplanned work, Export and calendar import),
`BlaizioNw.Scheduler.Repeat` (repeating events), `BlaizioNw.Scheduler.Zones` (time zones) and
`BlaizioNw.Scheduler.Calendar` (day, week, month, list, year and custom-span views, Print, and a Timeline /
Calendar / Split switch), `BlaizioNw.Scheduler.EventDialog` (the full event editor),
`BlaizioNw.Scheduler.Assistant` (Ask the schedule: `chrome.UseAssistant()`) and
`BlaizioNw.Scheduler.MySchedule` (`BzMySchedule`, the person's phone app, and `BzSchedulerRequests`, the
planner's inbox).

## Troubleshooting

- `NETSDK...` or "SDK NetWasm.Sdk not found": `global.json` is missing the `msbuild-sdks` entry, or
  the .NET SDK is older than 10.0.303.
- Warnings fail the build inside the library: it sets `TreatWarningsAsErrors`. Fix the warning;
  do not turn the setting off in the library.
- Blank page: open the console. A 404 for `browser/<Name>.mjs` means `app.mjs` names the wrong
  assembly or the page is served from the wrong root (`<base href>`).
- Utility classes in your markup have no effect: see the `blaizio-theming` skill (`blaizio.css`
  holds only the classes the components use).
