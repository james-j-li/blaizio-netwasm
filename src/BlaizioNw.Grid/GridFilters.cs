using System;
using System.Collections.Generic;
using System.Globalization;

namespace BlaizioNw.Grid;

/// <summary>
/// What each <see cref="GridFilterOp"/> means, per column kind. Text comparisons ignore ASCII case.
/// Ordered comparisons are numeric on number, date and boolean columns (a date's value is its ticks;
/// a filter value may be a DateTime, a number or text) and ordinal on text. Empty values match only
/// <see cref="GridFilterOp.IsEmpty"/> and <see cref="GridFilterOp.NotEquals"/>.
/// </summary>
internal static class GridFilters
{
    /// <summary>A filter value as a number for <paramref name="c"/>'s kind; NaN when it is not one.</summary>
    public static double ToNumber<TRow>(GridColumn<TRow> c, object? v)
    {
        switch (v)
        {
            case null:
                return double.NaN;
            case double d:
                return d;
            case float f:
                return f;
            case int i:
                return i;
            case long l:
                return l;
            case decimal m:
                return (double)m;
            case bool b:
                return b ? 1 : 0;
            case DateTime dt:
                return dt.Ticks;
            case string s:
                if (c.IsDate)
                {
                    return GridFormat.TryParseDate(s, out var date) && date is { } x ? x.Ticks : double.NaN;
                }

                if (c.IsBool)
                {
                    return GridFormat.TryParseBool(s, out var t) ? (t ? 1 : 0) : double.NaN;
                }

                // A filter value is the value itself: a percent column's 0.5 is 50%.
                return double.TryParse(s.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : double.NaN;
            default:
                return double.NaN;
        }
    }

    public static string ToText(object? v) => v switch
    {
        null => "",
        string s => s,
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        DateTime dt => GridFormat.RawDate(dt),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    /// <summary>The folded set of an <see cref="GridFilterOp.In"/> filter.</summary>
    public static HashSet<string> ToSet(object? v)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (v is IEnumerable<string> items)
        {
            foreach (var s in items)
            {
                set.Add(GridFormat.Fold(s));
            }
        }
        else if (v is string one)
        {
            set.Add(GridFormat.Fold(one));
        }

        return set;
    }

    /// <summary>Whether a filter is numeric for this column (compares <c>KeyNumber</c>), or textual (compares <c>KeyText</c>).</summary>
    public static bool IsNumericFor<TRow>(GridColumn<TRow> c) => c.IsNumeric || c.IsDate || c.IsBool;

    /// <summary>A test on a number (NaN = empty).</summary>
    public static Func<double, bool> NumberTest<TRow>(GridColumn<TRow> c, GridFilter f)
    {
        var a = ToNumber(c, f.Value);
        var b = ToNumber(c, f.Value2);
        switch (f.Op)
        {
            case GridFilterOp.Equals: return x => x == a;
            case GridFilterOp.NotEquals: return x => !(x == a);
            case GridFilterOp.Less: return x => x < a;
            case GridFilterOp.LessOrEqual: return x => x <= a;
            case GridFilterOp.Greater: return x => x > a;
            case GridFilterOp.GreaterOrEqual: return x => x >= a;
            case GridFilterOp.Between:
                {
                    var lo = double.IsNaN(b) ? a : Math.Min(a, b);
                    var hi = double.IsNaN(b) ? a : Math.Max(a, b);
                    if (double.IsNaN(a))
                    {
                        lo = b;
                        hi = b;
                    }

                    return x => x >= lo && x <= hi;
                }

            case GridFilterOp.IsTrue: return x => !double.IsNaN(x) && x != 0;
            case GridFilterOp.IsFalse: return x => x == 0;
            case GridFilterOp.IsEmpty: return double.IsNaN;
            default: return _ => true;
        }
    }

    /// <summary>A test on text (null or "" = empty).</summary>
    public static Func<string?, bool> TextTest(GridFilter f)
    {
        var needle = GridFormat.Fold(ToText(f.Value));
        var needle2 = GridFormat.Fold(ToText(f.Value2));
        switch (f.Op)
        {
            case GridFilterOp.Contains: return s => !string.IsNullOrEmpty(s) && GridFormat.ContainsFolded(s, needle);
            case GridFilterOp.StartsWith: return s => !string.IsNullOrEmpty(s) && GridFormat.StartsFolded(s, needle);
            case GridFilterOp.EndsWith: return s => !string.IsNullOrEmpty(s) && GridFormat.EndsFolded(s, needle);
            case GridFilterOp.Equals: return s => !string.IsNullOrEmpty(s) && GridFormat.EqualsFolded(s, needle);
            case GridFilterOp.NotEquals: return s => !GridFormat.EqualsFolded(s, needle);
            case GridFilterOp.Less: return s => !string.IsNullOrEmpty(s) && GridFormat.CompareText(s, needle) < 0;
            case GridFilterOp.LessOrEqual: return s => !string.IsNullOrEmpty(s) && GridFormat.CompareText(s, needle) <= 0;
            case GridFilterOp.Greater: return s => !string.IsNullOrEmpty(s) && GridFormat.CompareText(s, needle) > 0;
            case GridFilterOp.GreaterOrEqual: return s => !string.IsNullOrEmpty(s) && GridFormat.CompareText(s, needle) >= 0;
            case GridFilterOp.Between:
                {
                    var lo = GridFormat.CompareText(needle, needle2) <= 0 ? needle : needle2;
                    var hi = ReferenceEquals(lo, needle) ? needle2 : needle;
                    return s => !string.IsNullOrEmpty(s) && GridFormat.CompareText(s, lo) >= 0 && GridFormat.CompareText(s, hi) <= 0;
                }

            case GridFilterOp.In:
                {
                    var set = ToSet(f.Value);
                    return s => set.Contains(GridFormat.Fold(s));
                }

            case GridFilterOp.IsTrue: return s => GridFormat.TryParseBool(s, out var t) && t && !string.IsNullOrEmpty(s);
            case GridFilterOp.IsFalse: return s => GridFormat.TryParseBool(s, out var t) && !t && !string.IsNullOrEmpty(s);
            case GridFilterOp.IsEmpty: return string.IsNullOrEmpty;
            default: return _ => true;
        }
    }

    /// <summary>Whether the filter on a numeric column compares text instead (Contains and the like, and In).</summary>
    public static bool TextualOp(GridFilterOp op) =>
        op is GridFilterOp.Contains or GridFilterOp.StartsWith or GridFilterOp.EndsWith or GridFilterOp.In;

    /// <summary>A row test, the slow general way (the reference the columnar pipeline is checked against).</summary>
    public static Func<int, bool> Compile<TRow>(GridModel<TRow> m, GridColumn<TRow> c, GridFilter f)
    {
        if (IsNumericFor(c) && !TextualOp(f.Op))
        {
            var t = NumberTest(c, f);
            return i => t(m.KeyNumber(i, c));
        }

        var tt = TextTest(f);
        return i => tt(m.KeyText(i, c));
    }
}
