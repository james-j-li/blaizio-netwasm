using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputNumberSection
{
    public const string Title = "Input Number";

    public static Node Build()
    {
        var quantity = new Signal<int>(3);
        var price = new Signal<decimal>(9.5m);
        return Div(Class("row"),
            Div(Style("width:10rem"),
                new BzInputNumber<int> { Value = quantity, Min = 0, Max = 10, Label = "Quantity", Attributes = [Id("number-quantity")] },
                P(Id("number-echo"), Style("font-size:.8125rem;margin:.5rem 0 0"), Text(() => "Quantity: " + quantity.Value.ToString(CultureInfo.InvariantCulture)))),
            Div(Style("width:10rem"),
                new BzInputNumber<decimal>
                {
                    Value = price, Min = 0, Step = 0.25, Format = "N2", Culture = CultureInfo.InvariantCulture, Label = "Price",
                    Attributes = [Id("number-price")],
                }),
            Div(Style("width:10rem"), new BzInputNumber<double?> { Placeholder = "No buttons", Buttons = false, Label = "Optional" }),
            Div(Style("width:10rem"), new BzInputNumber<int> { DefaultValue = 4, Disabled = true, Label = "Disabled" }));
    }
}
