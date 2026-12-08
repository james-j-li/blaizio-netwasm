using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid.Charts;

/// <summary>Runs an action once, a fixed time after the last request; dispose to drop a pending run.</summary>
internal sealed class Debouncer : IDisposable
{
    private readonly int _ms;
    private IDisposable? _pending;

    public Debouncer(int ms) => _ms = ms;

    public bool Pending => _pending is not null;

    public void Schedule(Action action)
    {
        _pending?.Dispose();
        IDisposable? mine = null;
        mine = Timers.After(_ms, () =>
        {
            if (ReferenceEquals(_pending, mine))
            {
                _pending = null;
            }

            action();
        });
        _pending = mine;
    }

    public void Cancel()
    {
        _pending?.Dispose();
        _pending = null;
    }

    public void Dispose() => Cancel();
}

/// <summary>A column's values as numbers a chart can place: numbers as they are, dates as Unix milliseconds.</summary>
internal static class ColumnValues
{
    public static bool IsScale<TRow>(GridColumn<TRow> c) => GridChartData.IsNumeric(c) || c.Kind == GridColumnKind.Date;

    public static double Read<TRow>(GridModel<TRow> m, int sourceIndex, GridColumn<TRow> c) =>
        c.Kind == GridColumnKind.Date ? GridChartData.XValue(m, sourceIndex, c) : m.GetNumber(sourceIndex, c);

    public static string Write<TRow>(GridColumn<TRow> c, double v)
    {
        if (double.IsNaN(v))
        {
            return "-";
        }

        if (c.Kind == GridColumnKind.Date)
        {
            return new DateTime(621355968000000000L + (long)(v * 10000), DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return c.Kind == GridColumnKind.Percent ? SparkPath.Format(v * 100) + "%" : SparkPath.Format(v);
    }
}

/// <summary>The state a header histogram draws.</summary>
internal sealed record HistogramView(HistogramBins? Rows, HistogramBins? All, string RowsPath, string AllPath)
{
    public static HistogramView None { get; } = new(null, null, "", "");
}

internal static class HeaderHistogram
{
    public static Node Build<TRow>(GridHeaderContext<TRow> ctx, int bins)
    {
        if (!ColumnValues.IsScale(ctx.Column))
        {
            // Text has no scale: its share bar says more than a histogram could.
            return HeaderSummary.Build(ctx);
        }

        var m = ctx.Model;
        var c = ctx.Column;
        var view = new Signal<HistogramView>(HistogramView.None);
        var debounce = new Debouncer(GridCharts.DebounceMs);
        var cache = new WholeColumn<TRow>(m, c);

        void Recount()
        {
            var all = cache.Values();
            var (min, max) = cache.Range;
            var rows = m.ViewSourceIndexes;
            var whole = rows.Length == all.Length;
            HistogramBins shown;
            if (whole)
            {
                shown = GridHistogram.Bin(all, bins, min, max);
            }
            else
            {
                var values = new double[rows.Length];
                for (var i = 0; i < values.Length; i++)
                {
                    values[i] = ColumnValues.Read(m, rows[i], c);
                }

                shown = GridHistogram.Bin(values, bins, min, max);
            }

            var behind = whole ? null : cache.Bins(bins);
            // Filtered bars are drawn to the whole column's scale, so the filter's share is what you see.
            var peak = Math.Max(shown.Peak, behind?.Peak ?? 0);
            view.Value = new HistogramView(shown, behind, GridHistogram.Path(shown.Counts, peak), behind is null ? "" : GridHistogram.Path(behind.Counts, peak));
        }

        _ = new Effect(() =>
        {
            _ = m.ViewVersion.Value;
            _ = m.DataVersion.Value;
            debounce.Schedule(Recount);
        });
        OnCleanup(debounce.Dispose);

        var hits = new List<Content>(bins);
        var slot = GridHistogram.Width / bins;
        for (var b = 0; b < bins; b++)
        {
            var bin = b;
            hits.Add(SvgEl("rect",
                Class("bz-grid-hist-hit"),
                Attr("x", SparkPath.F(bin * slot)),
                Attr("y", "0"),
                Attr("width", SparkPath.F(slot)),
                Attr("height", SparkPath.F(GridHistogram.Height)),
                SvgEl("title", Text(() => BinTitle(c, view.Value, bin)))));
        }

        return SvgEl("svg",
        [
            Class("bz-grid-hist"),
            Attr("data-slot", "grid-histogram"),
            Attr("data-filtered", () => view.Value.All is null ? null : ""),
            Attr("viewBox", "0 0 " + SparkPath.F(GridHistogram.Width) + " " + SparkPath.F(GridHistogram.Height)),
            Attr("preserveAspectRatio", "none"),
            Attr("role", "img"),
            Attr("focusable", "false"),
            Attr("aria-label", () => Describe(c, view.Value)),
            SvgEl("path", Class("bz-grid-hist-all"), Attr("d", () => view.Value.AllPath)),
            SvgEl("path", Class("bz-grid-hist-bars"), Attr("d", () => view.Value.RowsPath)),
            .. hits,
        ]);
    }

    private static string Describe<TRow>(GridColumn<TRow> c, HistogramView v)
    {
        if (v.Rows is not { } rows)
        {
            return "Distribution of " + c.Title;
        }

        if (rows.Total == 0)
        {
            return "Distribution of " + c.Title + ": no values";
        }

        return "Distribution of " + c.Title + ": " + rows.Total.ToString("N0", CultureInfo.InvariantCulture) + " values from "
            + ColumnValues.Write(c, rows.Min) + " to " + ColumnValues.Write(c, rows.Max);
    }

    private static string BinTitle<TRow>(GridColumn<TRow> c, HistogramView v, int bin)
    {
        if (v.Rows is not { } rows || bin >= rows.Bins)
        {
            return "";
        }

        var lo = ColumnValues.Write(c, rows.EdgeOf(bin));
        var hi = ColumnValues.Write(c, bin + 1 >= rows.Bins ? rows.Max : rows.EdgeOf(bin + 1));
        var text = lo + " – " + hi + ": " + rows.Counts[bin].ToString("N0", CultureInfo.InvariantCulture);
        if (v.All is { } all)
        {
            text += " of " + all.Counts[bin].ToString("N0", CultureInfo.InvariantCulture);
        }

        return text;
    }
}

/// <summary>Every value of one column, read again only when the data changes.</summary>
internal sealed class WholeColumn<TRow>
{
    private readonly GridModel<TRow> _m;
    private readonly GridColumn<TRow> _c;
    private int _version = int.MinValue;
    private double[] _values = Array.Empty<double>();
    private HistogramBins? _bins;

    public WholeColumn(GridModel<TRow> m, GridColumn<TRow> c)
    {
        _m = m;
        _c = c;
    }

    public (double Min, double Max) Range { get; private set; } = (double.NaN, double.NaN);

    public double Mean { get; private set; } = double.NaN;

    public double[] Values()
    {
        var version = _m.DataVersion.Value; // read from a timer callback: nothing tracks it
        if (version == _version && _values.Length == _m.Source.Count)
        {
            return _values;
        }

        var n = _m.Source.Count;
        if (_values.Length != n)
        {
            _values = new double[n];
        }

        double sum = 0;
        var k = 0;
        for (var i = 0; i < n; i++)
        {
            var v = ColumnValues.Read(_m, i, _c);
            _values[i] = v;
            if (!double.IsNaN(v))
            {
                sum += v;
                k++;
            }
        }

        _version = version;
        _bins = null;
        Range = GridHistogram.RangeOf(_values);
        Mean = k == 0 ? double.NaN : sum / k;
        return _values;
    }

    public HistogramBins Bins(int bins)
    {
        var all = Values();
        if (_bins is null || _bins.Bins != bins)
        {
            _bins = GridHistogram.Bin(all, bins, Range.Min, Range.Max);
        }

        return _bins;
    }
}

/// <summary>What a header summary bar draws.</summary>
internal sealed record SummaryView(bool Scale, IReadOnlyList<(string Label, double Share, int Count)> Parts, int Total, bool Sampled,
    double Lo, double Hi, double Mean, string Label)
{
    public static SummaryView None { get; } = new(false, Array.Empty<(string, double, int)>(), 0, false, 0, 0, double.NaN, "");
}

internal static class HeaderSummary
{
    /// <summary>The categories shown by name; the rest are one "Other" part.</summary>
    public const int Parts = 5;

    /// <summary>Above this many rows a text column's shares are counted on an even sample of them.</summary>
    public const int SampleAbove = 250_000;

    public static Node Build<TRow>(GridHeaderContext<TRow> ctx)
    {
        var m = ctx.Model;
        var c = ctx.Column;
        var scale = ColumnValues.IsScale(c);
        var view = new Signal<SummaryView>(SummaryView.None);
        var debounce = new Debouncer(GridCharts.DebounceMs);
        var whole = scale ? new WholeColumn<TRow>(m, c) : null;

        void Recount() => view.Value = scale ? Scale(m, c, whole!) : Shares(m, c);

        _ = new Effect(() =>
        {
            _ = m.ViewVersion.Value;
            _ = m.DataVersion.Value;
            debounce.Schedule(Recount);
        });
        OnCleanup(debounce.Dispose);

        Node body;
        if (scale)
        {
            body = Div(
                Class("bz-grid-summary-track"),
                Div(Class("bz-grid-summary-range"), Style(() => RangeStyle(view.Value))),
                Div(Class("bz-grid-summary-mean"), Style(() => MeanStyle(view.Value))));
        }
        else
        {
            var parts = new List<Content>(Parts + 1);
            for (var p = 0; p <= Parts; p++)
            {
                var part = p;
                parts.Add(Div(
                    Class("bz-grid-summary-part"),
                    Attr("data-part", p == Parts ? "other" : (p + 1).ToString(CultureInfo.InvariantCulture)),
                    Style(() => part < view.Value.Parts.Count ? "flex-grow:" + view.Value.Parts[part].Share.ToString("0.####", CultureInfo.InvariantCulture) : "display:none"),
                    Attr("title", () => part < view.Value.Parts.Count ? PartTitle(view.Value, part) : null)));
            }

            body = Div([Class("bz-grid-summary-parts"), .. parts]);
        }

        return Div(
            Class("bz-grid-summary"),
            Attr("data-slot", "grid-summary"),
            Attr("data-kind", scale ? "range" : "share"),
            Attr("role", "img"),
            Attr("aria-label", () => view.Value.Label.Length == 0 ? "Summary of " + c.Title : view.Value.Label),
            body);
    }

    internal static SummaryView Shares<TRow>(GridModel<TRow> m, GridColumn<TRow> c)
    {
        var rows = m.ViewSourceIndexes;
        var n = rows.Length;
        var step = n > SampleAbove ? (double)n / SampleAbove : 1;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var order = new List<string>();
        var read = 0;
        for (double at = 0; at < n; at += step)
        {
            var key = m.GetText(rows[(int)at], c) ?? "";
            if (key.Length == 0)
            {
                key = "(empty)";
            }

            if (counts.TryGetValue(key, out var k))
            {
                counts[key] = k + 1;
            }
            else
            {
                counts[key] = 1;
                order.Add(key);
            }

            read++;
        }

        // Largest first; ties keep their first appearance.
        var ranked = new List<(string Key, int Count, int At)>(order.Count);
        for (var i = 0; i < order.Count; i++)
        {
            ranked.Add((order[i], counts[order[i]], i));
        }

        ranked.Sort((a, b) => a.Count != b.Count ? b.Count.CompareTo(a.Count) : a.At.CompareTo(b.At));
        var parts = new List<(string, double, int)>();
        var scaleUp = read == 0 ? 0 : (double)n / read;
        var rest = 0;
        for (var i = 0; i < ranked.Count; i++)
        {
            if (i < Parts)
            {
                parts.Add((ranked[i].Key, read == 0 ? 0 : (double)ranked[i].Count / read, (int)Math.Round(ranked[i].Count * scaleUp)));
            }
            else
            {
                rest += ranked[i].Count;
            }
        }

        if (rest > 0)
        {
            parts.Add(("Other (" + (ranked.Count - Parts).ToString("N0", CultureInfo.InvariantCulture) + ")", (double)rest / read, (int)Math.Round(rest * scaleUp)));
        }

        var label = c.Title + ": ";
        if (parts.Count == 0)
        {
            label += "no rows";
        }
        else
        {
            var bits = new List<string>();
            foreach (var (name, share, _) in parts)
            {
                bits.Add(name + " " + (share * 100).ToString("0", CultureInfo.InvariantCulture) + "%");
            }

            label += string.Join(", ", bits);
        }

        return new SummaryView(false, parts, n, step > 1, 0, 0, double.NaN, label);
    }

    internal static SummaryView Scale<TRow>(GridModel<TRow> m, GridColumn<TRow> c, WholeColumn<TRow> whole)
    {
        whole.Values();
        var (min, max) = whole.Range;
        var rows = m.ViewSourceIndexes;
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity, sum = 0;
        var k = 0;
        foreach (var r in rows)
        {
            var v = ColumnValues.Read(m, r, c);
            if (double.IsNaN(v))
            {
                continue;
            }

            if (v < lo)
            {
                lo = v;
            }

            if (v > hi)
            {
                hi = v;
            }

            sum += v;
            k++;
        }

        if (k == 0 || double.IsNaN(min))
        {
            return new SummaryView(true, Array.Empty<(string, double, int)>(), rows.Length, false, 0, 0, double.NaN, c.Title + ": no values");
        }

        var span = max - min;
        double At(double v) => span <= 0 ? 0.5 : (v - min) / span;
        var mean = sum / k;
        var label = c.Title + ": " + ColumnValues.Write(c, lo) + " to " + ColumnValues.Write(c, hi) + ", mean " + ColumnValues.Write(c, mean);
        return new SummaryView(true, Array.Empty<(string, double, int)>(), rows.Length, false, At(lo), At(hi), At(mean), label);
    }

    private static string RangeStyle(SummaryView v)
    {
        if (!v.Scale || double.IsNaN(v.Mean))
        {
            return "display:none";
        }

        var width = Math.Max(0.02, v.Hi - v.Lo);
        var left = Math.Min(v.Lo, 1 - width);
        return "inset-inline-start:" + Pct(left) + ";width:" + Pct(width);
    }

    private static string MeanStyle(SummaryView v) =>
        !v.Scale || double.IsNaN(v.Mean) ? "display:none" : "inset-inline-start:" + Pct(v.Mean);

    private static string PartTitle(SummaryView v, int part)
    {
        var (label, share, count) = v.Parts[part];
        return label + ": " + (share * 100).ToString("0.#", CultureInfo.InvariantCulture) + "% (" + (v.Sampled ? "about " : "")
            + count.ToString("N0", CultureInfo.InvariantCulture) + ")";
    }

    private static string Pct(double f) => (f * 100).ToString("0.###", CultureInfo.InvariantCulture) + "%";
}
