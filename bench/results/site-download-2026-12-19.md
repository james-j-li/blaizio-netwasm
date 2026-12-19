# Website download size: before/after (2026-12-19)

What changed: the website (site/) now splits the scheduler off into a module of its own, loaded only by the
pages that use it, and no longer links the library stylesheet twice. Every page used to download about
4,400 KB before it was interactive, most of it one 17.4 MB WebAssembly module (4.1 MB gzip).

- **Code splitting** (NetWasm.Sdk 0.17, `NetWasmCodeSplitting=true`): the scheduler pages and the dashboard
  example are reached only through `NetWasm.Splitting.LazyModule.LoadAsync("scheduler", ...)`
  (site/SchedulerPiece.cs), so the compiler moves their code into `BlaizioNw.Site.scheduler.lazy.wasm`.
  A scheduler page opened directly loads the piece before the app starts, so its first render still equals
  the prerendered HTML; a scheduler page reached from another page shows "Loading the scheduler" until the
  piece arrives.
- **The piece's preload** moves from every page to the piece's own pages (tools/site-piece-preload.mjs, run by
  the site's publish). NetWasm.UI 0.22 links every `browser/*.wasm` from index.html, which every prerendered
  page copies, so without this every page fetched the piece anyway and the split saved nothing (measured:
  4,495 KB on `/`).
- **One stylesheet less:** site.tw.css is the library sheet compiled together with the site's utilities, so
  the `blaizio.css` link NetWasm.UI adds was the same rules a second time (51 KB gzip, render blocking). The
  site's publish now leaves that link out (`SiteSkipLibrarySheet`). Apps are unaffected.

## Setup

- One Linux container shared with another agent's builds (load average about 3 on 4 cores during the "after"
  4g run), Chromium (Playwright) headless, 1280x800, a fresh context per load, cache disabled.
- `bench/firstpaint.mjs` serves the published folder like GitHub Pages (gzip, `x.html` for `/x`, 404.html
  fallback). **4g** = 9 Mbps down, 1.5 Mbps up, 85 ms latency; **fast** = no throttling. Interactive = the
  header's search button opens its dialog. Median of 5 loads; KB is bytes on the wire until interactive.
- Before: `dotnet publish site -c Release` at 6c9df0a. After: this branch (which also adds the data table's
  column features and the color picker's Image surface, about 240 KB raw to the main module).

## Size report: what is in the 17.4 MB module (before)

From a `NetWasmDebugInfo=true` build of 6c9df0a (same code section, plus a name section), function bodies
attributed by name. The code section is 15.4 MB and the data section 2.0 MB, of which 1.4 MB are UTF-16
string literals (mostly Tailwind class lists, two bytes a character).

| # | Contributor | Code bytes | Share of code |
|---:|---|---:|---:|
| 1 | Delegate invoke stubs (lambdas, `Func`/`Action` per signature) | 1,626,561 | 10.5% |
| 2 | BlaizioNw.Ui (components) | 1,595,807 | 10.3% |
| 3 | BlaizioNw.Scheduler* chrome (toolbar, editor, data, calendar, dialog, assistant, my schedule) | 1,539,901 | 10.0% |
| 4 | BlaizioNw.Base | 1,079,708 | 7.0% |
| 5 | .NET base library, other | 988,951 | 6.4% |
| 6 | BlaizioNw.Grid* | 888,826 | 5.8% |
| 7 | System.Linq | 827,358 | 5.4% |
| 8 | NetWasm.UI | 763,370 | 4.9% |
| 9 | Scheduler feature demos (Scheduling.Demos) | 753,422 | 4.9% |
| 10 | Site: gallery demo sections | 540,002 | 3.5% |
| 11 | .NET collections | 536,865 | 3.5% |
| 12 | Scheduler timeline (Scheduling.Timeline) | 448,579 | 2.9% |
| 13 | Virtual and interface dispatch stubs | 405,705 | 2.6% |
| 14 | Site: other pages and the shell | 361,733 | 2.3% |
| 15 | Site: scheduler pages | 340,254 | 2.2% |

Biggest single generic definitions: NetWasm.UI's `For<,>` (behind `Each`) 600 KB over all its
instantiations, `Enumerable` 382 KB, `BzDataGrid<T>` 247 KB, `List<T>` 244 KB, `BzGridChartPanel<T>` 203 KB
(two copies, one per row type). The scheduler as a whole (chrome, timeline, calendar, assistant, my schedule,
engine, recurrence, demos, the site's scheduler pages) is about 4.3 MB of code, 28%.

## Module sizes (bytes)

| File | raw | gzip -9 | brotli 11 |
|---|---:|---:|---:|
| BlaizioNw.Site.wasm, before | 17,450,547 | 4,143,411 | 2,673,170 |
| BlaizioNw.Site.wasm, after (main) | 11,461,699 | 2,642,836 | 1,715,805 |
| BlaizioNw.Site.scheduler.lazy.wasm, after | 6,471,732 | 1,640,992 | 1,065,773 |
| blaizio.css (no longer linked by the site) | 422,800 | 51,371 | 39,751 |

Brotli would take another 35% off the wasm, but GitHub Pages does not let a site choose its encoding (below).

## First paint and interactive (median of 5)

| network | route | FCP before | FCP after | interactive before | interactive after | KB before | KB after |
|---|---|---:|---:|---:|---:|---:|---:|
| 4g | `/` | 532 | 508 | 4,808 | **3,403** | 4,407 | **2,886** |
| 4g | `/components/button` | 500 | 472 | 4,705 | **3,293** | 4,398 | **2,877** |
| 4g | `/scheduler` | 532 | 504 | 4,930 | 5,006 | 4,416 | 4,504 |
| fast | `/` | 132 | 120 | 510 | 384 | 4,407 | 2,911 |
| fast | `/components/button` | 84 | 72 | 396 | 304 | 4,406 | 2,885 |
| fast | `/scheduler` | 128 | 120 | 739 | 609 | 4,443 | 4,531 |

- Every page outside the scheduler: 1.5 MB less on the wire and about 1.4 s sooner interactive on 4G (29%).
- Scheduler pages: about the same (+90 KB, +0 to 0.2 s on 4G across runs: the piece is fetched beside the
  main module, but is hashed and compiled after it). The prototype runs before the stylesheet change measured
  5,080 to 5,159 ms there, so treat the difference as within noise of a busy machine.
- FCP is 20 to 30 ms sooner everywhere: one render-blocking stylesheet less.
- `tests/e2e/hydration.mjs` on the split publish: every one of the 116 prerendered routes keeps 0 replaced
  nodes, desktop and phone, and every prerendered timeline keeps all its bars.

## Transfer: what else was looked at

| Idea | Finding | Done? |
|---|---|---|
| Brotli or precompressed `.br` on GitHub Pages | No GitHub documentation found says Pages serves `.br` files or chooses brotli, and Pages offers no setting or header control for it. Not verified live: github.io is unreachable from this sandbox, so the encoding Pages actually sends was not observed. Brotli would save another 35% of the wasm. | No: not in our control on Pages. |
| Streaming compilation, MIME type | The NetWasm 0.17 runtime fetches the wasm with `arrayBuffer()`, checks its SHA-256 against deployment.json, then calls `WebAssembly.compile`; it never uses `compileStreaming`, so download and compile do not overlap. Pages serves `.wasm` as `application/wasm`. | No: a runtime change, to ask NetWasm for (stream and hash at once). |
| Cache across deploys | File names carry no content hash (`BlaizioNw.Site.wasm`); Pages sends `Cache-Control: max-age=600` and custom headers are not possible (GitHub community discussion 4444, and GitHub staff quoted on Stack Overflow answer 15122268). Revalidation by ETag still makes a repeat visit within the day cheap. | No: hashed names need the runtime's deployment.json to carry them; ask NetWasm. |
| Preload / modulepreload | NetWasm.UI 0.22 already preloads deployment.json, the wasm and its sidecars and modulepreloads the runtime chain on every page. app.mjs is a 3-line module script found by the parser at once. The new piece is preloaded only by its pages. | Yes (piece preload moved). |
| Duplicate library stylesheet | blaizio.css and site.tw.css both carried the library's rules. | Yes: link dropped, 51 KB gzip. |
| Code splitting | Supported by NetWasm.Sdk 0.17 (`NetWasmCodeSplitting`, `NetWasm.Splitting.LazyModule`); NetWasm.UI 0.22 has no router integration, so the site wraps its scheduler routes itself. | Yes: scheduler and dashboard example, -1.5 MB gzip elsewhere. |

## Trimming: what is safe to cut next

Not done in this change; each is a candidate with its size from the report above.

- **More pieces:** the grid and plot pages (`BzDataGrid` 0.9 MB, `BzGridChartPanel` copies, the plot) and the
  ERP example could each be a piece the same way. The gallery demo sections (540 KB) are needed by every
  component page, so they would need one piece per section to help.
- **Delegate stubs (1.6 MB) and `For<,>` (600 KB):** generic instantiation over many item types. Fewer distinct
  `Each<T>` item types in the site and the scheduler chrome would shrink both; a NetWasm.UI matter mostly.
- **`NetWasmOptimizerMergeSimilarFunctions`** (off by default) merges near-identical functions but needs
  typed function references in the browser; not tried, as it changes the browser floor.
- **String literals (1.4 MB data, UTF-16):** the class lists. A UTF-8 literal pool is a compiler matter.
