// Not in upstream Blaizio: the floating bar of top destinations on a phone (Vercel's mobile
// dashboard), so the main places are one thumb away instead of behind the sidebar sheet.
using System.Linq;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A floating bar of up to five in-app links pinned to the bottom of a phone screen; hidden from the
/// <c>md</c> breakpoint up. The link of the open page is marked. Reuses <see cref="NavTab"/> for its
/// items (label, href, icon). Pass it to <see cref="BzAppShell.BottomNav"/>, which leaves room for it.
/// </summary>
public sealed class BzBottomNav : Component
{
    public NavTab[] Items { get; set; } = [];

    public string Label { get; set; } = "Main";

    protected override Node Build() => Nav(
        Attr("data-slot", "bottom-nav"),
        Attr("aria-label", Label),
        Primitive.Splat(Attributes,
            "bz-bottom-nav fixed inset-x-3 bottom-3 z-30 flex items-stretch justify-around gap-1 rounded-2xl border border-border/80 " +
            "bg-background/90 p-1.5 shadow-lg backdrop-blur-md md:hidden"),
        Spread(Items.Take(5).Select(item => (Content)Link(item.Href,
            Attr("data-slot", "bottom-nav-item"),
            Attr("data-active", () => BzNav.IsActive(item.Href, item.Match) ? "true" : "false"),
            Attr("aria-current", () => BzNav.IsActive(item.Href, item.Match) ? "page" : null),
            Class(
                "flex min-w-0 flex-1 flex-col no-underline items-center gap-0.5 rounded-xl px-2 py-1.5 text-[11px] font-medium text-muted-foreground outline-none " +
                "transition-colors hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 " +
                "data-[active=true]:bg-primary/10 data-[active=true]:text-primary [&_svg]:size-5"),
            item.Icon is { } icon ? new BzIcon { Icon = icon }.Render() : Spread(),
            Span(Class("max-w-full truncate"), item.Label))).ToArray()));
}
