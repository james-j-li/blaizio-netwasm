using BlaizioNw.Plot;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /plot/bench/{n}: one BzPlot of n points (two line series of n/2) in a fixed 1200×600 box, nothing
/// else on the page, for bench/plot.mjs to compare with other chart libraries drawing the same.
/// It marks "bench:data" once the data is generated, before the plot takes it.
/// </summary>
public static class PlotBenchPage
{
    public static Node Build(int n)
    {
        SiteJs.SetTitle("Plot benchmark - BlaizioNw");
        var m = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time } };
        var a = m.Add(new PlotSeries("A"));
        var b = m.Add(new PlotSeries("B"));
        var (ax, ay) = PlotDemoData.Sensor(n / 2, 1, 21, 1);
        var (bx, by) = PlotDemoData.Sensor(n / 2, 2, 8, 0.6);
        SiteJs.Mark("bench:data");
        a.Take(ax, ay);
        b.Take(bx, by);
        return Main(Id("main"), Class("p-4"),
            Div(Id("chart"), Style("width:1200px;height:600px"), new BzPlot { Model = m }.Render()));
    }
}
