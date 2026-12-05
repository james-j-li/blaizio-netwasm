using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ToolbarSection
{
    public const string Title = "Toolbar";

    public static Node Build()
    {
        var clicks = new Signal<int>(0);
        return Div(Class("flex flex-col"), Style("gap:.75rem;max-width:36rem"),
            Bar("toolbar", ToolbarOverflow.Wrap, clicks),
            Div(Style("max-width:16rem"), Bar("toolbar-scroll", ToolbarOverflow.Scroll, clicks)),
            P(Id("toolbar-clicks"), Style("font-size:.875rem"), Text(() => "Clicks: " + clicks.Value)));
    }

    private static Content Bar(string id, ToolbarOverflow overflow, Signal<int> clicks) => new BzToolbar
    {
        Overflow = overflow,
        Attributes = [Id(id), Attr("aria-label", "Formatting"), Style("max-width:100%")],
        ChildContent = new Slot(() => new Content[]
        {
            new BzToggleGroup
            {
                SelectionMode = SelectionMode.Multiple,
                Attributes = [Attr("aria-label", "Style")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzToggleGroupItem { Value = "bold", ChildContent = new Slot(() => "Bold") },
                    new BzToggleGroupItem { Value = "italic", ChildContent = new Slot(() => "Italic") },
                }),
            },
            new BzToolbarSeparator(),
            new BzToolbarButton { OnClick = () => clicks.Value++, ChildContent = new Slot(() => "Undo") },
            new BzToolbarButton { OnClick = () => clicks.Value++, ChildContent = new Slot(() => "Redo") },
            new BzToolbarSeparator(),
            new BzToolbarLink { Href = "#toolbar", ChildContent = new Slot(() => "Help") },
            new BzToolbarInput { Placeholder = "Search", Attributes = [Attr("aria-label", "Search")] },
        }),
    };
}
