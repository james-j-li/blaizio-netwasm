using System;
using System.Collections.Generic;

namespace BlaizioNw.Plot;

/// <summary>
/// The levels of detail of a sorted series. Level 0 is the points themselves. Level k (k ≥ 1) splits
/// them into buckets of 4^k points and keeps two vertices per bucket, its lowest and its highest point,
/// in the order they come in x. Drawn as a line at a level whose bucket is at most a pixel wide, it is
/// the envelope of the raw line: every peak and trough survives, at a fraction of the vertices.
/// Each level is built from the one below it, so the whole pyramid costs about 4/3 of a pass over the
/// points, and an append only recomputes the buckets it touched.
/// </summary>
internal sealed class LodPyramid
{
    /// <summary>Points per bucket grow by this much per level.</summary>
    public const int Factor = 4;

    // levels[k - 1] holds level k: 4 floats per bucket, (x - origin, y) of its first and its second vertex.
    private readonly List<float[]> _levels = new();
    private readonly List<int> _buckets = new();
    private readonly List<int> _dirtyFrom = new();

    /// <summary>The number of levels, level 0 (the points) included.</summary>
    public int LevelCount => _levels.Count + 1;

    /// <summary>Points per bucket at <paramref name="level"/>: 1, 4, 16, 64…</summary>
    public static long BucketSize(int level) => 1L << (2 * level);

    /// <summary>Vertices stored at <paramref name="level"/> (level ≥ 1).</summary>
    public int VertexCount(int level) => _buckets[level - 1] * 2;

    /// <summary>The (x - origin, y) floats of <paramref name="level"/> (level ≥ 1), 4 per bucket.</summary>
    public ReadOnlySpan<float> Floats(int level)
    {
        Need(level);
        return _levels[level - 1].AsSpan(0, _buckets[level - 1] * 4);
    }

    /// <summary>Vertices before this index at <paramref name="level"/> are unchanged since <see cref="MarkClean"/>.</summary>
    public int DirtyFrom(int level) => _dirtyFrom[level - 1];

    public void MarkClean()
    {
        for (var i = 0; i < _dirtyFrom.Count; i++)
        {
            _dirtyFrom[i] = _buckets[i] * 2;
        }
    }

    /// <summary>Builds every level from scratch.</summary>
    public void Rebuild(double[] x, double[] y, int count, double origin) => Rebuild(x, y, count, origin, out _, out _);

    // ---- big series: the fine levels later ------------------------------------------------------

    /// <summary>Series of at least this many points build levels 1 and 2 after the first frame (see <see cref="RebuildChecked"/>).</summary>
    public const int LazyFrom = 1 << 20;

    /// <summary>The level a big series builds straight from its points; the ones below it wait (see <see cref="Step"/>).</summary>
    public const int DirectLevel = 3;

    private double[]? _px, _py;
    private int _pcount;
    private double _porigin;
    private int _pendingLevel, _pendingBucket;

    /// <summary>Whether levels below the direct one are still to build (<see cref="Step"/>).</summary>
    public bool Pending => _pendingLevel != 0;

    /// <summary>
    /// Whether <paramref name="level"/> is built. Reading one that is not builds the rest at once (tens
    /// of milliseconds for millions of points), so views use another level until it is.
    /// </summary>
    public bool Ready(int level) => _pendingLevel == 0 || level == 0 || level >= DirectLevel || level < _pendingLevel;

    /// <summary>
    /// Builds the pyramid for a whole new set of points, checking on the way that x is ascending
    /// (no NaN): returns the first index that is not, or -1. Under <see cref="LazyFrom"/> points this
    /// is a check and <see cref="Rebuild(double[], double[], int, double, out double, out double)"/>.
    /// From it, one pass over the points checks the order, finds the y range and builds level 3
    /// (buckets of 64) directly; the levels above come from that, and levels 1 and 2, which only a view
    /// of under a few hundred thousand points draws, wait: <see cref="Step"/> builds them a slice at a
    /// time after the first frame, and anything that reads them first builds the rest at once.
    /// </summary>
    public int RebuildChecked(double[] x, double[] y, int count, double origin, out double minY, out double maxY)
    {
        if (count < LazyFrom)
        {
            var last = double.NegativeInfinity;
            for (var i = 0; i < count; i++)
            {
                if (!(x[i] >= last))
                {
                    minY = maxY = double.NaN;
                    return i;
                }

                last = x[i];
            }

            Rebuild(x, y, count, origin, out minY, out maxY);
            return -1;
        }

        _levels.Clear();
        _buckets.Clear();
        _dirtyFrom.Clear();
        _pendingLevel = 0;
        for (var level = 1; level < DirectLevel; level++)
        {
            _levels.Add(Array.Empty<float>());
            _buckets.Add((int)((count + BucketSize(level) - 1) / BucketSize(level)));
            _dirtyFrom.Add(0);
        }

        var size = (int)BucketSize(DirectLevel);
        var direct = (count + size - 1) / size;
        var floats = new float[direct * 4];
        var bad = Direct(x, y, count, size, origin, floats, out minY, out maxY);
        if (bad >= 0)
        {
            return bad;
        }

        _levels.Add(floats);
        _buckets.Add(direct);
        _dirtyFrom.Add(0);
        for (var below = direct; below > 1;)
        {
            var buckets = (below + Factor - 1) / Factor;
            var into = new float[Math.Max(16, buckets * 4)];
            FromLevel(_levels[_levels.Count - 1], below, 0, buckets, into);
            _levels.Add(into);
            _buckets.Add(buckets);
            _dirtyFrom.Add(0);
            below = buckets;
        }

        (_px, _py, _pcount, _porigin) = (x, y, count, origin);
        (_pendingLevel, _pendingBucket) = (1, 0);
        return -1;
    }

    /// <summary>The direct level's pass: buckets of <paramref name="size"/> points, the order check and the y range.</summary>
    private static int Direct(double[] x, double[] y, int count, int size, double origin, float[] into, out double minY, out double maxY)
    {
        double min = y[0], max = y[0], last = double.NegativeInfinity;
        for (int from = 0, at = 0; from < count; from += size, at += 4)
        {
            var to = Math.Min(count, from + size);
            int lo = from, hi = from;
            double lv = y[from], hv = lv;
            for (var i = from; i < to; i++)
            {
                var xv = x[i];
                if (!(xv >= last))
                {
                    minY = maxY = double.NaN;
                    return i;
                }

                last = xv;
                var yv = y[i];
                if (yv < lv) { lo = i; lv = yv; }
                if (yv > hv) { hi = i; hv = yv; }
                if (yv < min) { min = yv; }
                if (yv > max) { max = yv; }
            }

            var (a, b) = lo <= hi ? (lo, hi) : (hi, lo);
            into[at] = (float)(x[a] - origin);
            into[at + 1] = (float)y[a];
            into[at + 2] = (float)(x[b] - origin);
            into[at + 3] = (float)y[b];
        }

        (minY, maxY) = (min, max);
        return -1;
    }

    /// <summary>
    /// Builds about <paramref name="points"/> points' worth of the waiting levels (level 1, then 2);
    /// true while some remain.
    /// </summary>
    public bool Step(int points)
    {
        if (_pendingLevel == 1)
        {
            var buckets = _buckets[0];
            if (_levels[0].Length == 0)
            {
                _levels[0] = new float[buckets * 4];
            }

            var from = _pendingBucket;
            var to = (int)Math.Min(buckets, (long)from + Math.Max(1, points / Factor));
            var full = _pcount / Factor;
            FullBuckets(_px!, _py!, from, Math.Min(to, full), _porigin, _levels[0]);
            if (to > full)
            {
                FromPoints(_px!, _py!, full * Factor, _pcount, _porigin, _levels[0], full * 4);
            }

            (_pendingLevel, _pendingBucket) = to == buckets ? (2, 0) : (1, to);
        }
        else if (_pendingLevel == 2)
        {
            var buckets = _buckets[1];
            if (_levels[1].Length == 0)
            {
                _levels[1] = new float[buckets * 4];
            }

            var from = _pendingBucket;
            var to = (int)Math.Min(buckets, (long)from + Math.Max(1, points / 16));
            FromLevel(_levels[0], _buckets[0], from, to, _levels[1]);
            (_pendingLevel, _pendingBucket) = to == buckets ? (0, 0) : (2, to);
            if (_pendingLevel == 0)
            {
                (_px, _py) = (null, null);
            }
        }

        return Pending;
    }

    /// <summary>Before reading a waiting level: builds what is left.</summary>
    private void Need(int level)
    {
        if (Pending && level < DirectLevel)
        {
            while (Step(int.MaxValue))
            {
            }
        }
    }

    /// <summary>
    /// Builds every level from scratch, and gives the smallest and largest y on the way (as a plain
    /// scan from y[0] would: NaNs are skipped unless y[0] is one), which saves the caller a pass.
    /// </summary>
    public void Rebuild(double[] x, double[] y, int count, double origin, out double minY, out double maxY)
    {
        _levels.Clear();
        _buckets.Clear();
        _dirtyFrom.Clear();
        (_pendingLevel, _px, _py) = (0, null, null);
        _minY = _maxY = count > 0 ? y[0] : double.NaN;
        Extend(x, y, 0, count, origin);
        (minY, maxY) = (_minY, _maxY);
    }

    // The y range seen by the last level-1 pass (see Rebuild).
    private double _minY, _maxY;

    /// <summary>Points [oldCount, count) were added: recompute the buckets that hold them.</summary>
    public void Append(double[] x, double[] y, int oldCount, int count, double origin)
    {
        Need(1);
        Extend(x, y, oldCount, count, origin);
    }

    private void Extend(double[] x, double[] y, int oldCount, int count, double origin)
    {
        // Level 1 from the points, then each level from the one below; a level exists while it has more
        // than one bucket (the top level is a single bucket: the whole series' low and high).
        var level = 1;
        var below = count; // items in the level below: points at level 1
        var changedFrom = oldCount; // first changed item in the level below
        while (below > 1 || (level == 1 && below > 0))
        {
            var buckets = (below + Factor - 1) / Factor;
            if (_levels.Count < level)
            {
                _levels.Add(new float[Math.Max(16, buckets * 4)]);
                _buckets.Add(0);
                _dirtyFrom.Add(0);
            }

            var floats = _levels[level - 1];
            if (floats.Length < buckets * 4)
            {
                Array.Resize(ref floats, Math.Max(buckets * 4, floats.Length * 2));
                _levels[level - 1] = floats;
            }

            var first = changedFrom / Factor;
            if (level == 1)
            {
                FromPoints(x, y, first, count, origin, floats);
            }
            else
            {
                var lower = _levels[level - 2];
                FromLevel(lower, below, first, buckets, floats);
            }

            _buckets[level - 1] = buckets;
            _dirtyFrom[level - 1] = Math.Min(_dirtyFrom[level - 1], first * 2);
            changedFrom = first;
            below = buckets;
            level++;
            if (buckets <= 1)
            {
                break;
            }
        }

        // An emptied or shortened series leaves no stale levels above the new top.
        while (_levels.Count >= level)
        {
            _levels.RemoveAt(_levels.Count - 1);
            _buckets.RemoveAt(_buckets.Count - 1);
            _dirtyFrom.RemoveAt(_dirtyFrom.Count - 1);
        }
    }

    /// <summary>
    /// Level 1 from the points, buckets from <paramref name="firstBucket"/> on: the hot loop of a
    /// rebuild (one read of every point), so full buckets are unrolled, and the y range is kept on the way.
    /// </summary>
    private void FromPoints(double[] x, double[] y, int firstBucket, int count, double origin, float[] into)
    {
        var full = count / Factor;
        FullBuckets(x, y, firstBucket, full, origin, into);

        double min = _minY, max = _maxY;
        if (full < (count + Factor - 1) / Factor && full >= firstBucket)
        {
            FromPoints(x, y, full * Factor, count, origin, into, full * 4);
            for (var k = full * Factor; k < count; k++)
            {
                if (y[k] < min) { min = y[k]; }
                if (y[k] > max) { max = y[k]; }
            }
        }

        (_minY, _maxY) = (min, max);
    }

    private void FullBuckets(double[] x, double[] y, int fromBucket, int toBucket, double origin, float[] into)
    {
        double min = _minY, max = _maxY;
        var at = fromBucket * 4;
        for (var b = fromBucket; b < toBucket; b++, at += 4)
        {
            var i = b * Factor;
            double y0 = y[i], y1 = y[i + 1], y2 = y[i + 2], y3 = y[i + 3];
            int lo = i, hi = i;
            double lv = y0, hv = y0;
            if (y1 < lv) { lo = i + 1; lv = y1; }
            if (y1 > hv) { hi = i + 1; hv = y1; }
            if (y2 < lv) { lo = i + 2; lv = y2; }
            if (y2 > hv) { hi = i + 2; hv = y2; }
            if (y3 < lv) { lo = i + 3; lv = y3; }
            if (y3 > hv) { hi = i + 3; hv = y3; }

            // The y range: the bucket's low and high, unless a NaN at its start hid the others from them.
            if (!double.IsNaN(y0))
            {
                if (lv < min) { min = lv; }
                if (hv > max) { max = hv; }
            }
            else
            {
                for (var k = i + 1; k < i + Factor; k++)
                {
                    if (y[k] < min) { min = y[k]; }
                    if (y[k] > max) { max = y[k]; }
                }
            }

            if (lo <= hi)
            {
                into[at] = (float)(x[lo] - origin);
                into[at + 1] = (float)lv;
                into[at + 2] = (float)(x[hi] - origin);
                into[at + 3] = (float)hv;
            }
            else
            {
                into[at] = (float)(x[hi] - origin);
                into[at + 1] = (float)hv;
                into[at + 2] = (float)(x[lo] - origin);
                into[at + 3] = (float)lv;
            }
        }

        (_minY, _maxY) = (min, max);
    }

    private static void FromPoints(double[] x, double[] y, int from, int to, double origin, float[] into, int at)
    {
        int lo = from, hi = from;
        for (var i = from + 1; i < to; i++)
        {
            if (y[i] < y[lo])
            {
                lo = i;
            }

            if (y[i] > y[hi])
            {
                hi = i;
            }
        }

        var (a, b) = lo <= hi ? (lo, hi) : (hi, lo);
        into[at] = (float)(x[a] - origin);
        into[at + 1] = (float)y[a];
        into[at + 2] = (float)(x[b] - origin);
        into[at + 3] = (float)y[b];
    }

    private static void FromLevel(float[] lower, int below, int fromBucket, int toBucket, float[] into)
    {
        // Full buckets inline: the 8 vertices (16 floats) of the 4 buckets below, lowest and highest kept.
        var full = Math.Min(toBucket, below / Factor);
        for (var b = fromBucket; b < full; b++)
        {
            var f = b * 16;
            int lo = f, hi = f;
            float lv = lower[f + 1], hv = lv;
            for (var v = f + 2; v < f + 16; v += 2)
            {
                var yv = lower[v + 1];
                if (yv < lv) { lo = v; lv = yv; }
                if (yv > hv) { hi = v; hv = yv; }
            }

            var at = b * 4;
            var (a, c) = lo <= hi ? (lo, hi) : (hi, lo);
            into[at] = lower[a];
            into[at + 1] = lower[a + 1];
            into[at + 2] = lower[c];
            into[at + 3] = lower[c + 1];
        }

        for (var b = Math.Max(fromBucket, full); b < toBucket; b++)
        {
            FromBuckets(lower, b * Factor, Math.Min(below, (b + 1) * Factor), into, b * 4);
        }
    }

    private static void FromBuckets(float[] lower, int from, int to, float[] into, int at)
    {
        // The 2 * (to - from) vertices of the buckets below, in x order: keep the lowest and the highest.
        int lo = from * 2, hi = from * 2;
        for (var v = from * 2 + 1; v < to * 2; v++)
        {
            if (lower[v * 2 + 1] < lower[lo * 2 + 1])
            {
                lo = v;
            }

            if (lower[v * 2 + 1] > lower[hi * 2 + 1])
            {
                hi = v;
            }
        }

        var (a, b) = lo <= hi ? (lo, hi) : (hi, lo);
        into[at] = lower[a * 2];
        into[at + 1] = lower[a * 2 + 1];
        into[at + 2] = lower[b * 2];
        into[at + 3] = lower[b * 2 + 1];
    }

    /// <summary>
    /// The level to draw <paramref name="visiblePoints"/> across <paramref name="widthPx"/> pixels: the
    /// coarsest whose bucket still spans at most a pixel, so every pixel column shows the lowest and the
    /// highest point in it, at 2 to 8 vertices a pixel.
    /// </summary>
    public int ChooseLevel(long visiblePoints, double widthPx)
    {
        var pointsPerPixel = visiblePoints / Math.Max(1, widthPx);
        var level = 0;
        while (level + 1 < LevelCount && BucketSize(level + 1) <= pointsPerPixel)
        {
            level++;
        }

        return level;
    }

    /// <summary>The smallest and largest y in buckets [fromBucket, toBucket) of <paramref name="level"/> (≥ 1).</summary>
    public (double Min, double Max) Range(int level, int fromBucket, int toBucket)
    {
        Need(level);
        var f = _levels[level - 1];
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        for (var v = fromBucket * 2; v < toBucket * 2; v++)
        {
            var yv = f[v * 2 + 1];
            if (yv < min)
            {
                min = yv;
            }

            if (yv > max)
            {
                max = yv;
            }
        }

        return (min, max);
    }
}
