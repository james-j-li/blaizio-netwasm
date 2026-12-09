using NetWasm.UI;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>Every component, grouped by category: the sidebar on a component page and the phone menu.</summary>
public static class ComponentNav
{
    public static Node Build() =>
        Nav([Class("flex flex-col gap-5"), Attr("aria-label", "Components"),
            .. Catalog.Categories.Select(category => (Content)Div(
                H3(Class("mb-1 px-2 text-xs font-semibold uppercase tracking-wide text-muted-foreground"), category),
                Ul([Class("flex flex-col"),
                    .. Catalog.All.Where(e => e.Category == category).Select(e => (Content)Li(
                        e.Live is { } live ? ExternalItem(e, live) : Link(e.Href,
                            Attr("aria-current", () => Router.Current is { } r && r.PathName == e.Href ? "page" : null),
                            Class(() => "block rounded-md px-2 py-1 text-sm transition-colors " +
                                (Router.Current is { } r && r.PathName == e.Href
                                    ? "bg-accent font-medium text-accent-foreground"
                                    : "text-muted-foreground hover:bg-accent/60 hover:text-foreground")),
                            e.Label)))])))]);

    // A demo on a family kit's own site (Pawtrace's): a link out, in a new tab, with the kit's name and the
    // external-link glyph. 44px tall in the phone menu. On its own light page it is tinted like the
    // current page, without aria-current (the link goes elsewhere).
    private static Node ExternalItem(Entry e, string live) =>
        A(External.Attrs(live),
            Attr("data-component", e.Slug),
            Class(() => "flex items-center gap-1.5 rounded-md px-2 py-1 text-sm transition-colors max-lg:min-h-11 " +
                (Router.Current is { } r && r.PathName == e.Href
                    ? "bg-accent font-medium text-accent-foreground"
                    : "text-muted-foreground hover:bg-accent/60 hover:text-foreground")),
            Span(Class("min-w-0 truncate"), e.Label),
            Span(Attr("data-kit", e.Kit ?? ""), Class("rounded border border-border px-1 py-px text-[0.625rem] font-medium tracking-wide text-muted-foreground"), e.Kit ?? ""),
            Span(Class("ms-auto flex"), External.Marker()));
}
