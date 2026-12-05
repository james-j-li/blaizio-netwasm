using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DialogSection
{
    public const string Title = "Dialog";

    public static Node Build()
    {
        var open = new Signal<bool>(false);
        return Div(Class("row"),
            new BzDialog
            {
                Open = open,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-dialog")], ChildContent = new Slot(() => "Edit profile") },
                    new BzDialogContent
                    {
                        Attributes = [Class("sm:max-w-sm")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDialogHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDialogTitle { ChildContent = new Slot(() => "Edit profile") },
                                    new BzDialogDescription { ChildContent = new Slot(() => "Make changes to your profile here. Click save when you're done.") },
                                }),
                            },
                            Input(Id("name"), Attr("value", "Ada Lovelace"), Style("padding:.5rem;border:1px solid var(--input);border-radius:var(--radius);background:transparent;color:inherit")),
                            new BzDialogFooter
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzDialogClose { ChildContent = new Slot(() => "Cancel") },
                                    new BzButton { OnClick = () => open.Value = false, ChildContent = new Slot(() => "Save changes") },
                                }),
                            },
                        }),
                    },
                }),
            },
            P(Id("state"), Text(() => open.Value ? "open" : "closed")));
    }
}
