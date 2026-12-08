using System;
using NetWasm.UI;

namespace BlaizioNw.Grid;

/// <summary>
/// Runs a grid's per-frame work in the browser. BlaizioNw.Grid.Browser registers one with
/// <c>services.AddBlaizioGrid()</c>; without one (tests, prerendering) the grid shows its first rows
/// and handles keys in C#.
/// </summary>
public interface IGridHost
{
    /// <summary>
    /// Attaches to a mounted grid. <paramref name="onMessage"/> hears, as comma-separated text:
    /// <list type="bullet">
    /// <item><c>w,rowStart,rowEnd,colStart,colEnd,vw,vh</c>: the quantized window changed.</item>
    /// <item><c>k,key,mods</c>: a key the grid handles.</item>
    /// <item><c>p,kind,row,col,mods</c>: a press (kind d = down, c = double click, m = context menu, h = header, g = group toggle, x = checkbox).</item>
    /// <item><c>d,row,col</c>: a range drag reached another cell.</item>
    /// <item><c>r,col,width</c>: a column resize ended. <c>m,from,to</c>: a column moved. <c>a,col,width</c>: an autosize measured.</item>
    /// <item><c>s,fps,frameMs</c>: frame statistics.</item>
    /// </list>
    /// </summary>
    IGridSurface Create(Element root, Element viewport, Action<string> onMessage);
}

/// <summary>One grid's browser half.</summary>
public interface IGridSurface : IDisposable
{
    /// <summary>Options as JSON: chunk sizes, animation, pinned widths.</summary>
    void Configure(string json);

    /// <summary>The number of display rows and their height in CSS pixels.</summary>
    void SetRows(int count, double rowHeight);

    /// <summary>The widths of the centre (scrolling) columns in visible order, and of the pinned groups.</summary>
    void SetColumns(ReadOnlySpan<double> centreWidths, double leftWidth, double rightWidth);

    /// <summary>The first row and centre column the rendered window starts at.</summary>
    void SetOrigin(int rowStart, int colStart);

    /// <summary>Scrolls just enough to show a cell (col -1 leaves the horizontal position).</summary>
    void ScrollTo(int row, int col);

    /// <summary>Records the rows' positions before a reorder.</summary>
    void FlipBefore();

    /// <summary>Animates the rows from where they were to where they are.</summary>
    void FlipAfter(int ms);

    void Copy(string text);

    void DownloadBegin(string name, string mime);

    void DownloadChunk(string text);

    void DownloadEnd();

    void Focus();

    /// <summary>Measures the widest rendered text of a visible column (header included); answers with <c>a,col,width</c>.</summary>
    void Measure(int visibleCol);
}
