using System;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Plot;

/// <summary>How a <see cref="PlotSeries"/> is drawn.</summary>
public enum PlotKind
{
    /// <summary>A line through the points, in order of x.</summary>
    Line,

    /// <summary>A line with the area down to <see cref="PlotSeries.Baseline"/> filled.</summary>
    Area,

    /// <summary>A dot per point, coloured by its group. Points may come in any order.</summary>
    Scatter,

    /// <summary>A bar per point, from <see cref="PlotSeries.Baseline"/> to its value.</summary>
    Bar,
}

/// <summary>
/// One series of a <see cref="PlotModel"/>: its points and how they are drawn. Points are kept as
/// doubles, so the tooltip shows the exact values; what is uploaded for drawing is float32 relative to
/// the series' first x. Line, area and bar series need x in ascending order (equal values are fine),
/// which is what lets a view find its points by binary search and draw a level of detail.
/// </summary>
public sealed class PlotSeries
{
    private double[] _x = Array.Empty<double>();
    private double[] _y = Array.Empty<double>();
    private byte[] _groups = Array.Empty<byte>();
    private int _count;

    /// <param name="name">Shown in the legend and the tooltip.</param>
    /// <param name="kind">How the points are drawn.</param>
    public PlotSeries(string name, PlotKind kind = PlotKind.Line)
    {
        Name = name;
        Kind = kind;
    }

    public string Name { get; }

    public PlotKind Kind { get; }

    /// <summary>Any CSS colour, <c>var(--…)</c> included. Defaults to the theme's next <c>--chart-n</c>.</summary>
    public string? Color { get; set; }

    /// <summary>Line width in CSS pixels (line and area series).</summary>
    public double LineWidth { get; set; } = 1.5;

    /// <summary>Dot diameter in CSS pixels (scatter series).</summary>
    public double PointSize { get; set; } = 3;

    /// <summary>Where area fills and bars start from.</summary>
    public double Baseline { get; set; }

    /// <summary>
    /// The names of a scatter series' groups, by group number. Each group is drawn in the next theme
    /// colour and gets its own legend entry. Without it every point is in group 0, the series' colour.
    /// </summary>
    public string[]? Groups { get; set; }

    /// <summary>
    /// Keep at most this many points: an <see cref="Append"/> past it drops the oldest quarter. For
    /// live data that would otherwise grow without end. 0 keeps everything.
    /// </summary>
    public int MaxPoints { get; set; }

    /// <summary>Shown or hidden from the legend.</summary>
    public Signal<bool> Visible { get; } = new(true);

    /// <summary>A scatter series' hidden groups, one bit per group number (from the legend).</summary>
    public Signal<ulong> HiddenGroups { get; } = new(0);

    /// <summary>The number of points.</summary>
    public int Count => _count;

    /// <summary>The points' x values, in the order given.</summary>
    public ReadOnlySpan<double> X => _x.AsSpan(0, _count);

    /// <summary>The points' y values.</summary>
    public ReadOnlySpan<double> Y => _y.AsSpan(0, _count);

    /// <summary>The points' groups (scatter): empty when none were given.</summary>
    public ReadOnlySpan<byte> GroupOf => _groups.Length == 0 ? ReadOnlySpan<byte>.Empty : _groups.AsSpan(0, _count);

    /// <summary>Whether points must be in ascending x: every kind but scatter.</summary>
    public bool Sorted => Kind != PlotKind.Scatter;

    /// <summary>The smallest and largest x and y, or NaN when the series is empty.</summary>
    public double MinX { get; private set; } = double.NaN;

    public double MaxX { get; private set; } = double.NaN;

    public double MinY { get; private set; } = double.NaN;

    public double MaxY { get; private set; } = double.NaN;

    /// <summary>The x every uploaded value is relative to, so float32 keeps its precision.</summary>
    internal double Origin { get; private set; }

    /// <summary>Bumped when the points are replaced (everything is uploaded again).</summary>
    internal int Version { get; private set; }

    /// <summary>Points before this index are unchanged since the last upload.</summary>
    internal int CleanCount { get; set; }

    internal LodPyramid? Lod { get; private set; }

    internal ScatterIndex? Index { get; set; }

    /// <summary>Raised after the points change, once per <see cref="SetData"/> or <see cref="Append"/>.</summary>
    internal event Action<PlotSeries>? Changed;

    /// <summary>Replaces every point.</summary>
    public void SetData(ReadOnlySpan<double> x, ReadOnlySpan<double> y, ReadOnlySpan<byte> groups = default)
    {
        Check(x, y, groups);
        var xs = x.ToArray();
        var ys = y.ToArray();
        var built = Build(xs, ys);
        _x = xs;
        _y = ys;
        _groups = groups.IsEmpty ? Array.Empty<byte>() : groups.ToArray();
        _count = xs.Length;
        Rebuilt(built);
    }

    /// <summary>
    /// Replaces every point with these arrays, kept as they are rather than copied: for millions of
    /// points generated or loaded once. Do not change the arrays afterwards.
    /// </summary>
    public void Take(double[] x, double[] y, byte[]? groups = null)
    {
        Check(x, y, groups);
        var built = Build(x, y);
        _x = x;
        _y = y;
        _groups = groups ?? Array.Empty<byte>();
        _count = x.Length;
        Rebuilt(built);
    }

    /// <summary>
    /// Adds points at the end; for line, area and bar series their x must not be below the last.
    /// Only the new points (and the last bucket of each level of detail) are uploaded.
    /// </summary>
    public void Append(ReadOnlySpan<double> x, ReadOnlySpan<double> y, ReadOnlySpan<byte> groups = default)
    {
        Check(x, y, groups);
        if (x.Length == 0)
        {
            return;
        }

        if (!groups.IsEmpty && _count > 0 && _groups.Length == 0)
        {
            throw new ArgumentException("This series has no groups; give them from the first points on.", nameof(groups));
        }

        CheckOrder(x, _count > 0 ? _x[_count - 1] : double.NegativeInfinity);
        var oldCount = _count;
        Grow(_count + x.Length, !groups.IsEmpty || _groups.Length > 0);
        x.CopyTo(_x.AsSpan(_count));
        y.CopyTo(_y.AsSpan(_count));
        if (!groups.IsEmpty)
        {
            groups.CopyTo(_groups.AsSpan(_count));
        }

        _count += x.Length;
        if (MaxPoints > 0 && _count > MaxPoints)
        {
            // Drop the oldest quarter: a full rebuild and upload, but rare, rather than one per append.
            var keep = Math.Max(1, MaxPoints * 3 / 4);
            var drop = _count - keep;
            Array.Copy(_x, drop, _x, 0, keep);
            Array.Copy(_y, drop, _y, 0, keep);
            if (_groups.Length > 0)
            {
                Array.Copy(_groups, drop, _groups, 0, keep);
            }

            _count = keep;
            Rebuilt();
            return;
        }

        if (oldCount == 0)
        {
            Rebuilt();
            return;
        }

        Extend(x, y);
        Lod?.Append(_x, _y, oldCount, _count, Origin);
        Index = null;
        CleanCount = Math.Min(CleanCount, oldCount);
        Changed?.Invoke(this);
    }

    /// <summary>Removes every point.</summary>
    public void Clear() => SetData(ReadOnlySpan<double>.Empty, ReadOnlySpan<double>.Empty);

    /// <summary>The index of the first point with x at or after <paramref name="x"/> (sorted series).</summary>
    public int LowerBound(double x)
    {
        int lo = 0, hi = _count;
        while (lo < hi)
        {
            var mid = (lo + hi) >> 1;
            if (_x[mid] < x)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    /// <summary>The index of the first point with x after <paramref name="x"/> (sorted series).</summary>
    public int UpperBound(double x)
    {
        int lo = 0, hi = _count;
        while (lo < hi)
        {
            var mid = (lo + hi) >> 1;
            if (_x[mid] <= x)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    /// <summary>The point nearest to <paramref name="x"/> in x (sorted series), or -1 when empty.</summary>
    public int NearestByX(double x)
    {
        if (_count == 0)
        {
            return -1;
        }

        var i = LowerBound(x);
        if (i >= _count)
        {
            return _count - 1;
        }

        if (i > 0 && x - _x[i - 1] <= _x[i] - x)
        {
            return i - 1;
        }

        return i;
    }

    /// <summary>Writes points [from, from + into.Length / 2) as float32 (x - origin, y) pairs.</summary>
    internal void WriteFloats(int from, Span<float> into)
    {
        var origin = Origin;
        for (int i = 0, p = from; i + 1 < into.Length; i += 2, p++)
        {
            into[i] = (float)(_x[p] - origin);
            into[i + 1] = (float)_y[p];
        }
    }

    /// <summary>
    /// For new points of a sorted series: their pyramid and y range, built in the same pass that checks
    /// x is ascending, so a bad order throws before the series changes. Null for scatter series.
    /// </summary>
    private (LodPyramid Lod, double MinY, double MaxY)? Build(double[] x, double[] y)
    {
        if (!Sorted)
        {
            return null;
        }

        var lod = new LodPyramid();
        var bad = lod.RebuildChecked(x, y, x.Length, x.Length > 0 ? x[0] : 0, out var minY, out var maxY);
        if (bad >= 0)
        {
            throw OrderError(x, bad, bad > 0 ? x[bad - 1] : double.NegativeInfinity);
        }

        return (lod, minY, maxY);
    }

    private void Rebuilt((LodPyramid Lod, double MinY, double MaxY)? built = null)
    {
        MinX = MaxX = MinY = MaxY = double.NaN;
        Origin = _count > 0 ? _x[0] : 0;
        if (Sorted)
        {
            // x is ascending (checked), so its range is its ends, and the pyramid's pass gives y's.
            double minY, maxY;
            if (built is { } b)
            {
                (Lod, minY, maxY) = b;
            }
            else
            {
                Lod ??= new LodPyramid();
                Lod.Rebuild(_x, _y, _count, Origin, out minY, out maxY);
            }

            if (_count > 0)
            {
                (MinX, MaxX, MinY, MaxY) = (_x[0], _x[_count - 1], minY, maxY);
            }
        }
        else
        {
            Extend(_x.AsSpan(0, _count), _y.AsSpan(0, _count));
        }

        Index = null;
        Version++;
        CleanCount = 0;
        Changed?.Invoke(this);
    }

    private void Extend(ReadOnlySpan<double> x, ReadOnlySpan<double> y)
    {
        double minX = MinX, maxX = MaxX, minY = MinY, maxY = MaxY;
        if (double.IsNaN(minX) && x.Length > 0)
        {
            minX = maxX = x[0];
            minY = maxY = y[0];
        }

        for (var i = 0; i < x.Length; i++)
        {
            var xv = x[i];
            var yv = y[i];
            if (xv < minX)
            {
                minX = xv;
            }

            if (xv > maxX)
            {
                maxX = xv;
            }

            if (yv < minY)
            {
                minY = yv;
            }

            if (yv > maxY)
            {
                maxY = yv;
            }
        }

        (MinX, MaxX, MinY, MaxY) = (minX, maxX, minY, maxY);
    }

    private void Grow(int needed, bool groups)
    {
        if (_x.Length < needed)
        {
            var size = Math.Max(needed, Math.Max(1024, _x.Length * 2));
            Array.Resize(ref _x, size);
            Array.Resize(ref _y, size);
        }

        if (groups && _groups.Length < _x.Length)
        {
            Array.Resize(ref _groups, _x.Length);
        }
    }

    private void Check(ReadOnlySpan<double> x, ReadOnlySpan<double> y, ReadOnlySpan<byte> groups)
    {
        if (x.Length != y.Length)
        {
            throw new ArgumentException($"x has {x.Length} values and y has {y.Length}.", nameof(y));
        }

        if (!groups.IsEmpty && groups.Length != x.Length)
        {
            throw new ArgumentException($"groups has {groups.Length} values for {x.Length} points.", nameof(groups));
        }
    }

    private void CheckOrder(ReadOnlySpan<double> x, double after)
    {
        if (!Sorted)
        {
            return;
        }

        var last = after;
        for (var i = 0; i < x.Length; i++)
        {
            if (!(x[i] >= last))
            {
                throw OrderError(x, i, last);
            }

            last = x[i];
        }
    }

    private ArgumentException OrderError(ReadOnlySpan<double> x, int i, double last) => double.IsNaN(x[i])
        ? new ArgumentException($"x[{i}] is NaN.", "x")
        : new ArgumentException($"A {Kind.ToString().ToLowerInvariant()} series needs x in ascending order: x[{i}] = {x[i]} comes after {last}.", "x");
}
