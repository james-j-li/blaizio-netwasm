using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AlertDialogSection
{
    public const string Title = "AlertDialog";

    public static Node Build()
    {
        var result = new Signal<string>("nothing yet");
        return Div(Class("row"),
            new BzAlertDialog
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAlertDialogTrigger { Variant = ButtonVariant.Destructive, Attributes = [Id("open-alert")], ChildContent = new Slot(() => "Delete account") },
                    new BzAlertDialogContent
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzAlertDialogHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzAlertDialogTitle { ChildContent = new Slot(() => "Are you absolutely sure?") },
                                    new BzAlertDialogDescription { ChildContent = new Slot(() => "This action cannot be undone. This will permanently delete your account and remove your data from our servers.") },
                                }),
                            },
                            new BzAlertDialogFooter
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzAlertDialogCancel { Attributes = [Id("alert-cancel")], OnClick = () => result.Value = "cancelled", ChildContent = new Slot(() => "Cancel") },
                                    new BzAlertDialogAction { Variant = ButtonVariant.Destructive, Attributes = [Id("alert-action")], OnClick = () => result.Value = "deleted", ChildContent = new Slot(() => "Continue") },
                                }),
                            },
                        }),
                    },
                }),
            },
            new BzAlertDialog
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAlertDialogTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-alert-sm")], ChildContent = new Slot(() => "Small, with media") },
                    new BzAlertDialogContent
                    {
                        Size = AlertDialogSize.Sm,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzAlertDialogHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzAlertDialogMedia { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }) },
                                    new BzAlertDialogTitle { ChildContent = new Slot(() => "Discard draft?") },
                                    new BzAlertDialogDescription { ChildContent = new Slot(() => "Your changes will be lost.") },
                                }),
                            },
                            new BzAlertDialogFooter
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzAlertDialogCancel { ChildContent = new Slot(() => "Keep") },
                                    new BzAlertDialogAction { ChildContent = new Slot(() => "Discard") },
                                }),
                            },
                        }),
                    },
                }),
            },
            Span(Id("alert-result"), Text(() => result.Value)));
    }
}
