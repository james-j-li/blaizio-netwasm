using System;
using System.Globalization;
using System.Text;
using Net.Codecrete.QrCodeGenerator;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum QrCodeErrorCorrection { Low, Medium, Quartile, High }

public enum QrCodeSize { Sm, Default, Lg, Xl }

public enum QrCodeModuleStyle { Square, Rounded, Dots, Diamond }

public enum QrCodeEyeStyle { Square, Rounded, Circle }

/// <summary>
/// Encodes <see cref="Value"/> as an SVG QR symbol: no script, no raster. Encoding is
/// Net.Codecrete.QrCodeGenerator's; this draws it: module and eye shapes, a colour or a two-stop
/// gradient, the quiet zone, and a centre image or content with the modules beneath cleared so
/// the symbol still scans. A value that changes redraws the symbol.
/// </summary>
public sealed class BzQrCode : Component
{
    public Prop<string?> Value { get; set; }

    public QrCodeErrorCorrection ErrorCorrection { get; set; } = QrCodeErrorCorrection.Medium;

    public QrCodeSize Size { get; set; } = QrCodeSize.Default;

    public QrCodeModuleStyle ModuleStyle { get; set; } = QrCodeModuleStyle.Square;

    public QrCodeEyeStyle EyeStyle { get; set; } = QrCodeEyeStyle.Square;

    /// <summary>The modules' colour; <c>currentColor</c> unless set.</summary>
    public string? Foreground { get; set; }

    /// <summary>A second colour: the modules get a linear gradient from <see cref="Foreground"/> to this.</summary>
    public string? ForegroundEnd { get; set; }

    /// <summary>The gradient's direction in degrees.</summary>
    public double GradientAngle { get; set; } = 45;

    public string? Background { get; set; }

    /// <summary>The finder patterns' colour, when it differs from the modules'.</summary>
    public string? EyeColor { get; set; }

    /// <summary>The margin, in modules.</summary>
    public int QuietZone { get; set; } = 2;

    /// <summary>An image drawn in the centre (a logo).</summary>
    public string? ImageSrc { get; set; }

    /// <summary>Content laid over the centre instead of an image.</summary>
    public Slot? CenterContent { get; set; }

    /// <summary>The centre's share of the side, clamped to 0.05 to 0.5.</summary>
    public double CenterScale { get; set; } = 0.22;

    /// <summary>Clears the modules under the centre image or content.</summary>
    public bool Excavate { get; set; } = true;

    public string Label { get; set; } = "QR code";

    private const double ExcavatePad = 0.4;

    internal const string BaseClasses = "bz-qr-code relative inline-flex shrink-0 select-none overflow-hidden";

    internal static string SizeClasses(QrCodeSize size) => size switch
    {
        QrCodeSize.Sm => "bz-qr-code-size-sm",
        QrCodeSize.Lg => "bz-qr-code-size-lg",
        QrCodeSize.Xl => "bz-qr-code-size-xl",
        _ => "bz-qr-code-size-md",
    };

    internal static string SizeAttr(QrCodeSize size) => size switch
    {
        QrCodeSize.Sm => "sm",
        QrCodeSize.Lg => "lg",
        QrCodeSize.Xl => "xl",
        _ => "md",
    };

    protected override Node Build()
    {
        var value = Value;
        var gradientId = UseId("bzqr");
        return Div(
            Attr("data-slot", "qr-code"),
            Attr("data-size", SizeAttr(Size)),
            Attr("data-module-style", BzButton.Kebab(ModuleStyle)),
            Attr("data-eye-style", BzButton.Kebab(EyeStyle)),
            Primitive.Splat(Attributes, Tw.Merge(BaseClasses, SizeClasses(Size))),
            // Keyed by the value: a new value draws a new symbol.
            Each(() => new[] { value.Value }, v => v ?? "\u0000", v => Draw(v, gradientId)));
    }

    private Node Draw(string? value, string gradientId)
    {
        if (value is null)
        {
            return Contents.Of([], null);
        }

        QrCode qr;
        try
        {
            qr = QrCode.EncodeText(value, ErrorCorrection switch
            {
                QrCodeErrorCorrection.Low => QrCode.Ecc.Low,
                QrCodeErrorCorrection.Quartile => QrCode.Ecc.Quartile,
                QrCodeErrorCorrection.High => QrCode.Ecc.High,
                _ => QrCode.Ecc.Medium,
            });
        }
        catch (DataTooLongException)
        {
            return Div(Class("text-muted-foreground flex size-full items-center justify-center p-3 text-center text-xs"),
                Attr("role", "img"), Attr("aria-label", Label), Text("Value too long for a QR code"));
        }

        var n = qr.Size;
        var q = Math.Max(0, QuietZone);
        double total = n + 2 * q;
        var centerFraction = Math.Clamp(CenterScale, 0.05, 0.5);
        var centerSide = centerFraction * total;
        var centerPos = (total - centerSide) / 2;
        var excavate = Excavate && (ImageSrc is not null || CenterContent is not null);
        var lo = centerPos - ExcavatePad;
        var hi = centerPos + centerSide + ExcavatePad;

        var sb = new StringBuilder();
        for (var y = 0; y < n; y++)
        {
            for (var x = 0; x < n; x++)
            {
                if (!qr.GetModule(x, y) || InEye(x, y, n))
                {
                    continue;
                }

                double px = x + q, py = y + q;
                if (excavate && px + 1 > lo && px < hi && py + 1 > lo && py < hi)
                {
                    continue;
                }

                AppendModule(sb, px, py);
            }
        }

        var modules = sb.ToString();
        sb.Clear();
        AppendEye(sb, q, q);
        AppendEye(sb, q + n - 7, q);
        AppendEye(sb, q, q + n - 7);
        var eyes = sb.ToString();

        var fill = ForegroundEnd is not null ? "url(#" + gradientId + ")" : Foreground ?? "currentColor";
        // Anti-aliasing greys the shared edges of adjacent squares; crisp edges would jag curves.
        var crisp = ModuleStyle == QrCodeModuleStyle.Square && EyeStyle == QrCodeEyeStyle.Square;
        Content gradient = Spread();
        if (ForegroundEnd is not null)
        {
            var rad = GradientAngle * Math.PI / 180;
            var dx = Math.Cos(rad) / 2;
            var dy = Math.Sin(rad) / 2;
            gradient = SvgEl("defs", SvgEl("linearGradient",
                Attr("id", gradientId),
                Attr("x1", F(0.5 - dx)), Attr("y1", F(0.5 - dy)), Attr("x2", F(0.5 + dx)), Attr("y2", F(0.5 + dy)),
                SvgEl("stop", Attr("offset", "0"), Attr("stop-color", Foreground ?? "currentColor")),
                SvgEl("stop", Attr("offset", "1"), Attr("stop-color", ForegroundEnd))));
        }

        var svg = SvgEl("svg",
            Attr("class", "block size-full"),
            Attr("viewBox", "0 0 " + F(total) + " " + F(total)),
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("role", "img"),
            Attr("aria-label", Label),
            crisp ? Attr("shape-rendering", "crispEdges") : Spread(),
            SvgEl("title", Text(Label)),
            gradient,
            Background is null ? Spread() : SvgEl("rect", Attr("x", "0"), Attr("y", "0"), Attr("width", F(total)), Attr("height", F(total)), Attr("fill", Background)),
            SvgEl("path", Attr("d", modules), Attr("fill", fill)),
            SvgEl("path", Attr("d", eyes), Attr("fill", EyeColor ?? fill), Attr("fill-rule", "evenodd")),
            ImageSrc is null
                ? Spread()
                : SvgEl("image", Attr("href", ImageSrc), Attr("x", F(centerPos)), Attr("y", F(centerPos)),
                    Attr("width", F(centerSide)), Attr("height", F(centerSide)), Attr("preserveAspectRatio", "xMidYMid meet")));

        if (CenterContent is null)
        {
            return svg;
        }

        var pct = F(centerFraction * 100);
        return Contents.Of([], new Slot(() => new Content[]
        {
            svg,
            Div(Class("pointer-events-none absolute inset-0 flex items-center justify-center"), Attr("aria-hidden", "true"),
                Div(Class("flex items-center justify-center"), Style("width:" + pct + "%;height:" + pct + "%"), CenterContent)),
        }));
    }

    // The three finder patterns are drawn as "eyes", so the module loop skips their zones.
    private static bool InEye(int x, int y, int n) =>
        (x < 7 && y < 7) || (x >= n - 7 && y < 7) || (x < 7 && y >= n - 7);

    private void AppendModule(StringBuilder sb, double x, double y)
    {
        switch (ModuleStyle)
        {
            case QrCodeModuleStyle.Rounded:
                RoundedRect(sb, x, y, 1, 1, 0.3);
                break;
            case QrCodeModuleStyle.Dots:
                Circle(sb, x + 0.5, y + 0.5, 0.45);
                break;
            case QrCodeModuleStyle.Diamond:
                sb.Append($"M{F(x + 0.5)} {F(y)}L{F(x + 1)} {F(y + 0.5)}L{F(x + 0.5)} {F(y + 1)}L{F(x)} {F(y + 0.5)}Z");
                break;
            default:
                sb.Append($"M{F(x)} {F(y)}h1v1h-1z");
                break;
        }
    }

    // Frame, hole and pupil in ONE evenodd path.
    private void AppendEye(StringBuilder sb, double x, double y)
    {
        switch (EyeStyle)
        {
            case QrCodeEyeStyle.Rounded:
                RoundedRect(sb, x, y, 7, 7, 2.2);
                RoundedRect(sb, x + 1, y + 1, 5, 5, 1.4);
                RoundedRect(sb, x + 2, y + 2, 3, 3, 0.9);
                break;
            case QrCodeEyeStyle.Circle:
                Circle(sb, x + 3.5, y + 3.5, 3.5);
                Circle(sb, x + 3.5, y + 3.5, 2.5);
                Circle(sb, x + 3.5, y + 3.5, 1.5);
                break;
            default:
                RoundedRect(sb, x, y, 7, 7, 0);
                RoundedRect(sb, x + 1, y + 1, 5, 5, 0);
                RoundedRect(sb, x + 2, y + 2, 3, 3, 0);
                break;
        }
    }

    private static void RoundedRect(StringBuilder sb, double x, double y, double w, double h, double r)
    {
        if (r <= 0)
        {
            sb.Append($"M{F(x)} {F(y)}h{F(w)}v{F(h)}h{F(-w)}z");
            return;
        }

        r = Math.Min(r, Math.Min(w, h) / 2);
        var sw = w - 2 * r;
        var sh = h - 2 * r;
        sb.Append($"M{F(x + r)} {F(y)}h{F(sw)}a{F(r)} {F(r)} 0 0 1 {F(r)} {F(r)}v{F(sh)}a{F(r)} {F(r)} 0 0 1 {F(-r)} {F(r)}h{F(-sw)}a{F(r)} {F(r)} 0 0 1 {F(-r)} {F(-r)}v{F(-sh)}a{F(r)} {F(r)} 0 0 1 {F(r)} {F(-r)}z");
    }

    private static void Circle(StringBuilder sb, double cx, double cy, double r) =>
        sb.Append($"M{F(cx - r)} {F(cy)}a{F(r)} {F(r)} 0 1 0 {F(2 * r)} 0a{F(r)} {F(r)} 0 1 0 {F(-2 * r)} 0z");

    private static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
