using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AvatarSection
{
    public const string Title = "Avatar";

    // A tiny inline picture, so the gallery needs no network.
    internal const string Picture =
        "data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 40 40'%3E%3Crect width='40' height='40' fill='%236366f1'/%3E%3Ccircle cx='20' cy='16' r='7' fill='white'/%3E%3Cpath d='M6 38c2-9 26-9 28 0' fill='white'/%3E%3C/svg%3E";

    // Bytes that are not an image: the browser fails to decode them without a network request.
    internal const string Broken = "data:image/png;base64,AAAA";

    public static Node Build() =>
        Div(Class("row"),
            new BzAvatar
            {
                Attributes = [Id("avatar-ok")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAvatarImage { Src = Picture, Alt = "Ada" },
                    new BzAvatarFallback { ChildContent = new Slot(() => "AL") },
                }),
            },
            new BzAvatar
            {
                Size = AvatarSize.Lg,
                Attributes = [Id("avatar-broken")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAvatarImage { Src = Broken, Alt = "Grace" },
                    new BzAvatarFallback { ChildContent = new Slot(() => "GH") },
                    new BzAvatarBadge { Attributes = [Style("background:var(--success)")] },
                }),
            },
            new BzAvatar { Size = AvatarSize.Sm, ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => "SM") }) },
            new BzAvatarGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAvatar { ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => "A") }) },
                    new BzAvatar { ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => "B") }) },
                    new BzAvatar { ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => "C") }) },
                    new BzAvatarGroupCount { ChildContent = new Slot(() => "+3") },
                }),
            });
}
