using System;
using System.Globalization;

namespace BlaizioNw.Grid;

/// <summary>Text for values: what a cell shows, what CSV writes and what an editor starts with. Invariant culture throughout.</summary>
internal static class GridFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Number(double v, GridColumnKind kind, string? format)
    {
        if (double.IsNaN(v))
        {
            return "";
        }

        switch (kind)
        {
            case GridColumnKind.Currency:
                {
                    var code = string.IsNullOrEmpty(format) ? "USD" : format!;
                    var (symbol, digits, after) = Currency(code);
                    var abs = Math.Abs(v).ToString(digits == 0 ? "N0" : "N2", Inv);
                    var sign = v < 0 ? "-" : "";
                    return after ? sign + abs + " " + symbol : sign + symbol + abs;
                }

            case GridColumnKind.Percent:
                {
                    var digits = 1;
                    if (format is { Length: 2 } f && (f[0] == 'P' || f[0] == 'p') && f[1] >= '0' && f[1] <= '9')
                    {
                        digits = f[1] - '0';
                    }
                    else if (format is { Length: > 0 } && format[0] != 'P' && format[0] != 'p')
                    {
                        return (v * 100).ToString(format, Inv) + "%";
                    }

                    return (v * 100).ToString("N" + (char)('0' + digits), Inv) + "%";
                }

            default:
                return v.ToString(string.IsNullOrEmpty(format) ? "N2" : format, Inv);
        }
    }

    private static (string Symbol, int Digits, bool After) Currency(string code) => code switch
    {
        "USD" => ("$", 2, false),
        "EUR" => ("€", 2, false),
        "GBP" => ("£", 2, false),
        "JPY" => ("¥", 0, false),
        "CNY" => ("¥", 2, false),
        "INR" => ("₹", 2, false),
        "KRW" => ("₩", 0, false),
        _ => (code, 2, true),
    };

    public static string Date(DateTime? d, string? format) =>
        d is { } v ? v.ToString(string.IsNullOrEmpty(format) ? "yyyy-MM-dd" : format, Inv) : "";

    /// <summary>A number written so that it parses back exactly, without grouping.</summary>
    public static string Raw(double v) => double.IsNaN(v) ? "" : v.ToString("R", Inv);

    private static readonly double[] Pow10 = [1, 10, 100, 1e3, 1e4, 1e5, 1e6];

    /// <summary>
    /// Appends a number as <see cref="Raw"/> writes it, without the general formatter for the usual case:
    /// a value with at most six decimals that round-trips exactly through them (prices, quantities, ids).
    /// </summary>
    public static void AppendRaw(System.Text.StringBuilder sb, double v)
    {
        if (double.IsNaN(v))
        {
            return;
        }

        var a = Math.Abs(v);
        if (a < 1e12 && !double.IsInfinity(v))
        {
            for (var d = 0; d < Pow10.Length; d++)
            {
                var scaled = Math.Round(a * Pow10[d]);
                if (scaled / Pow10[d] == a)
                {
                    var n = (long)scaled;
                    if (v < 0 && n != 0)
                    {
                        sb.Append('-');
                    }

                    var whole = d == 0 ? n : n / (long)Pow10[d];
                    sb.Append(whole);
                    if (d > 0)
                    {
                        var frac = n % (long)Pow10[d];
                        if (frac != 0)
                        {
                            // Trailing zeros dropped: 1.50 is written 1.5, as "R" writes it.
                            var digits = d;
                            while (frac % 10 == 0)
                            {
                                frac /= 10;
                                digits--;
                            }

                            sb.Append('.');
                            var text = frac.ToString(CultureInfo.InvariantCulture);
                            sb.Append('0', digits - text.Length);
                            sb.Append(text);
                        }
                    }

                    return;
                }
            }
        }

        sb.Append(v.ToString("R", Inv));
    }

    /// <summary>Appends a date as <see cref="RawDate"/> writes it (yyyy-MM-dd, with THH:mm:ss when it has a time), digit by digit.</summary>
    public static void AppendRawDate(System.Text.StringBuilder sb, DateTime? value)
    {
        if (value is not { } d)
        {
            return;
        }

        Digits(sb, d.Year, 4);
        sb.Append('-');
        Digits(sb, d.Month, 2);
        sb.Append('-');
        Digits(sb, d.Day, 2);
        var t = d.TimeOfDay;
        if (t != TimeSpan.Zero)
        {
            sb.Append('T');
            Digits(sb, t.Hours, 2);
            sb.Append(':');
            Digits(sb, t.Minutes, 2);
            sb.Append(':');
            Digits(sb, t.Seconds, 2);
        }
    }

    private static void Digits(System.Text.StringBuilder sb, int v, int width)
    {
        Span<char> buf = stackalloc char[width];
        for (var i = width - 1; i >= 0; i--)
        {
            buf[i] = (char)('0' + v % 10);
            v /= 10;
        }

        sb.Append(buf);
    }

    public static string RawDate(DateTime? d) =>
        d is { } v ? (v.TimeOfDay == TimeSpan.Zero ? v.ToString("yyyy-MM-dd", Inv) : v.ToString("yyyy-MM-ddTHH:mm:ss", Inv)) : "";

    /// <summary>ASCII case-insensitive ordinal comparison (no culture tables in the Wasm).</summary>
    public static int CompareText(string? a, string? b)
    {
        a ??= "";
        b ??= "";
        var n = Math.Min(a.Length, b.Length);
        for (var i = 0; i < n; i++)
        {
            var x = Lower(a[i]);
            var y = Lower(b[i]);
            if (x != y)
            {
                return x < y ? -1 : 1;
            }
        }

        return a.Length.CompareTo(b.Length);
    }

    public static char Lower(char c) => c >= 'A' && c <= 'Z' ? (char)(c + 32) : c;

    /// <summary>Lower-cased ASCII letters; other characters as they are.</summary>
    public static string Fold(string? s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return "";
        }

        var t = s!;
        for (var i = 0; i < t.Length; i++)
        {
            if (t[i] >= 'A' && t[i] <= 'Z')
            {
                var chars = t.ToCharArray();
                for (var j = i; j < chars.Length; j++)
                {
                    chars[j] = Lower(chars[j]);
                }

                return new string(chars);
            }
        }

        return t;
    }

    /// <summary>Whether <paramref name="text"/> contains <paramref name="foldedNeedle"/> (already folded), ignoring ASCII case.</summary>
    public static bool ContainsFolded(string? text, string foldedNeedle)
    {
        if (foldedNeedle.Length == 0)
        {
            return true;
        }

        if (text is null || text.Length < foldedNeedle.Length)
        {
            return false;
        }

        // Find candidates for the first character with a vectorized search for either case.
        var first = foldedNeedle[0];
        var upper = first >= 'a' && first <= 'z' ? (char)(first - 32) : first;
        var last = text.Length - foldedNeedle.Length;
        var span = text.AsSpan();
        var i = 0;
        while (i <= last)
        {
            var rest = span.Slice(i, last - i + 1);
            var at = upper == first ? rest.IndexOf(first) : rest.IndexOfAny(first, upper);
            if (at < 0)
            {
                return false;
            }

            i += at;
            var j = 1;
            while (j < foldedNeedle.Length && Lower(text[i + j]) == foldedNeedle[j])
            {
                j++;
            }

            if (j == foldedNeedle.Length)
            {
                return true;
            }

            i++;
        }

        return false;
    }

    public static bool StartsFolded(string? text, string foldedNeedle)
    {
        if (text is null || text.Length < foldedNeedle.Length)
        {
            return false;
        }

        for (var j = 0; j < foldedNeedle.Length; j++)
        {
            if (Lower(text[j]) != foldedNeedle[j])
            {
                return false;
            }
        }

        return true;
    }

    public static bool EndsFolded(string? text, string foldedNeedle)
    {
        if (text is null || text.Length < foldedNeedle.Length)
        {
            return false;
        }

        var off = text.Length - foldedNeedle.Length;
        for (var j = 0; j < foldedNeedle.Length; j++)
        {
            if (Lower(text[off + j]) != foldedNeedle[j])
            {
                return false;
            }
        }

        return true;
    }

    public static bool EqualsFolded(string? text, string foldedNeedle) =>
        (text ?? "").Length == foldedNeedle.Length && StartsFolded(text ?? "", foldedNeedle);

    /// <summary>Parses a number as people type it: 1,234.5, $12, -3, 12.5% (a fraction for percent columns).</summary>
    public static bool TryParseNumber(string? text, GridColumnKind kind, out double value)
    {
        value = double.NaN;
        if (text is null)
        {
            return false;
        }

        var s = text.Trim();
        if (s.Length == 0)
        {
            return true; // empty
        }

        var percent = false;
        var buf = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
        {
            if ((c >= '0' && c <= '9') || c == '.' || c == '-' || c == '+' || c == 'e' || c == 'E')
            {
                buf.Append(c);
            }
            else if (c == '%')
            {
                percent = true;
            }
            else if (c == ',' || c == ' ' || c == '$' || c == '€' || c == '£' || c == '¥' || c == ' ')
            {
                // grouping and currency symbols
            }
            else
            {
                return false;
            }
        }

        if (!double.TryParse(buf.ToString(), NumberStyles.Float, Inv, out var v) || double.IsInfinity(v))
        {
            return false;
        }

        // A percent column's editor shows 12.5 for 0.125, so what is typed is a percentage either way.
        value = kind == GridColumnKind.Percent || percent ? v / 100 : v;
        return true;
    }

    public static bool TryParseDate(string? text, out DateTime? value)
    {
        value = null;
        var s = text?.Trim() ?? "";
        if (s.Length == 0)
        {
            return true;
        }

        string[] formats = ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy/MM/dd", "d MMM yyyy", "MMM d, yyyy", "MMM d yyyy", "dd MMM yyyy"];
        if (DateTime.TryParseExact(s, formats, Inv, DateTimeStyles.None, out var d))
        {
            value = d;
            return true;
        }

        return false;
    }

    public static bool TryParseBool(string? text, out bool value)
    {
        var s = Fold(text?.Trim());
        switch (s)
        {
            case "true":
            case "yes":
            case "y":
            case "1":
            case "x":
            case "on":
                value = true;
                return true;
            case "false":
            case "no":
            case "n":
            case "0":
            case "":
            case "off":
                value = false;
                return true;
            default:
                value = false;
                return false;
        }
    }

    public static string Num(double v) => v.ToString("0.##", Inv);
}
