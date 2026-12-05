using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ColorPickerSection
{
    public const string Title = "Color Picker";

    public static Node Build()
    {
        var color = new Signal<string>("#2563eb");
        var paint = new Signal<string>("linear-gradient(90deg, #f97316 0%, #8b5cf6 100%)");
        return Div(Class("row"), Style("align-items:flex-start"),
            Div(Style("display:grid;gap:.5rem"),
                new BzColorPicker
                {
                    Value = color,
                    ShowAlpha = true,
                    ShowFormatPicker = true,
                    ShowEyeDropper = true,
                    ShowSaved = true,
                    Swatches = ["#ef4444", "#f59e0b", "#10b981", "#2563eb", "#8b5cf6", "#0f172a"],
                    Attributes = [Id("color-picker")],
                },
                P(Id("color-picker-echo"), Style("font-size:.8125rem;margin:0;font-family:monospace"), Text(() => color.Value))),
            Div(Style("display:grid;gap:.5rem"),
                new BzColorPicker
                {
                    Value = paint,
                    ShowGradient = true,
                    Attributes = [Id("color-picker-gradient")],
                },
                Div(Id("color-picker-gradient-preview"), Style(() => "height:2.5rem;border-radius:.5rem;background:" + paint.Value))),
            new BzColorPicker
            {
                DefaultValue = "oklch(0.7 0.185 285)",
                DefaultFormat = ColorFormat.Oklch,
                Size = ColorPickerSize.Sm,
                Attributes = [Id("color-picker-custom")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzColorArea(),
                    new BzColorHueSlider(),
                    Div(Class("flex items-center gap-2"), new BzColorPreview { Attributes = [Class("size-9 rounded-md")] }, new BzColorInput { Attributes = [Class("grow")] }),
                    new BzColorPalette
                    {
                        Groups =
                        [
                            new ColorPaletteGroup("Blue", ["#dbeafe", "#93c5fd", "#3b82f6", "#1d4ed8", "#1e3a8a"]),
                            new ColorPaletteGroup("Rose", ["#ffe4e6", "#fda4af", "#f43f5e", "#be123c", "#881337"]),
                        ],
                    },
                }),
            });
    }
}
