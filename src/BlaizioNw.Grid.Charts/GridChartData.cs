using System;
using System.Collections.Generic;
using System.Globalization;
using BlaizioNw.Grid;

namespace BlaizioNw.Grid.Charts;

/// <summary>What draws a <see cref="GridChartData"/>.</summary>
public enum GridChartRenderer
{
    /// <summary>Nothing to draw: see <see cref="GridChartData.Message"/>.</summary>
    None,

    /// <summary><c>BzChart</c> / <c>BzPieChart</c>: SVG with axes and a tooltip, for up to a few hundred points.</summary>
    Chart,

    /// <summary><c>BzPlot</c>: WebGL with zoom and pan, for large series.</summary>
    Plot,
}

/// <summary>What x holds.</summary>
public enum GridChartXKind
{
    /// <summary>The row's position in the view, from 1.</summary>
    Ordinal,

    /// <summary>A number column's values.</summary>
    Number,

    /// <summary>A date column's values, as Unix milliseconds (UTC).</summary>
    Date,

    /// <summary>Categories (a text, status or boolean column): x is the category's index.</summary>
    Category,
}

/// <summary>One value column's points.</summary>
public sealed record GridChartSeries(string Name, string ColumnId, double[] Y);

/// <summary>
/// Chart-ready data taken from a grid: x and one y array per value column, in x order, plus the title
/// and the renderer to use. Built by <see cref="From{TRow}"/>; pure, so it is tested without a browser.
/// </summary>
public sealed class GridChartData
{
    /// <summary>Series with more points than this go to <c>BzPlot</c> (when one is registered).</summary>
    public const int ChartPointLimit = 200;

    /// <summary>Pie slices: the largest this many categories, then "Other".</summary>
    public const int PieSlices = 12;

    /// <summary>Category bars: the largest this many, then "Other".</summary>
    public const int BarCategories = 24;

    /// <summary>Category lines and areas keep at most this many categories (in view order).</summary>
    public const int LineCategories = 200;

    /// <summary>Points read at most, over every series.</summary>
    public const int DefaultMaxPoints = 2_000_000;

    /// <summary>The label of the slice or bar that gathers the smallest categories.</summary>
    public const string OtherLabel = "Other";

    private GridChartData(GridChartKind kind, GridChartRenderer renderer, GridChartXKind xKind, string title, string subtitle, string xTitle,
        double[] x, string[] labels, IReadOnlyList<GridChartSeries> series, int rows, bool capped, bool downsampled, string? message)
    {
        Kind = kind;
        Renderer = renderer;
        XKind = xKind;
        Title = title;
        Subtitle = subtitle;
        XTitle = xTitle;
        X = x;
        Labels = labels;
        Series = series;
        Rows = rows;
        Capped = capped;
        Downsampled = downsampled;
        Message = message;
    }

    public GridChartKind Kind { get; }

    public GridChartRenderer Renderer { get; }

    public GridChartXKind XKind { get; }

    /// <summary>"Price by Date", "Volume share by Sector".</summary>
    public string Title { get; }

    /// <summary>"12,345 rows · sum per Sector".</summary>
    public string Subtitle { get; }

    /// <summary>The x column's title, or "Row".</summary>
    public string XTitle { get; }

    /// <summary>x per point, ascending except for scatter (view order) and categories (their order).</summary>
    public double[] X { get; }

    /// <summary>A label per point: the category, or x written as the x column writes it.</summary>
    public string[] Labels { get; }

    public IReadOnlyList<GridChartSeries> Series { get; }

    /// <summary>The grid rows read.</summary>
    public int Rows { get; }

    /// <summary>Rows were left out to stay under the point cap.</summary>
    public bool Capped { get; }

    /// <summary>Points were averaged into buckets because no <c>BzPlot</c> renderer is registered.</summary>
    public bool Downsampled { get; }

    /// <summary>Why there is nothing to draw, when <see cref="Renderer"/> is <see cref="GridChartRenderer.None"/>.</summary>
    public string? Message { get; }

    /// <summary>The number of points per series.</summary>
    public int Count => X.Length;

    internal static GridChartData Empty(GridChartKind kind, string message) =>
        new(kind, GridChartRenderer.None, GridChartXKind.Ordinal, "Chart", "", "Row", Array.Empty<double>(), Array.Empty<string>(),
            Array.Empty<GridChartSeries>(), 0, false, false, message);

    /// <summary>Whether a column holds numbers a chart can plot.</summary>
    public static bool IsNumeric<TRow>(GridColumn<TRow> c) =>
        !GridCharts.IsSparkline(c) && (c.Kind is GridColumnKind.Number or GridColumnKind.Currency or GridColumnKind.Percent or GridColumnKind.Progress
            || (c.Kind == GridColumnKind.Custom && c.Number is not null));

    /// <summary>Whether a column holds categories (text, status, boolean).</summary>
    public static bool IsCategory<TRow>(GridColumn<TRow> c) =>
        !GridCharts.IsSparkline(c) && !IsNumeric(c) && c.Kind != GridColumnKind.Date;

    /// <summary>Which renderer draws <paramref name="points"/> points per series of this kind.</summary>
    public static GridChartRenderer Choose(GridChartKind kind, GridChartXKind xKind, int points, bool plotAvailable)
    {
        if (points == 0)
        {
            return GridChartRenderer.None;
        }

        if (kind == GridChartKind.Pie || xKind == GridChartXKind.Category)
        {
            return GridChartRenderer.Chart;
        }

        return points > ChartPointLimit && plotAvailable ? GridChartRenderer.Plot : GridChartRenderer.Chart;
    }

    /// <summary>Shapes what <paramref name="spec"/> asks for from the model as it is now.</summary>
    public static GridChartData From<TRow>(GridModel<TRow> model, GridChartSpec spec, bool plotAvailable = true, int maxPoints = DefaultMaxPoints)
    {
        var kind = spec.Kind.Value;
        if (spec.FromRange.Value)
        {
            return model.Selection.Range.Value is { } range
                ? FromRange(model, range, kind, spec.XColumn.Value, plotAvailable, maxPoints)
                : Empty(kind, "Select a range of cells to chart it, or chart columns instead.");
        }

        return FromColumns(model, kind, spec.XColumn.Value, spec.YColumns.Value, plotAvailable, maxPoints);
    }

    /// <summary>
    /// The number columns of a cell range as series, its leaf rows in view order. x is
    /// <paramref name="xColumn"/> when given, else the range's first date column, else (for bar and
    /// pie) its first text column, else the row order.
    /// </summary>
    public static GridChartData FromRange<TRow>(GridModel<TRow> model, GridRange range, GridChartKind kind, string? xColumn = null,
        bool plotAvailable = true, int maxPoints = DefaultMaxPoints)
    {
        var visible = model.VisibleColumns.Value;
        var c0 = Math.Max(0, Math.Min(range.Col0, range.Col1));
        var c1 = Math.Min(visible.Count - 1, Math.Max(range.Col0, range.Col1));
        GridColumn<TRow>? x = xColumn is null ? null : Find(model, xColumn);
        if (x is null)
        {
            for (var c = c0; c <= c1 && x is null; c++)
            {
                if (visible[c].Kind == GridColumnKind.Date)
                {
                    x = visible[c];
                }
            }

            for (var c = c0; c <= c1 && x is null && kind is GridChartKind.Bar or GridChartKind.Pie; c++)
            {
                if (IsCategory(visible[c]))
                {
                    x = visible[c];
                }
            }
        }

        var ys = new List<GridColumn<TRow>>();
        for (var c = c0; c <= c1; c++)
        {
            if (IsNumeric(visible[c]) && !ReferenceEquals(visible[c], x))
            {
                ys.Add(visible[c]);
            }
        }

        var r0 = Math.Max(0, Math.Min(range.Row0, range.Row1));
        var r1 = Math.Min(model.RowCount - 1, Math.Max(range.Row0, range.Row1));
        var rows = new List<int>(Math.Max(0, r1 - r0 + 1));
        for (var r = r0; r <= r1; r++)
        {
            var vr = model.RowAt(r);
            if (vr.SourceIndex >= 0)
            {
                rows.Add(vr.SourceIndex);
            }
        }

        if (ys.Count == 0 && !(x is not null && IsCategory(x) && kind is GridChartKind.Bar or GridChartKind.Pie))
        {
            return Empty(kind, "The selected range has no number column. Select cells that include numbers.");
        }

        var where = rows.Count == 0 ? "" : "rows " + (r0 + 1).ToString("N0", CultureInfo.InvariantCulture) + "–" + (r1 + 1).ToString("N0", CultureInfo.InvariantCulture);
        return Shape(model, rows.ToArray(), kind, x, ys, plotAvailable, maxPoints, where);
    }

    /// <summary>
    /// <paramref name="yColumns"/> over every filtered row in view order, along
    /// <paramref name="xColumn"/> (null: the row order). Without value columns, bar and pie count rows
    /// per category.
    /// </summary>
    public static GridChartData FromColumns<TRow>(GridModel<TRow> model, GridChartKind kind, string? xColumn, IReadOnlyList<string> yColumns,
        bool plotAvailable = true, int maxPoints = DefaultMaxPoints)
    {
        var x = xColumn is null ? null : Find(model, xColumn);
        var ys = new List<GridColumn<TRow>>();
        foreach (var id in yColumns)
        {
            if (Find(model, id) is { } c && IsNumeric(c) && !ReferenceEquals(c, x) && !ys.Contains(c))
            {
                ys.Add(c);
            }
        }

        if (ys.Count == 0 && !(x is not null && IsCategory(x) && kind is GridChartKind.Bar or GridChartKind.Pie))
        {
            return Empty(kind, "Choose a number column to chart.");
        }

        return Shape(model, model.ViewSourceIndexes.ToArray(), kind, x, ys, plotAvailable, maxPoints, "");
    }

    private static GridColumn<TRow>? Find<TRow>(GridModel<TRow> model, string id)
    {
        foreach (var c in model.Columns)
        {
            if (c.Id == id)
            {
                return c;
            }
        }

        return null;
    }

    private static GridChartData Shape<TRow>(GridModel<TRow> model, int[] rows, GridChartKind kind, GridColumn<TRow>? x, List<GridColumn<TRow>> ys,
        bool plotAvailable, int maxPoints, string where)
    {
        var capped = false;
        var perRow = Math.Max(1, ys.Count);
        if ((long)rows.Length * perRow > maxPoints)
        {
            Array.Resize(ref rows, Math.Max(1, maxPoints / perRow));
            capped = true;
        }

        if (x is not null && IsCategory(x))
        {
            return Categories(model, rows, kind, x, ys, where, capped);
        }

        if (kind == GridChartKind.Pie)
        {
            return ColumnShares(model, rows, ys, where, capped);
        }

        var xKind = x is null ? GridChartXKind.Ordinal : x.Kind == GridColumnKind.Date ? GridChartXKind.Date : GridChartXKind.Number;
        var n = rows.Length;
        var xs = new double[n];
        var keep = new int[n];
        var m = 0;
        for (var i = 0; i < n; i++)
        {
            var v = x is null ? i + 1 : XValue(model, rows[i], x);
            if (double.IsNaN(v))
            {
                continue;
            }

            xs[m] = v;
            keep[m] = rows[i];
            m++;
        }

        Array.Resize(ref xs, m);
        Array.Resize(ref keep, m);
        if (x is not null && kind != GridChartKind.Scatter)
        {
            // Lines, areas and bars run along x: a stable sort keeps the view order among equal x.
            var order = new int[m];
            for (var i = 0; i < m; i++)
            {
                order[i] = i;
            }

            var keys = (double[])xs.Clone();
            Array.Sort(keys, order);
            StableTies(keys, order);
            var sortedRows = new int[m];
            for (var i = 0; i < m; i++)
            {
                sortedRows[i] = keep[order[i]];
            }

            xs = keys;
            keep = sortedRows;
        }

        var series = new List<GridChartSeries>(ys.Count);
        foreach (var y in ys)
        {
            var values = new double[m];
            for (var i = 0; i < m; i++)
            {
                values[i] = model.GetNumber(keep[i], y);
            }

            series.Add(new GridChartSeries(y.Title, y.Id, values));
        }

        var renderer = Choose(kind, xKind, m, plotAvailable);
        var downsampled = false;
        if (renderer == GridChartRenderer.Chart && m > ChartPointLimit * 2)
        {
            // No WebGL plot: average into buckets so the SVG chart stays light.
            (xs, keep, series) = Downsample(xs, keep, series, ChartPointLimit * 2, kind == GridChartKind.Scatter);
            downsampled = true;
        }

        var labels = new string[xs.Length];
        if (renderer == GridChartRenderer.Chart)
        {
            for (var i = 0; i < xs.Length; i++)
            {
                labels[i] = x is null ? xs[i].ToString("N0", CultureInfo.InvariantCulture) : WriteX(model, keep[i], x, xs[i], xKind);
            }
        }

        var yNames = Names(ys);
        var title = x is null ? yNames : yNames + (kind == GridChartKind.Scatter ? " against " : " by ") + x.Title;
        var subtitle = Caption(m, where, null, capped, downsampled);
        return new GridChartData(kind, renderer, xKind, title, subtitle, x?.Title ?? "Row", xs, labels, series, rows.Length, capped, downsampled, null);
    }

    private static GridChartData Categories<TRow>(GridModel<TRow> model, int[] rows, GridChartKind kind, GridColumn<TRow> x, List<GridColumn<TRow>> ys,
        string where, bool capped)
    {
        // Categories in order of first appearance in the view; per category a sum per value column,
        // or a row count when there is none.
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        var names = new List<string>();
        var count = ys.Count == 0;
        var width = count ? 1 : (kind == GridChartKind.Pie ? 1 : ys.Count);
        var sums = new List<double[]>();
        foreach (var r in rows)
        {
            var key = model.GetText(r, x) ?? "";
            if (key.Length == 0)
            {
                key = "(empty)";
            }

            if (!index.TryGetValue(key, out var k))
            {
                k = names.Count;
                index[key] = k;
                names.Add(key);
                sums.Add(new double[width]);
            }

            var s = sums[k];
            if (count)
            {
                s[0]++;
                continue;
            }

            for (var j = 0; j < width; j++)
            {
                var v = model.GetNumber(r, ys[j]);
                if (!double.IsNaN(v))
                {
                    s[j] += v;
                }
            }
        }

        var order = new int[names.Count];
        for (var i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }

        var limit = kind switch
        {
            GridChartKind.Pie => PieSlices,
            GridChartKind.Bar => BarCategories,
            _ => LineCategories,
        };
        var other = false;
        if (kind is GridChartKind.Pie or GridChartKind.Bar)
        {
            // Largest first (by the first series), ties in view order.
            var keys = new double[order.Length];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = -sums[i][0];
            }

            Array.Sort(keys, order);
            StableTies(keys, order);
            other = order.Length > limit;
        }

        var shown = Math.Min(order.Length, other ? limit : (kind is GridChartKind.Pie or GridChartKind.Bar ? order.Length : Math.Min(order.Length, limit)));
        var n = shown + (other ? 1 : 0);
        var labels = new string[n];
        var xs = new double[n];
        var columns = new double[width][];
        for (var j = 0; j < width; j++)
        {
            columns[j] = new double[n];
        }

        for (var i = 0; i < n; i++)
        {
            xs[i] = i;
        }

        for (var i = 0; i < shown; i++)
        {
            labels[i] = names[order[i]];
            for (var j = 0; j < width; j++)
            {
                columns[j][i] = sums[order[i]][j];
            }
        }

        if (other)
        {
            labels[shown] = OtherLabel;
            for (var i = shown; i < order.Length; i++)
            {
                for (var j = 0; j < width; j++)
                {
                    columns[j][shown] += sums[order[i]][j];
                }
            }
        }

        var series = new List<GridChartSeries>(width);
        if (count)
        {
            series.Add(new GridChartSeries("Rows", "", columns[0]));
        }
        else
        {
            for (var j = 0; j < width; j++)
            {
                series.Add(new GridChartSeries(ys[j].Title, ys[j].Id, columns[j]));
            }
        }

        var yNames = count ? "Rows" : (kind == GridChartKind.Pie ? ys[0].Title : Names(ys));
        var title = kind == GridChartKind.Pie ? yNames + " share by " + x.Title : yNames + " by " + x.Title;
        var how = (count ? "count" : "sum") + " per " + x.Title;
        var subtitle = Caption(rows.Length, where, how, capped, false);
        var renderer = n == 0 ? GridChartRenderer.None : GridChartRenderer.Chart;
        return new GridChartData(kind, renderer, GridChartXKind.Category, title, subtitle, x.Title, xs, labels, series, rows.Length, capped, false,
            n == 0 ? "No rows to chart." : null);
    }

    // A pie without a category column: each value column's total is a slice.
    private static GridChartData ColumnShares<TRow>(GridModel<TRow> model, int[] rows, List<GridColumn<TRow>> ys, string where, bool capped)
    {
        var totals = new double[ys.Count];
        var labels = new string[ys.Count];
        var xs = new double[ys.Count];
        for (var j = 0; j < ys.Count; j++)
        {
            labels[j] = ys[j].Title;
            xs[j] = j;
            foreach (var r in rows)
            {
                var v = model.GetNumber(r, ys[j]);
                if (!double.IsNaN(v))
                {
                    totals[j] += v;
                }
            }
        }

        var series = new[] { new GridChartSeries("Total", "", totals) };
        var subtitle = Caption(rows.Length, where, "sum per column", capped, false);
        return new GridChartData(GridChartKind.Pie, rows.Length == 0 ? GridChartRenderer.None : GridChartRenderer.Chart, GridChartXKind.Category,
            "Share of " + Names(ys), subtitle, "Column", xs, labels, series, rows.Length, capped, false, rows.Length == 0 ? "No rows to chart." : null);
    }

    private static (double[] X, int[] Rows, List<GridChartSeries> Series) Downsample(double[] xs, int[] rows, List<GridChartSeries> series, int buckets, bool scatter)
    {
        var n = xs.Length;
        if (scatter)
        {
            // Scatter keeps real points: an even stride through them.
            var outX = new double[buckets];
            var outRows = new int[buckets];
            var outSeries = new List<GridChartSeries>();
            var picks = new int[buckets];
            for (var b = 0; b < buckets; b++)
            {
                picks[b] = (int)((long)b * n / buckets);
                outX[b] = xs[picks[b]];
                outRows[b] = rows[picks[b]];
            }

            foreach (var s in series)
            {
                var y = new double[buckets];
                for (var b = 0; b < buckets; b++)
                {
                    y[b] = s.Y[picks[b]];
                }

                outSeries.Add(s with { Y = y });
            }

            return (outX, outRows, outSeries);
        }

        var bx = new double[buckets];
        var br = new int[buckets];
        var means = new List<GridChartSeries>();
        for (var b = 0; b < buckets; b++)
        {
            var start = (int)((long)b * n / buckets);
            bx[b] = xs[start];
            br[b] = rows[start];
        }

        foreach (var s in series)
        {
            var y = new double[buckets];
            for (var b = 0; b < buckets; b++)
            {
                int start = (int)((long)b * n / buckets), end = (int)((long)(b + 1) * n / buckets);
                double sum = 0;
                var k = 0;
                for (var i = start; i < end; i++)
                {
                    if (!double.IsNaN(s.Y[i]))
                    {
                        sum += s.Y[i];
                        k++;
                    }
                }

                y[b] = k == 0 ? double.NaN : sum / k;
            }

            means.Add(s with { Y = y });
        }

        return (bx, br, means);
    }

    // Array.Sort is not stable: restore view order among equal keys (order holds original positions).
    private static void StableTies(double[] keys, int[] order)
    {
        var i = 0;
        while (i < keys.Length)
        {
            var j = i + 1;
            while (j < keys.Length && keys[j].Equals(keys[i]))
            {
                j++;
            }

            if (j - i > 1)
            {
                Array.Sort(order, i, j - i);
            }

            i = j;
        }
    }

    internal static double XValue<TRow>(GridModel<TRow> model, int sourceIndex, GridColumn<TRow> x)
    {
        if (x.Kind == GridColumnKind.Date && x.Date is { } date)
        {
            return date(model.Source[sourceIndex]) is { } d ? ToUnixMs(d) : double.NaN;
        }

        return model.GetNumber(sourceIndex, x);
    }

    internal static double ToUnixMs(DateTime d)
    {
        var utc = d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : d;
        return (utc.Ticks - 621355968000000000L) / 10000.0;
    }

    private static string WriteX<TRow>(GridModel<TRow> model, int sourceIndex, GridColumn<TRow> x, double v, GridChartXKind kind) =>
        kind == GridChartXKind.Date
            ? new DateTime(621355968000000000L + (long)(v * 10000), DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : model.GetText(sourceIndex, x) ?? v.ToString("G6", CultureInfo.InvariantCulture);

    private static string Names<TRow>(List<GridColumn<TRow>> ys)
    {
        if (ys.Count <= 2)
        {
            var names = new string[ys.Count];
            for (var i = 0; i < ys.Count; i++)
            {
                names[i] = ys[i].Title;
            }

            return string.Join(" and ", names);
        }

        return ys[0].Title + ", " + ys[1].Title + " and " + (ys.Count - 2).ToString(CultureInfo.InvariantCulture) + " more";
    }

    private static string Caption(int rows, string where, string? how, bool capped, bool downsampled)
    {
        var parts = new List<string>
        {
            rows.ToString("N0", CultureInfo.InvariantCulture) + (rows == 1 ? " row" : " rows"),
        };
        if (where.Length > 0)
        {
            parts.Add(where);
        }

        if (how is not null)
        {
            parts.Add(how);
        }

        if (capped)
        {
            parts.Add("capped at " + DefaultMaxPoints.ToString("N0", CultureInfo.InvariantCulture) + " points");
        }

        if (downsampled)
        {
            parts.Add("averaged");
        }

        return string.Join(" · ", parts);
    }
}
