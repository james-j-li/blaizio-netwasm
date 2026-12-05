using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class BadgeSection
{
    public const string Title = "Badge";

    public static Node Build() =>
        Div(Class("row"),
            new BzBadge { ChildContent = new Slot(() => "Default") },
            new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Secondary") },
            new BzBadge { Variant = BadgeVariant.Destructive, ChildContent = new Slot(() => "Destructive") },
            new BzBadge { Variant = BadgeVariant.Outline, ChildContent = new Slot(() => "Outline") },
            new BzBadge { Variant = BadgeVariant.Success, ChildContent = new Slot(() => "Success") },
            new BzBadge { Variant = BadgeVariant.Warning, ChildContent = new Slot(() => "Warning") },
            new BzBadge { Variant = BadgeVariant.Info, ChildContent = new Slot(() => "Info") },
            new BzBadge
            {
                Variant = BadgeVariant.Link,
                RenderAs = new Slot<BzRenderProps>(p => A(Href("#badges"), Id("badge-link"), Spread(p.Attributes), "A link badge")),
            });
}
