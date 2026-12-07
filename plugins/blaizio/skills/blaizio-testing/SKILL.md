---
name: blaizio-testing
description: Write and run tests for BlaizioNw components and the apps built with them - fast in-memory tests with NwUi.Testing and xunit, and browser checks with Playwright against a published app. Use when adding tests, checking behaviour like keyboard and ARIA, or verifying a change before a PR.
---

# Testing BlaizioNw code

Two layers, as the library itself does:

| Layer | What | Where in blaizio-netwasm |
|---|---|---|
| Unit | Render a component into an in-memory DOM with `NwUi.Testing`, click, type, assert attributes. No browser, runs in a plain .NET test project. | `tests/BlaizioNw.Tests/*Tests.cs` |
| Browser | Publish an app, serve it, drive Chromium with Playwright, fail on any console error. | `tests/e2e/*.mjs` against `samples/Gallery` |

`BlaizioNw.Base` and `BlaizioNw.Ui` never touch the browser directly; they call scripts through
`IBzScripts`. That is why they run under `NwUi.Testing`, and why a test can fake the scripts.

## Unit tests

Project file (as `tests/BlaizioNw.Tests/BlaizioNw.Tests.csproj`): `net10.0`, packages
`NwUi.Testing`, `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, and a
`ProjectReference` to `BlaizioNw.Ui`. Copy `tests/BlaizioNw.Tests/TestHost.cs` and
`FakeScripts.cs` into it: components call browser scripts through `IBzScripts`, and
`TestHost.Render(component)` renders with a `FakeScripts` standing in for the browser.

```csharp
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

public class SaveButtonTests
{
    [Fact]
    public void Loading_disables_the_button_and_announces_busy()
    {
        var loading = new Signal<bool>(false);
        using var r = TestHost.Render(new BzButton
        {
            Loading = loading,
            Attributes = [Attr("data-test", "save")],
            OnClick = () => loading.Value = true,
            ChildContent = new Slot(() => "Save"),
        });

        r.Click(r.Find("[data-test=save]"));

        Assert.Equal("true", r.Find("[data-test=save]").GetAttribute("aria-busy"));
        Assert.True(r.Find("[data-test=save]").HasAttribute("disabled"));
    }
}
```

The renderer (`r`) has `Find(selector)`, `FindAll(selector)`, `Click(el)`, `KeyDown(el, "ArrowDown")`,
`Input(el, "text")`, `Change(...)`, `Focus(el)`, `Focused`, and `Dispatch(...)` for other events.
Elements have `GetAttribute`, `HasAttribute`, `Text`, `Tag`, `Parent`, `Children`, `FindAll`. After work that is
queued rather than immediate (timers, batched effects), call `Scheduler.Flush()`.

To check what a component asked of the browser, or to play a script's callback, keep the fake:

```csharp
var scripts = new FakeScripts();
using var r = TestHost.Render(component, scripts);   // = TestRenderer.Render(component, new Services().Add<IBzScripts>(scripts))
// scripts.Calls lists "module.function" calls; scripts.Live the created script handles,
// whose callbacks a test can play (a dismiss request, a placement).
```

What to assert: what a user and an assistive technology observe. Roles, `aria-*`,
`data-state`, focus moves, keys, and the values your signals end up with. Use `data-test`
attributes or roles as selectors, not the styling classes.

## Browser checks

```sh
dotnet publish samples/Gallery -c Debug -o artifacts/gallery
for t in tests/e2e/*.mjs; do [ "${t##*/}" = site.mjs ] || node $t artifacts/gallery || break; done
dotnet publish site -c Release -o artifacts/site && cp artifacts/site/index.html artifacts/site/404.html
node tests/e2e/site.mjs artifacts/site
```

They need the `playwright` package and a Chromium it can launch. Each script serves the folder
with a tiny Node HTTP server, so copy `tests/e2e/smoke.mjs` as the template for your own app:
it fails on any console error, then exercises a dialog (open, focus inside, Escape, focus returns).

Run every script after changing a shared primitive (`src/BlaizioNw.Base/Primitives`): a change made
for one family can break another.

## In this repository

```sh
dotnet build BlaizioNw.slnx      # warnings are errors
dotnet test tests/BlaizioNw.Tests
```
There is no CI job for tests yet (only the Pages workflow), so run them locally before a PR and say
which ones you ran.
