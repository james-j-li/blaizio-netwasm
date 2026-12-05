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
                    Attributes = [Style("width:20rem"), Attr("data-testid", "hover-card")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        Div(Style("display:grid;gap:.25rem"),
                            El("h4", Style("margin:0;font-size:.875rem;font-weight:600"), "Jane Doe"),
                            P(Style("margin:0;font-size:.875rem;color:var(--muted-foreground)"), "Product designer. Building accessible component libraries and writing about design systems."),
                            A(Id("hover-card-link"), Href("#"), Style("font-size:.75rem"), "View profile")),
                        new BzHoverCardArrow(),
                    }),
                },
            }),
        },
        new BzHoverCard
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzHoverCardTrigger { Attributes = [Href("#"), Id("hover-card-link-trigger")], ChildContent = new Slot(() => "A plain link (side right)") },
                new BzHoverCardContent
                {
                    Side = Side.Right,
                    ChildContent = new Slot(() => P(Style("margin:0;font-size:.875rem"), "Previews what the link points at.")),
                },
            }),
        });
}
