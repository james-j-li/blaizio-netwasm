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
- `NetWasm.Sdk` **0.16.0** (an MSBuild SDK, pinned in `global.json`).
- `NwUi` / `NwUi.Browser` **0.20.x**. NetWasm.UI is 0.x, so a minor release may change APIs: keep
  the range `[0.20.0, 0.21.0)` that BlaizioNw is built against.
- Node is not needed to use the library. `blaizio.css` and the browser scripts are committed.

Check what the repository pins today before copying versions: `global.json` and
`Directory.Packages.props` at its root.

## Getting the library

The packages (`BlaizioNw.Base`, `BlaizioNw.Browser`, `BlaizioNw.Syntax`, `BlaizioNw.Ui`) are not on
a NuGet feed yet. Reference the source:

```sh
git submodule add https://github.com/james-j-li/blaizio-netwasm external/blaizio-netwasm
git submodule update --init --recursive   # BlaizioNw itself holds the scheduler as a submodule
```

Then use `ProjectReference`s (below). The library's own `Directory.Build.props` and
`Directory.Packages.props` apply to its projects, so you do not copy them. Alternatively run
`dotnet pack` on the four projects into a local folder and add that folder as a NuGet source.

## Files of a minimal app

`global.json`
```json
{
  "sdk": { "version": "10.0.303", "rollForward": "latestFeature" },
  "msbuild-sdks": { "NetWasm.Sdk": "0.16.0" }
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
    <PackageReference Include="NwUi.Browser" Version="[0.20.0, 0.21.0)" />
    <ProjectReference Include="../external/blaizio-netwasm/src/BlaizioNw.Browser/BlaizioNw.Browser.csproj" />
    <ProjectReference Include="../external/blaizio-netwasm/src/BlaizioNw.Ui/BlaizioNw.Ui.csproj" />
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

Reference `external/blaizio-netwasm/external/netwasm-scheduler/src/Scheduling.Timeline/Scheduling.Timeline.csproj`
(or your own submodule of https://github.com/james-j-li/netwasm-scheduler). Its stylesheet and script
are linked automatically, and its colours follow the Blaizio theme. See the `netwasm-scheduler`
plugin for the API. For a Blaizio toolbar, context menu, editors and toasts around it, also reference
`external/blaizio-netwasm/src/BlaizioNw.Scheduler/BlaizioNw.Scheduler.csproj` (not on NuGet yet) and
see "The scheduler chrome" in the `blaizio-components` skill (its toasts need a `BzToastProvider` on
the page).

## Troubleshooting

- `NETSDK...` or "SDK NetWasm.Sdk not found": `global.json` is missing the `msbuild-sdks` entry, or
  the .NET SDK is older than 10.0.303.
- Warnings fail the build inside the library: it sets `TreatWarningsAsErrors`. Fix the warning;
  do not turn the setting off in the library.
- Blank page: open the console. A 404 for `browser/<Name>.mjs` means `app.mjs` names the wrong
  assembly or the page is served from the wrong root (`<base href>`).
- Utility classes in your markup have no effect: see the `blaizio-theming` skill (`blaizio.css`
  holds only the classes the components use).
