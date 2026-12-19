namespace Site;

/// <summary>
/// The Scheduler page's performance tables, copied in by hand: the scheduler's own stress benchmark
/// (netwasm-scheduler bench/timeline.mjs) and this site's first paint, client-rendered against prerendered
/// (bench/firstpaint.mjs; bench/results/scheduler-rendering-2026-12-19.md). Run them again and update both,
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
        "connection, and the calendar, My schedule and the showcase show their events with it. It becomes interactive at " +
        "about the same time, since that still waits for the download. The timeline on this page is the exception: its " +
        "toolbar and header come with the HTML, but its bars need a measured viewport and are drawn when the app starts.";

    // Each cell: rendered in the browser only, then prerendered.
    public static readonly string[] RenderHeader =
        ["Page, on 4G (browser only → prerendered)", "First paint", "Schedule visible", "Interactive"];

    public static readonly string[][] RenderRows =
    [
        ["Timeline (/scheduler)", "5.08 s → 0.52 s", "5.06 s → 4.99 s", "5.10 s → 5.07 s"],
        ["Calendar", "5.00 s → 0.51 s", "4.93 s → 0.49 s", "5.04 s → 4.79 s"],
        ["My schedule", "5.01 s → 0.51 s", "4.97 s → 0.49 s", "5.04 s → 4.80 s"],
        ["Showcase", "5.10 s → 0.52 s", "5.06 s → 0.49 s", "5.11 s → 4.82 s"],
        ["Timeline, phone", "6.07 s → 0.64 s", "6.04 s → 5.91 s", "6.19 s → 6.06 s"],
        ["Calendar, phone", "5.89 s → 0.61 s", "5.82 s → 0.59 s", "5.99 s → 5.86 s"],
        ["My schedule, phone", "5.87 s → 0.64 s", "5.85 s → 0.61 s", "5.98 s → 5.80 s"],
        ["Showcase, phone", "5.92 s → 0.63 s", "5.90 s → 0.60 s", "6.02 s → 5.90 s"],
    ];

    public const string RenderMethod =
        "Median of 5 loads with an empty cache, headless Chromium, the published site served as GitHub Pages serves it. " +
        "4G is 9 Mbps down, 1.5 Mbps up and 85 ms latency; the phone rows are a 390×844 viewport with the processor slowed " +
        "four times. Schedule visible is the first moment a bar or an event has a size on screen. Both sites download the same " +
        "4,400 KB; the prerendered HTML is 10 to 20 KB against 1.4 KB. Without throttling the first paint goes from about " +
        "0.7 s to 0.1 s. Rendering per request on a server (NwUi.Server) is not in the table: the timeline is a browser " +
        "assembly today, so only a publish-time prerender can draw it. Full numbers: bench/results/scheduler-rendering-2026-12-19.md.";
}
