---
name: blaizio-contributing
description: Work inside the blaizio-netwasm repository - port a Blaizio component family, add or fix a component, add a gallery demo and site page, rebuild the stylesheet, and keep this plugin's component reference current. Use when changing the library itself rather than an app that uses it.
---

# Contributing to blaizio-netwasm

Read `PORTING.md` first. It is the authoritative recipe: where each upstream file goes, the
Blazor-to-NetWasm.UI translation table, what to keep and leave out, the per-family progress table,
and the steps after porting. This skill is the checklist around it.

## Layout

| Path | What |
|---|---|
| `src/BlaizioNw.Base/Components/<F>/` | Headless `Base<F>*`: behaviour, ARIA, `data-state`, focus. No styles. Namespace `BlaizioNw`. |
| `src/BlaizioNw.Ui/Components/<F>/` | Styled `Bz<F>*` over Base. Namespace `BlaizioNw.Ui`. |
| `src/BlaizioNw.Browser/lib/ts/` | Upstream's TypeScript behaviour modules, unchanged, bundled to `wwwroot/dist`. |
| `upstream/` | Upstream styles and `BLAIZIO_COMMIT`, the upstream commit being followed. |
| `styles/` | Tailwind build that produces `src/BlaizioNw.Ui/wwwroot/blaizio.css` (committed). |
| `samples/Gallery/Sections/` | One demo per family; also the site's demos and the Code tab source. |
| `site/` | The website; `site/Catalog.cs` lists every component page. |
| `tests/BlaizioNw.Tests/`, `tests/e2e/` | Unit tests (NwUi.Testing) and Playwright checks. |
| `external/netwasm-scheduler` | The scheduler, a submodule (`git submodule update --init`). |
| `src/BlaizioNw.Scheduler` | The scheduler's toolbar, bar and row menus, event and link editors, conflict dialog, toasts and skeleton, from Blaizio components. |
| `plugins/blaizio/` | This plugin. `references/` is generated. |

## Adding or changing a component: the checklist

1. **Port or edit** `Base<F>` and `Bz<F>` following `PORTING.md`. Keep upstream's contract exactly:
   element types, `role`/`aria-*`, `data-state` values, `data-slot` names, and the styled class
   strings, copied verbatim as literals (the CSS build scans `.cs` files; an interpolated class is
   never generated). Put a header comment in the file naming what was left out of upstream and why.
2. **Styles**, if the component adds classes: `cd styles && pnpm install && pnpm build`. Commit the
   regenerated `blaizio.css` and `site/wwwroot/site.tw.css`.
3. **Browser behaviour**, if a TypeScript module changed: `cd src/BlaizioNw.Browser/lib && pnpm install && pnpm build`.
4. **Gallery section**: `samples/Gallery/Sections/<F>Section.cs` with `public const string Title`
   and `public static Node Build()`, registered in `Sections/All.cs`. Give interactive elements
   `Id(...)` or `data-test` attributes so the browser checks can find them.
5. **Site page**: an entry in `site/Catalog.cs` (`slug`, label, one-line blurb, category from
   `Catalog.Categories`, and the section).
6. **Tests**: `tests/BlaizioNw.Tests/<F>Tests.cs` for behaviour, and browser checks in the matching
   `tests/e2e/<group>.mjs`.
7. **Build and test** (see below). Warnings are errors.
8. **PORTING.md**: update the family's row (`done` / `partial` with the gap named).
9. **Plugin reference**: `node plugins/blaizio/scripts/gen-reference.mjs`, and commit the changed
   files under `plugins/blaizio/skills/blaizio-components/references/` and `site/wwwroot/llms.txt`.
   CI runs it with `--check` and fails when they are stale. The MCP server (`src/BlaizioNw.Mcp`)
   embeds the same files, so it serves the change once rebuilt.

## Build and verify

```sh
git submodule update --init
dotnet build BlaizioNw.slnx
dotnet test tests/BlaizioNw.Tests
dotnet publish samples/Gallery -c Debug -o artifacts/gallery
for t in tests/e2e/*.mjs; do [ "${t##*/}" = site.mjs ] || node $t artifacts/gallery || break; done
```
Run every e2e script after touching `src/BlaizioNw.Base/Primitives`. CI only publishes the site, so
these runs are the only check: report which ones you ran in the PR.

## Translation reminders (details in PORTING.md)

- `Build()` runs once. Read plain props into locals at the top; anything that changes is a signal
  read inside a lambda.
- `EventCallback` becomes `Action`/`Action<T>`; `OnAfterRender(firstRender)` becomes `OnMount`;
  `IAsyncDisposable` becomes `OnCleanup`.
- Scripts: `var scripts = BzScripts.Current;` while building, `scripts.Create(...)` in `OnMount`,
  `Dispose()` in `OnCleanup`. Never call JS directly from Base or Ui.
- Portals: `Portal("body", ...)` unless `Inline`. Exit animations: `When(...).AnimateExit()`.
- Leave out what exists only because of Blazor (render-mode diagnostics, circuit workarounds,
  `ShouldRender`). Keep everything a user can observe: keys, focus moves, announcements.

## Scheduler changes

The scheduler has its own repository. Change it there, then move the pin here: check out the new
commit inside `external/netwasm-scheduler` and commit the submodule. This repository uses it in two
places: `src/BlaizioNw.Scheduler` (the toolbar, menu, editors, toasts and skeleton, from Blaizio components) and the
site's `/scheduler` page (`site/Pages/SchedulerPage.cs`), checked by `tests/e2e/scheduler.mjs` and the
scheduler step of `tests/e2e/site.mjs` (the dashboard's schedule card by `tests/e2e/example.mjs`).
The scheduler's feature demos (its `Scheduling.Demos` catalog, referenced by the site) have a page each:
`/scheduler/demos` (`site/Pages/SchedulerDemosPage.cs`) and `/scheduler/demos/<id>`
(`SchedulerDemoPage.cs`, controls mapped to Blaizio components in `SchedulerDemoControls.cs`), checked by
`tests/e2e/scheduler-demos.mjs`, which reads the catalog from the submodule's source. How much chrome each
demo gets is the table in `site/Pages/SchedulerDemoChrome.cs` (a demo not listed gets `Full`).
**Every scheduler feature has its own demo page; a new chrome feature needs its demo wired on the site
and a line in `scheduler-demos.mjs`.** **A chrome feature is not done until it passes on a phone by
touch**: add its steps to `tests/e2e/lib/scheduler-phone.mjs` (run by `scheduler.mjs` on an iPhone 13 and
a Pixel 7, gestures through CDP touch, never the mouse), and keep the phone pass of `scheduler-demos.mjs`
green. When a pin brings new demos, add them to that table (and to the
e2e's `chromeOf` if not `Full`) and let the e2e read its counts (it takes the number of demos and groups from the catalog's source, 120 in
twenty now). The calendar views' chrome (`BlaizioNw.Scheduler.Calendar`) is checked by
`tests/e2e/scheduler-calendar.mjs` (desktop, both phones by touch, German, Japanese and Arabic at 360 px; List,
Year, By person, Print and Split with a drag each way), the full event editor (`BlaizioNw.Scheduler.EventDialog`)
by `tests/e2e/scheduler-event-dialog.mjs`, Ask the schedule (`BlaizioNw.Scheduler.Assistant`) by
`tests/e2e/scheduler-assistant.mjs` and My schedule (`BlaizioNw.Scheduler.MySchedule`) by
`tests/e2e/scheduler-my.mjs`; register a new script in `.github/workflows/ci.yml`'s site list. Their words are
`SchedulerChromeText` keys (`Ask*`, `My*`) in all eleven languages (`SchedulerChromeTextTests` checks it), and
`tests/js/scheduler-projects.test.mjs` lists what each optional project may reference.
The e2e opens `/scheduler?group=0` (ungrouped) so bars sit on resource rows. `BlaizioNw.Scheduler` is `net10.0-netwasm`, so only its
scheduler-free `SchedulerFormat.cs` is unit tested (compiled into the test project); its own classes
are plain CSS in `wwwroot/bz-scheduler.css`, so it needs no Tailwind build. The timeline's Nova Calm
tokens are in `styles/preset-calm.css`, and the range-label contrast fixes and the grid's badge, load
and minimap tokens in `styles/scheduler.css`
(then `pnpm build` in `styles/`).
