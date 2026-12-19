# Scheduler pages: client rendering against server (publish-time) rendering, 2026-12-19

The same commit of the site (default branch at db7430c, scheduler submodule at 030462b, NetWasm.UI 0.22) published twice:

- **prerender**: `dotnet publish site -c Release` (what GitHub Pages serves: `NetWasmUIPrerender` + `NetWasmUIHydrate`);
- **client**: the same with `-p:NetWasmUIPrerender=false -p:NetWasmUIHydrate=false` (an empty `#app`, the app builds the page).

Measured with `bench/firstpaint.mjs` (see its header), which now also takes `FP_CONTENT` (a selector per route for the
page's real content), `FP_VIEWPORT` and `FP_CPU`. One Linux container (4-core Xeon, no GPU), headless Chromium, a fresh
context per load, cache disabled, median of 5 loads, ms from navigation start.

- **content** = the first moment an element matching the route's selector has a size: `.tl-body .bar` on `/scheduler`
  (the timeline's bars), `.cal-ev` on `/scheduler/calendar`, `.bar` on `/scheduler/my` and `/scheduler/showcase`.
- **interactive** = the first moment a click on the header's search button opens the search dialog.
- **4g** = 9 Mbps down, 1.5 Mbps up, 85 ms latency. **fast** = localhost, no throttling.
- **phone** = 390x844 viewport, CPU slowed 4x (`Emulation.setCPUThrottlingRate`), 4g.

```
FP_CONTENT='{"/scheduler":".tl-body .bar","/scheduler/calendar":".cal-ev","/scheduler/my":".bar","/scheduler/showcase":".bar"}' \
  node bench/firstpaint.mjs <dir> <label> 5 /scheduler,/scheduler/calendar,/scheduler/my,/scheduler/showcase 4g,fast
FP_VIEWPORT=390x844 FP_CPU=4 FP_CONTENT=... node bench/firstpaint.mjs <dir> <label> 5 <routes> 4g
```

## Results

| site | network | route | FCP ms | LCP ms | content ms | interactive ms | KB transferred | HTML KB |
|---|---|---|---:|---:|---:|---:|---:|---:|
| client | 4g | `/scheduler` | 5084 | 5084 | 5060 | 5103 | 4383 | 1.4 |
| client | 4g | `/scheduler/calendar` | 5000 | 5000 | 4932 | 5036 | 4398 | 1.4 |
| client | 4g | `/scheduler/my` | 5008 | 5008 | 4972 | 5035 | 4381 | 1.4 |
| client | 4g | `/scheduler/showcase` | 5096 | 5096 | 5059 | 5113 | 4381 | 1.4 |
| client | fast | `/scheduler` | 804 | 804 | 778 | 831 | 4406 | 1.4 |
| client | fast | `/scheduler/calendar` | 728 | 728 | 671 | 749 | 4402 | 1.4 |
| client | fast | `/scheduler/my` | 668 | 664 | 634 | 690 | 4401 | 1.4 |
| client | fast | `/scheduler/showcase` | 728 | 728 | 690 | 737 | 4403 | 1.4 |
| prerender | 4g | `/scheduler` | 524 | 524 | 4990 | 5069 | 4421 | 19.8 |
| prerender | 4g | `/scheduler/calendar` | 512 | 512 | 491 | 4791 | 4392 | 15.0 |
| prerender | 4g | `/scheduler/my` | 508 | 508 | 490 | 4798 | 4387 | 9.9 |
| prerender | 4g | `/scheduler/showcase` | 520 | 520 | 493 | 4823 | 4402 | 12.1 |
| prerender | fast | `/scheduler` | 116 | 116 | 719 | 810 | 4425 | 19.8 |
| prerender | fast | `/scheduler/calendar` | 108 | 108 | 82 | 512 | 4415 | 15.0 |
| prerender | fast | `/scheduler/my` | 104 | 104 | 72 | 510 | 4389 | 9.9 |
| prerender | fast | `/scheduler/showcase` | 116 | 116 | 81 | 581 | 4413 | 12.1 |
| client-phone | 4g | `/scheduler` | 6068 | 6068 | 6041 | 6189 | 4401 | 1.4 |
| client-phone | 4g | `/scheduler/calendar` | 5892 | 5892 | 5818 | 5994 | 4398 | 1.4 |
| client-phone | 4g | `/scheduler/my` | 5868 | 5868 | 5845 | 5976 | 4396 | 1.4 |
| client-phone | 4g | `/scheduler/showcase` | 5920 | 5920 | 5900 | 6021 | 4399 | 1.4 |
| prerender-phone | 4g | `/scheduler` | 636 | 636 | 5906 | 6064 | 4421 | 19.8 |
| prerender-phone | 4g | `/scheduler/calendar` | 612 | 612 | 594 | 5861 | 4405 | 15.0 |
| prerender-phone | 4g | `/scheduler/my` | 644 | 644 | 609 | 5795 | 4407 | 9.9 |
| prerender-phone | 4g | `/scheduler/showcase` | 632 | 632 | 602 | 5903 | 4394 | 12.1 |

Interactive, every run (ms):

```
client
  4g /scheduler: 5350, 5075, 5103, 5102, 5205
  4g /scheduler/calendar: 5036, 4988, 5011, 5086, 5049
  4g /scheduler/my: 4973, 5035, 5038, 4977, 5067
  4g /scheduler/showcase: 5139, 5113, 5118, 5072, 5068
  fast /scheduler: 844, 780, 831, 834, 817
  fast /scheduler/calendar: 767, 749, 802, 743, 726
  fast /scheduler/my: 682, 690, 693, 707, 672
  fast /scheduler/showcase: 751, 737, 728, 723, 748
pre
  4g /scheduler: 5261, 5009, 5032, 5069, 5073
  4g /scheduler/calendar: 4791, 4765, 4763, 4900, 4854
  4g /scheduler/my: 4826, 4755, 4767, 4822, 4798
  4g /scheduler/showcase: 4811, 4818, 4836, 4823, 4847
  fast /scheduler: 876, 825, 781, 810, 794
  fast /scheduler/calendar: 595, 539, 512, 497, 508
  fast /scheduler/my: 555, 514, 495, 476, 510
  fast /scheduler/showcase: 577, 673, 581, 525, 619
client-phone
  4g /scheduler: 6527, 6120, 6233, 6189, 6154
  4g /scheduler/calendar: 6010, 5902, 6004, 5994, 5872
  4g /scheduler/my: 5976, 5867, 6001, 5945, 6120
  4g /scheduler/showcase: 6087, 6033, 6007, 5939, 6021
pre-phone
  4g /scheduler: 6443, 6086, 6064, 5994, 5980
  4g /scheduler/calendar: 6014, 5939, 5771, 5765, 5861
  4g /scheduler/my: 5740, 5914, 5824, 5794, 5795
  4g /scheduler/showcase: 5850, 5974, 5903, 5841, 5908
```

## What it says

- **First paint**: about 5.0 s -> 0.5 s on 4G (6.0 s -> 0.6 s on the slowed phone), 0.7 s -> 0.1 s unthrottled.
- **Schedule visible**: the calendar, My schedule and the showcase have their events in the HTML, so they are visible
  at first paint (about 0.5 s on 4G instead of 5 s). **The timeline on `/scheduler` is not**: its prerendered HTML has
  the toolbar, the header and the chrome but no rows or bars (0 `.bar` elements; a timeline has no measured viewport
  in Node), so its bars still appear when the app starts (4.99 s against 5.06 s on 4G).
- **Interactive**: 0.2 to 0.3 s earlier on the pages whose content was prerendered (hydration adopts the DOM), unchanged
  on `/scheduler`. The 4,400 KB download (almost all of it the site's WebAssembly) decides it in both.
- **Per-request server rendering** (NwUi.Server on ASP.NET Core) was not measured for the scheduler: `Scheduling.Timeline`
  and `Scheduling.Calendar` target `net10.0-netwasm` only, so a .NET server cannot load them. samples/Ssr (a data grid)
  renders in 1.0 to 6.2 ms per request (ssr-prerender-2026-12-19.md).

## The scheduler's own stress benchmark, the same day

netwasm-scheduler at 030462b, `node bench/timeline.mjs artifacts/web <resources> 20 artifacts/gallery`, same machine.

| project | first bars | scroll frames over 33 ms | drop: engine | drop, to next frame | .wasm |
|---|---:|---:|---:|---:|---:|
| 20,050 events, 1,000 resources | 212 ms | 0 / 239 | 0.8 ms | 14.2 ms (max 14.6) | 938 KB |
| 100,050 events, 5,000 resources | 445 ms | 0 / 239 | 3.7 ms | 13.8 ms (max 14.1) | 938 KB |

150 of 150 checks passed at 20,050 events; at 100,050, 149 of 150 (the "Dim" check found an already selected finished
event on screen: the check depends on the time of day, not on the timeline).

## Hydration, every prerendered route

All 116 prerendered routes were loaded at 1280x800 and on a Pixel 7: no page errors and no page wider than the screen.
NetWasm.UI reported nodes that "did not match the client render and were replaced" on these routes (desktop): `/` 2,
`/components/calendar` 4, `/components/color-picker` 7, `/components/rich-text-editor` 1, `/components/select` 5,
`/components/table` 37, `/components/virtualizer` 104, `/examples/dashboard` 20, `/grid` 1, `/scheduler` 5,
`/scheduler/assistant` 2, `/scheduler/calendar` 4, `/scheduler/my` 2; on the phone also `/components/app-shell` 1,
`/components/sidebar` 1 and `/examples/erp` 1. With the visitor's clock 20 days after the build, `/scheduler/my` (17) and
`/scheduler/showcase` (13) replace more: their schedules are built around the build day.
