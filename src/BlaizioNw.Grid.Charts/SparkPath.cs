using System;
using System.Globalization;
using System.Text;

namespace BlaizioNw.Grid.Charts;

/// <summary>How a sparkline column draws a row's values.</summary>
public enum SparkKind
{
    /// <summary>A line through the values, with a faint area under it and a dot on the last value.</summary>
    Line,

    /// <summary>A bar per value from zero (or the nearest edge when every value has one sign).</summary>
    Bar,

    /// <summary>A bar per value of the same height: up for positive, down for negative, none for zero.</summary>
    WinLoss,
}

/// <summary>
/// The SVG paths of one sparkline in a <see cref="SparkPath.Width"/> × <see cref="SparkPath.Height"/>
/// box (stretched to the cell, so strokes use <c>vector-effect: non-scaling-stroke</c>).
/// <see cref="Main"/> is the line or the positive bars, <see cref="Negative"/> the negative bars,
/// <see cref="Fill"/> the area under a line and <see cref="Marker"/> the last point (a zero-length
/// segment drawn with a round cap, so it stays round however the box is stretched).
/// </summary>
public readonly record struct SparkShape(string Main, string Negative, string Fill, string Marker, int Count, double Min, double Max, double First, double Last)
{
    /// <summary>No values: every path empty.</summary>
    public static SparkShape Empty { get; } = new("", "", "", "", 0, double.NaN, double.NaN, double.NaN, double.NaN);

    /// <summary>"min 1.2, max 4.5, last 3.3" for <c>aria-label</c>; "no data" when there are no values.</summary>
    public string Describe()
    {
        if (Count == 0)
        {
            return "no data";
        }

        return "min " + SparkPath.Format(Min) + ", max " + SparkPath.Format(Max) + ", last " + SparkPath.Format(Last);
    }
}

/// <summary>
/// Builds sparkline paths. Pure and allocation-light: one string per path. NaN values are gaps: a line
/// breaks there and a bar is left out; they count toward the spacing so values stay aligned in time.
/// </summary>
public static class SparkPath
{
    /// <summary>The width of the drawing box (the SVG viewBox).</summary>
    public const double Width = 100;

    /// <summary>The height of the drawing box.</summary>
    public const double Height = 24;

    // Room for the stroke and the end dot at the top and bottom of a line.
    private const double Pad = 3;

    /// <summary>The shape of <paramref name="values"/> drawn as <paramref name="kind"/>.</summary>
    public static SparkShape Build(SparkKind kind, ReadOnlySpan<double> values) => kind switch
    {
        SparkKind.Bar => Bars(values),
        SparkKind.WinLoss => WinLoss(values),
        _ => Line(values),
    };

    /// <summary>A line, its area and its last point.</summary>
    public static SparkShape Line(ReadOnlySpan<double> values)
    {
        if (!Range(values, out var min, out var max, out var first, out var last, out var count))
        {
            return SparkShape.Empty;
        }

        var n = values.Length;
        var line = new StringBuilder(n * 12);
        var fill = new StringBuilder(n * 12 + 32);
        var run = 0;
        double runX0 = 0, prevX = 0;
        double lastX = 0, lastY = 0;
        for (var i = 0; i < n; i++)
        {
            var v = values[i];
            if (double.IsNaN(v))
            {
                Dot(line, run);
                CloseRun(fill, run, runX0, prevX);
                run = 0;
                continue;
            }

            var x = n == 1 ? Width / 2 : Width * i / (n - 1);
            var y = Y(v, min, max);
            line.Append(run == 0 ? (line.Length == 0 ? "M" : " M") : " L").Append(F(x)).Append(' ').Append(F(y));
            fill.Append(run == 0 ? (fill.Length == 0 ? "M" : " M") : " L").Append(F(x)).Append(' ').Append(F(y));
            if (run == 0)
            {
                runX0 = x;
            }

            run++;
            prevX = x;
            lastX = x;
            lastY = y;
        }

        Dot(line, run);
        CloseRun(fill, run, runX0, prevX);
        if (count == 1)
        {
            // One value: a short level stroke, so there is something to see beside the dot.
            line.Clear().Append('M').Append(F(lastX - 4)).Append(' ').Append(F(lastY)).Append(" L").Append(F(lastX + 4)).Append(' ').Append(F(lastY));
            fill.Clear();
        }

        var marker = "M" + F(lastX) + " " + F(lastY) + " l0 0";
        return new SparkShape(line.ToString(), "", fill.ToString(), marker, count, min, max, first, last);
    }

    /// <summary>A bar per value; negative bars go in <see cref="SparkShape.Negative"/>.</summary>
    public static SparkShape Bars(ReadOnlySpan<double> values)
    {
        if (!Range(values, out var min, out var max, out var first, out var last, out var count))
        {
            return SparkShape.Empty;
        }

        // Bars grow from zero when it is in range, else from the edge nearest to it.
        var lo = Math.Min(min, 0);
        var hi = Math.Max(max, 0);
        if (lo == hi)
        {
            hi = lo + 1;
        }

        var zero = Height - Height * (0 - lo) / (hi - lo);
        var pos = new StringBuilder(values.Length * 20);
        var neg = new StringBuilder();
        Slots(values.Length, out var slot, out var bar);
        for (var i = 0; i < values.Length; i++)
        {
            var v = values[i];
            if (double.IsNaN(v))
            {
                continue;
            }

            var y = Height - Height * (v - lo) / (hi - lo);
            var top = Math.Min(y, zero);
            var h = Math.Abs(zero - y);
            if (h < 0.75)
            {
                // A zero (or tiny) value still shows as a hairline, so a gap means "no data".
                h = 0.75;
                top = v < 0 ? zero : zero - h;
                if (top < 0)
                {
                    top = 0;
                }
            }

            Rect(v < 0 ? neg : pos, i * slot + (slot - bar) / 2, top, bar, h);
        }

        return new SparkShape(pos.ToString(), neg.ToString(), "", "", count, min, max, first, last);
    }

    /// <summary>Equal bars up for wins (positive) and down for losses (negative); zero draws nothing.</summary>
    public static SparkShape WinLoss(ReadOnlySpan<double> values)
    {
        if (!Range(values, out var min, out var max, out var first, out var last, out var count))
        {
            return SparkShape.Empty;
        }

        const double gap = 1.5;
        var half = Height / 2;
        var pos = new StringBuilder(values.Length * 20);
        var neg = new StringBuilder();
        Slots(values.Length, out var slot, out var bar);
        for (var i = 0; i < values.Length; i++)
        {
            var v = values[i];
            if (double.IsNaN(v) || v == 0)
            {
                continue;
            }

            var x = i * slot + (slot - bar) / 2;
            if (v > 0)
            {
                Rect(pos, x, 1, bar, half - gap / 2 - 1);
            }
            else
            {
                Rect(neg, x, half + gap / 2, bar, half - gap / 2 - 1);
            }
        }

        return new SparkShape(pos.ToString(), neg.ToString(), "", "", count, min, max, first, last);
    }

    /// <summary>
    /// A value as the add-on writes it on labels: compact for large numbers (12.3K, 4.5M, 2.1B, 3T, 2,400T),
    /// up to two decimals for small ones, invariant culture.
    /// </summary>
    public static string Format(double v)
    {
        if (double.IsNaN(v))
        {
            return "-";
        }

        var a = Math.Abs(v);
        if (a >= 1e18 || (a > 0 && a < 1e-3))
        {
            return v.ToString("0.#E+0", CultureInfo.InvariantCulture);
        }

        if (a >= 1e4)
        {
            var (scale, suffix) = a >= 1e12 ? (1e12, "T") : a >= 1e9 ? (1e9, "B") : a >= 1e6 ? (1e6, "M") : (1e3, "K");
            var n = v / scale;
            return n.ToString(Math.Abs(n) >= 100 ? "#,0" : "0.#", CultureInfo.InvariantCulture) + suffix;
        }

        return a >= 100
            ? v.ToString("#,0", CultureInfo.InvariantCulture)
            : v.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static bool Range(ReadOnlySpan<double> values, out double min, out double max, out double first, out double last, out int count)
    {
        min = double.PositiveInfinity;
        max = double.NegativeInfinity;
        first = last = double.NaN;
        count = 0;
        foreach (var v in values)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
            {
                continue;
            }

            if (count++ == 0)
            {
                first = v;
            }

            last = v;
            if (v < min)
            {
                min = v;
            }

            if (v > max)
            {
                max = v;
            }
        }

        if (count == 0)
        {
            min = max = double.NaN;
            return false;
        }

        return true;
    }

    private static double Y(double v, double min, double max) =>
        max == min ? Height / 2 : Height - Pad - (Height - 2 * Pad) * (v - min) / (max - min);

    // A run of one point has no segment to stroke: a zero-length one with a round cap draws it as a dot.
    private static void Dot(StringBuilder line, int run)
    {
        if (run == 1)
        {
            line.Append(" l0 0");
        }
    }

    private static void CloseRun(StringBuilder fill, int run, double x0, double x1)
    {
        if (run >= 2)
        {
            fill.Append(" L").Append(F(x1)).Append(' ').Append(F(Height)).Append(" L").Append(F(x0)).Append(' ').Append(F(Height)).Append(" Z");
        }
        else if (run == 1)
        {
            // A lone point has no area: drop the move-to it left behind.
            var at = fill.ToString().LastIndexOf('M');
            fill.Length = at > 0 ? at - 1 : 0;
        }
    }

    private static void Slots(int n, out double slot, out double bar)
    {
        slot = Width / Math.Max(1, n);
        // A gap of a fifth of the slot, but at most 2 units, so dense series stay solid.
        bar = Math.Max(slot * 0.5, slot - Math.Min(2, slot * 0.2));
    }

    private static void Rect(StringBuilder sb, double x, double y, double w, double h)
    {
        if (sb.Length > 0)
        {
            sb.Append(' ');
        }

        sb.Append('M').Append(F(x)).Append(' ').Append(F(y))
          .Append('h').Append(F(w)).Append('v').Append(F(h)).Append('h').Append(F(-w)).Append('Z');
    }

    internal static string F(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
}
