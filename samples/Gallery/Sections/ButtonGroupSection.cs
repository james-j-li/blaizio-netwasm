using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ButtonGroupSection
{
    public const string Title = "ButtonGroup";

    public static Node Build() =>
        Div(Class("row"),
            new BzButtonGroup
            {
                Attributes = [Attr("aria-label", "Text alignment")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Left") },
                    new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Center") },
                    new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Right") },
                }),
            },
            new BzButtonGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzButton { Variant = ButtonVariant.Secondary, ChildContent = new Slot(() => "Save") },
                    new BzButtonGroupSeparator(),
                    new BzButton { Variant = ButtonVariant.Secondary, Size = ButtonSize.Icon, Attributes = [Attr("aria-label", "More")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronDown }) },
                }),
            },
            new BzButtonGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzButtonGroupText { ChildContent = new Slot(() => "https://") },
                    new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "example.com") },
                }),
            },
            new BzButtonGroup
            {
                Orientation = Orientation.Vertical,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Icon, Attributes = [Attr("aria-label", "Up")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronUp }) },
                    new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Icon, Attributes = [Attr("aria-label", "Down")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronDown }) },
                }),
            });
}
