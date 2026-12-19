using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace BlaizioNw.Plot.Browser;

/// <summary><see cref="IPlotRenderer"/> in the browser: WebGL2 through plot.mjs.</summary>
public sealed class BrowserPlotRenderer : IPlotRenderer
{
    public IPlotSurface Create(Element host, Action<string> onMessage)
    {
        if (!PlotJs.HasPage())
        {
            return NoSurface.Instance;   // prerendering in Node: nothing to draw on yet
        }

        using var handle = BrowserDom.GetHandle(host);
        var id = PlotJs.Create(handle);
        return new Surface(id, PlotJs.Listen(id, onMessage));
    }

    private sealed class NoSurface : IPlotSurface
    {
        public static readonly NoSurface Instance = new();

        public void Configure(string json) { }

        public void SetSeries(int slot, string json) { }

        public void RemoveSeries(int slot) { }

        public void Reserve(int slot, int level, int vertices, int keep) { }

        public void Write(int slot, int level, int fromVertex, ReadOnlySpan<float> xy) { }

        public void WriteGroups(int slot, int fromPoint, ReadOnlySpan<byte> groups) { }

        public void SetDraw(int slot, int level, int first, int count) { }

        public void SetExtent(double x0, double x1, double y0, double y1) { }

        public void FitY(double y0, double y1, int animateMs) { }

        public void SetView(double x0, double x1, double y0, double y1, int animateMs) { }

        public void SetMarkers(double[] xySlot) { }

        public void SetBackgroundWork(bool pending) { }

        public void Dispose() { }
    }

    private sealed class Surface(int id, JSSubscription listening) : IPlotSurface
    {
        public void Configure(string json) => PlotJs.Configure(id, json);

        public void SetSeries(int slot, string json) => PlotJs.SetSeries(id, slot, json);

        public void RemoveSeries(int slot) => PlotJs.RemoveSeries(id, slot);

        public void Reserve(int slot, int level, int vertices, int keep) => PlotJs.Reserve(id, slot, level, vertices, keep);

        public void Write(int slot, int level, int fromVertex, ReadOnlySpan<float> xy) => PlotJs.Write(id, slot, level, fromVertex, xy);

        public void WriteGroups(int slot, int fromPoint, ReadOnlySpan<byte> groups) => PlotJs.WriteGroups(id, slot, fromPoint, groups);

        public void SetDraw(int slot, int level, int first, int count) => PlotJs.SetDraw(id, slot, level, first, count);

        public void SetExtent(double x0, double x1, double y0, double y1) => PlotJs.SetExtent(id, x0, x1, y0, y1);

        public void FitY(double y0, double y1, int animateMs) => PlotJs.FitY(id, y0, y1, animateMs);

        public void SetView(double x0, double x1, double y0, double y1, int animateMs) => PlotJs.SetView(id, x0, x1, y0, y1, animateMs);

        public void SetMarkers(double[] xySlot) => PlotJs.SetMarkers(id, xySlot);

        public void SetBackgroundWork(bool pending) => PlotJs.SetBackgroundWork(id, pending ? 1 : 0);

        public void Dispose()
        {
            listening.Dispose();
            PlotJs.Destroy(id);
        }
    }
}

/// <summary>Registers BzPlot's renderer.</summary>
public static class PlotServices
{
    /// <summary>Lets <see cref="BzPlot"/> draw in the browser. Call where the app builds its services.</summary>
    public static Services AddBlaizioPlot(this Services services) =>
        services.Add<IPlotRenderer>(new BrowserPlotRenderer());
}
