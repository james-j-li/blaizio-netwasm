namespace Site;

/// <summary>
/// The Plot page's benchmark table: bench/plot.mjs's run of 2026-12-08 (bench/results/plot-2026-12-08.md; Plotly from 2026-12-07),
/// copied in by hand. Run it again and update both after a change that could move these numbers.
/// </summary>
internal static class PlotBenchmark
{
    public const string Summary =
        "The same data in the same browser: two line series sharing n points, zoomed in to 1/2000 of their range, panned and zoomed back out, " +
        "180 view changes in all. Up to a million points, BzPlot, uPlot and ECharts all keep up at 60 frames a second; uPlot draws its first frame soonest at a hundred thousand, they tie at a million, and BzPlot is first at ten million. " +
        "At ten million, BzPlot is the one that stays smooth once settled (most of its slow frames come in the first second, while WebGL starts and its finest levels are built): it draws a few thousand vertices whatever the data.";

    public static readonly string[] Header = ["Library", "Points", "First draw", "Mean frame", "95th percentile frame", "Frames over 33 ms"];

    public static readonly string[][] Rows =
    [
        ["BzPlot", "100,000", "63 ms", "17.9 ms", "25.5 ms", "3 of 180"],
        ["uPlot", "100,000", "54 ms", "19.8 ms", "29.4 ms", "2 of 180"],
        ["ECharts", "100,000", "118 ms", "17.7 ms", "26.7 ms", "1 of 180"],
        ["Chart.js", "100,000", "70 ms", "23.6 ms", "47.0 ms", "34 of 180"],
        ["Plotly (scattergl)", "100,000", "763 ms", "157.8 ms", "265.8 ms", "180 of 180"],
        ["BzPlot", "1,000,000", "70 ms", "18.7 ms", "32.6 ms", "8 of 180"],
        ["uPlot", "1,000,000", "70 ms", "19.2 ms", "29.6 ms", "3 of 180"],
        ["ECharts", "1,000,000", "182 ms", "24.3 ms", "59.1 ms", "26 of 180"],
        ["Chart.js", "1,000,000", "88 ms", "58.9 ms", "100.4 ms", "120 of 180"],
        ["Plotly (scattergl)", "1,000,000", "2629 ms", "888.5 ms", "1254.0 ms", "180 of 180"],
        ["BzPlot", "10,000,000", "140 ms", "21.7 ms", "38.7 ms", "16 of 180"],
        ["uPlot", "10,000,000", "209 ms", "32.5 ms", "112.1 ms", "47 of 180"],
        ["ECharts", "10,000,000", "1564 ms", "127.8 ms", "241.6 ms", "180 of 180"],
        ["Chart.js", "10,000,000", "447 ms", "463.2 ms", "1369.1 ms", "123 of 180"],
        ["Plotly (scattergl)", "10,000,000", "—", "did not finish in 3 minutes", "—", "—"],
    ];

    public const string Method =
        "Headless Chromium on a 4-core 2.3 GHz Xeon with no GPU, so WebGL (BzPlot, Plotly) runs on the CPU through SwiftShader: a machine with a GPU is faster for every library, " +
        "the WebGL ones most. BzPlot shows its first frame with Canvas 2D while WebGL starts up. A frame is timed from the view change to the next animation frame; 16.7 ms is 60 fps. " +
        "uPlot 1.6.32, ECharts 6.1.0 (LTTB sampling), Chart.js 4.6.3 (min-max decimation), Plotly 4.3.1 (scattergl). Run it yourself: bench/plot.mjs.";
}
