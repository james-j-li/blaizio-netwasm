namespace Site;

/// <summary>
/// The Plot page's benchmark table: bench/plot.mjs's run of 2026-12-07 (bench/results/plot-2026-12-07.md),
/// copied in by hand. Run it again and update both after a change that could move these numbers.
/// </summary>
internal static class PlotBenchmark
{
    public const string Summary =
        "The same data in the same browser: two line series sharing n points, zoomed in to 1/2000 of their range, panned and zoomed back out, " +
        "180 view changes in all. Up to a million points, BzPlot, uPlot and ECharts all keep up at 60 frames a second; uPlot draws its first frame soonest, BzPlot within a few tens of milliseconds of it. " +
        "At ten million, BzPlot is the one that stays smooth: its frames cost the same at any size, because it draws a few thousand vertices whatever the data.";

    public static readonly string[] Header = ["Library", "Points", "First draw", "Mean frame", "95th percentile frame", "Frames over 33 ms"];

    public static readonly string[][] Rows =
    [
        ["BzPlot", "100,000", "68 ms", "17.0 ms", "19.3 ms", "1 of 180"],
        ["uPlot", "100,000", "38 ms", "17.8 ms", "23.3 ms", "0 of 180"],
        ["ECharts", "100,000", "68 ms", "16.8 ms", "18.7 ms", "0 of 180"],
        ["Chart.js", "100,000", "71 ms", "20.3 ms", "37.0 ms", "14 of 180"],
        ["Plotly (scattergl)", "100,000", "763 ms", "157.8 ms", "265.8 ms", "180 of 180"],
        ["BzPlot", "1,000,000", "80 ms", "16.9 ms", "20.8 ms", "0 of 180"],
        ["uPlot", "1,000,000", "55 ms", "17.2 ms", "22.5 ms", "0 of 180"],
        ["ECharts", "1,000,000", "136 ms", "18.5 ms", "27.6 ms", "4 of 180"],
        ["Chart.js", "1,000,000", "68 ms", "50.2 ms", "83.0 ms", "110 of 180"],
        ["Plotly (scattergl)", "1,000,000", "2629 ms", "888.5 ms", "1254.0 ms", "180 of 180"],
        ["BzPlot", "10,000,000", "226 ms", "17.9 ms", "24.5 ms", "4 of 180"],
        ["uPlot", "10,000,000", "177 ms", "28.1 ms", "96.9 ms", "34 of 180"],
        ["ECharts", "10,000,000", "871 ms", "98.8 ms", "197.9 ms", "180 of 180"],
        ["Chart.js", "10,000,000", "295 ms", "378.7 ms", "922.5 ms", "115 of 180"],
        ["Plotly (scattergl)", "10,000,000", "—", "did not finish in 3 minutes", "—", "—"],
    ];

    public const string Method =
        "Headless Chromium on a 4-core 2.3 GHz Xeon with no GPU, so WebGL (BzPlot, Plotly) runs on the CPU through SwiftShader: a machine with a GPU is faster for every library, " +
        "the WebGL ones most. BzPlot shows its first frame with Canvas 2D while WebGL starts up. A frame is timed from the view change to the next animation frame; 16.7 ms is 60 fps. " +
        "uPlot 1.6.32, ECharts 6.1.0 (LTTB sampling), Chart.js 4.6.3 (min-max decimation), Plotly 4.3.1 (scattergl). Run it yourself: bench/plot.mjs.";
}
