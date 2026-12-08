using System;

namespace BlaizioNw.Grid;

/// <summary>
/// The rendered window's arithmetic. grid.mjs exports the same functions (rowWindow, colWindow,
/// scaleFor, lowerBound, poolRows, poolCols); tests check both against brute force and the same vectors.
/// <para>
/// Rows move in chunks of <see cref="RowChunk"/> rows with one chunk of margin on each side, both
/// edges derived from chunk indexes, so small scrolls change nothing. Columns move in chunks of
/// <see cref="ColChunkPx"/> pixels the same way. The scrollable height is capped at
/// <see cref="ScrollCap"/>; beyond it scroll positions are scaled.
/// </para>
/// </summary>
internal static class GridWindowMath
{
    public const int RowChunk = 8;
    public const double ColChunkPx = 240;
    public const double ScrollCap = 8_000_000;

    /// <summary>The rows to render, [start, end), for a viewport of <paramref name="height"/> at <paramref name="top"/> (unscaled pixels).</summary>
    public static (int Start, int End) RowWindow(double top, double height, double rowHeight, int count, int chunk = RowChunk)
    {
        if (count <= 0 || rowHeight <= 0)
        {
            return (0, 0);
        }

        var first = (int)Math.Floor(Math.Max(0, top) / rowHeight);
        var last = (int)Math.Floor((Math.Max(0, top) + Math.Max(1, height) - 1) / rowHeight);
        first = Math.Min(first, count - 1);
        last = Math.Max(first, Math.Min(last, count - 1));
        var c0 = first / chunk;
        var c1 = last / chunk;
        return (Math.Max(0, (c0 - 1) * chunk), Math.Min(count, (c1 + 2) * chunk));
    }

    /// <summary>The most rows <see cref="RowWindow"/> can return for this viewport: the size of the row pool.</summary>
    public static int PoolRows(double height, double rowHeight, int chunk = RowChunk)
    {
        var visible = (int)Math.Ceiling(Math.Max(1, height) / rowHeight) + 1;
        var span = (visible - 1 + chunk - 1) / chunk;
        return (span + 3) * chunk;
    }

    /// <summary>The largest i with prefix[i] &lt;= x, clamped to [0, prefix.Length - 2]: the column containing x.</summary>
    public static int LowerBound(ReadOnlySpan<double> prefix, double x)
    {
        int lo = 0, hi = prefix.Length - 2;
        if (hi < 0)
        {
            return 0;
        }

        while (lo < hi)
        {
            var mid = (lo + hi + 1) >> 1;
            if (prefix[mid] <= x)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return lo;
    }

    /// <summary>
    /// The centre columns to render, [start, end), for a visible width <paramref name="width"/> at
    /// <paramref name="left"/>. <paramref name="prefix"/> has one more entry than there are columns:
    /// prefix[i] is column i's left edge and the last entry the total width.
    /// </summary>
    public static (int Start, int End) ColWindow(ReadOnlySpan<double> prefix, double left, double width, double chunkPx = ColChunkPx)
    {
        var n = prefix.Length - 1;
        if (n <= 0)
        {
            return (0, 0);
        }

        var (px0, px1) = PixelWindow(left, width, chunkPx);
        var start = LowerBound(prefix, px0);
        var end = start;
        while (end < n && prefix[end] < px1)
        {
            end++;
        }

        return (start, Math.Max(start + 1, end));
    }

    /// <summary>The quantized pixel range a column window covers.</summary>
    public static (double From, double To) PixelWindow(double left, double width, double chunkPx = ColChunkPx)
    {
        left = Math.Max(0, left);
        var q0 = (int)Math.Floor(left / chunkPx) - 1;
        var q1 = (int)Math.Floor((left + Math.Max(1, width) - 1) / chunkPx) + 1;
        return (Math.Max(0, q0 * chunkPx), (q1 + 1) * chunkPx);
    }

    /// <summary>The most columns <see cref="ColWindow"/> can return for this width: the size of the column pool.</summary>
    public static int PoolCols(ReadOnlySpan<double> prefix, double width, double chunkPx = ColChunkPx)
    {
        var n = prefix.Length - 1;
        if (n <= 0)
        {
            return 0;
        }

        var total = prefix[n];
        var max = 1;
        var chunks = (int)Math.Ceiling(total / chunkPx) + 1;
        // For a window starting in chunk q, the widest is the one whose left edge is at the chunk's end.
        for (var q = 0; q <= chunks; q++)
        {
            var (s, e) = ColWindow(prefix, q * chunkPx + chunkPx - 1, width, chunkPx);
            max = Math.Max(max, e - s);
        }

        return max;
    }

    /// <summary>
    /// The scrollable height for <paramref name="contentHeight"/> pixels of rows in a viewport of
    /// <paramref name="viewHeight"/>, and the factor from scroll position to content position (1 under the cap).
    /// </summary>
    public static (double ScrollHeight, double Factor) ScaleFor(double contentHeight, double viewHeight, double cap = ScrollCap)
    {
        if (contentHeight <= cap || cap <= viewHeight)
        {
            return (contentHeight, 1);
        }

        return (cap, (contentHeight - viewHeight) / (cap - viewHeight));
    }

    /// <summary>Content position of a scroll position.</summary>
    public static double VirtualTop(double scrollTop, double factor) => scrollTop * factor;

    /// <summary>Scroll position of a content position.</summary>
    public static double ScrollTopFor(double virtualTop, double factor) => virtualTop / factor;

    /// <summary>The slot that shows a row in a pool of <paramref name="pool"/> rows: rows keep their slot while the window moves.</summary>
    public static int Slot(int index, int pool) => pool <= 0 ? 0 : ((index % pool) + pool) % pool;

    /// <summary>The row a slot shows for a window starting at <paramref name="start"/>.</summary>
    public static int RowOfSlot(int slot, int start, int pool) => start + Slot(slot - start, pool);
}
