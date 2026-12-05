using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ScrollAreaSection
{
    public const string Title = "Scroll Area";

    public static Node Build()
    {
        var tags = new List<Content>();
        for (var i = 1; i <= 40; i++)
        {
            tags.Add(Div(Class("border-b py-1"), Style("font-size:.875rem"), "v1.2.0-beta." + i));
        }

        var cards = new List<Content>();
        for (var i = 1; i <= 12; i++)
        {
            cards.Add(Div(Class("bg-muted flex shrink-0 items-center justify-center rounded-md"), Style("width:6rem;height:6rem;font-size:.875rem"), "Card " + i));
        }

        return Div(Class("row"), Style("align-items:flex-start"),
            new BzScrollArea
            {
                Attributes = [Id("scroll-area"), Class("w-48 rounded-md border"), Style("height:14rem")],
                ChildContent = new Slot(() => Div(Style("padding:1rem"), P(Class("mb-2 font-medium"), Style("font-size:.875rem"), "Tags"), Div(tags.ToArray()))),
            },
            new BzScrollArea
            {
                Orientation = ScrollAreaOrientation.Horizontal,
                Behavior = ScrollAreaType.Always,
                Attributes = [Class("rounded-md border"), Style("width:18rem")],
                ChildContent = new Slot(() => Div([Class("flex w-max"), Style("gap:.75rem;padding:1rem"), .. cards])),
            });
    }
}
