using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class BannerSection
{
    public const string Title = "Banner";

    public static Node Build() => Div(Class("flex flex-col gap-3 overflow-hidden rounded-xl border border-border"),
        new BzBanner
        {
            Title = "New:",
            Dismissible = true,
            Attributes = [Id("banner-primary")],
            ChildContent = new Slot(() => "Dashboards now update in real time."),
            Action = new Slot(() => new BzButton { Variant = ButtonVariant.Link, Size = ButtonSize.Sm, ChildContent = new Slot(() => "Learn more") }),
        },
        new BzBanner
        {
            Tone = StatusTone.Warning,
            Title = "Scheduled maintenance",
            ChildContent = new Slot(() => "Sunday 02:00 to 03:00 UTC."),
        },
        new BzBanner
        {
            Tone = StatusTone.Neutral,
            Dismissible = true,
            ChildContent = new Slot(() => "You are viewing a read-only copy."),
        });
}
