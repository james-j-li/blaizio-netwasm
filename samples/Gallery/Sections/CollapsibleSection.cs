using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CollapsibleSection
{
    public const string Title = "Collapsible";

    public static Node Build() => Div(Style("max-width:22rem"),
        new BzCollapsible
        {
            ChildContent = new Slot(() => new Content[]
            {
                Div(Class("flex items-center justify-between"), Style("gap:1rem"),
                    Span(Style("font-size:.875rem;font-weight:600"), "Order #4189"),
                    new BzCollapsibleTrigger { Attributes = [Id("collapsible-trigger"), Style("font-size:.875rem;text-decoration:underline")], ChildContent = new Slot(() => "Details") }),
                new BzCollapsibleContent
                {
                    KeepRendered = true,
                    Attributes = [Id("collapsible-content")],
                    ChildContent = new Slot(() => Div(Class("flex flex-col gap-1 text-muted-foreground"), Style("padding-top:.5rem;font-size:.875rem"),
                        P("Shipped 2 December"),
                        P("Tracking 1Z 999 AA1 01 2345 6784"))),
                },
            }),
        });
}
