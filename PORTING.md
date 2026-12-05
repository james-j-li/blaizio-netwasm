# Porting a Blaizio component family

BlaizioNw is a port of [Blaizio](https://github.com/blaizio/blaizio) (MIT) from Blazor to
[NetWasm.UI](https://github.com/matengo/NetWasm.UI). This file is the recipe and the progress list.
The upstream commit it follows is in `upstream/BLAIZIO_COMMIT`; read the upstream source there
(`src/Blaizio.Base/Components/<Family>`, `src/Blaizio.Ui/Components/<Family>`) while porting.

## Where things go

| Upstream | Here |
|---|---|
| `Blaizio.Base/Components/<F>/Base<F>*.razor` | `src/BlaizioNw.Base/Components/<F>/Base<F>.cs` (C#, one file per family is fine) |
| `Blaizio.Base/lib/ts/*.ts` | `src/BlaizioNw.Browser/lib/ts/` **unchanged**; called through `IBzScripts` |
| `Blaizio.Ui/Components/<F>/Bz<F>*.razor` | `src/BlaizioNw.Ui/Components/<F>/Bz<F>.cs` |
| `Blaizio.Ui/Styles/*.css` | `upstream/styles/` unchanged; compiled by `styles/` into `src/BlaizioNw.Ui/wwwroot/blaizio.css` |
| docs examples | a section in `samples/Gallery/Sections/<F>.cs` |
| bUnit tests | `tests/BlaizioNw.Tests/<F>Tests.cs` with `NwUi.Testing` and `FakeScripts` |

Namespaces: `BlaizioNw` (headless, same names as upstream's `Base*`) and `BlaizioNw.Ui` (styled, `Bz*`).

## Translating a component

`Build()` runs **once**. There is no re-render: anything that changes is a signal read inside a
lambda (`Attr("aria-expanded", () => ...)`, `Text(() => ...)`, `When(() => ..., ...)`). Read plain
props into locals at the top of `Build`; a lambda that captures `this.X` reads the prop, not a signal.

| Blazor (upstream) | NetWasm.UI (here) |
|---|---|
| `bool? Open` + `bool DefaultOpen` + `EventCallback<bool> OpenChanged`, `ControllableState` | `Signal<bool>? Open` + `bool DefaultOpen` + `Action<bool>? OnOpenChange`, wrapped in `Controllable<T>`; `Set` only from user actions |
| `RenderFragment ChildContent` | `Slot? ChildContent`; render with `ChildContent is null ? Spread() : ChildContent` |
| `RenderFragment<T>` | `Slot<T>`; render with `slot.With(arg)` |
| `RenderAs` + `BasePrimitive` | `Slot<BzRenderProps>? RenderAs` + `Primitive.Render(tag, attrs, child, RenderAs)` |
| `CascadingValue` / `[CascadingParameter]` | a `Context<T>`: `Provide(ctx, value)` in the root, `Use(ctx)` in parts (while building only) |
| `Class`, `Style`, `[Parameter(CaptureUnmatchedValues)] Attributes` | the component's `Attributes` (`class`, `id`, `aria-*`, `@on...` from the tag) |
| `PropBuilder ... .Merge(Attributes, Class)` | on the element itself: `Primitive.Splat(Attributes, "base classes")`; when handing classes to a child **component**: `Attributes = [Class("..."), Splat(Attributes)]` |
| `EventCallback` | `Action` / `Action<T>` |
| `Identifier.Create("x")` | `UseId("bz-x")` |
| `@if (Present)` + `PresenceSurfaceBase` + `ts/presence.ts` | `When(() => open, () => ...).AnimateExit()`: NetWasm.UI keeps it with `data-state="closed"` until the style's exit animation ends |
| `portal.ts` / `data-bz-portal` | `Portal("body", ...)` unless `Inline`. Never emit `data-bz-portal` |
| `FloatingSurfaceBase` + `positioning.ts` | `Surfaces.Floating(anchorSelector, el, options, onPlaced)`; the script always gets `inline: true` (the framework owns where nodes live) |
| `BaseFocusScope` | `Surfaces.FocusScope(el, trapped, loop)` |
| dismissable layer, scroll lock | `Surfaces.DismissableLayer(...)`, `Surfaces.ScrollLock()` |
| any other `ts/` module | `var scripts = BzScripts.Current;` while building, `scripts.Create(module, factory, new BzArgs()...)` in `OnMount`, `Dispose()` in `OnCleanup`. `BzArgs().Element(el)` passes a DOM element, `.Ref(new BzCallbacks((method, args) => ...))` the object the script calls back (`invokeMethodAsync`). Results the script awaits: `BzCallbacks.WithResult` |
| `[JSInvokable] Task OnX(...)` | a case in that `BzCallbacks` handler. It runs inside `Scheduler.Batch` |
| `IJSRuntime` one-off call | `scripts.Call(module, fn, args)` |
| `OnAfterRender(firstRender)` | `OnMount(() => ...)` (DOM reads such as `GetRect()` belong here or in handlers) |
| `IAsyncDisposable` | `OnCleanup(() => ...)` |
| a component as the result of a `When` branch | `new X { ... }.Render()` (a branch returns a `Node`) |
| `Tw.Merge(...)` | `Tw.Merge(...)` joins only; there is no tailwind-merge (see `Tw.cs`) |
| `BzIcon Icon="@BzGlyphs.X"` | `new BzIcon { Icon = BzGlyphs.X }`; add a missing glyph to `Icons/BzGlyphs.cs` from upstream `Blaizio.Icons.Tabler/Tabler.Outline.cs` |

**Keep upstream's contract exactly:** element types, `role`/`aria-*`, `data-state` values,
`data-slot` names and the class strings of the styled components. The stylesheet is upstream's,
and it selects on all of them. Copy class strings verbatim, as literals (the CSS build scans the
`.cs` files for them; an interpolated class is a class the CSS will not have).

**Leave out** what exists only because of Blazor: render-mode diagnostics, server-circuit
workarounds, `JSDisconnectedException` handling, `OnParametersSet` reconciliation, `ShouldRender`.
**Keep** everything a user can observe: keys, focus moves, what announces what.

## After porting a family

1. `cd styles && pnpm install && pnpm build` (new utility classes reach `blaizio.css`).
2. `dotnet build BlaizioNw.slnx` (warnings are errors) and `dotnet test tests/BlaizioNw.Tests`.
3. Add its gallery section and check it in a browser (`node tests/e2e/smoke.mjs artifacts/gallery`, see README).
4. Update the table below.

## Progress

`done` ported and checked in the gallery; `todo` not started; `—` upstream has no such layer.

| Family | Headless (Base) | Styled (Ui) |
|---|---|---|
| Accordion | todo | todo |
| Alert | — | todo |
| AlertDialog | — | todo |
| AspectRatio | todo | todo |
| Attachment | todo | todo |
| Avatar | todo | todo |
| Badge | — | todo |
| Breadcrumb | — | todo |
| Bubble | — | todo |
| Button | — | done |
| ButtonGroup | — | todo |
| Calendar | todo | todo |
| Card | — | todo |
| Carousel | todo | todo |
| Chart | — | todo |
| Checkbox | todo | todo |
| CodeBlock | — | todo |
| Collapsible | todo | todo |
| ColorArea | todo | — |
| ColorPicker | — | todo |
| Combobox | todo | todo |
| Command | todo | todo |
| ContextMenu | todo | todo |
| CopyButton | todo | — |
| Dialog | done | done |
| DirectionProvider | — | todo |
| Drawer | — | todo |
| DropdownMenu | todo | todo |
| Empty | — | todo |
| Field | — | todo |
| HoverCard | todo | todo |
| Image | todo | todo |
| InputColor | — | todo |
| InputDate | — | todo |
| InputGroup | — | todo |
| InputNumber | todo | todo |
| InputOtp | todo | todo |
| InputTags | todo | todo |
| InputText | — | todo |
| InputTime | — | todo |
| Item | — | todo |
| Kbd | — | todo |
| Label | — | todo |
| Marker | — | todo |
| Menubar | todo | todo |
| Message | — | todo |
| MessageScroller | todo | todo |
| NavigationMenu | todo | todo |
| Pagination | — | todo |
| Panel | — | todo |
| Popover | todo | todo |
| Progress | todo | todo |
| QrCode | — | todo |
| RadioGroup | todo | todo |
| Resizable | todo | todo |
| ScrollArea | todo | todo |
| Select | todo | todo |
| Separator | todo | todo |
| Sheet | — | todo |
| Sidebar | — | todo |
| Skeleton | — | todo |
| Slider | todo | todo |
| Sortable | todo | todo |
| Spinner | — | done |
| Switch | todo | todo |
| Table | todo | todo |
| TableOfContents | todo | todo |
| Tabs | todo | todo |
| ThemeSwitcher | — | todo |
| Toast | todo | todo |
| Toggle | todo | todo |
| ToggleGroup | todo | todo |
| Toolbar | todo | todo |
| Tooltip | todo | todo |
| Trace | — | todo |
| Tree | todo | todo |
| Virtualizer | — | todo |