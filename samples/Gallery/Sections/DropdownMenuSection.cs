using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DropdownMenuSection
{
    public const string Title = "Dropdown Menu";

    public static Node Build()
    {
        var last = new Signal<string>("none");
        var statusBar = new Signal<bool>(true);
        var position = new Signal<string?>("bottom");
        Slot T(string s) => new(() => s);
        return Div(Class("row"),
            new BzDropdownMenu
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuTrigger
                    {
                        RenderAs = new Slot<BzRenderProps>(p => new BzButton { Variant = ButtonVariant.Outline, Attributes = [Attr("data-test", "dd-trigger"), Splat(p.Attributes)], ChildContent = T("Open menu") }),
                    },
                    new BzDropdownMenuContent
                    {
                        Attributes = [Attr("data-test", "dd-content"), Style("width:14rem")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDropdownMenuGroup
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDropdownMenuLabel { ChildContent = T("My Account") },
                                    new BzDropdownMenuItem { OnSelect = _ => last.Value = "profile", ChildContent = new Slot(() => new Content[] { "Profile", new BzDropdownMenuShortcut { ChildContent = T("⇧⌘P") } }) },
                                    new BzDropdownMenuItem { OnSelect = _ => last.Value = "billing", ChildContent = new Slot(() => new Content[] { "Billing", new BzDropdownMenuShortcut { ChildContent = T("⌘B") } }) },
                                    new BzDropdownMenuItem { Disabled = true, ChildContent = T("Settings (disabled)") },
                                }),
                            },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuCheckboxItem { Checked = statusBar, ChildContent = T("Status bar") },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuLabel { Inset = true, ChildContent = T("Panel position") },
                            new BzDropdownMenuRadioGroup
                            {
                                Value = position,
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDropdownMenuRadioItem { Value = "top", ChildContent = T("Top") },
                                    new BzDropdownMenuRadioItem { Value = "bottom", ChildContent = T("Bottom") },
                                }),
                            },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuSub
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDropdownMenuSubTrigger { Attributes = [Attr("data-test", "dd-sub-trigger")], ChildContent = T("Invite users") },
                                    new BzDropdownMenuSubContent
                                    {
                                        Attributes = [Attr("data-test", "dd-sub-content")],
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzDropdownMenuItem { OnSelect = _ => last.Value = "email", ChildContent = T("Email") },
                                            new BzDropdownMenuItem { OnSelect = _ => last.Value = "message", ChildContent = T("Message") },
                                        }),
                                    },
                                }),
                            },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuItem { Variant = MenuItemVariant.Destructive, OnSelect = _ => last.Value = "delete", ChildContent = T("Delete") },
                        }),
                    },
                }),
            },
            P(Id("dd-state"), Text(() => "selected: " + last.Value + ", status bar: " + (statusBar.Value ? "on" : "off") + ", position: " + position.Value)));
    }
}
