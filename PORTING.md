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
| docs examples | a section in `samples/Gallery/Sections/<F>Section.cs`, and an entry in `site/Catalog.cs` for its page on the website |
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
3. Add its gallery section to `samples/Gallery/Sections/All.cs`, write its browser checks in
   `tests/e2e/<group>.mjs`, and run every script there against the published gallery (see README):
   a shared primitive changed for one family can break another.
4. Update the table below.

## Progress

`done` ported and checked in the gallery (tests/e2e/*.mjs); `partial` ported with the gap named; `todo` not started; `—` upstream has no such layer. Each component file's header comment lists what was left out of upstream and why.

| Family | Headless (Base) | Styled (Ui) |
|---|---|---|
| Accordion | done | done |
| Alert | — | done |
| AlertDialog | — | done |
| AspectRatio | done | done |
| Attachment | done | done |
| Avatar | done | done |
| Badge | — | done |
| Breadcrumb | — | done |
| Bubble | — | done |
| Button | — | done |
| ButtonGroup | — | done |
| Calendar | done | done |
| Card | — | done |
| Carousel | done | done |
| Chart | — | done |
| Checkbox | done | done |
| CodeBlock | — | done (highlighting in BlaizioNw.Syntax) |
| Collapsible | done | done |
| ColorArea | done | — |
| ColorPicker | — | done (the Image surface: `BzColorImage`, `ImageFillValue`) |
| Combobox | done | done |
| Command | done | done |
| ContextMenu | done | done |
| CopyButton | done | — |
| Dialog | done | done |
| DirectionProvider | — | done |
| Drawer | — | done |
| DropdownMenu | done | done |
| Empty | — | done |
| Field | — | done |
| HoverCard | done | done |
| Image | done | done |
| InputColor | — | done |
| InputDate | — | done |
| InputGroup | — | done |
| InputNumber | done | done |
| InputOtp | done | done |
| InputTags | done | done |
| InputText | — | done |
| InputTime | — | done |
| Item | — | done |
| Kbd | — | done |
| Label | — | done |
| Marker | — | done |
| Menubar | done | done |
| Message | — | done |
| MessageScroller | done | done |
| NavigationMenu | done | done |
| Pagination | — | done |
| Panel | — | done |
| Popover | done | done |
| Progress | done | done |
| QrCode | — | done |
| RadioGroup | done | done |
| Resizable | done | done |
| ScrollArea | done | done |
| Select | done | done |
| Separator | done | done |
| Sheet | — | done |
| Sidebar | — | done |
| Skeleton | — | done |
| Slider | done | done |
| Sortable | done | done |
| Spinner | — | done |
| Switch | done | done |
| Table | done | done |
| TableOfContents | done | done |
| Tabs | done | done |
| ThemeSwitcher | — | done |
| Toast | done | done |
| Toggle | done | done |
| ToggleGroup | done | done |
| Toolbar | done | done |
| Tooltip | done | done |
| Trace | — | done |
| Tree | done | done |
| Virtualizer | — | done |

## Beyond upstream

The app layer (README, "App layer") is BlaizioNw's own: no upstream family to port. Its components
live beside the ported ones in `src/BlaizioNw.Ui/Components`, each file's header says what it is
for, and they follow the same rules: a gallery section, a `site/Catalog.cs` entry, unit tests
(`AppShellTests`, `DashboardComponentsTests`) and browser checks (`tests/e2e/applayer.mjs` on the
gallery, `tests/e2e/example.mjs` on the website's example app). Elements they render restate what
a CSS reset would have given (list markers, margins), since the stylesheet ships without one.

`BzPlot` (`src/BlaizioNw.Plot` and `src/BlaizioNw.Plot.Browser`, README "Plot") is new too: a WebGL2
chart for millions of points, not a port. Blaizio's own `BzChart` (SVG, small data) is ported as it
was and stays the chart for a few thousand points. BzPlot has its own checks: `PlotTests` (unit),
`node --test tests/js/*.test.mjs` (`plot.mjs`), the `plot` step of `tests/e2e/site.mjs` on the
website's `/plot` page, and `bench/plot.mjs` against other chart libraries. It is not in the
gallery or `site/Catalog.cs`, so the skills' component reference does not list it.

`BzDataGrid` (`src/BlaizioNw.Grid`, `src/BlaizioNw.Grid.Browser`, and the graph add-on
`src/BlaizioNw.Grid.Charts`; README "Data Grid") is new as well: a virtualized grid for a million rows
with sorting, filtering, grouping, editing with undo and the ARIA grid keyboard model, plus sparkline
columns, header histograms and a chart panel. The ported `BzDataTable` has upstream's
column sizing, pinning and reordering (`ResizableColumns`, `ReorderableColumns`, `Pinned`, `ColumnWidths`,
`ColumnOrder`), plus one addition of BlaizioNw's own, a column menu (Move earlier, Move later, Wider,
Narrower, Reset width) on each header for touch, where upstream leaves a header drag to a mouse or pen and
a touch scrolls. It also has upstream's cell editing with its API names: the Cell, Row, Dialog and Drawer
modes (`EditMode`, `EditOnClick`, `OnEdit`, `EditorLabels`, the `EditForm*` labels, `EditDialogContent` /
`EditDrawerContent`), `Editable` / `Editor` / `Options` / `Validate` / `EditorContent` on a property
column and `BzEditActionsColumn`, over the same grid script (`ts/dataTable.ts`). Where Blazor's model
does not carry over it differs: a column writes through a `Setter` (the port has no expression trees to
derive one), rules come from `Validate` rather than DataAnnotations attributes, dates and times edit as
`DateTime` and `TimeSpan` (the Ui package targets netstandard2.1), and `OnEdit` is a
`Func<DataTableEditEventArgs<TItem>, Task>`. On a touch screen a double tap edits a cell, and the row
buttons and the form's fields are 44px. Its checks: `DataTableEditingTests` and `DataTableEditFormTests`
(unit) and `tests/e2e/table-edit.mjs` (desktop keys and a phone by touch) against the gallery's
"DataTable editing" section, with a catalog demo on the site's Table page.

`BzDataGrid`'s checks: `GridTests`, `GridPipelineTests` and `GridChartsTests` (unit), `tests/js/grid.test.mjs`,
`tests/e2e/grid.mjs` on the website's `/grid` page, and `bench/grid.mjs` against other data grids. It
has a gallery section and a catalog entry (`data-grid`), so the component reference lists it.

The AI building blocks (`BzChat`, `ChatSession`, `BzPromptInput`, `BzThinking`, `BzReasoning`,
`BzStreamingText`; [docs/ai-components.md](docs/ai-components.md)) are BlaizioNw's own as well, built
from the ported conversation parts (MessageScroller, Message, Bubble, Attachment). They hold no model
SDK: an app passes a `ChatResponder` that streams the reply. Their checks: `ChatTests` (unit) and
`tests/e2e/ai.mjs` on the gallery. Markdown (`src/BlaizioNw.Base/Text/Markdown`: a parser, a writer and
`MdJson`; `BzMarkdown` in the Ui package; [docs/markdown-and-editor.md](docs/markdown-and-editor.md))
is new too: hand-written, no JavaScript. Its checks: `MarkdownParserTests`, `MarkdownWriterTests`,
`MarkdownTests` (unit) and the Markdown steps of `tests/e2e/display.mjs`. `BzRichTextEditor`
(`Components/RichText`, script `ts/richText.ts`) edits Markdown on that core; its checks are
`RichTextEditorTests` and `tests/e2e/editor.mjs`. The release notes (`Components/ReleaseNotes`,
[docs/communication.md](docs/communication.md)) render on the same core: `ReleaseNotesTests` and
the release-notes steps of `tests/e2e/display.mjs`. The mail components (`Components/Mail`) are new
as well, on the same core and the editor: `MailboxModelTests`, `MailTests` and `tests/e2e/mail.mjs`. `src/BlaizioNw.Mcp` is not a component but an MCP server for coding
assistants; it embeds the skills' generated reference, so regenerate it before a release
(`McpServerTests` checks every page is there and runs the server over stdio).
