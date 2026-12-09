using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>/components/{slug}: the sidebar, the component's header, its demos, and the neighbours.</summary>
public static class ComponentPage
{
    public static Node Build(Entry entry)
    {
        SiteJs.SetTitle($"{entry.Label} - BlaizioNw");
        var index = Array.IndexOf(Catalog.All, entry);
        var previous = index > 0 ? Catalog.All[index - 1] : null;
        var next = index < Catalog.All.Length - 1 ? Catalog.All[index + 1] : null;

        return Div(Class("mx-auto flex w-full max-w-7xl flex-1 gap-10 px-4 sm:px-6"),
            El("aside", Class("sticky top-14 hidden h-[calc(100dvh-3.5rem)] w-56 shrink-0 overflow-y-auto py-8 pe-2 lg:block"),
                ComponentNav.Build()),
            Main(Id("main"), Class("min-w-0 flex-1 py-8 lg:py-10"),
                Nav(Class("mb-4 flex items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
                    Link("/components", Class("relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5"), "Components"),
                    new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5")] },
                    Span(Class("text-foreground"), Attr("aria-current", "page"), entry.Label)),
                Div(Class("mb-8 flex flex-col gap-3"),
                    Div(new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => entry.Category) }),
                    H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), entry.Label),
                    P(Class("m-0 max-w-2xl text-lg text-muted-foreground"), entry.Blurb)),
                Div([Class("flex flex-col gap-10"), .. entry.Demos.Select((d, i) => (Content)new DemoView(d, i).Render())]),
                Div(Class("mt-12 grid gap-4 border-t border-border pt-8 sm:grid-cols-2"),
                    previous is null ? Div() : Neighbour(previous, "Previous", alignEnd: false),
                    next is null ? Div() : Neighbour(next, "Next", alignEnd: true))));
    }

    internal static Node Neighbour(Entry entry, string label, bool alignEnd)
    {
        var cls = Class("group flex flex-col gap-1 rounded-xl border border-border p-4 transition-colors hover:bg-accent/50 " + (alignEnd ? "sm:items-end sm:text-end" : ""));
        // A demo on Pawtrace's own site opens there, in a new tab.
        return entry.Live is { } live
            ? A(External.Attrs(live), Attr("data-neighbour", entry.Slug), cls,
                Span(Class("text-xs text-muted-foreground"), label + " · on " + entry.Kit + "'s site"),
                Span(Class("inline-flex items-center gap-1.5 font-medium"), entry.Label, External.Marker()),
                Span(Class("text-sm text-muted-foreground"), entry.Blurb))
            : Link(entry.Href, Attr("data-neighbour", entry.Slug), cls,
                Span(Class("text-xs text-muted-foreground"), label),
                Span(Class("font-medium"), entry.Label),
                Span(Class("text-sm text-muted-foreground"), entry.Blurb));
    }
}
