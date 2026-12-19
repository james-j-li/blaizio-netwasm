using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Grid.Browser;

/// <summary>
/// The imports of grid.mjs. A surface is an int, so the calls made while scrolling have only
/// primitive parameters; column widths go as a span of .NET memory that grid.mjs copies during the call.
/// </summary>
internal static class GridJs
{
    private const string Module = "blaizio.grid";

    [JSImport("hasPage", Module)]
    public static extern bool HasPage();

    [JSImport("create", Module)]
    public static extern int Create(JSObject root, JSObject viewport);

    [JSImport("configure", Module)]
    public static extern void Configure(int id, string json);

    [JSImport("setRows", Module)]
    public static extern void SetRows(int id, int count, double rowHeight);

    [JSImport("setColumns", Module)]
    public static extern void SetColumns(int id, ReadOnlySpan<double> widths, double left, double right);

    [JSImport("setOrigin", Module)]
    public static extern void SetOrigin(int id, int rowStart, int colStart);

    [JSImport("scrollTo", Module)]
    public static extern void ScrollTo(int id, int row, int col);

    [JSImport("flipBefore", Module)]
    public static extern void FlipBefore(int id);

    [JSImport("flipAfter", Module)]
    public static extern void FlipAfter(int id, int ms);

    [JSImport("copy", Module)]
    public static extern void Copy(int id, string text);

    [JSImport("downloadBegin", Module)]
    public static extern void DownloadBegin(int id, string name, string mime);

    [JSImport("downloadChunk", Module)]
    public static extern void DownloadChunk(int id, string text);

    [JSImport("downloadEnd", Module)]
    public static extern void DownloadEnd(int id);

    [JSImport("focus", Module)]
    public static extern void Focus(int id);

    [JSImport("measure", Module)]
    public static extern void Measure(int id, int col);

    [JSImport("destroy", Module)]
    public static extern void Destroy(int id);

    // Declared last on purpose: the NetWasm compiler keys a callback by its method's metadata token and
    // parameter index, without the assembly, and BzPlot's PlotJs.Listen sits at the token this method had
    // when it came second (both assemblies have the same shape). A collision fails the app's build (NW1011).
    [JSImport("listen", Module)]
    public static extern JSSubscription Listen(int id, Action<string> handler);
}
