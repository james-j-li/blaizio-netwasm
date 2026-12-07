using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class NotificationCenterSection
{
    public const string Title = "Notification Center";

    public static Node Build()
    {
        var items = new Signal<IReadOnlyList<NotificationItem>>(new[]
        {
            new NotificationItem("1", "Build failed on main", "web · TypeError in Checkout.cs", "2m ago") { Tone = StatusTone.Danger },
            new NotificationItem("2", "Grace mentioned you", "\"Can you take a look at ATL-142?\"", "1h ago"),
            new NotificationItem("3", "Weekly report is ready", Time: "Mon", Read: true),
        });
        var next = 4;
        return Div(Class("flex items-center gap-3"),
            new BzNotificationCenter { Items = items, Attributes = [Id("notifications")] },
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Attributes = [Id("notify")],
                OnClick = () => items.Value = new[] { new NotificationItem((next++).ToString(System.Globalization.CultureInfo.InvariantCulture), "Deployment ready", "atlas · production", "now") { Tone = StatusTone.Success } }.Concat(items.Value).ToList(),
                ChildContent = new Slot(() => "Send a notification"),
            });
    }
}
