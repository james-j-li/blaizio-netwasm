using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class QrCodeSection
{
    public const string Title = "QrCode";

    public static Node Build()
    {
        var value = new Signal<string?>("https://github.com/matengo/NetWasm.UI");
        return Div(Class("row"),
            new BzQrCode { Value = value, Attributes = [Id("qr")] },
            new BzQrCode { Value = "Blaizio", ModuleStyle = QrCodeModuleStyle.Dots, EyeStyle = QrCodeEyeStyle.Circle, Foreground = "#6366f1", ForegroundEnd = "#ec4899" },
            new BzQrCode { Value = "rounded", Size = QrCodeSize.Sm, ModuleStyle = QrCodeModuleStyle.Rounded, EyeStyle = QrCodeEyeStyle.Rounded, ErrorCorrection = QrCodeErrorCorrection.High, CenterContent = new Slot(() => new BzBadge { ChildContent = new Slot(() => "Nw") }) },
            new BzButton { Variant = ButtonVariant.Outline, Attributes = [Id("qr-change")], OnClick = () => value.Value = "changed", ChildContent = new Slot(() => "Change value") });
    }
}
