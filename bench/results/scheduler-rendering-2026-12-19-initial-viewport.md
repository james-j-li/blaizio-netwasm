# Scheduler pages: client rendering against server (publish-time) rendering, 2026-12-19, with InitialViewport

The second run of the day. Before: [scheduler-rendering-2026-12-19.md](scheduler-rendering-2026-12-19.md) (scheduler
0.9.2, submodule at 030462b), where the timeline on `/scheduler` was the exception: its prerendered HTML had no rows
and no bars. Now the scheduler is 0.9.3 (submodule at 0ef74f3), whose `TimelineOptions.InitialViewport` lays out
rows, header ticks and bars in the first render without a measured viewport, and the site's prerendered timelines set
it (`/scheduler`, `/scheduler/event-dialog`, `/scheduler/my`, `/scheduler/assistant`, `/scheduler/showcase`,
`/examples/dashboard`; not `/scheduler/data`, whose events come from its sources after the app starts).

The same commit of the site (branch claude/project-thread-vrv6wb at f7b1ede, NetWasm.UI 0.22) published twice:

- **prerender**: `dotnet publish site -c Release` (what GitHub Pages serves: `NetWasmUIPrerender` + `NetWasmUIHydrate`);
- **client**: the same with `-p:NetWasmUIPrerender=false -p:NetWasmUIHydrate=false` (an empty `#app`, the app builds the page).

Measured with `bench/firstpaint.mjs` exactly as before. One Linux container (4-core Xeon, no GPU), headless Chromium, a
fresh context per load, cache disabled, median of 5 loads, ms from navigation start. Another agent was working on the
same machine (load average 0.8 to 2.9 during the runs); the one cell that looked off (`/scheduler` on the phone,
interactive) was run again: 6100 ms prerendered against 6168 ms client, the same as in the table within 100 ms.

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
| client | 4g | `/scheduler` | 5128 | 5130 | 5112 | 5150 | 4398 | 1.4 |
| client | 4g | `/scheduler/calendar` | 5156 | 5156 | 5065 | 5177 | 4414 | 1.4 |
| client | 4g | `/scheduler/my` | 5056 | 5056 | 4994 | 5076 | 4401 | 1.4 |
| client | 4g | `/scheduler/showcase` | 5092 | 5092 | 5057 | 5101 | 4397 | 1.4 |
| client | fast | `/scheduler` | 848 | 848 | 810 | 867 | 4421 | 1.4 |
| client | fast | `/scheduler/calendar` | 676 | 676 | 620 | 717 | 4417 | 1.4 |
| client | fast | `/scheduler/my` | 652 | 652 | 608 | 684 | 4416 | 1.4 |
| client | fast | `/scheduler/showcase` | 756 | 754 | 709 | 755 | 4419 | 1.4 |
| prerender | 4g | `/scheduler` | 528 | 528 | 508 | 4996 | 4417 | 24.0 |
| prerender | 4g | `/scheduler/calendar` | 508 | 508 | 492 | 4824 | 4407 | 15.0 |
| prerender | 4g | `/scheduler/my` | 516 | 516 | 492 | 4799 | 4403 | 11.1 |
| prerender | 4g | `/scheduler/showcase` | 520 | 520 | 494 | 4873 | 4411 | 13.3 |
| prerender | fast | `/scheduler` | 116 | 116 | 97 | 614 | 4442 | 24.0 |
| prerender | fast | `/scheduler/calendar` | 112 | 112 | 85 | 614 | 4430 | 15.0 |
| prerender | fast | `/scheduler/my` | 112 | 112 | 82 | 605 | 4425 | 11.1 |
| prerender | fast | `/scheduler/showcase` | 108 | 108 | 76 | 506 | 4429 | 13.3 |
| client-phone | 4g | `/scheduler` | 6040 | 6040 | 6015 | 6173 | 4417 | 1.4 |
| client-phone | 4g | `/scheduler/calendar` | 5876 | 5876 | 5780 | 5967 | 4414 | 1.4 |
| client-phone | 4g | `/scheduler/my` | 5968 | 5968 | 5948 | 6075 | 4412 | 1.4 |
| client-phone | 4g | `/scheduler/showcase` | 5948 | 5948 | 5927 | 6047 | 4414 | 1.4 |
| prerender-phone | 4g | `/scheduler` | 624 | 624 | 604 | 6168 | 4441 | 24.0 |
| prerender-phone | 4g | `/scheduler/calendar` | 616 | 616 | 588 | 5932 | 4421 | 15.0 |
| prerender-phone | 4g | `/scheduler/my` | 656 | 656 | 618 | 5845 | 4421 | 11.1 |
| prerender-phone | 4g | `/scheduler/showcase` | 616 | 616 | 592 | 5851 | 4413 | 13.3 |

Interactive, every run (ms):

```
client
  4g /scheduler: 5440, 5150, 5081, 5101, 5151
  4g /scheduler/calendar: 5198, 5245, 5177, 5157, 5150
  4g /scheduler/my: 4990, 5088, 5041, 5076, 5090
  4g /scheduler/showcase: 5109, 5090, 5101, 5091, 5102
  fast /scheduler: 855, 867, 873, 899, 846
  fast /scheduler/calendar: 763, 716, 717, 674, 718
  fast /scheduler/my: 633, 669, 710, 712, 684
  fast /scheduler/showcase: 794, 729, 772, 720, 755
pre
  4g /scheduler: 5283, 4897, 4881, 4997, 4996
  4g /scheduler/calendar: 4829, 4786, 4824, 4759, 4909
  4g /scheduler/my: 4823, 4767, 4789, 4812, 4799
  4g /scheduler/showcase: 4896, 4846, 4873, 4876, 4844
  fast /scheduler: 614, 613, 799, 731, 576
  fast /scheduler/calendar: 582, 502, 614, 666, 759
  fast /scheduler/my: 605, 624, 542, 528, 613
  fast /scheduler/showcase: 559, 551, 505, 492, 506
client-phone
  4g /scheduler: 6426, 6173, 6095, 6092, 6276
  4g /scheduler/calendar: 5967, 5902, 5976, 5935, 5972
  4g /scheduler/my: 6103, 6065, 6157, 5985, 6075
  4g /scheduler/showcase: 6047, 6091, 5987, 5988, 6109
pre-phone
  4g /scheduler: 6510, 6184, 6168, 6154, 6135
  4g /scheduler/calendar: 5939, 5847, 5802, 5932, 6028
  4g /scheduler/my: 5853, 5852, 5833, 5845, 5731
  4g /scheduler/showcase: 5826, 5851, 5967, 5849, 5911
```

## Against the morning's run

| `/scheduler`, prerendered | before (0.9.2) | now (0.9.3, InitialViewport) |
|---|---:|---:|
| Bars in the HTML | 0 | 14 (rows 15, header ticks 11) |
| Schedule visible, 4G desktop | 4990 ms | 508 ms |
| Schedule visible, 4G phone | 5906 ms | 604 ms |
| Interactive, 4G desktop | 5069 ms | 4996 ms |
| Interactive, unthrottled | 810 ms | 614 ms |
| Interactive, 4G phone | 6064 ms | 6168 ms (6100 ms run again) |
| HTML | 19.8 KB | 24.0 KB |

## What it says

- **First paint**: about 5.1 s -> 0.5 s on 4G (6.0 s -> 0.6 s on the slowed phone), 0.7 to 0.8 s -> 0.1 s unthrottled.
- **Schedule visible**: now on every page measured, `/scheduler` included: its prerendered HTML has the timeline's rows,
  header and bars (5.11 s -> 0.51 s on 4G, 6.02 s -> 0.60 s on the phone). Hydration keeps every one of those bars
  (tests/e2e/hydration.mjs: 14 of 14 on `/scheduler`, desktop and Pixel 7; 0 replaced nodes on all 116 routes).
- **What the first screen shows**: the HTML's timeline is at the start of its axis, scrolled to the top left, since a
  scroll position cannot be written into HTML. On `/scheduler` that is the project's first week, two weeks back,
  where most work is finished and the page's filter hides it, so about one bar is in view on a desktop; the page then
  scrolls to today when the app starts (smoothly, as it did before), and today's bars come with it, at about the
  interactive time. `/scheduler/my`, `/scheduler/showcase`, `/scheduler/assistant` and `/scheduler/event-dialog` do the
  same (their HTML shows the week's first days, then today). The dashboard's card opens on this week and does not move.
  No layout moves at the start: the timeline's box keeps its size (the wide screen's minimap row is added on mount, as
  before).
- **Interactive**: 0.1 to 0.3 s earlier on 4G and unthrottled on the pages whose content was prerendered, `/scheduler`
  now included (5.15 s -> 5.00 s on 4G, 0.87 s -> 0.61 s unthrottled: hydration adopts the timeline's elements instead
  of building them). On the slowed phone `/scheduler` is the same either way (6.17 s against 6.17 s; 6.10 s against
  6.17 s run again): adopting more prerendered elements costs about what building them did. The 4,400 KB download
  (almost all of it the site's WebAssembly) decides it in both.
- **Per-request server rendering** (NwUi.Server on ASP.NET Core) is still not measured for the scheduler:
  `Scheduling.Timeline` and `Scheduling.Calendar` target `net10.0-netwasm` only, so a .NET server cannot load them.
