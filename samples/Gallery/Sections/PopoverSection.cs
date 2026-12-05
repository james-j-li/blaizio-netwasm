using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class PopoverSection
{
    public const string Title = "Popover";

    private const string InputStyle = "padding:.375rem .5rem;border:1px solid var(--input);border-radius:var(--radius);background:transparent;color:inherit;width:100%";

    public static Node Build()
    {
        var open = new Signal<bool>(false);
        return Div(Class("row"),
            new BzPopover
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-popover")], ChildContent = new Slot(() => "Dimensions") },
                    new BzPopoverContent
                    {
                        Attributes = [Style("width:20rem"), Id("popover-form")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzPopoverHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzPopoverTitle { ChildContent = new Slot(() => "Dimensions") },
                                    new BzPopoverDescription { ChildContent = new Slot(() => "How wide the image sits in the page.") },
                                }),
                            },
                            Div(Style("margin-top:1rem;display:grid;gap:.5rem"),
                                Label(Attr("for", "pop-width"), "Width"),
                                Input(Id("pop-width"), Attr("value", "100%"), Style(InputStyle)),
                                Label(Attr("for", "pop-max-width"), "Max width"),
                                Input(Id("pop-max-width"), Attr("value", "300px"), Style(InputStyle))),
                        }),
                    },
                }),
            },
            new BzPopover
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-popover-arrow")], ChildContent = new Slot(() => "With arrow (top)") },
                    new BzPopoverContent
                    {
                        Side = Side.Top,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzPopoverHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzPopoverTitle { ChildContent = new Slot(() => "Notifications") },
                                    new BzPopoverDescription { ChildContent = new Slot(() => "Choose what you want to be notified about.") },
                                }),
                            },
                            new BzPopoverArrow(),
                        }),
                    },
                }),
            },
            new BzPopover
            {
                Open = open,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverAnchor
                    {
                        Attributes = [Id("popover-anchor"), Style("display:inline-flex;gap:.25rem;align-items:center;padding:.25rem;border:1px dashed var(--border);border-radius:var(--radius)")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Span(Style("padding:0 .5rem"), "Anchored field"),
                            new BzPopoverTrigger { Variant = ButtonVariant.Ghost, Size = ButtonSize.Sm, Attributes = [Id("open-popover-anchored")], ChildContent = new Slot(() => "Pick") },
                        }),
                    },
                    new BzPopoverContent
                    {
                        Align = Align.Start,
                        Attributes = [Id("popover-anchored")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzPopoverTitle { ChildContent = new Slot(() => "Controlled") },
                            P(Style("font-size:.875rem;margin:.5rem 0 0"), "Positioned against the dashed box, not the button."),
                            Div(Style("margin-top:.75rem"), new BzPopoverClose { Size = ButtonSize.Sm, Attributes = [Id("close-popover-anchored")], ChildContent = new Slot(() => "Done") }),
                        }),
                    },
                }),
            },
            new BzButton { Variant = ButtonVariant.Secondary, Attributes = [Id("toggle-popover-anchored")], OnClick = () => open.Value = true, ChildContent = new Slot(() => "Open from outside") },
            Span(Id("popover-state"), Text(() => open.Value ? "open" : "closed")));
    }
}
