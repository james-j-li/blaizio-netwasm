# Scheduler rendered per request on a server against the browser only (2026-12-20)

What is new: `BlaizioNw.Scheduler` and `BlaizioNw.Scheduler.Calendar` have a `net10.0` build beside the browser's
(scheduler 0.10.0, submodule at 899c355, gives the timeline and calendar theirs), so samples/Ssr can render a schedule
for each request. Its `/schedule?team=N` page is one team's crew (10 people and their jobs from four weeks back to six ahead, about 380 of
a store of 20,000 over a year) on the timeline with the chrome's toolbar, menus, editors and toasts, and the week calendar under it. The
timeline opens on today at 08:00 (`TimelineViewport.Start`), so the HTML has the bars that are on screen. The jobs
travel with the page in a keyed resource, so hydration asks the API nothing. `/schedule/csr?team=N` is the same page
rendered in the browser only: the client's bare `index.html`, then the app builds the page and loads the team from
`/api/schedule`. Before this, the scheduler's pages could not be rendered per request (its assemblies were browser-only).

## Setup

- samples/Ssr/Ssr.Server at 922a9ae, `dotnet build -c Release`, `ASPNETCORE_ENVIRONMENT=Production`, Kestrel on
  localhost, response compression on (gzip, as the sample has it: the Wasm is compressed on each request too, the same
  for both pages). The client's `Ssr.Client.wasm` is 5,282,609 B (1,463,544 B gzip -6).
- One Linux container (4-core Xeon, no GPU), headless Chromium; load average 0.5 to 0.8 during the runs.
- `node bench/ssr-schedule.mjs http://127.0.0.1:5190 5` (the script's header has the details).
- Server: Node `fetch` on the same machine, after 10 warm-up requests per route; the time to the whole response
  (render and transfer). 100 sequential requests, then 100 in waves of 10 at once; the schedule's requests go round
  the ten teams. "HTML KB" here is uncompressed.
- Browser: a fresh context per load, cache disabled, median of 5 loads, ms from navigation start. **4g** = 9 Mbps
  down, 1.5 Mbps up, 85 ms latency; **fast** = localhost, no throttling; **phone** = 390x844, CPU slowed 4x, 4g.
  **schedule** = the first moment a timeline bar with a size is inside the timeline's visible box (right of the labels,
  below the header; it is read from layout, so it can come a frame before the paint that FCP reports).
  **interactive** = the app has started (`html[data-ready]`) and the timeline's browser half has attached, so a drag
  moves a bar (samples/Ssr/smoke.mjs checks that drag). "HTML KB" here is on the wire (gzip).

## Server render time (ms)

| route | p50 sequential | p95 sequential | p50 10 concurrent | p95 10 concurrent | HTML KB |
|---|---:|---:|---:|---:|---:|
| `/` | 1.1 | 1.6 | 4.4 | 7.5 | 10.7 |
| `/orders` (200-row data grid) | 3.5 | 10.4 | 19.4 | 48.3 | 73.2 |
| `/schedule?team=N` | 7.0 | 12.3 | 33.0 | 41.1 | 208.5 |
| `/schedule/csr` (the shell, a file) | 0.5 | 0.7 | 2.2 | 6.1 | 2.7 |

The schedule page's HTML is 208.5 KB (44.5 KB gzip): 72 timeline bars (the axis's rendered window around the
visible box, not only the bars on screen), the week calendar's events, the chrome's toolbar and the team's jobs as
the resource's text. Ten at once
on four cores take about 4.7 times as long each as one at a time: a render is CPU work, so the cores are shared.

## First paint, schedule on screen, interactive (median of 5, ms)

| device | network | rendered | FCP | schedule | interactive | KB transferred | HTML KB |
|---|---|---|---:|---:|---:|---:|---:|
| desktop | 4g | server | **388** | **341** | 2375 | 2174 | 44.5 |
| desktop | 4g | client only | 2304 | 2496 | 2496 | 2139 | 1.1 |
| desktop | fast | server | **112** | **51** | 258 | 2175 | 44.5 |
| desktop | fast | client only | 160 | 266 | 266 | 2150 | 1.1 |
| phone | 4g | server | **492** | **366** | 2825 | 2174 | 44.5 |
| phone | 4g | client only | 2544 | 3023 | 3023 | 2136 | 1.1 |

Every run (ms):

```
desktop 4g server: schedule 343, 345, 339, 341, 339; interactive 2380, 2379, 2370, 2375, 2375
desktop 4g client only: schedule 2499, 2496, 2501, 2490, 2493; interactive 2499, 2496, 2501, 2490, 2493
desktop fast server: schedule 49, 51, 66, 46, 58; interactive 261, 254, 274, 257, 258
desktop fast client only: schedule 267, 266, 266, 263, 270; interactive 267, 266, 266, 263, 270
phone 4g server: schedule 369, 366, 366, 360, 367; interactive 2819, 2803, 2836, 2825, 2829
phone 4g client only: schedule 3040, 3036, 3022, 3023, 3020; interactive 3040, 3036, 3022, 3023, 3020
```

## What it says

- **Schedule on screen**: 2.50 s -> 0.34 s on 4G desktop, 3.02 s -> 0.37 s on the slowed phone, 0.27 s -> 0.05 s
  unthrottled. The server's HTML has today's bars where they will stay (hydration keeps all of them: smoke.mjs).
- **Interactive**: 0.12 s earlier on 4G desktop (2.50 s -> 2.38 s) and 0.20 s on the phone (3.02 s -> 2.83 s):
  hydration adopts the server's elements, and the page does not wait for `/api/schedule` after the app starts. Without
  throttling the two are the same (0.26 s against 0.27 s). The 2.1 MB download decides it either way.
- **Costs**: 7 ms of server CPU per page at p50 (12 ms p95) one at a time, 33 ms (41 ms) ten at once on four cores;
  43 KB more HTML on the wire (the elements and the jobs; the client-only page fetches the jobs from the API as 4.3 KB
gzip instead), 35 KB more in all.
- **Against the website's prerendered pages** (bench/results/scheduler-rendering-2026-12-20-today.md): the same shape,
  since a publish-time render and a per-request render both put the schedule in the HTML. Per request costs server CPU
  on every visit, and in return the HTML has this request's data (one team, today's jobs, the signed-in user's own),
  which a page rendered at publish time cannot have. This is the sample's page and the sample's 2.1 MB client, not the
  website's (whose client is 4.4 MB), so the absolute numbers differ from the website's tables.
