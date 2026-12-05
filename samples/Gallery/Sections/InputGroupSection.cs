using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputGroupSection
{
    public const string Title = "Input Group";

    public static Node Build()
    {
        var query = new Signal<string>("");
        return Div(Class("row"),
            Div(Style("width:18rem"), new BzInputGroup
            {
                Attributes = [Id("group-search")],
                ChildContent = new Slot(() => new Content[] {
                    new BzInputGroupInput { Value = query, Placeholder = "Search..." },
                    new BzInputGroupAddon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                    new BzInputGroupAddon
                    {
                        Align = InputGroupAddonAlign.InlineEnd,
                        ChildContent = new Slot(() => new BzInputGroupButton
                        {
                            Size = InputGroupButtonSize.IconXs,
                            Attributes = [Id("group-clear"), Attr("aria-label", "Clear")],
                            OnClick = () => query.Value = "",
                            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                        }),
                    } }),
            }),
            Div(Style("width:18rem"), new BzInputGroup
            {
                ChildContent = new Slot(() => new Content[] {
                    new BzInputGroupAddon { ChildContent = new Slot(() => new BzInputGroupText { ChildContent = new Slot(() => "https://") }) },
                    new BzInputGroupInput { Placeholder = "example.com" },
                    new BzInputGroupAddon
                    {
                        Align = InputGroupAddonAlign.InlineEnd,
                        ChildContent = new Slot(() => new BzInputGroupText { ChildContent = new Slot(() => ".org") }),
                    } }),
            }),
            Div(Style("width:18rem"), new BzInputGroup
            {
                ChildContent = new Slot(() => new Content[] {
                    new BzInputGroupInput { Rows = 3, Placeholder = "Ask anything" },
                    new BzInputGroupAddon
                    {
                        Align = InputGroupAddonAlign.BlockEnd,
                        ChildContent = new Slot(() => new Content[] {
                            new BzInputGroupText { ChildContent = new Slot(() => "52% used") },
                            new BzInputGroupButton { Size = InputGroupButtonSize.Sm, Variant = ButtonVariant.Default, Attributes = [Style("margin-inline-start:auto")], ChildContent = new Slot(() => "Send") } }),
                    } }),
            }));
    }
}
