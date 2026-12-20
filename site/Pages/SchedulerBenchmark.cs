namespace Site;

/// <summary>
/// The Scheduler page's performance tables, copied in by hand: the scheduler's own stress benchmark
/// (netwasm-scheduler bench/timeline.mjs) and this site's first paint, client-rendered against prerendered
/// (bench/firstpaint.mjs; bench/results/scheduler-rendering-2026-12-20-today.md), and the Ssr sample's schedule rendered
/// per request (bench/ssr-schedule.mjs; bench/results/ssr-schedule-2026-12-20.md). Run them again and update them, and the
/// README, after a change that could move these numbers.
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
        "bars, opened on today (TimelineViewport.Start) and laid out for a desktop-sized box until the page has measured the " +
        "real one. The app keeps those bars where they are. It becomes interactive a little sooner, since that still waits " +
        "for the download. The third column is the other way to put the schedule in the HTML: rendered on a server for each " +
        "request, with that request's data. It needs a server, so it is the Ssr sample's schedule page, not this site.";

    // Each row: one measure; the columns: this site rendered in the browser only, this site prerendered, and the Ssr
    // sample's /schedule page rendered per request (with the same sample page rendered in the browser only in brackets,
    // since its download is not the site's).
    public static readonly string[] RenderHeader =
        ["On 4G", "Browser only", "Prerendered (this site)", "Per request (Ssr sample)"];

    public static readonly string[][] RenderRows =
    [
        ["Timeline, first paint", "5.26 s", "0.50 s", "0.39 s (2.30 s)"],
        ["Timeline, schedule visible", "5.24 s", "0.48 s", "0.34 s (2.50 s)"],
        ["Timeline, interactive", "5.30 s", "4.99 s", "2.38 s (2.50 s)"],
        ["Calendar, schedule visible", "5.21 s", "0.46 s", "not measured"],
        ["My schedule, schedule visible", "5.13 s", "0.47 s", "not measured"],
        ["Showcase, schedule visible", "5.27 s", "0.47 s", "not measured"],
        ["Phone: timeline, first paint", "6.23 s", "0.60 s", "0.49 s (2.54 s)"],
        ["Phone: timeline, schedule visible", "6.20 s", "0.57 s", "0.37 s (3.02 s)"],
        ["Phone: timeline, interactive", "6.35 s", "6.20 s", "2.83 s (3.02 s)"],
        ["Phone: calendar, schedule visible", "5.86 s", "0.54 s", "not measured"],
        ["Server time per page", "none", "none (once, at publish)", "7 ms (33 ms, 10 at once)"],
        ["HTML on the wire", "1.4 KB", "12 to 27 KB", "44 KB"],
    ];

    public const string RenderMethod =
        "Median of 5 loads with an empty cache, headless Chromium, 20 December 2026. The site is served as GitHub Pages serves " +
        "it; the sample from its ASP.NET Core server in Release, on the same machine. 4G is 9 Mbps down, 1.5 Mbps up and 85 ms " +
        "latency; the phone rows are a 390×844 viewport with the processor slowed four times. Schedule visible is the first " +
        "moment a bar or an event has a size on screen. Both builds of the site download the same 4,500 KB; the sample's page " +
        "downloads 2,100 KB, so compare its column with its own browser-only time, in brackets. Its server time is the " +
        "median render on a 4-core machine, one request at a time and ten at once. Without throttling the site's first paint " +
        "goes from about 0.7 s to 0.1 s. Full numbers: bench/results/scheduler-rendering-2026-12-20-today.md and " +
        "bench/results/ssr-schedule-2026-12-20.md.";
}
