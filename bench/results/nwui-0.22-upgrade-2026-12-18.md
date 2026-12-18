# NetWasm.UI 0.20 → 0.22 (NetWasm.Sdk 0.16.0 → 0.17.0), before and after

Same machine, same browser, run back to back on 2026-12-18: Intel Xeon @ 2.10 GHz, 4 cores, no GPU,
headless Chromium (Playwright). "Before" is the default branch (NwUi 0.20, Sdk 0.16.0), "after" is this
upgrade. No source changed, so every difference comes from the framework and the SDK.
Single runs (the grid at 1 run per cell instead of 3), so differences under about 15 % are noise.

## Download size

| | 0.20 / Sdk 0.16 | 0.22 / Sdk 0.17 | Change |
|---|---|---|---|
| Blaizio site `.wasm`, raw | 19,401,949 B | 17,375,186 B | **−2.03 MB (−10.4 %)** |
| Blaizio site `.wasm`, gzip -9 | 4,327,827 B | 4,114,739 B | −213 KB (−4.9 %) |
| Scheduler demo `.wasm`, raw | 1,009,951 B (986 KB) | 960,136 B (938 KB) | **−49.8 KB (−4.9 %)**, budget 992 KB |
| Scheduler demo `.wasm`, gzip -9 | 318,653 B | 303,487 B | −15 KB (−4.8 %) |

## BzPlot (`bench/plot.mjs`, 2 series, 180 zoom/pan frames)

| Points | Library | First draw before → after | Mean frame before → after | Frames over 33 ms before → after |
|---|---|---|---|---|
| 1M | BzPlot | 104 → 82 ms | 19.4 → 19.7 ms | 11 → 8 / 180 |
| 1M | uPlot | 77 → 92 ms | 20.4 → 20.2 ms | 9 → 12 / 180 |
| 10M | BzPlot | 155 → 195 ms | 22.9 → 21.5 ms | 24 → 16 / 180 |
| 10M | uPlot | 253 → 287 ms | 37.6 → 33.8 ms | 51 → 44 / 180 |

uPlot does not change between the runs, so its spread (up to 20 %) is the noise level. BzPlot stays ahead of
uPlot at 10M points in both runs (mean frame 21.5 vs 33.8 ms after the upgrade).

## BzDataGrid (`bench/grid.mjs`, 1,000,000 rows × 16 columns)

| | First render | Scroll v mean/p95 | Sort price / name | Filter 1 / 2 | Memory |
|---|---|---|---|---|---|
| BzDataGrid, 0.20 | 630 ms | 21.0 / 29.4 ms (1 slow) | 122 / 926 ms | 107 / 73 ms | 160 MB |
| BzDataGrid, 0.22 | **373 ms** | 19.0 / 26.8 ms (0 slow) | 107 / 669 ms | 63 / 74 ms | 160 MB |
| Glide Data Grid, run 1 | 176 ms | 16.7 / 18.0 ms | 1,360 / 3,604 ms | 3,464 / 3,678 ms | 271 MB |
| Glide Data Grid, run 2 | 177 ms | 16.7 / 17.4 ms | 1,058 / 2,727 ms | 2,981 / 3,058 ms | 271 MB |

Glide also sped up between runs (sorting −22 to −24 %), so part of BzDataGrid's gain is the machine. The
first render (−41 %) and name sort (−28 %) gains are larger than that.

## Scheduler (`bench/timeline.mjs`, 100,050 events on 5,000 resources)

| | 0.20 | 0.22 |
|---|---|---|
| First bars after navigation (3 runs / 2 runs) | 689, 646, 456 ms | 1,011, 589 ms |
| Scroll, drag, zoom, touch swipe: frames over 33 ms | 0 in every section | 0 in every section except 1 frame in the zoom sweep and 1 in the RTL drag (both seen in earlier runs too) |
| Drop → next frame | 13.0 to 14.9 ms | 12.9 to 14.9 ms |

Load times vary by ±40 % from run to run on this machine; there is no clear change. Frame times are the same.

## Takeaway

The upgrade is free: no code changes, smaller downloads (−10 % raw for the whole site, −5 % for the scheduler
demo), and no performance regression. The grid's first render and sort look faster, plot and scheduler hold.
NetWasm.UI 0.22's headline, server rendering on ASP.NET Core, is not used yet: the site is a static
GitHub Pages build with prerendering off.
