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
                        Link(e.Href,
                            Attr("aria-current", () => Router.Current is { } r && r.PathName == e.Href ? "page" : null),
                            Class(() => "block rounded-md px-2 py-1 text-sm transition-colors " +
                                (Router.Current is { } r && r.PathName == e.Href
                                    ? "bg-accent font-medium text-accent-foreground"
                                    : "text-muted-foreground hover:bg-accent/60 hover:text-foreground")),
                            e.Label,
                            // A page from a family kit (Pawtrace) says so.
                            e.Kit is { } kit
                                ? Span(Attr("data-kit", kit), Class("ms-1.5 rounded border border-border px-1 py-px align-[0.0625rem] text-[0.625rem] font-medium tracking-wide text-muted-foreground"), kit)
                                : Spread())))])))]);
}
