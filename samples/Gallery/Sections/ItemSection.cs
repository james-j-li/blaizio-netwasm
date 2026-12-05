using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ItemSection
{
    public const string Title = "Item";

    public static Node Build()
    {
        var pressed = new Signal<int>(0);
        return Div(Style("max-width:28rem;display:grid;gap:.75rem"),
            new BzItem
            {
                Variant = ItemVariant.Outline,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzItemMedia { Variant = ItemMediaVariant.Icon, ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.InfoCircle }) },
                    new BzItemContent
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzItemTitle { ChildContent = new Slot(() => "Two-factor authentication") },
                            new BzItemDescription { ChildContent = new Slot(() => "Verify your identity with a second step when you sign in.") },
                        }),
                    },
                    new BzItemActions { ChildContent = new Slot(() => new BzButton { Size = ButtonSize.Sm, Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Enable") }) },
                }),
            },
            new BzItemGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzItem
                    {
                        Size = ItemSize.Sm,
                        OnClick = () => pressed.Value++,
                        Attributes = [Id("item-pressable")],
                        ChildContent = new Slot(() => new BzItemContent { ChildContent = new Slot(() => new BzItemTitle { ChildContent = new Slot(() => "A pressable item") }) }),
                    },
                    new BzItemSeparator(),
                    new BzItem
                    {
                        Size = ItemSize.Sm,
                        Variant = ItemVariant.Muted,
                        ChildContent = new Slot(() => new BzItemContent { ChildContent = new Slot(() => new BzItemTitle { ChildContent = new Slot(() => "A muted item") }) }),
                    },
                }),
            },
            P(Id("item-presses"), Text(() => pressed.Value)));
    }
}
