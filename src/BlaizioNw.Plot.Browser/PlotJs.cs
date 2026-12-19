using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;

namespace BlaizioNw.Plot.Browser;

/// <summary>
/// The imports of plot.mjs. A surface is an int, so the calls made every frame (setDraw, fitY) have
/// only primitive parameters and compile to direct WebAssembly calls. Vertex data goes as a span: a
/// view of .NET's memory that plot.mjs copies to the GPU during the call, with nothing copied before.
/// </summary>
internal static class PlotJs
{
    private const string Module = "blaizio.plot";

    [JSImport("hasPage", Module)]
    public static extern bool HasPage();

    [JSImport("create", Module)]
    public static extern int Create(JSObject host);

    [JSImport("listen", Module)]
    public static extern JSSubscription Listen(int id, Action<string> handler);

    [JSImport("configure", Module)]
    public static extern void Configure(int id, string json);

    [JSImport("setSeries", Module)]
    public static extern void SetSeries(int id, int slot, string json);

    [JSImport("removeSeries", Module)]
    public static extern void RemoveSeries(int id, int slot);

    [JSImport("reserve", Module)]
    public static extern void Reserve(int id, int slot, int level, int vertices, int keep);

    [JSImport("write", Module)]
    public static extern void Write(int id, int slot, int level, int from, ReadOnlySpan<float> xy);

    [JSImport("writeGroups", Module)]
    public static extern void WriteGroups(int id, int slot, int from, ReadOnlySpan<byte> groups);

    [JSImport("setDraw", Module)]
    public static extern void SetDraw(int id, int slot, int level, int first, int count);

    [JSImport("setExtent", Module)]
    public static extern void SetExtent(int id, double x0, double x1, double y0, double y1);

    [JSImport("setView", Module)]
    public static extern void SetView(int id, double x0, double x1, double y0, double y1, int ms);

    [JSImport("fitY", Module)]
    public static extern void FitY(int id, double y0, double y1, int ms);

    [JSImport("setMarkers", Module)]
    public static extern void SetMarkers(int id, double[] xySlot);

    [JSImport("setBackgroundWork", Module)]
    public static extern void SetBackgroundWork(int id, int pending);

    [JSImport("destroy", Module)]
    public static extern void Destroy(int id);
}
