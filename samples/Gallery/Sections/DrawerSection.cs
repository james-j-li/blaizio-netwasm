using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DrawerSection
{
    public const string Title = "Drawer";

    public static Node Build()
    {
        var snap = new Signal<double>(0.5);
        return Div(Class("row"),
            Drawer("drawer-bottom", "Bottom", PanelSide.Bottom, null, null),
            Drawer("drawer-end", "End", PanelSide.End, null, null),
            Drawer("drawer-snap", "Snap points", PanelSide.Bottom, [0.5, 1], snap),
            Span(Id("drawer-snap-state"), Text(() => snap.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
    }

    private static Node Drawer(string id, string label, PanelSide side, double[]? snaps, Signal<double>? snap) => new BzDrawer
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzDrawerTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-" + id)], ChildContent = new Slot(() => label) },
            new BzDrawerContent
            {
                Side = side,
                SnapPoints = snaps,
                SnapPoint = snap,
                Attributes = [Attr("data-testid", id)],
                ChildContent = new Slot(() => new Content[]
                {
                    Div(Style("margin:0 auto;width:100%;max-width:24rem;display:flex;flex-direction:column"),
                        new BzDrawerHeader
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzDrawerTitle { ChildContent = new Slot(() => "Move goal") },
                                new BzDrawerDescription { ChildContent = new Slot(() => "Set your daily activity goal.") },
                            }),
                        },
                        P(Style("margin:0;padding:1rem;text-align:center;font-size:2.25rem;font-weight:700"), "350"),
                        new BzDrawerFooter
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzButton { ChildContent = new Slot(() => "Submit") },
                                new BzDrawerClose { Attributes = [Id("close-" + id)], ChildContent = new Slot(() => "Cancel") },
                            }),
                        }),
                }),
            },
        }),
    }.Render();
}
