using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ButtonSection
{
    public const string Title = "Button";

    public static Node Build()
    {
        var loading = new Signal<bool>(false);
        return Div(Class("row"),
            new BzButton { ChildContent = new Slot(() => "Default") },
            new BzButton { Variant = ButtonVariant.Secondary, ChildContent = new Slot(() => "Secondary") },
            new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Outline") },
            new BzButton { Variant = ButtonVariant.Ghost, ChildContent = new Slot(() => "Ghost") },
            new BzButton { Variant = ButtonVariant.Destructive, ChildContent = new Slot(() => "Destructive") },
            new BzButton { Variant = ButtonVariant.Link, ChildContent = new Slot(() => "Link") },
            new BzButton { Size = ButtonSize.Sm, ChildContent = new Slot(() => "Small") },
            new BzButton { Disabled = true, ChildContent = new Slot(() => "Disabled") },
            new BzButton
            {
                Loading = loading,
                Attributes = [Id("loading")],
                OnClick = () => loading.Value = true,
                ChildContent = new Slot(() => "Save"),
            });
    }

}
