using System;
using System.Globalization;
using System.Text;

namespace BlaizioNw.Grid.Charts;

/// <summary>
/// Counts of values in equal-width bins over [<see cref="Min"/>, <see cref="Max"/>]. The last bin is
/// closed (it holds <see cref="Max"/>); NaN values are not counted. When every value is the same,
/// they all fall in the middle bin.
/// </summary>
public sealed class HistogramBins
{
    public HistogramBins(double min, double max, int[] counts, int total)
    {
        Min = min;
        Max = max;
        Counts = counts;
        Total = total;
        var peak = 0;
        foreach (var c in counts)
        {
            if (c > peak)
            {
                peak = c;
            }
        }

        Peak = peak;
    }

    public double Min { get; }

    public double Max { get; }

    public int[] Counts { get; }

    /// <summary>The values counted (NaN left out).</summary>
    public int Total { get; }

    /// <summary>The largest count.</summary>
    public int Peak { get; }

    public int Bins => Counts.Length;

    /// <summary>The bin <paramref name="value"/> falls in, or -1 outside the range or NaN.</summary>
    public int BinOf(double value) => GridHistogram.BinOf(value, Min, Max, Counts.Length);

    /// <summary>The lower edge of bin <paramref name="bin"/>.</summary>
    public double EdgeOf(int bin) => Max == Min ? Min : Min + (Max - Min) * bin / Counts.Length;
}

/// <summary>Bins numbers for the header histogram, and draws the bins as one SVG path.</summary>
public static class GridHistogram
{
    /// <summary>The width of the drawing box (the SVG viewBox).</summary>
    public const double Width = 100;

    /// <summary>The height of the drawing box.</summary>
    public const double Height = 20;

    /// <summary>The range of the finite values: (NaN, NaN) when there are none.</summary>
    public static (double Min, double Max) RangeOf(ReadOnlySpan<double> values)
    {
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (var v in values)
        {
            if (v < min)
            {
                min = v;
            }

            if (v > max)
            {
                max = v;
            }
        }

        return min > max ? (double.NaN, double.NaN) : (min, max);
    }

    /// <summary>Bins <paramref name="values"/> over their own range.</summary>
    public static HistogramBins Bin(ReadOnlySpan<double> values, int bins)
    {
        var (min, max) = RangeOf(values);
        return Bin(values, bins, min, max);
    }

    /// <summary>
    /// Bins <paramref name="values"/> over a given range (so a filtered set can be drawn on the same
    /// edges as the whole column); values outside it are not counted.
    /// </summary>
    public static HistogramBins Bin(ReadOnlySpan<double> values, int bins, double min, double max)
    {
        if (bins < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(bins), "A histogram needs at least one bin.");
        }

        var counts = new int[bins];
        var total = 0;
        if (double.IsNaN(min) || double.IsNaN(max))
        {
            return new HistogramBins(min, max, counts, 0);
        }

        foreach (var v in values)
        {
            var b = BinOf(v, min, max, bins);
            if (b >= 0)
            {
                counts[b]++;
                total++;
            }
        }

        return new HistogramBins(min, max, counts, total);
    }

    /// <summary>The bin of <paramref name="v"/> among <paramref name="bins"/> over [min, max], or -1.</summary>
    public static int BinOf(double v, double min, double max, int bins)
    {
        if (double.IsNaN(v) || v < min || v > max)
        {
            return -1;
        }

        if (max == min)
        {
            return bins / 2;
        }

        var b = (int)((v - min) / (max - min) * bins);
        return b >= bins ? bins - 1 : b;
    }

    /// <summary>
    /// The bins as one path of bars, scaled so <paramref name="peak"/> fills the height. A non-empty
    /// bin is at least a hairline tall, so a single outlier still shows.
    /// </summary>
    public static string Path(int[] counts, int peak)
    {
        if (counts.Length == 0 || peak <= 0)
        {
            return "";
        }

        var slot = Width / counts.Length;
        var gap = Math.Min(1, slot * 0.25);
        var sb = new StringBuilder(counts.Length * 24);
        for (var i = 0; i < counts.Length; i++)
        {
            var c = counts[i];
            if (c <= 0)
            {
                continue;
            }

            var h = Math.Max(1, Height * c / peak);
            if (sb.Length > 0)
            {
                sb.Append(' ');
            }

            sb.Append('M').Append(F(i * slot + gap / 2)).Append(' ').Append(F(Height - h))
              .Append('h').Append(F(slot - gap)).Append('v').Append(F(h)).Append('h').Append(F(-(slot - gap))).Append('Z');
        }

        return sb.ToString();
    }

    private static string F(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
}
