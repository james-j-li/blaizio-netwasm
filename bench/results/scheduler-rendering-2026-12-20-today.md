# Scheduler pages: client rendering against server rendering, 2026-12-20, opening on today

The third run. Before: [scheduler-rendering-2026-12-19-initial-viewport.md](scheduler-rendering-2026-12-19-initial-viewport.md)
(scheduler 0.9.3), where the prerendered timelines started at the beginning of their axis and scrolled to today when
the app started. Now the scheduler is 0.10.0 (submodule at 899c355), whose `TimelineViewport.Start` opens the first
render on a given moment, and the site's prerendered timelines open on today in their HTML (`/scheduler`,
`/scheduler/event-dialog`, `/scheduler/my`, `/scheduler/assistant`, `/scheduler/showcase`, `/examples/dashboard`; not
`/scheduler/data`, whose axis reaches today only once its loader has run). The scroll to today on start is gone.

The same commit of the site (branch claude/project-thread-vrv6wb at 12c5e9b, NetWasm.UI 0.22) published twice:

- **prerender**: `dotnet publish site -c Release` (what GitHub Pages serves);
- **client**: the same with `-p:NetWasmUIPrerender=false -p:NetWasmUIHydrate=false` (an empty `#app`).

Measured with `bench/firstpaint.mjs` exactly as before: one Linux container (4-core Xeon, no GPU), headless Chromium, a
fresh context per load, cache disabled, median of 5 loads, ms from navigation start, load average 1.3 to 1.5.

- **content** = the first moment an element matching the route's selector has a size: `.tl-body .bar` on `/scheduler`,
  `.cal-ev` on `/scheduler/calendar`, `.bar` on `/scheduler/my` and `/scheduler/showcase`.
- **interactive** = the first moment a click on the header's search button opens the search dialog.
- **4g** = 9 Mbps down, 1.5 Mbps up, 85 ms latency. **fast** = localhost, no throttling.
- **phone** = 390x844 viewport, CPU slowed 4x, 4g.

```
FP_CONTENT='{"/scheduler":".tl-body .bar","/scheduler/calendar":".cal-ev","/scheduler/my":".bar","/scheduler/showcase":".bar"}' \
  node bench/firstpaint.mjs <dir> <label> 5 /scheduler,/scheduler/calendar,/scheduler/my,/scheduler/showcase 4g,fast
FP_VIEWPORT=390x844 FP_CPU=4 FP_CONTENT=... node bench/firstpaint.mjs <dir> <label> 5 <routes> 4g
```

Per-request server rendering is measured separately, on the Ssr sample's own schedule page:
[ssr-schedule-2026-12-20.md](ssr-schedule-2026-12-20.md).

## Results

| site | network | route | FCP ms | LCP ms | content ms | interactive ms | KB transferred | HTML KB |
|---|---|---|---:|---:|---:|---:|---:|---:|
| client | 4g | `/scheduler` | 5264 | 5264 | 5243 | 5299 | 4490 | 1.4 |
| client | 4g | `/scheduler/calendar` | 5256 | 5256 | 5214 | 5258 | 4501 | 1.4 |
| client | 4g | `/scheduler/my` | 5156 | 5156 | 5127 | 5178 | 4489 | 1.4 |
| client | 4g | `/scheduler/showcase` | 5300 | 5300 | 5270 | 5311 | 4489 | 1.4 |
| client | fast | `/scheduler` | 760 | 760 | 737 | 807 | 4510 | 1.4 |
| client | fast | `/scheduler/calendar` | 724 | 724 | 688 | 732 | 4510 | 1.4 |
| client | fast | `/scheduler/my` | 620 | 620 | 582 | 632 | 4508 | 1.4 |
| client | fast | `/scheduler/showcase` | 760 | 760 | 728 | 766 | 4511 | 1.4 |
| prerender | 4g | `/scheduler` | 500 | 500 | 482 | 4990 | 4511 | 26.9 |
| prerender | 4g | `/scheduler/calendar` | 484 | 484 | 463 | 4906 | 4499 | 15.0 |
| prerender | 4g | `/scheduler/my` | 484 | 484 | 466 | 4895 | 4496 | 12.1 |
| prerender | 4g | `/scheduler/showcase` | 492 | 492 | 465 | 4945 | 4503 | 14.1 |
| prerender | fast | `/scheduler` | 120 | 120 | 89 | 614 | 4537 | 26.9 |
| prerender | fast | `/scheduler/calendar` | 88 | 88 | 68 | 476 | 4522 | 15.0 |
| prerender | fast | `/scheduler/my` | 96 | 96 | 67 | 484 | 4517 | 12.1 |
| prerender | fast | `/scheduler/showcase` | 104 | 104 | 75 | 503 | 4522 | 14.1 |
| client-phone | 4g | `/scheduler` | 6232 | 6232 | 6202 | 6346 | 4509 | 1.4 |
| client-phone | 4g | `/scheduler/calendar` | 5932 | 5932 | 5862 | 5996 | 4505 | 1.4 |
| client-phone | 4g | `/scheduler/my` | 5924 | 5924 | 5894 | 6007 | 4504 | 1.4 |
| client-phone | 4g | `/scheduler/showcase` | 6080 | 6080 | 6060 | 6163 | 4506 | 1.4 |
| prerender-phone | 4g | `/scheduler` | 596 | 596 | 572 | 6199 | 4536 | 26.9 |
| prerender-phone | 4g | `/scheduler/calendar` | 560 | 560 | 536 | 5878 | 4517 | 15.0 |
| prerender-phone | 4g | `/scheduler/my` | 612 | 612 | 578 | 5819 | 4516 | 12.1 |
| prerender-phone | 4g | `/scheduler/showcase` | 580 | 580 | 558 | 5876 | 4516 | 14.1 |

Interactive, every run (ms):

```
client
  4g /scheduler: 5490, 5275, 5317, 5299, 5291
  4g /scheduler/calendar: 5257, 5251, 5264, 5262, 5258
  4g /scheduler/my: 5185, 5178, 5189, 5157, 5142
  4g /scheduler/showcase: 5320, 5290, 5326, 5311, 5295
  fast /scheduler: 815, 811, 782, 807, 805
  fast /scheduler/calendar: 749, 735, 729, 732, 727
  fast /scheduler/my: 632, 625, 641, 644, 631
  fast /scheduler/showcase: 742, 771, 756, 766, 772
pre
  4g /scheduler: 5181, 5028, 4978, 4990, 4969
  4g /scheduler/calendar: 4965, 4894, 4882, 4952, 4906
  4g /scheduler/my: 4895, 4899, 4895, 4887, 4898
  4g /scheduler/showcase: 4961, 4943, 4945, 4919, 4976
  fast /scheduler: 614, 584, 590, 646, 638
  fast /scheduler/calendar: 479, 490, 465, 457, 476
  fast /scheduler/my: 471, 542, 419, 513, 484
  fast /scheduler/showcase: 509, 482, 541, 497, 503
client-phone
  4g /scheduler: 6550, 6331, 6413, 6346, 6313
  4g /scheduler/calendar: 5996, 6009, 6025, 5956, 5981
  4g /scheduler/my: 6004, 6007, 6006, 6012, 6015
  4g /scheduler/showcase: 6164, 6142, 6144, 6163, 6166
pre-phone
  4g /scheduler: 6163, 6198, 6202, 6199, 6222
  4g /scheduler/calendar: 5916, 5834, 5947, 5877, 5878
  4g /scheduler/my: 5819, 5801, 5805, 5942, 5953
  4g /scheduler/showcase: 5868, 5938, 5973, 5835, 5876
```

## What the first screen shows

Bars inside each timeline's visible box (right of the labels, below the header) in the prerendered HTML with
JavaScript off, against all the bars the HTML has (20 December 2026, a Sunday):

| route | desktop 1280x800 | phone 390x844 |
|---|---:|---:|
| `/scheduler` | 14 of 61 | 6 of 61 |
| `/scheduler/my` | 17 of 92 | 0 of 92 |
| `/scheduler/showcase` | 16 of 91 | 0 of 91 |
| `/scheduler/assistant` | 10 of 14 | 5 of 14 |
| `/scheduler/event-dialog` | 12 of 12 | 6 of 12 |
| `/examples/dashboard` | 14 of 79 | 2 of 79 |

On the phone, My schedule and the showcase open on today at 07:00, which is an empty Sunday morning in both demos'
data: the first screen is today's empty hours, and the app shows the same (no bar comes into view at the start;
tests/e2e/hydration.mjs checks that). Hydration keeps every bar where it was: no bar moves more than 2 px, none leaves
the view, none appears, on all six routes at desktop size and on a Pixel 7, and no page has a replaced node.

## Against the previous run

| `/scheduler`, prerendered | 2026-12-19 (0.9.3) | now (0.10.0, opening on today) |
|---|---:|---:|
| Bars in the visible box before start, desktop | about 1 (the project's first week) | 14 (today) |
| Scroll after start | smooth scroll to today | none |
| Schedule visible, 4G desktop | 508 ms | 482 ms |
| Schedule visible, 4G phone | 604 ms | 572 ms |
| Interactive, 4G desktop | 4996 ms | 4990 ms |
| Interactive, unthrottled | 614 ms | 614 ms |
| Interactive, 4G phone | 6168 ms | 6199 ms |
| HTML | 24.0 KB | 26.9 KB |

The site's WebAssembly is unchanged by this branch's chrome changes: `BlaizioNw.Site.wasm` 11,456,353 B (2,659,122 B
gzip -6), the scheduler piece `BlaizioNw.Site.scheduler.lazy.wasm` 6,479,305 B (1,651,320 B gzip), 122 B less than
before the two-target chrome build (the site's own page code changed in between).

## What it says

- **First paint and schedule visible**: about 5.2 s -> 0.5 s on 4G (6.0 s -> 0.6 s on the slowed phone), 0.6 to
  0.8 s -> 0.1 s unthrottled, as before. What is new is what that first screen is: today's work, where the page
  stays, instead of the start of the axis followed by a scroll.
- **Interactive**: 0.3 to 0.4 s earlier on 4G desktop (`/scheduler` 5.30 s -> 4.99 s), 0.1 to 0.3 s on the phone
  (`/scheduler` 6.35 s -> 6.20 s), and 0.15 to 0.26 s unthrottled: hydration adopts the HTML's elements instead of
  building them. The 4.5 MB download decides it either way.
- **Rendered per request** on a server, the third way, needs a server, so it is measured on samples/Ssr's schedule
  page rather than on this site: schedule visible 2.50 s -> 0.34 s on 4G desktop and 3.02 s -> 0.37 s on the phone
  against the same page rendered in the browser only, for 7 ms of server time per page.
