using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AccordionSection
{
    public const string Title = "Accordion";

    public static Node Build() => Div(Style("max-width:28rem"),
        new BzAccordion
        {
            SelectionMode = SelectionMode.Single,
            Collapsible = true,
            DefaultValue = "shipping",
            Attributes = [Id("accordion")],
            ChildContent = new Slot(() => new Content[]
            {
                Item("shipping", "Shipping", "We ship to most countries within five working days."),
                Item("returns", "Returns", "Return anything within 30 days for a full refund."),
                Item("support", "Support", "Write to us any time; we answer within a day."),
            }),
        });

    private static BzAccordionItem Item(string value, string title, string body) => new()
    {
        Value = value,
        ChildContent = new Slot(() => new Content[]
        {
            new BzAccordionTrigger { Attributes = [Id("accordion-" + value)], ChildContent = new Slot(() => title) },
            new BzAccordionContent { ChildContent = new Slot(() => body) },
        }),
    };
}
