using System;
using NetWasm.UI;

namespace BlaizioNw.Plot;

/// <summary>
/// Draws plots. BlaizioNw.Plot.Browser registers the WebGL2 one with <c>services.AddBlaizioPlot()</c>;
/// without one (tests, prerendering) a plot renders its legend and frame and draws nothing.
/// </summary>
public interface IPlotRenderer
{
    /// <summary>
    /// Creates the drawing surface inside <paramref name="host"/> (an empty element the surface owns),
    /// called once the host is in the document. <paramref name="onMessage"/> hears from the surface:
    /// <list type="bullet">
    /// <item><c>v,x0,x1,y0,y1,plotWidth,plotHeight,stageWidth,stageHeight</c>: the view changed (once per frame at most); answer with
    /// <see cref="IPlotSurface.SetDraw"/> for each series, and <see cref="IPlotSurface.FitY"/> to fit y.</item>
    /// <item><c>h,x,y,px,py</c>: the pointer is over the plot at these data coordinates (and CSS pixels in the stage); <c>l</c>: it left.</item>
    /// <item><c>i,x</c>, <c>i,y</c> or <c>i,xy</c>: the person zoomed or panned these axes themselves; <c>r</c>: they asked to reset the view.</item>
    /// <item><c>s,fps,frameMs,vertices</c>: drawing statistics, twice a second while drawing.</item>
    /// <item><c>w</c>: the surface is idle, after <see cref="IPlotSurface.SetBackgroundWork"/>(true): do a slice of background work.</item>
    /// </list>
    /// </summary>
    IPlotSurface Create(Element host, Action<string> onMessage);
}

/// <summary>One plot's drawing surface. Series are numbered by slot; each has levels of vertices.</summary>
public interface IPlotSurface : IDisposable
{
    /// <summary>The plot's options as JSON: the axes' kinds and labels, the navigator.</summary>
    void Configure(string json);

    /// <summary>Adds or restyles the series in <paramref name="slot"/> (JSON: kind, colours, sizes, origin, visible).</summary>
    void SetSeries(int slot, string json);

    void RemoveSeries(int slot);

    /// <summary>
    /// Makes room for <paramref name="vertices"/> vertices at <paramref name="level"/>, keeping the first
    /// <paramref name="keep"/> already there.
    /// </summary>
    void Reserve(int slot, int level, int vertices, int keep);

    /// <summary>Writes (x - origin, y) float pairs at <paramref name="level"/> from vertex <paramref name="fromVertex"/>.</summary>
    void Write(int slot, int level, int fromVertex, ReadOnlySpan<float> xy);

    /// <summary>Writes a scatter series' groups from point <paramref name="fromPoint"/>.</summary>
    void WriteGroups(int slot, int fromPoint, ReadOnlySpan<byte> groups);

    /// <summary>Which vertices to draw for the series in <paramref name="slot"/>: <paramref name="count"/> from <paramref name="first"/> at <paramref name="level"/>.</summary>
    void SetDraw(int slot, int level, int first, int count);

    /// <summary>The whole data's extent: what reset shows, the navigator's range and the pan limits.</summary>
    void SetExtent(double x0, double x1, double y0, double y1);

    /// <summary>Moves y only (fitting y to the visible points), easing over <paramref name="animateMs"/>; x keeps moving as it was.</summary>
    void FitY(double y0, double y1, int animateMs);

    /// <summary>Moves the view, easing over <paramref name="animateMs"/> (0 jumps).</summary>
    void SetView(double x0, double x1, double y0, double y1, int animateMs);

    /// <summary>Hover markers to draw: (x, y, slot) triples in data coordinates; empty clears them.</summary>
    void SetMarkers(double[] xySlot);

    /// <summary>
    /// Whether C# has background work (levels of detail still to build): while true, the surface sends
    /// <c>w</c> in idle moments after its first frame, until C# sets it false.
    /// </summary>
    void SetBackgroundWork(bool pending);
}
