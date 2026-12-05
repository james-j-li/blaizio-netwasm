using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputColorSection
{
    public const string Title = "Input Color";

    public static Node Build()
    {
        var color = new Signal<string?>("#2563eb");
        return Div(Class("row"),
            new BzInputColor
            {
                Value = color,
                Swatches = ["#ef4444", "#f59e0b", "#10b981", "#2563eb", "#8b5cf6"],
                Attributes = [Id("input-color")],
                InputAttributes = [Id("input-color-field")],
            },
            new BzInputColor { DefaultValue = "#10b98180", DefaultFormat = ColorFormat.Rgb, ShowAlpha = true, ShowFormatPicker = true, Attributes = [Id("input-color-rgb")] },
            new BzInputColor { DefaultValue = "#f59e0b", Disabled = true },
            P(Id("input-color-echo"), Style("font-size:.8125rem;margin:0;font-family:monospace"),
                Text(() => "Color: " + (color.Value ?? "none"))));
    }
}
