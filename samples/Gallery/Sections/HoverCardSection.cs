using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class HoverCardSection
{
    public const string Title = "HoverCard";

    public static Node Build() => Div(Class("row"),
        new BzHoverCard
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzHoverCardTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton { Variant = ButtonVariant.Link, Attributes = [Id("hover-card-trigger"), Splat(p.Attributes)], ChildContent = new Slot(() => "@janedoe") }),
                },
                new BzHoverCardContent
                {
                    Attributes = [Class("w-80"), Attr("data-testid", "hover-card")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        Div(Class("space-y-1"),
                            El("h4", Class("text-sm font-semibold"), "Jane Doe"),
                            P(Class("text-sm text-muted-foreground"), "Product designer. Building accessible component libraries and writing about design systems."),
                            A(Id("hover-card-link"), Href("#"), Class("text-xs underline"), "View profile")),
                        new BzHoverCardArrow(),
                    }),
                },
            }),
        },
        new BzHoverCard
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzHoverCardTrigger { Attributes = [Href("#"), Id("hover-card-link-trigger"), Class("underline")], ChildContent = new Slot(() => "A plain link (side right)") },
                new BzHoverCardContent
                {
                    Side = Side.Right,
                    ChildContent = new Slot(() => P(Class("text-sm"), "Previews what the link points at.")),
                },
            }),
        });
}
