// Port of Blaizio.Ui/Components/ColorPicker's color model: ColorFormat, ColorPickerMode,
// ColorPickerSize, GradientType, ColorPaletteGroup, ColorMath, GradientValue, ImageFillFit and
// ImageFillValue. Pure logic, kept
// apart from the components in BzColorPicker.cs. Adapted to netstandard2.1 (no TrimEntries, no
// Enum.GetValues<T>, no [Description]: the labels are the Label() extensions at the end).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BlaizioNw.Ui;

/// <summary>The string format a <see cref="BzColorPicker"/> reads and writes its value in.</summary>
public enum ColorFormat
{
    /// <summary>Hex - <c>#2563eb</c>, or <c>#2563eb80</c> when alpha is below 1. The default.</summary>
    Hex,

    /// <summary>Modern rgb - <c>rgb(37 99 235)</c>, or <c>rgb(37 99 235 / 0.5)</c> with alpha.</summary>
    Rgb,

    /// <summary>Legacy rgba - <c>rgba(37, 99, 235, 0.5)</c>, alpha always written.</summary>
    Rgba,

    /// <summary>Modern hsl - <c>hsl(217 91% 60%)</c>, or with <c>/ alpha</c>.</summary>
    Hsl,

    /// <summary>Legacy hsla - <c>hsla(217, 91%, 60%, 0.5)</c>, alpha always written.</summary>
    Hsla,

    /// <summary>Hue-saturation-brightness (aka HSV, the design-tool space) - <c>hsb(217 84% 92%)</c>.</summary>
    Hsb,

    /// <summary>Hue-whiteness-blackness - <c>hwb(217 15% 8%)</c>.</summary>
    Hwb,

    /// <summary>Naive print separation - <c>device-cmyk(84% 58% 0% 8%)</c>.</summary>
    Cmyk,

    /// <summary>Perceptual lightness-chroma-hue - <c>oklch(0.55 0.19 262)</c>.</summary>
    Oklch,

    /// <summary>Perceptual Lab - <c>oklab(0.55 -0.02 -0.19)</c>.</summary>
    Oklab,
}

/// <summary>Which surface a <see cref="BzColorPicker"/> is editing on - and therefore what its <c>Value</c> holds.</summary>
public enum ColorPickerMode
{
    /// <summary>One color, picked off the saturation/value area; <c>Value</c> is a color string in the active <see cref="ColorFormat"/>. The default.</summary>
    Solid,

    /// <summary>A gradient; <c>Value</c> is the CSS paint, and the color parts edit the selected stop.</summary>
    Gradient,

    /// <summary>
    /// A picture: place it, rotate it and grade it (<see cref="BzColorImage"/>); <c>Value</c> is the
    /// CSS paint of the <see cref="ImageFillValue"/>, and a plain color handed in keeps the surface.
    /// </summary>
    Image,
}

/// <summary>How an <see cref="ImageFillValue"/> lays its bitmap into the box it paints.</summary>
public enum ImageFillFit
{
    /// <summary>Scale until the box is covered, cropping the overflow. The default.</summary>
    Fill,

    /// <summary>Scale until the whole image is visible, letterboxing the rest.</summary>
    Fit,

    /// <summary>Paint at the bitmap's own size, cropped by the box.</summary>
    Crop,

    /// <summary>Repeat from the top-start corner, each tile half the box wide.</summary>
    Tile,
}

/// <summary>Width preset of a <see cref="BzColorPicker"/>. Override freely via <c>Class</c>.</summary>
public enum ColorPickerSize
{
    /// <summary>224px wide.</summary>
    Sm,

    /// <summary>256px wide. The default.</summary>
    Default,

    /// <summary>288px wide.</summary>
    Lg,
}

/// <summary>The shape a <see cref="GradientValue"/> paints its stops along.</summary>
public enum GradientType
{
    /// <summary>A straight ramp along <see cref="GradientValue.Angle"/> - CSS <c>linear-gradient</c>. The default.</summary>
    Linear,

    /// <summary>Rings out from the centre - CSS <c>radial-gradient</c>. Ignores the angle.</summary>
    Radial,

    /// <summary>Sweeps around the centre from <see cref="GradientValue.Angle"/> - CSS <c>conic-gradient</c>.</summary>
    Angular,

    /// <summary>Square rings out from the centre. CSS has no diamond function, so it renders as four quadrant ramps composited into one <c>background-image</c> value. Ignores the angle.</summary>
    Diamond,
}

/// <summary>
/// One named row of a <see cref="BzColorPalette"/> - a label and the shades under it. Rows with the
/// same number of shades line up column by column, the way a design-system palette reads.
/// </summary>
/// <param name="Label">The row heading, e.g. <c>"Blue"</c>.</param>
/// <param name="Colors">The shades, light to dark - any parseable CSS color strings.</param>
public sealed record ColorPaletteGroup(string Label, IReadOnlyList<string> Colors);

/// <summary>
/// Color conversions and string round-tripping for the <see cref="BzColorPicker"/> family. The
/// picker's internal model is HSVA (hue 0-360, saturation/value/alpha 0-1) - the natural space of
/// the area-plus-sliders UI - and this converts to and from every supported CSS-facing format,
/// including the perceptual OKLab/OKLCH pair (Björn Ottosson's matrices over linear sRGB).
/// </summary>
public static class ColorMath
{
    // ---- HSV <-> RGB ----------------------------------------------------------------------------

    /// <summary>HSV to RGB bytes. Hue in degrees (wrapped), saturation and value in <c>[0, 1]</c>.</summary>
    public static (byte R, byte G, byte B) HsvToRgb(double h, double s, double v)
    {
        var (r, g, b) = HsvToRgbF(h, s, v);
        return (Byte(r), Byte(g), Byte(b));
    }

    /// <summary>HSV to sRGB in <c>[0, 1]</c>, unrounded - what the perceptual formats serialize from.</summary>
    public static (double R, double G, double B) HsvToRgbF(double h, double s, double v)
    {
        h = Wrap(h);
        s = Math.Clamp(s, 0, 1);
        v = Math.Clamp(v, 0, 1);

        var c = v * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = v - c;
        var (r, g, b) = (h / 60) switch
        {
            < 1 => (c, x, 0d),
            < 2 => (x, c, 0d),
            < 3 => (0d, c, x),
            < 4 => (0d, x, c),
            < 5 => (x, 0d, c),
            _ => (c, 0d, x),
        };
        return (r + m, g + m, b + m);
    }

    /// <summary>RGB bytes to HSV. A grey (s = 0) reports hue 0.</summary>
    public static (double H, double S, double V) RgbToHsv(byte r, byte g, byte b) =>
        RgbToHsv(r / 255.0, g / 255.0, b / 255.0);

    private static (double H, double S, double V) RgbToHsv(double rf, double gf, double bf)
    {
        var max = Math.Max(rf, Math.Max(gf, bf));
        var min = Math.Min(rf, Math.Min(gf, bf));
        var delta = max - min;

        var h = delta == 0 ? 0
            : max == rf ? 60 * ((gf - bf) / delta % 6)
            : max == gf ? 60 * ((bf - rf) / delta + 2)
            : 60 * ((rf - gf) / delta + 4);
        return (Wrap(h), max == 0 ? 0 : delta / max, max);
    }

    // ---- parsing --------------------------------------------------------------------------------

    /// <summary>
    /// Parse a color string into HSVA, auto-detecting the format. Accepts hex with or without the
    /// leading <c>#</c>, every function form the picker serializes - <c>rgb()</c>/<c>rgba()</c>,
    /// <c>hsl()</c>/<c>hsla()</c>, <c>hwb()</c>, <c>cmyk()</c>/<c>device-cmyk()</c>,
    /// <c>oklch()</c>, <c>oklab()</c> - in both comma and space syntaxes, and a bare
    /// <c>r g b</c> / <c>r, g, b(, a)</c> number list.
    /// </summary>
    public static bool TryParse(string? text, out double h, out double s, out double v, out double a)
    {
        (h, s, v, a) = (0, 0, 0, 1);
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim();

        if (text.StartsWith('#')) return TryParseHex(text[1..], ref h, ref s, ref v, ref a);

        var open = text.IndexOf('(');
        if (open > 0 && text.EndsWith(')'))
        {
            var fn = text[..open].Trim().ToLowerInvariant();
            var body = text[(open + 1)..^1];
            var parts = SplitComponents(body);
            // A word where a number belongs is not a color. The channel readers below take
            // whatever they cannot read as 0, which made rgb(a b c) parse as black.
            if (!Array.TrueForAll(parts, IsComponent)) return false;
            return fn switch
            {
                "rgb" or "rgba" => TryParseRgb(parts, ref h, ref s, ref v, ref a),
                "hsl" or "hsla" => TryParseHsl(parts, ref h, ref s, ref v, ref a),
                "hsb" or "hsv" => TryParseHsb(parts, ref h, ref s, ref v, ref a),
                "hwb" => TryParseHwb(parts, ref h, ref s, ref v, ref a),
                "cmyk" or "device-cmyk" => TryParseCmyk(parts, ref h, ref s, ref v, ref a),
                "oklch" => TryParseOklch(parts, ref h, ref s, ref v, ref a),
                "oklab" => TryParseOklab(parts, ref h, ref s, ref v, ref a),
                _ => false,
            };
        }

        // Bare hex ("ff8800", "f80") - hex digits only, at a hex length.
        if (text.Length is 3 or 4 or 6 or 8 && text.All(Uri.IsHexDigit))
            return TryParseHex(text, ref h, ref s, ref v, ref a);

        // Bare number list ("255 128 0", "255, 128, 0, 0.5") - read as rgb.
        var bare = SplitComponents(text);
        return bare.Length is 3 or 4 && bare.All(p => double.TryParse(
                p.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            && TryParseRgb(bare, ref h, ref s, ref v, ref a);
    }

    private static bool TryParseHex(string hex, ref double h, ref double s, ref double v, ref double a)
    {
        if (hex.Length is not (3 or 4 or 6 or 8) || !hex.All(Uri.IsHexDigit)) return false;
        if (hex.Length <= 4) // rgb / rgba shorthand - double each digit
            hex = string.Concat(hex.Select(c => $"{c}{c}"));

        byte Channel(int index) => byte.Parse(hex.AsSpan(index * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        (h, s, v) = RgbToHsv(Channel(0), Channel(1), Channel(2));
        a = hex.Length == 8 ? Channel(3) / 255.0 : 1;
        return true;
    }

    private static bool TryParseRgb(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        double Channel(string part) =>
            Math.Clamp(part.EndsWith('%') ? Number(part[..^1]) / 100 : Number(part) / 255, 0, 1);

        (h, s, v) = RgbToHsv(Channel(parts[0]), Channel(parts[1]), Channel(parts[2]));
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    private static bool TryParseHsl(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        var hue = Wrap(Number(parts[0].TrimEnd('d', 'e', 'g')));
        var sl = Math.Clamp(Number(parts[1].TrimEnd('%')) / 100, 0, 1);
        var l = Math.Clamp(Number(parts[2].TrimEnd('%')) / 100, 0, 1);

        // HSL to HSV: value is the cone top over this lightness; saturation re-derived around it.
        v = l + sl * Math.Min(l, 1 - l);
        s = v == 0 ? 0 : 2 * (1 - l / v);
        h = hue;
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    private static bool TryParseHsb(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        // HSB IS the picker's internal HSV - the channels map straight through.
        h = Wrap(Number(parts[0].TrimEnd('d', 'e', 'g')));
        s = Math.Clamp(Number(parts[1].TrimEnd('%')) / 100, 0, 1);
        v = Math.Clamp(Number(parts[2].TrimEnd('%')) / 100, 0, 1);
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    private static bool TryParseHwb(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        var hue = Wrap(Number(parts[0].TrimEnd('d', 'e', 'g')));
        var w = Math.Clamp(Number(parts[1].TrimEnd('%')) / 100, 0, 1);
        var blk = Math.Clamp(Number(parts[2].TrimEnd('%')) / 100, 0, 1);
        if (w + blk >= 1) // an achromatic hwb - the spec normalizes to grey
        {
            var grey = w / (w + blk);
            (h, s, v) = (hue, 0, grey);
        }
        else
        {
            v = 1 - blk;
            s = 1 - w / v;
            h = hue;
        }
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    private static bool TryParseCmyk(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (4 or 5)) return false;

        double Component(string part) =>
            Math.Clamp(part.EndsWith('%') ? Number(part[..^1]) / 100 : Number(part), 0, 1);

        var (c, m, y, k) = (Component(parts[0]), Component(parts[1]), Component(parts[2]), Component(parts[3]));
        (h, s, v) = RgbToHsv((1 - c) * (1 - k), (1 - m) * (1 - k), (1 - y) * (1 - k));
        a = parts.Length == 5 ? ParseAlpha(parts[4]) : 1;
        return true;
    }

    private static bool TryParseOklch(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        var l = parts[0].EndsWith('%') ? Number(parts[0][..^1]) / 100 : Number(parts[0]);
        var c = parts[1].EndsWith('%') ? Number(parts[1][..^1]) / 100 * 0.4 : Number(parts[1]); // 100% = 0.4
        var hue = Wrap(Number(parts[2].TrimEnd('d', 'e', 'g'))) * Math.PI / 180;

        (h, s, v) = OklabToHsv(l, c * Math.Cos(hue), c * Math.Sin(hue));
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    private static bool TryParseOklab(string[] parts, ref double h, ref double s, ref double v, ref double a)
    {
        if (parts.Length is not (3 or 4)) return false;

        var l = parts[0].EndsWith('%') ? Number(parts[0][..^1]) / 100 : Number(parts[0]);
        double Axis(string part) => part.EndsWith('%') ? Number(part[..^1]) / 100 * 0.4 : Number(part); // 100% = ±0.4

        (h, s, v) = OklabToHsv(l, Axis(parts[1]), Axis(parts[2]));
        a = parts.Length == 4 ? ParseAlpha(parts[3]) : 1;
        return true;
    }

    // ---- serialization --------------------------------------------------------------------------

    /// <summary>Serialize HSVA in the given <paramref name="format"/>. Alpha is omitted where the format allows, when 1.</summary>
    public static string Format(double h, double s, double v, double a, ColorFormat format)
    {
        a = Math.Clamp(a, 0, 1);
        var (r, g, b) = HsvToRgb(h, s, v);
        return format switch
        {
            ColorFormat.Rgb => a < 1 ? $"rgb({r} {g} {b} / {Num(a)})" : $"rgb({r} {g} {b})",
            ColorFormat.Rgba => $"rgba({r}, {g}, {b}, {Num(a)})",
            ColorFormat.Hsl => FormatHsl(h, s, v, a, legacy: false),
            ColorFormat.Hsla => FormatHsl(h, s, v, a, legacy: true),
            ColorFormat.Hsb => FormatHsb(h, s, v, a),
            ColorFormat.Hwb => FormatHwb(h, s, v, a),
            ColorFormat.Cmyk => FormatCmyk(r, g, b, a),
            // The perceptual formats serialize from the UNROUNDED channels: 8-bit rgb would quantize
            // oklch's lightness and chroma into visible steps (0.7 coming back as 0.693).
            ColorFormat.Oklch => FormatOklch(HsvToRgbF(h, s, v), a),
            ColorFormat.Oklab => FormatOklab(HsvToRgbF(h, s, v), a),
            _ => a < 1 ? $"#{r:x2}{g:x2}{b:x2}{Byte(a):x2}" : $"#{r:x2}{g:x2}{b:x2}",
        };
    }

    /// <summary>
    /// The perceptual format a string is written in - <c>oklch()</c> or <c>oklab()</c> - or null for
    /// everything else. These two can address colors outside the sRGB gamut, so the picker keeps the
    /// source text of a value in one of them and hands it back untouched while the model still
    /// matches (see <c>BzColorPicker.Serialize</c>); every other format round-trips through 8-bit
    /// sRGB losslessly and needs no such memory.
    /// </summary>
    public static ColorFormat? PerceptualFormat(string? text)
    {
        var trimmed = text?.TrimStart();
        if (trimmed is null) return null;
        if (trimmed.StartsWith("oklch(", StringComparison.OrdinalIgnoreCase)) return ColorFormat.Oklch;
        if (trimmed.StartsWith("oklab(", StringComparison.OrdinalIgnoreCase)) return ColorFormat.Oklab;
        return null;
    }

    /// <summary>True when two color strings parse to the same 8-bit RGBA - the swatch-selected test.</summary>
    public static bool AreEqual(string? left, string? right)
    {
        if (!TryParse(left, out var h1, out var s1, out var v1, out var a1)) return false;
        if (!TryParse(right, out var h2, out var s2, out var v2, out var a2)) return false;
        return HsvToRgb(h1, s1, v1) == HsvToRgb(h2, s2, v2) && Byte(a1) == Byte(a2);
    }

    private static string FormatHsl(double h, double s, double v, double a, bool legacy)
    {
        // HSV to HSL: same hue; lightness sits mid-cone, saturation re-derived around it.
        var l = v * (1 - s / 2);
        var sl = l is 0 or 1 ? 0 : (v - l) / Math.Min(l, 1 - l);
        if (legacy)
            return $"hsla({Num(Wrap(h))}, {Num(sl * 100)}%, {Num(l * 100)}%, {Num(a)})";
        var head = $"hsl({Num(Wrap(h))} {Num(sl * 100)}% {Num(l * 100)}%";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    private static string FormatHsb(double h, double s, double v, double a)
    {
        var head = $"hsb({Num(Wrap(h))} {Num(Math.Clamp(s, 0, 1) * 100)}% {Num(Math.Clamp(v, 0, 1) * 100)}%";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    private static string FormatHwb(double h, double s, double v, double a)
    {
        var w = (1 - s) * v;
        var blk = 1 - v;
        var head = $"hwb({Num(Wrap(h))} {Num(w * 100)}% {Num(blk * 100)}%";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    private static string FormatCmyk(byte r, byte g, byte b, double a)
    {
        var (rf, gf, bf) = (r / 255.0, g / 255.0, b / 255.0);
        var k = 1 - Math.Max(rf, Math.Max(gf, bf));
        var (c, m, y) = k >= 1 ? (0d, 0d, 0d)
            : ((1 - rf - k) / (1 - k), (1 - gf - k) / (1 - k), (1 - bf - k) / (1 - k));
        var head = $"device-cmyk({Num(c * 100)}% {Num(m * 100)}% {Num(y * 100)}% {Num(k * 100)}%";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    private static string FormatOklch((double R, double G, double B) rgb, double a)
    {
        var (l, la, lb) = RgbToOklab(rgb.R, rgb.G, rgb.B);
        var c = Math.Sqrt(la * la + lb * lb);
        var hue = c < 0.0002 ? 0 : Wrap(Math.Atan2(lb, la) * 180 / Math.PI);
        var head = $"oklch({Num3(l)} {Num3(c)} {Num(hue)}";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    private static string FormatOklab((double R, double G, double B) rgb, double a)
    {
        var (l, la, lb) = RgbToOklab(rgb.R, rgb.G, rgb.B);
        var head = $"oklab({Num3(l)} {Num3(la)} {Num3(lb)}";
        return a < 1 ? $"{head} / {Num(a)})" : $"{head})";
    }

    // ---- OKLab (Björn Ottosson's sRGB matrices) -------------------------------------------------

    private static (double L, double A, double B) RgbToOklab(double r, double g, double b)
    {
        var (lr, lg, lb) = (SrgbToLinear(r), SrgbToLinear(g), SrgbToLinear(b));

        var l = Math.Cbrt(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb);
        var m = Math.Cbrt(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb);
        var s = Math.Cbrt(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb);

        return (
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static (double H, double S, double V) OklabToHsv(double lab, double a, double b)
    {
        var l = Math.Pow(lab + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(lab - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(lab - 0.0894841775 * a - 1.2914855480 * b, 3);

        var lr = +4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        var lg = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        var lb = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;

        // Clamp into the sRGB gamut - an out-of-gamut oklch pick lands on the nearest channel edge.
        return RgbToHsv(
            Math.Clamp(LinearToSrgb(lr), 0, 1),
            Math.Clamp(LinearToSrgb(lg), 0, 1),
            Math.Clamp(LinearToSrgb(lb), 0, 1));
    }

    private static double SrgbToLinear(double c) =>
        c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static double LinearToSrgb(double c) =>
        c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(Math.Max(c, 0), 1 / 2.4) - 0.055;

    // ---- shared bits ----------------------------------------------------------------------------

    // "r, g, b, a" and "r g b / a" both flatten to bare components.
    private static string[] SplitComponents(string body) =>
        body.Replace("/", " ").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim()).Where(part => part.Length > 0).ToArray();

    // What a color function may hold between its brackets: a number, a percentage, a hue in
    // degrees, or "none" (CSS for a component that is missing, which reads as 0 here).
    private static bool IsComponent(string part)
    {
        if (part.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        var number = part.EndsWith('%') ? part[..^1]
            : part.EndsWith("deg", StringComparison.Ordinal) ? part[..^3]
            : part;
        return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private static double ParseAlpha(string part) =>
        Math.Clamp(part.EndsWith('%') ? Number(part[..^1]) / 100 : Number(part), 0, 1);

    private static double Number(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static byte Byte(double fraction) => (byte)Math.Clamp(Math.Round(fraction * 255), 0, 255);

    private static double Wrap(double hue)
    {
        hue %= 360;
        return hue < 0 ? hue + 360 : hue;
    }

    private static string Num(double value) => Rounded(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static string Num3(double value) => Rounded(value, 3).ToString("0.###", CultureInfo.InvariantCulture);

    // A value that rounds to zero from below is negative zero, which is written "-0".
    private static double Rounded(double value, int digits)
    {
        var rounded = Math.Round(value, digits);
        return rounded == 0 ? 0 : rounded;
    }
}

/// <summary>One stop of a <see cref="GradientValue"/>.</summary>
/// <param name="Color">The stop color - any string <see cref="ColorMath"/> can parse.</param>
/// <param name="Position">Where it sits along the ramp, <c>0</c>-<c>1</c>.</param>
public sealed record GradientStop(string Color, double Position);

/// <summary>
/// The gradient a <see cref="BzColorPicker"/> edits in <see cref="ColorPickerMode.Gradient"/>: a
/// shape, an angle and an ordered stop list. <see cref="ToCss"/> renders it as a CSS paint (what
/// the picker's <c>Value</c> carries in gradient mode) and <see cref="TryParse"/> reads one back,
/// so <c>@bind-Value</c> round-trips.
/// </summary>
/// <remarks>
/// Assign the string to the <c>background</c> shorthand. <see cref="GradientType.Diamond"/> has no
/// CSS function of its own - it renders as four quadrant ramps, each carrying its own position and
/// size, which only the shorthand accepts. Every other shape is a single gradient function and
/// works anywhere a <c>&lt;image&gt;</c> does, <c>background-image</c> included.
/// </remarks>
/// <param name="Type">The shape. Defaults to <see cref="GradientType.Linear"/>.</param>
/// <param name="Angle">Ramp direction in degrees, for <see cref="GradientType.Linear"/> and <see cref="GradientType.Angular"/>. <c>180</c> is the CSS default (top to bottom).</param>
/// <param name="Stops">The stops, sorted by position. Always at least two.</param>
public sealed record GradientValue(
    GradientType Type,
    double Angle,
    IReadOnlyList<GradientStop> Stops)
{
    /// <summary>The CSS default direction - top to bottom.</summary>
    public const double DefaultAngle = 180;

    /// <summary>A two-stop linear ramp from <paramref name="color"/> to its transparent self.</summary>
    public static GradientValue FromColor(string color)
    {
        var transparent = ColorMath.TryParse(color, out var h, out var s, out var v, out _)
            ? ColorMath.Format(h, s, v, 0, ColorFormat.Hex)
            : "#00000000";
        return new(GradientType.Linear, DefaultAngle, [new(color, 0), new(transparent, 1)]);
    }

    /// <summary>The stops sorted by position - the order every renderer and editor sees.</summary>
    public IReadOnlyList<GradientStop> Sorted => [.. Stops.OrderBy(stop => stop.Position)];

    /// <summary>This gradient with one stop's color replaced.</summary>
    public GradientValue WithStopColor(int index, string color) =>
        index < 0 || index >= Stops.Count
            ? this
            : this with { Stops = [.. Stops.Select((stop, i) => i == index ? stop with { Color = color } : stop)] };

    /// <summary>This gradient with one stop moved along the ramp (clamped to <c>0</c>-<c>1</c>).</summary>
    public GradientValue WithStopPosition(int index, double position) =>
        index < 0 || index >= Stops.Count
            ? this
            : this with
            {
                Stops = [.. Stops.Select((stop, i) => i == index ? stop with { Position = Math.Clamp(position, 0, 1) } : stop)],
            };

    /// <summary>This gradient with a stop inserted at <paramref name="position"/>, colored by sampling the ramp there.</summary>
    public GradientValue WithStopAdded(double position, out int index)
    {
        position = Math.Clamp(position, 0, 1);
        var color = ColorAt(position);
        var stops = new List<GradientStop>(Stops);
        index = stops.FindIndex(stop => stop.Position > position);
        if (index < 0) index = stops.Count;
        stops.Insert(index, new(color, position));
        return this with { Stops = stops };
    }

    /// <summary>This gradient without one stop. Two stops is the floor - removing below it is a no-op.</summary>
    public GradientValue WithStopRemoved(int index) =>
        Stops.Count <= 2 || index < 0 || index >= Stops.Count
            ? this
            : this with { Stops = [.. Stops.Where((_, i) => i != index)] };

    /// <summary>The ramp color at <paramref name="position"/>, interpolated in sRGB like the browser does.</summary>
    public string ColorAt(double position)
    {
        var sorted = Sorted;
        if (sorted.Count == 0) return "#000000";

        var lower = sorted[0];
        var upper = sorted[^1];
        foreach (var stop in sorted)
        {
            if (stop.Position <= position) lower = stop;
            if (stop.Position >= position) { upper = stop; break; }
        }

        if (!ColorMath.TryParse(lower.Color, out var h1, out var s1, out var v1, out var a1)) return lower.Color;
        if (!ColorMath.TryParse(upper.Color, out var h2, out var s2, out var v2, out var a2)) return lower.Color;

        var span = upper.Position - lower.Position;
        var t = span <= 0 ? 0 : Math.Clamp((position - lower.Position) / span, 0, 1);

        // Mix through RGB, not HSV: that is what the browser paints between two stops.
        var (r1, g1, b1) = ColorMath.HsvToRgb(h1, s1, v1);
        var (r2, g2, b2) = ColorMath.HsvToRgb(h2, s2, v2);
        var (h, s, v) = ColorMath.RgbToHsv(
            (byte)Math.Round(r1 + (r2 - r1) * t),
            (byte)Math.Round(g1 + (g2 - g1) * t),
            (byte)Math.Round(b1 + (b2 - b1) * t));
        return ColorMath.Format(h, s, v, a1 + (a2 - a1) * t, ColorFormat.Hex);
    }

    /// <summary>The CSS paint for this gradient - what the picker's <c>Value</c> holds in gradient mode.</summary>
    public string ToCss()
    {
        var stops = string.Join(", ", Sorted.Select(stop => $"{Paintable(stop.Color)} {Percent(stop.Position)}"));
        return Type switch
        {
            GradientType.Radial => $"radial-gradient(circle at center, {stops})",
            GradientType.Angular => $"conic-gradient(from {Degrees(Angle)} at center, {stops})",
            GradientType.Diamond => string.Join(", ", DiamondCorners.Select(corner =>
                $"linear-gradient(to {corner.Direction}, {stops}) {corner.Origin} / 50% 50% no-repeat")),
            _ => $"linear-gradient({Degrees(Angle)}, {stops})",
        };
    }

    /// <summary>A paint that previews the ramp itself, ignoring shape and angle - for the stop bar.</summary>
    public string ToRampCss() =>
        $"linear-gradient(to right, {string.Join(", ", Sorted.Select(stop => $"{Paintable(stop.Color)} {Percent(stop.Position)}"))})";

    // A stop keeps the picker's format, and two of the formats are not CSS a browser paints:
    // hsb() is not a CSS function at all and device-cmyk() has no browser support. One such stop
    // makes the whole gradient invalid, so those are written as rgb() in the paint. The stop
    // itself is untouched, so the picker still shows it in its own format.
    private static string Paintable(string color) =>
        (color.StartsWith("hsb", StringComparison.OrdinalIgnoreCase) || color.StartsWith("device-cmyk", StringComparison.OrdinalIgnoreCase))
        && ColorMath.TryParse(color, out var h, out var s, out var v, out var a)
            ? ColorMath.Format(h, s, v, a, ColorFormat.Rgb)
            : color;

    /// <inheritdoc cref="ToCss"/>
    public override string ToString() => ToCss();

    // The four quadrants of the diamond: each ramp runs from the element's centre out to its corner.
    private static readonly (string Direction, string Origin)[] DiamondCorners =
    [
        ("top left", "left top"),
        ("top right", "right top"),
        ("bottom left", "left bottom"),
        ("bottom right", "right bottom"),
    ];

    // ---- parsing ------------------------------------------------------------------------------

    /// <summary>
    /// Read a CSS gradient back into the model. Accepts what <see cref="ToCss"/> writes plus the
    /// usual hand-written forms: <c>linear-gradient</c> with an angle or a <c>to &lt;side&gt;</c>
    /// keyword, <c>radial-gradient</c>/<c>conic-gradient</c> with or without a shape/position
    /// prelude, and stops with or without explicit positions.
    /// </summary>
    public static bool TryParse(string? text, out GradientValue gradient)
    {
        gradient = FromColor("#000000");
        if (string.IsNullOrWhiteSpace(text)) return false;

        var trimmed = text.Trim();
        var layers = SplitTopLevel(trimmed, ',');

        // The diamond's four quadrant layers all carry the same stop list - read the first one.
        if (layers.Count == 4 && layers.All(layer => layer.Contains("linear-gradient(", StringComparison.OrdinalIgnoreCase))
            && layers.All(layer => layer.Contains("50%", StringComparison.Ordinal)))
        {
            var first = layers[0];
            var open = first.IndexOf('(');
            var close = MatchingParen(first, open);
            if (open < 0 || close < 0 || !TryParseStops(first[(open + 1)..close], skipPrelude: true, out var corners))
                return false;
            gradient = new(GradientType.Diamond, DefaultAngle, corners);
            return true;
        }

        var (type, prefix) = trimmed switch
        {
            _ when trimmed.StartsWith("linear-gradient(", StringComparison.OrdinalIgnoreCase) => (GradientType.Linear, "linear-gradient("),
            _ when trimmed.StartsWith("radial-gradient(", StringComparison.OrdinalIgnoreCase) => (GradientType.Radial, "radial-gradient("),
            _ when trimmed.StartsWith("conic-gradient(", StringComparison.OrdinalIgnoreCase) => (GradientType.Angular, "conic-gradient("),
            _ => (GradientType.Linear, ""),
        };
        if (prefix.Length == 0) return false;

        var body = trimmed[(prefix.Length - 1)..];
        var end = MatchingParen(body, 0);
        if (end < 0) return false;

        var inner = body[1..end];
        var angle = type == GradientType.Radial ? DefaultAngle : AngleOf(inner, type);
        if (!TryParseStops(inner, skipPrelude: true, out var stops)) return false;

        gradient = new(type, angle, stops);
        return true;
    }

    // The prelude is the leading direction/shape argument, when the first comma-separated part
    // carries no color: "45deg", "to right", "from 90deg at center", "circle at center".
    private static bool TryParseStops(string inner, bool skipPrelude, out IReadOnlyList<GradientStop> stops)
    {
        var parts = SplitTopLevel(inner, ',');
        if (skipPrelude && parts.Count > 0 && IsPrelude(parts[0]))
            parts.RemoveAt(0);

        var parsed = new List<GradientStop>();
        foreach (var part in parts)
        {
            if (!TryParseStop(part, parsed.Count, parts.Count, out var stop)) continue;
            parsed.Add(stop);
        }

        // A gradient needs two ends; anything less is not something the editor can drive.
        if (parsed.Count < 2)
        {
            stops = [];
            return false;
        }

        stops = [.. parsed.OrderBy(stop => stop.Position)];
        return true;
    }

    private static bool IsPrelude(string part)
    {
        var text = part.Trim();
        if (text.StartsWith("to ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("from ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("at ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("circle", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("ellipse", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("in ", StringComparison.OrdinalIgnoreCase))
            return true;
        // A bare angle: "45deg", "0.25turn", ".5rad".
        return TryParseAngle(text, out _);
    }

    private static bool TryParseStop(string part, int index, int count, out GradientStop stop)
    {
        stop = new("#000000", 0);
        var text = part.Trim();
        if (text.Length == 0) return false;

        // The position is the trailing token, when it is a percentage or a bare fraction.
        var space = LastTopLevelSpace(text);
        double? position = null;
        if (space > 0)
        {
            var tail = text[(space + 1)..].Trim();
            if (tail.EndsWith('%') && double.TryParse(tail[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent))
            {
                position = percent / 100;
                text = text[..space].Trim();
            }
            else if (double.TryParse(tail, NumberStyles.Float, CultureInfo.InvariantCulture, out var fraction))
            {
                position = fraction;
                text = text[..space].Trim();
            }
        }

        if (!ColorMath.TryParse(text, out _, out _, out _, out _)) return false;

        // No explicit position: spread the stop evenly, the way CSS does.
        var spread = count > 1 ? (double)index / (count - 1) : 0;
        stop = new(text, Math.Clamp(position ?? spread, 0, 1));
        return true;
    }

    private static double AngleOf(string inner, GradientType type)
    {
        var parts = SplitTopLevel(inner, ',');
        if (parts.Count == 0) return DefaultAngle;
        var prelude = parts[0].Trim();

        if (type == GradientType.Angular)
        {
            var from = prelude.IndexOf("from ", StringComparison.OrdinalIgnoreCase);
            if (from < 0) return 0; // conic's own default is 0deg (12 o'clock)
            var rest = prelude[(from + 5)..].Trim();
            var at = rest.IndexOf(" at ", StringComparison.OrdinalIgnoreCase);
            if (at >= 0) rest = rest[..at];
            return TryParseAngle(rest.Trim(), out var conic) ? conic : 0;
        }

        if (TryParseAngle(prelude, out var angle)) return angle;

        // The `to <side>` keywords, as their equivalent angles.
        return (prelude.StartsWith("to ", StringComparison.OrdinalIgnoreCase) ? prelude.Substring(3) : prelude).Trim().ToLowerInvariant() switch
        {
            "top" => 0,
            "right" => 90,
            "bottom" => 180,
            "left" => 270,
            "top right" or "right top" => 45,
            "bottom right" or "right bottom" => 135,
            "bottom left" or "left bottom" => 225,
            "top left" or "left top" => 315,
            _ => DefaultAngle,
        };
    }

    private static bool TryParseAngle(string text, out double degrees)
    {
        degrees = 0;
        var (suffix, scale) = text switch
        {
            _ when text.EndsWith("deg", StringComparison.OrdinalIgnoreCase) => ("deg", 1d),
            _ when text.EndsWith("turn", StringComparison.OrdinalIgnoreCase) => ("turn", 360d),
            // "grad" before "rad": every grad value also ends in "rad".
            _ when text.EndsWith("grad", StringComparison.OrdinalIgnoreCase) => ("grad", 0.9),
            _ when text.EndsWith("rad", StringComparison.OrdinalIgnoreCase) => ("rad", 180 / Math.PI),
            _ => ("", 0d),
        };
        if (suffix.Length == 0) return false;
        if (!double.TryParse(text[..^suffix.Length].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var raw))
            return false;
        degrees = raw * scale;
        return true;
    }

    // ---- text helpers -------------------------------------------------------------------------

    /// <summary>Split on a separator that is not inside parentheses - <c>rgb(1, 2, 3)</c> stays whole.</summary>
    private static List<string> SplitTopLevel(string text, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var buffer = new StringBuilder();
        foreach (var ch in text)
        {
            if (ch == '(') depth++;
            else if (ch == ')') depth--;
            if (ch == separator && depth == 0)
            {
                parts.Add(buffer.ToString().Trim());
                buffer.Clear();
                continue;
            }
            buffer.Append(ch);
        }
        if (buffer.Length > 0) parts.Add(buffer.ToString().Trim());
        return [.. parts.Where(part => part.Length > 0)];
    }

    private static int LastTopLevelSpace(string text)
    {
        var depth = 0;
        var last = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')') depth--;
            else if (text[i] == ' ' && depth == 0) last = i;
        }
        return last;
    }

    private static int MatchingParen(string text, int open)
    {
        if (open < 0 || open >= text.Length || text[open] != '(') return -1;
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')' && --depth == 0) return i;
        }
        return -1;
    }

    private static string Percent(double position) =>
        Math.Round(position * 100, 2).ToString(CultureInfo.InvariantCulture) + "%";

    private static string Degrees(double angle) =>
        Math.Round(angle, 2).ToString(CultureInfo.InvariantCulture) + "deg";
}

/// <summary>The labels the picker shows for its enums (upstream's <c>[Description]</c> values).</summary>
public static class ColorPickerLabels
{
    /// <summary>Every format, in dropdown order.</summary>
    public static readonly ColorFormat[] Formats =
    [
        ColorFormat.Hex, ColorFormat.Rgb, ColorFormat.Rgba, ColorFormat.Hsl, ColorFormat.Hsla,
        ColorFormat.Hsb, ColorFormat.Hwb, ColorFormat.Cmyk, ColorFormat.Oklch, ColorFormat.Oklab,
    ];

    /// <summary>Every gradient shape, in dropdown order.</summary>
    public static readonly GradientType[] GradientTypes =
        [GradientType.Linear, GradientType.Radial, GradientType.Angular, GradientType.Diamond];

    public static string Label(this ColorFormat format) => format switch
    {
        ColorFormat.Rgb => "RGB",
        ColorFormat.Rgba => "RGBA",
        ColorFormat.Hsl => "HSL",
        ColorFormat.Hsla => "HSLA",
        ColorFormat.Hsb => "HSB",
        ColorFormat.Hwb => "HWB",
        ColorFormat.Cmyk => "CMYK",
        ColorFormat.Oklch => "OKLCH",
        ColorFormat.Oklab => "OKLab",
        _ => "HEX",
    };

    public static string Label(this ColorPickerMode mode) => mode switch
    {
        ColorPickerMode.Gradient => "Gradient",
        ColorPickerMode.Image => "Image",
        _ => "Solid",
    };

    public static string Label(this ImageFillFit fit) => fit.ToString();

    /// <summary>Every image fit, in dropdown order.</summary>
    public static readonly ImageFillFit[] ImageFits = [ImageFillFit.Fill, ImageFillFit.Fit, ImageFillFit.Crop, ImageFillFit.Tile];

    public static string Label(this GradientType type) => type.ToString();

    /// <summary>The <c>data-size</c> value of a picker size.</summary>
    public static string Attribute(this ColorPickerSize size) => size switch
    {
        ColorPickerSize.Sm => "sm",
        ColorPickerSize.Lg => "lg",
        _ => "md",
    };
}
