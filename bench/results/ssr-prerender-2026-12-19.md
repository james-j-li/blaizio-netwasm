# Prerendered site and SSR sample: before/after (2026-12-19)

What changed: the website (site/) went from client-only rendering to publish-time prerendering with
hydration (NetWasm.UI 0.22: `NetWasmUIPrerender`, `NetWasmUIHydrate`, `NetWasmUIPrerenderShell=404.html`),
after the library's start-up was made safe without a DOM. 109 routes are prerendered (landing, components
index, all 102 component pages, /plot, /grid, /scheduler/demos, two examples). The scheduler pages stay
client-rendered (the scheduler's timeline needs a real page on mount). Separately, samples/Ssr renders
BlaizioNw per request on ASP.NET Core (not hosted).

## Setup

- One Linux container, Chromium (Playwright) headless, 1280x800, a fresh context per load, cache disabled.
- `bench/firstpaint.mjs`: serves the published folder like GitHub Pages (gzip, `x.html` for `/x`,
  404.html fallback) on localhost. Profiles: **4g** = CDP `Network.emulateNetworkConditions`, 9 Mbps down,
  1.5 Mbps up, 85 ms latency; **fast** = no throttling.
- FCP and LCP from the Paint/LCP APIs; **interactive** = first moment a click on the header's search
  button opens the search dialog (the app's handlers are attached). Times are ms from navigation start,
  median of 5 loads. "KB transferred" is bytes on the wire until interactive.
- Before: `dotnet publish site -c Release` at cdd3ce2 (Release 0.2.0). After: this branch.
  `/scheduler` is not prerendered in either, so it is the control row.

## First paint and interactive (median of 5)

| network | route | FCP before | FCP after | LCP before | LCP after | interactive before | interactive after | HTML KB before | HTML KB after |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 4g | `/` | 5032 | **544** | 5032 | **544** | 5029 | 4817 | 1.4 | 15.0 |
| 4g | `/components/button` | 4796 | **504** | 4796 | **504** | 4843 | 4718 | 1.4 | 6.3 |
| 4g | `/scheduler` | 5080 | **5128** | 5076 | **5128** | 5102 | 5148 | 1.4 | 1.4 |
| fast | `/` | 708 | **128** | 708 | **128** | 720 | 501 | 1.4 | 15.0 |
| fast | `/components/button` | 492 | **96** | 492 | **96** | 570 | 391 | 1.4 | 6.3 |
| fast | `/scheduler` | 804 | **768** | 804 | **768** | 820 | 793 | 1.4 | 1.4 |

A second baseline run, after the "after" run, gave 4g `/` 5068 / 5058 ms (FCP / interactive), 4g
`/components/button` 4788 / 4844, fast `/` 712 / 723, fast `/components/button` 468 / 537: within about
40 ms of the first. Bytes transferred until interactive are the same within 1% (about 4,390 KB, almost
all of it the 4.1 MB gzip Wasm), so the gain is not from sending less.

Hydration on the prerendered pages (console warning "N node(s) did not match ... replaced"): `/` 2 nodes,
`/grid` 1 node; `/components`, `/components/button`, `/components/dialog`, `/components/data-grid`,
`/components/theme-switcher`, `/examples/erp`, `/scheduler/demos` none.

## Sizes

| | before | after |
|---|---:|---:|
| site `BlaizioNw.Site.wasm` raw | 17,375,186 B | 17,373,955 B |
| site `BlaizioNw.Site.wasm` gzip -6 | 4,148,541 B | 4,153,748 B (+5.2 KB) |
| scheduler perf demo `Scheduling.Web.wasm` (external, client-only, budget 992 KB) | unchanged code | 960,136 B (938 KiB) |
| SSR sample client `Ssr.Client.wasm` (Release) | - | 2,038,474 B |

## SSR sample: server render time

samples/Ssr/Ssr.Server, Release, Production logging, Kestrel on localhost, Node `fetch` on the same
machine, after 10 warm-up requests; time to the full response (render + transfer). 100 sequential
requests, then 100 more in waves of 10 concurrent.

| route | p50 sequential | p95 sequential | p50 10 concurrent | p95 10 concurrent | HTML KB |
|---|---:|---:|---:|---:|---:|
| `/` | 1.0 | 1.5 | 7.1 | 9.7 | 10.3 |
| `/orders` (200-row data grid + transferred data) | 6.2 | 8.9 | 31.0 | 42.0 | 72.7 |

## What changed, in short

- First contentful paint on prerendered routes: about **5.0 s -> 0.5 s on 4G** and **0.5-0.7 s -> 0.1 s
  unthrottled**. LCP follows FCP (the largest element is in the prerendered HTML).
- Interactive: slightly earlier (about 120-210 ms on 4G, 180-220 ms unthrottled), because hydrating
  adopts the existing DOM instead of building it; the Wasm download still dominates.
- The control route (`/scheduler`, not prerendered) is unchanged within noise.
- Costs: HTML per prerendered page grows from 1.4 KB to 6-15 KB gzip; the publish takes about 50 s more
  (109 routes in Node); the Wasm is 5 KB gzip larger (the no-page fallbacks).

## Notes on noise

Five loads per cell on a shared container; localhost has no real latency, so the 4G profile's 85 ms is
the only round-trip cost. Within a cell, runs were within about 120 ms on 4G and 100 ms unthrottled,
apart from a slower first load in some cells (up to +290 ms; raw runs in firstpaint-before-2026-12-19.md
and firstpaint-after-2026-12-19.md). The FCP change is far larger than that spread. The interactive
change is small but consistent: every "after" run of `/components/button` (4711-4728 ms on 4G) is
faster than every "before" run (4777-4863 ms). The SSR timings are on the same
machine as the client, so they include no network.

## Update: scheduler pages prerendered too

After netwasm-scheduler PR 26 (scripts and views do nothing without a page, `TimelineView.HasPage`), the site
lists all 8 `/scheduler*` routes and the Node `Element` stub is gone. The prerendered `/scheduler` HTML holds the
toolbar, header and rows (the timeline's bars come at start-up: there is no measured viewport in Node);
`/scheduler/calendar` holds its events. Not re-measured; the `/scheduler` row above is the client-rendered baseline.
