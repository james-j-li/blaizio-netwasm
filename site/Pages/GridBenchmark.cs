namespace Site;

/// <summary>
/// The Data Grid page's benchmark table: bench/grid.mjs's run (bench/results/grid-2026-12-08.md), copied in by hand.
/// Run it again and update both, and the README, after a change that could move these numbers.
/// </summary>
internal static class GridBenchmark
{
    public const string Summary =
        "A million rows, 16 columns, the same seeded data in every grid. BzDataGrid sorts and filters a million rows " +
        "faster than the others here and uses the least memory. Its first render is third, and its frames while " +
        "scrolling are a little over 16.7 ms on this machine, as are most of the others'. It keeps more elements in the " +
        "page than all but Tabulator.";

    public static readonly string[] Header =
        ["Library (1,000,000 rows)", "First render", "Scroll: mean / p95 frame", "Sort price / name", "Filter 1 / 2", "Memory", "DOM elements"];

    public static readonly string[][] Rows =
    [
        ["BzDataGrid", "382 ms", "18.8 / 27.9 ms", "118 / 706 ms", "72 / 85 ms", "158 MB", "2,013"],
        ["AG Grid Community 36.3", "1,333 ms", "22.5 / 68.7 ms", "4,940 / 6,086 ms", "2,600 / 1,300 ms", "480 MB", "670"],
        ["Tabulator 6.7", "684 ms", "43.6 / 82.3 ms", "7,736 / 7,814 ms", "2,015 / 1,208 ms", "424 MB", "2,505"],
        ["TanStack Table 9.3 + Virtual", "1,898 ms", "20.7 / 64.4 ms", "6,050 / 9,628 ms", "2,894 / 1,791 ms", "753 MB", "297"],
        ["RevoGrid 4.32", "234 ms", "18.8 / 27.7 ms", "1,068 / 4,036 ms", "1,037 / 1,394 ms", "279 MB", "456"],
        ["Handsontable 18.1", "249 ms", "17.4 / 35.4 ms", "6,099 / 10,424 ms", "784 / 879 ms", "300 MB", "361"],
        ["Glide Data Grid 6.0 (canvas)", "143 ms", "16.7 / 18.2 ms", "1,622 / 4,299 ms", "4,900 / 5,056 ms", "271 MB", "30"],
    ];

    public const string Method =
        "Median of 3 runs, headless Chromium without a GPU, 4-core 2.1 GHz Xeon, 1200×600 box, 32 px rows. " +
        "Scroll is vertical, 120 programmatic steps. Sort is a click on the header until the expected row is first; " +
        "filter is Name contains \"an\", then also Price > 500. Memory is the JavaScript heap after a GC plus all " +
        "WebAssembly memory, data included. 10,000, 100,000 and 10,000 × 100 columns, and the method in full: " +
        "bench/results/grid-2026-12-08.md. Run it with node bench/grid.mjs artifacts/site.";
}
