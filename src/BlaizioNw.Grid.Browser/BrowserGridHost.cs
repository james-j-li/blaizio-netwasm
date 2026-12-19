using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace BlaizioNw.Grid.Browser;

/// <summary><see cref="IGridHost"/> in the browser: grid.mjs.</summary>
public sealed class BrowserGridHost : IGridHost
{
    public IGridSurface Create(Element root, Element viewport, Action<string> onMessage)
    {
        if (!GridJs.HasPage())
        {
            return NoSurface.Instance;   // prerendering in Node: no page to scroll yet
        }

        using var r = BrowserDom.GetHandle(root);
        using var v = BrowserDom.GetHandle(viewport);
        var id = GridJs.Create(r, v);
        return new Surface(id, GridJs.Listen(id, onMessage));
    }

    private sealed class NoSurface : IGridSurface
    {
        public static readonly NoSurface Instance = new();

        public void Configure(string json) { }

        public void SetRows(int count, double rowHeight) { }

        public void SetColumns(ReadOnlySpan<double> centreWidths, double leftWidth, double rightWidth) { }

        public void SetOrigin(int rowStart, int colStart) { }

        public void ScrollTo(int row, int col) { }

        public void FlipBefore() { }

        public void FlipAfter(int ms) { }

        public void Copy(string text) { }

        public void DownloadBegin(string name, string mime) { }

        public void DownloadChunk(string text) { }

        public void DownloadEnd() { }

        public void Focus() { }

        public void Measure(int visibleCol) { }

        public void Dispose() { }
    }

    private sealed class Surface(int id, JSSubscription listening) : IGridSurface
    {
        public void Configure(string json) => GridJs.Configure(id, json);

        public void SetRows(int count, double rowHeight) => GridJs.SetRows(id, count, rowHeight);

        public void SetColumns(ReadOnlySpan<double> centreWidths, double leftWidth, double rightWidth) =>
            GridJs.SetColumns(id, centreWidths, leftWidth, rightWidth);

        public void SetOrigin(int rowStart, int colStart) => GridJs.SetOrigin(id, rowStart, colStart);

        public void ScrollTo(int row, int col) => GridJs.ScrollTo(id, row, col);

        public void FlipBefore() => GridJs.FlipBefore(id);

        public void FlipAfter(int ms) => GridJs.FlipAfter(id, ms);

        public void Copy(string text) => GridJs.Copy(id, text);

        public void DownloadBegin(string name, string mime) => GridJs.DownloadBegin(id, name, mime);

        public void DownloadChunk(string text) => GridJs.DownloadChunk(id, text);

        public void DownloadEnd() => GridJs.DownloadEnd(id);

        public void Focus() => GridJs.Focus(id);

        public void Measure(int visibleCol) => GridJs.Measure(id, visibleCol);

        public void Dispose()
        {
            listening.Dispose();
            GridJs.Destroy(id);
        }
    }
}

/// <summary>Registers BzDataGrid's browser half.</summary>
public static class GridServices
{
    /// <summary>Lets <see cref="BzDataGrid{TRow}"/> scroll, drag and copy in the browser. Call where the app builds its services.</summary>
    public static Services AddBlaizioGrid(this Services services) =>
        services.Add<IGridHost>(new BrowserGridHost());
}
