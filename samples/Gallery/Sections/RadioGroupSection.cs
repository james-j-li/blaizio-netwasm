using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class RadioGroupSection
{
    public const string Title = "Radio Group";

    public static Node Build()
    {
        var plan = new Signal<string?>("free");
        return Div(Class("row"),
            new BzRadioGroup
            {
                Value = plan,
                AriaLabel = "Plan",
                Attributes = [Id("radio-group")],
                ChildContent = new Slot(() => new Content[]
                {
                    Option("free", "Free"),
                    Option("pro", "Pro"),
                    Option("team", "Team"),
                }),
            },
            Span(Id("radio-state"), Style("font-size:.875rem"), Text(() => plan.Value ?? "")));
    }

    private static Node Option(string value, string label) => Label(Class("flex items-center gap-2"), Style("font-size:.875rem"),
        new BzRadioGroupItem { Value = value, Attributes = [Id("radio-" + value)] },
        label);
}
