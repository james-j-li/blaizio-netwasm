using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AlertSection
{
    public const string Title = "Alert";

    public static Node Build() =>
        Div(Style("display:grid;gap:.75rem;max-width:36rem"),
            new BzAlert
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.InfoCircle },
                    new BzAlertTitle { ChildContent = new Slot(() => "Heads up!") },
                    new BzAlertDescription { ChildContent = new Slot(() => "You can add components to your app using the CLI.") },
                }),
            },
            new BzAlert
            {
                Variant = AlertVariant.Destructive,
                Attributes = [Id("alert-destructive")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.AlertCircle },
                    new BzAlertTitle { ChildContent = new Slot(() => "Unable to process your payment.") },
                    new BzAlertDescription { ChildContent = new Slot(() => "Please verify your billing information and try again.") },
                    new BzAlertAction { ChildContent = new Slot(() => new BzButton { Size = ButtonSize.Xs, Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Retry") }) },
                }),
            },
            new BzAlert
            {
                Variant = AlertVariant.Success,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.CircleCheck },
                    new BzAlertTitle { ChildContent = new Slot(() => "Saved") },
                }),
            });
}
