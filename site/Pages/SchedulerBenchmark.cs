namespace Site;

/// <summary>
/// The Scheduler page's performance tables, copied in by hand: the scheduler's own stress benchmark
/// (netwasm-scheduler bench/timeline.mjs) and this site's first paint, client-rendered against prerendered
/// (bench/firstpaint.mjs; bench/results/scheduler-rendering-2026-12-19-initial-viewport.md). Run them again and update both,
/// and the README, after a change that could move these numbers.
/// </summary>
internal static class SchedulerBenchmark
{
    public const string StressSummary =
        "The scheduler's own demo with a generated project, on its own page so that its download is the timeline's alone. " +
        "No frame took longer than 33 ms while scrolling, dragging or zooming, at either size.";

    public static readonly string[] StressHeader =
        ["Project", "First bars on screen", "Scroll frames over 33 ms", "Drop: engine", "Drop, to the next frame", "WebAssembly"];

    public static readonly string[][] StressRows =
    [
        ["20,050 events, 1,000 resources", "212 ms", "0 / 239", "0.8 ms", "14.2 ms", "938 KB"],
        ["100,050 events, 5,000 resources", "445 ms", "0 / 239", "3.7 ms", "13.8 ms", "938 KB"],
    ];

    public const string StressMethod =
        "Headless Chromium without a GPU, 4-core Xeon, 19 December 2026, scheduler 0.9.2. First bars is from navigation, " +
        "with the files served from the same machine. A drop is a bar let go after a drag: the engine reschedules what depends " +
        "on it, and the time to the next frame is what the hand feels. Run it with node bench/timeline.mjs artifacts/web 5000 20 " +
        "in the scheduler's repository.";

    public const string RenderSummary =
        "This site is prerendered: each page's first screen is in its HTML, and the app takes it over when its WebAssembly " +
        "has loaded. Against the same site rendered in the browser only, the page shows about ten times sooner on a 4G " +
        "connection, and every scheduler page shows its schedule with it: the calendar's events, and the timeline's rows and " +
        "bars, laid out for a desktop-sized box (TimelineOptions.InitialViewport) until the page has measured the real one. " +
        "The HTML's timeline starts at the beginning of its axis; when the app starts it keeps those bars and scrolls to " +
        "today. It becomes interactive at about the same time, since that still waits for the download.";

    // Each cell: rendered in the browser only, then prerendered.
    public static readonly string[] RenderHeader =
        ["Page, on 4G (browser only → prerendered)", "First paint", "Schedule visible", "Interactive"];

    public static readonly string[][] RenderRows =
    [
        ["Timeline (/scheduler)", "5.13 s → 0.53 s", "5.11 s → 0.51 s", "5.15 s → 5.00 s"],
        ["Calendar", "5.16 s → 0.51 s", "5.07 s → 0.49 s", "5.18 s → 4.82 s"],
        ["My schedule", "5.06 s → 0.52 s", "4.99 s → 0.49 s", "5.08 s → 4.80 s"],
        ["Showcase", "5.09 s → 0.52 s", "5.06 s → 0.49 s", "5.10 s → 4.87 s"],
        ["Timeline, phone", "6.04 s → 0.62 s", "6.02 s → 0.60 s", "6.17 s → 6.17 s"],
        ["Calendar, phone", "5.88 s → 0.62 s", "5.78 s → 0.59 s", "5.97 s → 5.93 s"],
        ["My schedule, phone", "5.97 s → 0.66 s", "5.95 s → 0.62 s", "6.08 s → 5.85 s"],
        ["Showcase, phone", "5.95 s → 0.62 s", "5.93 s → 0.59 s", "6.05 s → 5.85 s"],
    ];

    public const string RenderMethod =
        "Median of 5 loads with an empty cache, headless Chromium, the published site served as GitHub Pages serves it. " +
        "4G is 9 Mbps down, 1.5 Mbps up and 85 ms latency; the phone rows are a 390×844 viewport with the processor slowed " +
        "four times. Schedule visible is the first moment a bar or an event has a size on screen. Both sites download the same " +
        "4,400 KB (4,500 KB since the scheduler became a download of its own, which the site's other pages now skip: they " +
        "take 2,900 KB, bench/results/site-download-2026-12-19.md); the prerendered HTML is 11 to 24 KB against 1.4 KB. " +
        "Without throttling the first paint goes from about " +
        "0.7 s to 0.1 s. Rendering per request on a server (NwUi.Server) is not in the table: the timeline is a browser " +
        "assembly today, so only a publish-time prerender can draw it. Full numbers: bench/results/scheduler-rendering-2026-12-19-initial-viewport.md.";
}
