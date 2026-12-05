using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SheetSection
{
    public const string Title = "Sheet";

    public static Node Build() => Div(Class("row"),
        Sheet(PanelSide.End, "End"),
        Sheet(PanelSide.Start, "Start"),
        Sheet(PanelSide.Top, "Top"),
        Sheet(PanelSide.Bottom, "Bottom"));

    private static Node Sheet(PanelSide side, string label) => new BzSheet
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzSheetTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-sheet-" + label.ToLowerInvariant())], ChildContent = new Slot(() => label) },
            new BzSheetContent
            {
                Side = side,
                Attributes = [Attr("data-testid", "sheet-" + label.ToLowerInvariant())],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetTitle { ChildContent = new Slot(() => "Edit profile") },
                            new BzSheetDescription { ChildContent = new Slot(() => "Make changes to your profile here. Click save when you're done.") },
                        }),
                    },
                    Div(Style("padding:0 1rem"), Input(Id("sheet-name-" + label.ToLowerInvariant()), Attr("value", "Ada Lovelace"), Style("padding:.375rem .5rem;border:1px solid var(--input);border-radius:var(--radius);background:transparent;color:inherit;width:100%"))),
                    new BzSheetFooter
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzButton { ChildContent = new Slot(() => "Save changes") },
                            new BzSheetClose { ChildContent = new Slot(() => "Close") },
                        }),
                    },
                }),
            },
        }),
    }.Render();
}
