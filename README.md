# BlaizioNw

A port of [Blaizio](https://github.com/blaizio/blaizio) (MIT), a Blazor component library, to
[NetWasm.UI](https://github.com/matengo/NetWasm.UI). C# components compiled to WebAssembly: no
Blazor, no Razor runtime.

| Package | Target | What it holds |
|---|---|---|
| `BlaizioNw.Base` | netstandard2.1 | Headless components: behaviour, ARIA, `data-state`, focus and dismiss handling. No styles. |
| `BlaizioNw.Browser` | net10.0-netwasm | The browser half: Blaizio's TypeScript behaviour modules (bundled to `wwwroot/dist`) and the `[JSImport]` bridge to them. |
| `BlaizioNw.Ui` | netstandard2.1 | Styled components on top of Base, with `blaizio.css`: Blaizio's look as plain CSS on CSS variables. |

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

## Status

The bridge and the first families are working: Dialog, Button and Spinner. Every family is
tracked in [PORTING.md](PORTING.md), along with the recipe for porting the next one.

## Build

Requires .NET SDK 10.0.303 or later (NetWasm's minimum; pinned in `global.json`).

```sh
dotnet build && dotnet test
dotnet publish samples/Gallery -c Debug -o artifacts/gallery
node tests/e2e/smoke.mjs artifacts/gallery      # needs the playwright package
```

Node is a development-only dependency, used in two places:
- `src/BlaizioNw.Browser/lib`: `pnpm install && pnpm build` rebuilds the behaviour bundle.
- `styles/`: `pnpm install && pnpm build` regenerates `blaizio.css` after a ported component
  adds classes.

Both outputs are committed, so a consumer never needs Node.

## Licence

MIT, see [LICENSE.md](LICENSE.md). It is derived from Blaizio (MIT): its licence is in
[upstream/LICENSE-blaizio.md](upstream/LICENSE-blaizio.md), and the commit it was taken from is in
`upstream/BLAIZIO_COMMIT`.
