namespace Site;

/// <summary>
/// The Plot page's benchmark table: bench/plot.mjs's run of 2026-12-07 (bench/results/plot-2026-12-07.md),
/// copied in by hand. Run it again and update both after a change that could move these numbers.
/// </summary>
internal static class PlotBenchmark
{
    public const string Summary =
        "The same data in the same browser: two line series sharing n points, zoomed in to 1/2000 of their range, panned and zoomed back out, " +
        "180 view changes in all. Up to a million points, BzPlot, uPlot and ECharts all keep up at 60 frames a second; uPlot draws its first frame soonest. " +
        "At ten million, BzPlot is the one that stays smooth: its frames cost the same at any size, because it draws a few thousand vertices whatever the data.";

    public static readonly string[] Header = ["Library", "Points", "First draw", "Mean frame", "95th percentile frame", "Frames over 33 ms"];

    public static readonly string[][] Rows =
    [
        ["BzPlot", "100,000", "184 ms", "17.8 ms", "25.9 ms", "1 of 180"],
        ["uPlot", "100,000", "37 ms", "18.3 ms", "24.5 ms", "0 of 180"],
        ["ECharts", "100,000", "94 ms", "17.0 ms", "20.4 ms", "0 of 180"],
        ["Chart.js", "100,000", "82 ms", "21.3 ms", "39.9 ms", "18 of 180"],
        ["Plotly (scattergl)", "100,000", "805 ms", "174.6 ms", "299.9 ms", "180 of 180"],
        ["BzPlot", "1,000,000", "142 ms", "17.6 ms", "26.2 ms", "1 of 180"],
        ["uPlot", "1,000,000", "75 ms", "17.7 ms", "25.0 ms", "3 of 180"],
        ["ECharts", "1,000,000", "183 ms", "19.3 ms", "32.9 ms", "8 of 180"],
        ["Chart.js", "1,000,000", "81 ms", "57.1 ms", "92.1 ms", "122 of 180"],
        ["Plotly (scattergl)", "1,000,000", "2608 ms", "925.7 ms", "1303.4 ms", "180 of 180"],
        ["BzPlot", "10,000,000", "543 ms", "19.0 ms", "29.2 ms", "2 of 180"],
        ["uPlot", "10,000,000", "186 ms", "29.5 ms", "98.4 ms", "36 of 180"],
        ["ECharts", "10,000,000", "1245 ms", "125.1 ms", "260.6 ms", "180 of 180"],
        ["Chart.js", "10,000,000", "362 ms", "429.6 ms", "1100.2 ms", "124 of 180"],
        ["Plotly (scattergl)", "10,000,000", "—", "did not finish in 3 minutes", "—", "—"],
    ];

    public const string Method =
        "Headless Chromium on a 4-core 2.3 GHz Xeon with no GPU, so WebGL (BzPlot, Plotly) runs on the CPU through SwiftShader: a machine with a GPU is faster for every library, " +
        "the WebGL ones most. Most of BzPlot's first draw here is starting WebGL. A frame is timed from the view change to the next animation frame; 16.7 ms is 60 fps. " +
        "uPlot 1.6.32, ECharts 6.1.0 (LTTB sampling), Chart.js 4.6.3 (min-max decimation), Plotly 4.3.1 (scattergl). Run it yourself: bench/plot.mjs.";
}
