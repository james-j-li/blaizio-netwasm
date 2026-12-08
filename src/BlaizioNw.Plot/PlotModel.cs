using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Plot;

/// <summary>What an axis holds, which decides its ticks and how values are written.</summary>
public enum PlotAxisKind
{
    /// <summary>Plain numbers: ticks at 1, 2 and 5 times a power of ten.</summary>
    Number,

    /// <summary>Unix time in milliseconds: ticks at whole seconds, minutes, hours, days, months, years.</summary>
    Time,
}

/// <summary>An axis of a <see cref="PlotModel"/>.</summary>
public sealed class PlotAxis
{
    public PlotAxisKind Kind { get; set; }

    /// <summary>Written along the axis.</summary>
    public string? Label { get; set; }

    /// <summary>Writes a value in the tooltip. Defaults to up to 6 significant digits, or a date and time.</summary>
    public Func<double, string>? Format { get; set; }

    internal string Write(double v)
    {
        if (Format is not null)
        {
            return Format(v);
        }

        if (Kind == PlotAxisKind.Time)
        {
            var t = DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Round(v)).UtcDateTime;
            return t.ToString(t.Millisecond != 0 ? "yyyy-MM-dd HH:mm:ss.fff" : t.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        return v.ToString("G6", CultureInfo.InvariantCulture);
    }
}

/// <summary>The part of the data on screen.</summary>
public readonly record struct PlotView(double X0, double X1, double Y0, double Y1)
{
    public double Width => X1 - X0;

    public double Height => Y1 - Y0;
}

/// <summary>One series' row in the tooltip.</summary>
public sealed record PlotHoverRow(string Name, string Color, string Value, int Series, int Index);

/// <summary>What the pointer is over: the tooltip's title and rows, and where to show it (CSS pixels in the plot).</summary>
public sealed record PlotHover(string Title, IReadOnlyList<PlotHoverRow> Rows, double Px, double Py, bool Flip);

/// <summary>How drawing goes: frames per second, the time a frame takes to draw, and the vertices drawn.</summary>
public readonly record struct PlotStats(double Fps, double FrameMs, long Vertices);

/// <summary>
/// A plot's data and state: its series, axes and view, the hovered point and drawing statistics.
/// Render it with <see cref="BzPlot"/>. It keeps the surface in step with the series: a new series or
/// <see cref="PlotSeries.SetData"/> uploads everything, an <see cref="PlotSeries.Append"/> only what
/// was added. On every view change it picks, per series, the level of detail and the range of
/// vertices to draw, and fits y to what is visible.
/// </summary>
public sealed class PlotModel
{
    private const int Chunk = 1 << 16;
    private const double HoverRadiusPx = 16;
    private static readonly string[] Palette = ["var(--chart-1)", "var(--chart-2)", "var(--chart-3)", "var(--chart-4)", "var(--chart-5)"];

    private readonly List<PlotSeries> _series = new();
    // Levels with at most this many vertices go up whole; bigger ones a chunk at a time, when drawn.
    private const int EagerVertices = 1 << 14;

    private readonly Dictionary<PlotSeries, Uploaded> _uploaded = new();
    private IPlotSurface? _surface;
    private float[]? _chunk;
    private double _plotW = 1, _plotH = 1, _stageW = 1, _stageH = 1;
    private bool _haveSize;
    private (double X, double Y, double Px, double Py)? _pointer;

    /// <summary>The horizontal axis.</summary>
    public PlotAxis X { get; init; } = new();

    /// <summary>The vertical axis.</summary>
    public PlotAxis Y { get; init; } = new();

    /// <summary>
    /// Zoom and pan both axes (the wheel, a drag, a pinch), as for scatter plots. Off, they move x only
    /// and y follows what is visible (<see cref="AutoY"/>), as for time series.
    /// </summary>
    public bool ZoomBoth { get; init; }

    /// <summary>A strip under the plot showing the whole series, with the visible range as a handle to drag.</summary>
    public bool Navigator { get; init; }

    /// <summary>For live data: keep the last this many x units in view as points arrive (while <see cref="Following"/>).</summary>
    public double? FollowWindow { get; set; }

    /// <summary>Whether the view keeps up with new points. Panning or zooming x turns it off.</summary>
    public Signal<bool> Following { get; } = new(true);

    /// <summary>Whether y is fitted to the visible points. Zooming or panning y turns it off; reset turns it on.</summary>
    public Signal<bool> AutoY { get; } = new(true);

    /// <summary>The view, as the surface last reported it.</summary>
    public Signal<PlotView> View { get; } = new(default);

    /// <summary>The hovered point, or null.</summary>
    public Signal<PlotHover?> Hover { get; } = new(null);

    /// <summary>Drawing statistics, while drawing.</summary>
    public Signal<PlotStats> Stats { get; } = new(default);

    /// <summary>Bumped when any series' points change.</summary>
    public Signal<int> DataVersion { get; } = new(0);

    public IReadOnlyList<PlotSeries> Series => _series;

    /// <summary>The points in every series.</summary>
    public long PointCount
    {
        get
        {
            long n = 0;
            foreach (var s in _series)
            {
                n += s.Count;
            }

            return n;
        }
    }

    internal bool Attached => _surface is not null;

    /// <summary>Adds a series (drawn on top of those before it).</summary>
    public PlotSeries Add(PlotSeries series)
    {
        _series.Add(series);
        series.Changed += OnChanged;
        if (_surface is not null)
        {
            Upload(series);
            Refresh(fit: false);
        }

        DataVersion.Value++;
        return series;
    }

    public void Remove(PlotSeries series)
    {
        var slot = _series.IndexOf(series);
        if (slot < 0)
        {
            return;
        }

        series.Changed -= OnChanged;
        _series.RemoveAt(slot);
        _uploaded.Remove(series);
        if (_surface is not null)
        {
            // Slots are positions: the series after it move down one, so send them again.
            for (var i = slot; i <= _series.Count; i++)
            {
                _surface.RemoveSeries(i);
            }

            for (var i = slot; i < _series.Count; i++)
            {
                _uploaded.Remove(_series[i]);
                Upload(_series[i]);
            }

            Refresh(fit: false);
        }

        DataVersion.Value++;
    }

    /// <summary>The colour of series <paramref name="slot"/> (group <paramref name="group"/> of a scatter series with groups).</summary>
    public string ColorOf(int slot, int group = -1)
    {
        var s = _series[slot];
        if (group >= 0 && s.Groups is { Length: > 0 })
        {
            return group == 0 && s.Color is not null ? s.Color : Palette[(slot + group) % Palette.Length];
        }

        return s.Color ?? Palette[slot % Palette.Length];
    }

    /// <summary>Shows all the data (and turns <see cref="AutoY"/> and <see cref="Following"/> back on).</summary>
    public void ResetView(int animateMs = 250)
    {
        AutoY.Value = true;
        Following.Value = true;
        if (_surface is null || Extent() is not { } e)
        {
            return;
        }

        if (FollowWindow is { } w && e.X1 - e.X0 > w)
        {
            e = e with { X0 = e.X1 - w };
        }

        var (y0, y1) = ZoomBoth ? Pad(e.Y0, e.Y1) : FitY(e.X0, e.X1) ?? Pad(e.Y0, e.Y1);
        _surface.SetView(e.X0, e.X1, y0, y1, animateMs);
    }

    /// <summary>Shows x from <paramref name="x0"/> to <paramref name="x1"/> (y fitted, unless zooming both axes).</summary>
    public void ZoomTo(double x0, double x1, int animateMs = 250)
    {
        if (_surface is null || !(x1 > x0))
        {
            return;
        }

        Following.Value = false;
        var v = View.Peek();
        var (y0, y1) = AutoY.Peek() && !ZoomBoth ? FitY(x0, x1) ?? (v.Y0, v.Y1) : (v.Y0, v.Y1);
        _surface.SetView(x0, x1, y0, y1, animateMs);
    }

    /// <summary>Connects the surface: configures it, uploads every series and shows everything.</summary>
    internal void Attach(IPlotSurface surface)
    {
        _surface = surface;
        _uploaded.Clear();
        surface.Configure(ConfigJson());
        foreach (var s in _series)
        {
            Upload(s);
        }

        SendExtent();
        ResetView(0);
    }

    internal void Detach()
    {
        _surface = null;
        _uploaded.Clear();
    }

    /// <summary>A message from the surface (see <see cref="IPlotRenderer.Create"/>).</summary>
    internal void OnMessage(string message)
    {
        if (message.Length == 0)
        {
            return;
        }

        Scheduler.Batch(() =>
        {
            switch (message[0])
            {
                case 'v':
                    var v = Numbers(message);
                    if (v.Length >= 8)
                    {
                        (_plotW, _plotH, _stageW, _stageH) = (Math.Max(1, v[4]), Math.Max(1, v[5]), v[6], v[7]);
                        _haveSize = true;
                        OnView(new PlotView(v[0], v[1], v[2], v[3]));
                    }

                    break;
                case 'h':
                    var h = Numbers(message);
                    if (h.Length >= 4)
                    {
                        _pointer = (h[0], h[1], h[2], h[3]);
                        UpdateHover();
                    }

                    break;
                case 'l':
                    _pointer = null;
                    UpdateHover();
                    break;
                case 'i':
                    if (message.IndexOf('x') > 0)
                    {
                        Following.Value = false;
                    }

                    if (message.IndexOf('y') > 0)
                    {
                        AutoY.Value = false;
                    }

                    break;
                case 'r':
                    ResetView();
                    break;
                case 'w':
                    Background();
                    break;
                case 's':
                    var s = Numbers(message);
                    if (s.Length >= 3)
                    {
                        Stats.Value = new PlotStats(s[0], s[1], (long)s[2]);
                    }

                    break;
            }
        });
    }

    /// <summary>The view moved: fit y if asked, and tell the surface what to draw.</summary>
    internal void OnView(PlotView view)
    {
        if (AutoY.Peek() && !ZoomBoth && _surface is not null && FitY(view.X0, view.X1) is { } fit)
        {
            var (y0, y1) = fit;
            if (Math.Abs(y0 - view.Y0) > 1e-9 * Math.Max(1, Math.Abs(view.Height)) || Math.Abs(y1 - view.Y1) > 1e-9 * Math.Max(1, Math.Abs(view.Height)))
            {
                _surface.FitY(y0, y1, 120);
            }
        }

        View.Value = view;
        SendDraw(view);
        if (_pointer is not null)
        {
            UpdateHover();
        }
    }

    /// <summary>
    /// The draw range of a sorted series at <paramref name="view"/>: the level and vertices covering
    /// the visible points plus one either side, so lines run off the edges instead of stopping short.
    /// </summary>
    internal static (int Level, int First, int Count) DrawRange(PlotSeries s, PlotView view, double widthPx)
    {
        if (s.Count == 0)
        {
            return (0, 0, 0);
        }

        if (!s.Sorted || s.Lod is null)
        {
            return (0, 0, s.Count);
        }

        var i0 = Math.Max(0, s.LowerBound(view.X0) - 1);
        var i1 = Math.Min(s.Count, s.UpperBound(view.X1) + 1);
        if (i1 <= i0)
        {
            return (0, i0, 0);
        }

        var level = s.Lod.ChooseLevel(i1 - i0, widthPx);
        if (!s.Lod.Ready(level))
        {
            // Still building (a big series, just after its first frame): the points themselves, at
            // most 64 a pixel, rather than wait for the level.
            level = 0;
        }

        if (level == 0)
        {
            return (0, i0, i1 - i0);
        }

        var b = LodPyramid.BucketSize(level);
        var b0 = (int)(i0 / b);
        var b1 = (int)((i1 - 1) / b) + 1;
        return (level, b0 * 2, (b1 - b0) * 2);
    }

    /// <summary>The lowest and highest y of the visible series between <paramref name="x0"/> and <paramref name="x1"/>, padded; null when none.</summary>
    internal (double Y0, double Y1)? FitY(double x0, double x1)
    {
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (var s in _series)
        {
            if (!s.Visible.Peek() || s.Count == 0)
            {
                continue;
            }

            var (lo, hi) = s.Sorted ? VisibleRange(s, x0, x1) : (s.MinY, s.MaxY);
            if (s.Kind is PlotKind.Area or PlotKind.Bar && !double.IsInfinity(lo))
            {
                lo = Math.Min(lo, s.Baseline);
                hi = Math.Max(hi, s.Baseline);
            }

            min = Math.Min(min, lo);
            max = Math.Max(max, hi);
        }

        return double.IsInfinity(min) || double.IsInfinity(max) ? null : Pad(min, max);
    }

    /// <summary>
    /// The y range of a sorted series' points in [x0, x1], at the same cost at any zoom: whole buckets
    /// from a level with at most about 2,000 of them in range, and the points of the part-buckets at
    /// either end one by one (under a thousandth of the range).
    /// </summary>
    internal static (double Min, double Max) VisibleRange(PlotSeries s, double x0, double x1)
    {
        var i0 = s.LowerBound(x0);
        var i1 = s.UpperBound(x1);
        var y = s.Y;
        if (i1 <= i0)
        {
            // Nothing inside: the line between the points either side is what shows.
            var a = Math.Max(0, i0 - 1);
            var b = Math.Min(s.Count - 1, i0);
            return (Math.Min(y[a], y[b]), Math.Max(y[a], y[b]));
        }

        var lod = s.Lod!;
        var level = 0;
        while (level + 1 < lod.LevelCount && (i1 - i0) / LodPyramid.BucketSize(level + 1) >= 1024)
        {
            level++;
        }

        if (!lod.Ready(level))
        {
            // Not built yet: whole buckets from the direct level (still exact, the edges are scanned).
            level = LodPyramid.DirectLevel;
        }

        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        if (level == 0)
        {
            Scan(y, i0, i1, ref min, ref max);
            return (min, max);
        }

        var size = LodPyramid.BucketSize(level);
        var b0 = (int)((i0 + size - 1) / size); // the first whole bucket
        var b1 = (int)(i1 / size); // past the last whole bucket
        Scan(y, i0, (int)Math.Min(i1, b0 * size), ref min, ref max);
        Scan(y, (int)Math.Max(i0, b1 * size), i1, ref min, ref max);
        if (b1 > b0)
        {
            var (lo, hi) = lod.Range(level, b0, b1);
            min = Math.Min(min, lo);
            max = Math.Max(max, hi);
        }

        return (min, max);
    }

    private static void Scan(ReadOnlySpan<double> y, int from, int to, ref double min, ref double max)
    {
        for (var i = from; i < to; i++)
        {
            if (y[i] < min)
            {
                min = y[i];
            }

            if (y[i] > max)
            {
                max = y[i];
            }
        }
    }

    /// <summary>Data coordinates per pixel: the inverse of what <see cref="OnView"/> last saw.</summary>
    internal (double PxPerX, double PxPerY) Scale()
    {
        var v = View.Peek();
        return (_plotW / Math.Max(1e-300, v.Width), _plotH / Math.Max(1e-300, v.Height));
    }

    private void OnChanged(PlotSeries series)
    {
        if (_surface is not null)
        {
            Upload(series);
            SendExtent();
            Refresh(fit: true);
        }

        DataVersion.Value++;
    }

    /// <summary>After a data change: follow the newest points, or redraw the current view.</summary>
    private void Refresh(bool fit)
    {
        if (_surface is null)
        {
            return;
        }

        if (FollowWindow is { } w && Following.Peek() && Extent() is { } e)
        {
            var x0 = e.X1 - w;
            var (y0, y1) = AutoY.Peek() && !ZoomBoth ? FitY(x0, e.X1) ?? Pad(e.Y0, e.Y1) : (View.Peek().Y0, View.Peek().Y1);
            _surface.SetView(x0, e.X1, y0, y1, 0);
            return;
        }

        if (!_haveSize)
        {
            return;
        }

        if (fit)
        {
            OnView(View.Peek());
        }
        else
        {
            SendDraw(View.Peek());
        }
    }

    private void SendDraw(PlotView view)
    {
        if (_surface is null)
        {
            return;
        }

        for (var slot = 0; slot < _series.Count; slot++)
        {
            var s = _series[slot];
            var (level, first, count) = s.Visible.Peek() ? DrawRange(s, view, _plotW) : (0, 0, 0);
            EnsureUploaded(s, slot, level, first, count);
            _surface.SetDraw(slot, level, first, count);
        }
    }

    /// <summary>
    /// Sends a series' changes to the surface. Small levels go up whole. A big one (the points of a
    /// large series, and the finest levels above them) only gets its buffer sized here: its chunks go
    /// up when a view first draws them (<see cref="EnsureUploaded"/>), which at the level a view picks is
    /// a few thousand vertices. So a first draw of ten million points uploads a few megabytes, not
    /// a hundred, and zooming in uploads only the part on screen.
    /// </summary>
    private void Upload(PlotSeries s)
    {
        var surface = _surface!;
        var slot = _series.IndexOf(s);
        var full = !_uploaded.TryGetValue(s, out var state) || state.Version != s.Version;
        if (full)
        {
            surface.SetSeries(slot, SeriesJson(slot));
            state = new Uploaded(s.Version);
            _uploaded[s] = state;
        }

        var clean = full ? 0 : Math.Min(s.CleanCount, s.Count);
        surface.Reserve(slot, 0, s.Count, clean);
        // Unsorted series (scatter) draw every point, so those go up whole.
        Sync(s, state!, slot, 0, s.Count, clean, eager: !s.Sorted || s.Lod is null);

        if (!s.GroupOf.IsEmpty && clean < s.Count)
        {
            surface.WriteGroups(slot, clean, s.GroupOf.Slice(clean));
        }

        if (s.Lod is { } lod)
        {
            for (var level = 1; level < lod.LevelCount; level++)
            {
                var vertices = lod.VertexCount(level);
                var keep = full ? 0 : Math.Min(lod.DirtyFrom(level), vertices);
                surface.Reserve(slot, level, vertices, keep);
                Sync(s, state!, slot, level, vertices, keep, eager: false);
            }

            lod.MarkClean();
            if (lod.Pending)
            {
                surface.SetBackgroundWork(true);
            }
        }

        s.CleanCount = s.Count;
    }

    // Points' worth of waiting pyramid levels to build per 'w' message: a few milliseconds.
    private const int BackgroundPoints = 1 << 21;

    /// <summary>On 'w', when the surface is idle: a slice of the waiting levels of detail (see LodPyramid.Step).</summary>
    private void Background()
    {
        foreach (var s in _series)
        {
            if (s.Lod is { Pending: true } lod)
            {
                lod.Step(BackgroundPoints);
                return;
            }
        }

        _surface?.SetBackgroundWork(false);
    }

    /// <summary>Vertices from <paramref name="keep"/> on changed: send them now, or mark their chunks to send when drawn.</summary>
    private void Sync(PlotSeries s, Uploaded state, int slot, int level, int vertices, int keep, bool eager)
    {
        var done = state.Level(level, vertices);
        if (eager || vertices <= EagerVertices)
        {
            if (keep < vertices)
            {
                Send(s, slot, level, keep, vertices);
            }

            done.SetAll(true);
            return;
        }

        // The chunk holding `keep` changed in part: send it again whole when it is next drawn.
        for (var c = keep / Chunk; c < done.Count; c++)
        {
            done[c] = false;
        }
    }

    /// <summary>Uploads the chunks of vertices [first, first + count) of a level that are not up yet.</summary>
    private void EnsureUploaded(PlotSeries s, int slot, int level, int first, int count)
    {
        if (count <= 0 || !_uploaded.TryGetValue(s, out var state) || state.Levels.Count <= level)
        {
            return;
        }

        var done = state.Levels[level];
        var vertices = level == 0 ? s.Count : s.Lod!.VertexCount(level);
        var end = Math.Min(vertices, first + count + 1);
        for (var c = Math.Max(0, first) / Chunk; c < done.Count && c * Chunk < end; c++)
        {
            if (!done[c])
            {
                Send(s, slot, level, c * Chunk, Math.Min(vertices, (c + 1) * Chunk));
                done[c] = true;
            }
        }
    }

    /// <summary>Writes vertices [from, to) of a level, in chunks.</summary>
    private void Send(PlotSeries s, int slot, int level, int from, int to)
    {
        var surface = _surface!;
        if (level > 0)
        {
            surface.Write(slot, level, from, s.Lod!.Floats(level).Slice(from * 2, (to - from) * 2));
            return;
        }

        _chunk ??= new float[Chunk * 2];
        for (; from < to; from += Chunk)
        {
            var n = Math.Min(Chunk, to - from);
            var span = _chunk.AsSpan(0, n * 2);
            s.WriteFloats(from, span);
            surface.Write(slot, 0, from, span);
        }
    }

    /// <summary>What of a series is on the surface: its version, and per level which chunks are.</summary>
    private sealed class Uploaded(int version)
    {
        public int Version { get; } = version;

        public List<System.Collections.BitArray> Levels { get; } = new();

        public System.Collections.BitArray Level(int level, int vertices)
        {
            while (Levels.Count <= level)
            {
                Levels.Add(new System.Collections.BitArray(0));
            }

            var done = Levels[level];
            var chunks = (vertices + Chunk - 1) / Chunk;
            if (done.Count != chunks)
            {
                done.Length = chunks; // new chunks start out not sent
            }

            return done;
        }
    }

    private void SendExtent()
    {
        if (_surface is not null && Extent() is { } e)
        {
            var (y0, y1) = Pad(e.Y0, e.Y1);
            _surface.SetExtent(e.X0, e.X1, y0, y1);
        }
    }

    /// <summary>Every series' extent together, or null when there are no points.</summary>
    internal PlotView? Extent()
    {
        double x0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y0 = double.PositiveInfinity, y1 = double.NegativeInfinity;
        foreach (var s in _series)
        {
            if (s.Count == 0)
            {
                continue;
            }

            x0 = Math.Min(x0, s.MinX);
            x1 = Math.Max(x1, s.MaxX);
            y0 = Math.Min(y0, s.Kind is PlotKind.Area or PlotKind.Bar ? Math.Min(s.MinY, s.Baseline) : s.MinY);
            y1 = Math.Max(y1, s.Kind is PlotKind.Area or PlotKind.Bar ? Math.Max(s.MaxY, s.Baseline) : s.MaxY);
        }

        if (double.IsInfinity(x0))
        {
            return null;
        }

        if (x1 <= x0)
        {
            (x0, x1) = (x0 - 1, x1 + 1);
        }

        return new PlotView(x0, x1, y0, y1);
    }

    private static (double, double) Pad(double min, double max)
    {
        if (!(max > min))
        {
            var d = Math.Abs(min) > 0 ? Math.Abs(min) * 0.1 : 1;
            return (min - d, max + d);
        }

        var pad = (max - min) * 0.06;
        return (min - pad, max + pad);
    }

    private void UpdateHover()
    {
        if (_pointer is not { } p || !_haveSize)
        {
            if (Hover.Peek() is not null)
            {
                Hover.Value = null;
                _surface?.SetMarkers(Array.Empty<double>());
            }

            return;
        }

        var (pxPerX, pxPerY) = Scale();
        var rows = new List<PlotHoverRow>();
        var markers = new List<double>();
        string? title = null;

        // Scatter first: a point under the pointer is the most specific answer.
        for (var slot = _series.Count - 1; slot >= 0 && title is null; slot--)
        {
            var s = _series[slot];
            if (s.Sorted || !s.Visible.Peek() || s.Count == 0)
            {
                continue;
            }

            s.Index ??= new ScatterIndex(s);
            var hidden = s.HiddenGroups.Peek();
            var i = s.Index.Nearest(s, p.X, p.Y, pxPerX, pxPerY, HoverRadiusPx, g => (hidden & (1UL << (g & 63))) == 0);
            if (i < 0)
            {
                continue;
            }

            var group = s.GroupOf.IsEmpty ? -1 : s.GroupOf[i];
            var name = group >= 0 && s.Groups is { } names && group < names.Length ? names[group] : s.Name;
            title = name;
            rows.Add(new PlotHoverRow(X.Label ?? "x", ColorOf(slot, group), X.Write(s.X[i]), slot, i));
            rows.Add(new PlotHoverRow(Y.Label ?? "y", ColorOf(slot, group), Y.Write(s.Y[i]), slot, i));
            markers.AddRange([s.X[i], s.Y[i], slot]);
        }

        if (title is null)
        {
            // Sorted series: the point nearest the pointer in x, and each series' value there.
            double? at = null;
            for (var slot = 0; slot < _series.Count; slot++)
            {
                var s = _series[slot];
                if (!s.Sorted || !s.Visible.Peek() || s.Count == 0)
                {
                    continue;
                }

                var i = s.NearestByX(p.X);
                if (Math.Abs(s.X[i] - p.X) * pxPerX > 48)
                {
                    continue;
                }

                if (at is null || Math.Abs(s.X[i] - p.X) < Math.Abs(at.Value - p.X))
                {
                    at = s.X[i];
                }
            }

            if (at is { } x)
            {
                title = X.Write(x);
                for (var slot = 0; slot < _series.Count; slot++)
                {
                    var s = _series[slot];
                    if (!s.Sorted || !s.Visible.Peek() || s.Count == 0)
                    {
                        continue;
                    }

                    var i = s.NearestByX(x);
                    if (Math.Abs(s.X[i] - x) * pxPerX > 48)
                    {
                        continue;
                    }

                    rows.Add(new PlotHoverRow(s.Name, ColorOf(slot), Y.Write(s.Y[i]), slot, i));
                    markers.AddRange([s.X[i], s.Y[i], slot]);
                }
            }
        }

        if (title is null)
        {
            if (Hover.Peek() is not null)
            {
                Hover.Value = null;
                _surface?.SetMarkers(Array.Empty<double>());
            }

            return;
        }

        var hover = new PlotHover(title, rows, p.Px, p.Py, p.Px > _stageW * 0.6);
        if (!Same(Hover.Peek(), hover))
        {
            Hover.Value = hover;
            _surface?.SetMarkers(markers.ToArray());
        }
    }

    private static bool Same(PlotHover? a, PlotHover b)
    {
        if (a is null || a.Title != b.Title || a.Px != b.Px || a.Py != b.Py || a.Rows.Count != b.Rows.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Rows.Count; i++)
        {
            if (a.Rows[i] != b.Rows[i])
            {
                return false;
            }
        }

        return true;
    }

    private string ConfigJson()
    {
        var sb = new StringBuilder("{");
        sb.Append("\"x\":{\"kind\":\"").Append(X.Kind == PlotAxisKind.Time ? "time" : "number").Append("\",\"label\":");
        Str(sb, X.Label);
        sb.Append("},\"y\":{\"kind\":\"").Append(Y.Kind == PlotAxisKind.Time ? "time" : "number").Append("\",\"label\":");
        Str(sb, Y.Label);
        sb.Append("},\"zoomBoth\":").Append(ZoomBoth ? "true" : "false");
        sb.Append(",\"navigator\":").Append(Navigator ? "true" : "false");
        return sb.Append('}').ToString();
    }

    internal string SeriesJson(int slot)
    {
        var s = _series[slot];
        var sb = new StringBuilder("{");
        sb.Append("\"kind\":\"").Append(s.Kind.ToString().ToLowerInvariant()).Append('"');
        sb.Append(",\"origin\":").Append(Num(s.Origin));
        sb.Append(",\"lineWidth\":").Append(Num(s.LineWidth));
        sb.Append(",\"pointSize\":").Append(Num(s.PointSize));
        sb.Append(",\"baseline\":").Append(Num(s.Baseline));
        sb.Append(",\"visible\":").Append(s.Visible.Peek() ? "true" : "false");
        sb.Append(",\"grouped\":").Append(s.GroupOf.IsEmpty ? "false" : "true");
        sb.Append(",\"hiddenGroups\":").Append(Num(s.HiddenGroups.Peek()));
        sb.Append(",\"colors\":[");
        var groups = s.Groups is { Length: > 0 } g ? g.Length : 0;
        if (groups == 0)
        {
            Str(sb, ColorOf(slot));
        }

        for (var i = 0; i < groups; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            Str(sb, ColorOf(slot, i));
        }

        return sb.Append("]}").ToString();
    }

    /// <summary>Sends a series' style again (after its visibility changed).</summary>
    internal void Restyle(PlotSeries s)
    {
        var slot = _series.IndexOf(s);
        if (_surface is null || slot < 0)
        {
            return;
        }

        _surface.SetSeries(slot, SeriesJson(slot));
        if (_haveSize)
        {
            OnView(View.Peek());
        }
    }

    private static string Num(double v) => double.IsNaN(v) || double.IsInfinity(v) ? "0" : v.ToString("R", CultureInfo.InvariantCulture);

    private static void Str(StringBuilder sb, string? s)
    {
        if (s is null)
        {
            sb.Append("null");
            return;
        }

        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                default:
                    if (c < ' ')
                    {
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        sb.Append('"');
    }

    private static double[] Numbers(string message)
    {
        // "v,1,2,3": the numbers after the first comma.
        var parts = message.Split(',');
        var result = new double[parts.Length - 1];
        for (var i = 1; i < parts.Length; i++)
        {
            result[i - 1] = double.Parse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        return result;
    }
}
