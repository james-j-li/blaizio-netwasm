using System;

namespace BlaizioNw.Plot;

/// <summary>
/// A uniform grid over a scatter series' points, so the point under the pointer is found by looking
/// at a few cells instead of every point. Built on first hover (about 2 passes over the points) and
/// dropped when the points change.
/// </summary>
internal sealed class ScatterIndex
{
    private readonly double _minX;
    private readonly double _minY;
    private readonly double _cellW;
    private readonly double _cellH;
    private readonly int _size;
    private readonly int[] _cellStart;
    private readonly int[] _order;

    public ScatterIndex(PlotSeries series)
    {
        var n = series.Count;
        var x = series.X;
        var y = series.Y;
        _size = (int)Math.Max(8, Math.Min(1024, Math.Sqrt(n / 4.0)));
        _minX = n > 0 ? series.MinX : 0;
        _minY = n > 0 ? series.MinY : 0;
        _cellW = n > 0 && series.MaxX > series.MinX ? (series.MaxX - series.MinX) / _size : 1;
        _cellH = n > 0 && series.MaxY > series.MinY ? (series.MaxY - series.MinY) / _size : 1;

        // Counting sort of the points by cell.
        _cellStart = new int[_size * _size + 1];
        var cellOf = new int[n];
        for (var i = 0; i < n; i++)
        {
            var c = Cell(x[i], y[i]);
            cellOf[i] = c;
            _cellStart[c + 1]++;
        }

        for (var c = 0; c < _size * _size; c++)
        {
            _cellStart[c + 1] += _cellStart[c];
        }

        _order = new int[n];
        var next = (int[])_cellStart.Clone();
        for (var i = 0; i < n; i++)
        {
            _order[next[cellOf[i]]++] = i;
        }
    }

    /// <summary>
    /// The point nearest to (<paramref name="x"/>, <paramref name="y"/>) within <paramref name="radiusPx"/>
    /// pixels, where a pixel is 1 / <paramref name="pxPerX"/> in x and 1 / <paramref name="pxPerY"/> in y;
    /// -1 if none. Only points whose group is visible (<paramref name="groupVisible"/>) count.
    /// </summary>
    public int Nearest(PlotSeries series, double x, double y, double pxPerX, double pxPerY, double radiusPx, Func<int, bool>? groupVisible = null)
    {
        var xs = series.X;
        var ys = series.Y;
        var groups = series.GroupOf;
        var rx = radiusPx / pxPerX;
        var ry = radiusPx / pxPerY;
        var cx0 = Clamp((int)Math.Floor((x - rx - _minX) / _cellW));
        var cx1 = Clamp((int)Math.Floor((x + rx - _minX) / _cellW));
        var cy0 = Clamp((int)Math.Floor((y - ry - _minY) / _cellH));
        var cy1 = Clamp((int)Math.Floor((y + ry - _minY) / _cellH));
        var best = -1;
        var bestD = radiusPx * radiusPx;
        for (var cy = cy0; cy <= cy1; cy++)
        {
            for (var cx = cx0; cx <= cx1; cx++)
            {
                var c = cy * _size + cx;
                for (var k = _cellStart[c]; k < _cellStart[c + 1]; k++)
                {
                    var i = _order[k];
                    var dx = (xs[i] - x) * pxPerX;
                    var dy = (ys[i] - y) * pxPerY;
                    var d = dx * dx + dy * dy;
                    if (d <= bestD && (groupVisible is null || groups.IsEmpty || groupVisible(groups[i])))
                    {
                        // Ties go to the later point: it is drawn on top.
                        if (d < bestD || i > best)
                        {
                            best = i;
                            bestD = d;
                        }
                    }
                }
            }
        }

        return best;
    }

    private int Cell(double x, double y) =>
        Clamp((int)((y - _minY) / _cellH)) * _size + Clamp((int)((x - _minX) / _cellW));

    private int Clamp(int c) => c < 0 ? 0 : c >= _size ? _size - 1 : c;
}
