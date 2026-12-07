// Not in upstream Blaizio: tabs that are links, for the sub-pages of a page (GitHub's repository
// tabs, Linear's compact view pills). Unlike BzTabs (one page, panels swapped in place) each tab is
// a route, so the address bar, back button and "open in new tab" all work. Too many to fit scroll
// sideways rather than folding into a "More" menu.
using System;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>The look of a <see cref="BzNavTabs"/>.</summary>
public enum NavTabsVariant
{
    /// <summary>Text with a primary underline under the current tab, on the header's bottom rule.</summary>
    Underline,

    /// <summary>Compact rounded pills; the current one is filled.</summary>
    Pill,
}

/// <summary>One tab of a <see cref="BzNavTabs"/>.</summary>
public sealed record NavTab(string Label, string Href, Icon? Icon = null, string? Count = null, NavMatch Match = NavMatch.Exact);

/// <summary>
/// A row of tabs that are in-app links; the tab of the open page is marked. With
/// <see cref="Selected"/> the tabs are local instead: a click sets the signal to the tab's
/// <c>Href</c> and nothing navigates (a preview, or tabs inside one page).
/// </summary>
public sealed class BzNavTabs : Component
{
    public NavTab[] Items { get; set; } = [];

    public NavTabsVariant Variant { get; set; } = NavTabsVariant.Underline;

    /// <summary>The accessible name of the <c>&lt;nav&gt;</c>.</summary>
    public string Label { get; set; } = "Sections";

    /// <summary>Local mode: holds the selected tab's <c>Href</c>.</summary>
    public Signal<string>? Selected { get; set; }

    private const string UnderlineList = "bz-nav-tabs flex items-center gap-5 overflow-x-auto [scrollbar-width:none]";

    private const string UnderlineTab =
        "relative inline-flex h-10 shrink-0 no-underline items-center gap-2 whitespace-nowrap text-sm text-muted-foreground outline-none " +
        "transition-colors hover:text-foreground focus-visible:text-foreground focus-visible:underline " +
        "data-[active=true]:font-medium data-[active=true]:text-foreground " +
        "after:absolute after:inset-x-0 after:-bottom-px after:h-0.5 after:rounded-full after:bg-transparent data-[active=true]:after:bg-primary " +
        "[&_svg]:size-4 [&_svg]:shrink-0";

    private const string PillList = "bz-nav-tabs flex items-center gap-1 overflow-x-auto [scrollbar-width:none]";

    private const string PillTab =
        "inline-flex h-8 shrink-0 items-center gap-1.5 no-underline whitespace-nowrap rounded-md px-2.5 text-sm text-muted-foreground outline-none " +
        "transition-colors hover:bg-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 " +
        "data-[active=true]:bg-muted data-[active=true]:font-medium data-[active=true]:text-foreground " +
        "[&_svg]:size-3.5 [&_svg]:shrink-0";

    protected override Node Build()
    {
        var (items, selected) = (Items, Selected);
        var pill = Variant == NavTabsVariant.Pill;
        var tabClasses = pill ? PillTab : UnderlineTab;
        return Nav(
            Attr("data-slot", "nav-tabs"),
            Attr("data-variant", pill ? "pill" : "underline"),
            Attr("aria-label", Label),
            Primitive.Splat(Attributes, pill ? PillList : UnderlineList),
            Spread(items.Select(tab =>
            {
                Func<bool> active = selected is null ? () => BzNav.IsActive(tab.Href, tab.Match) : () => selected.Value == tab.Href;
                Content[] body =
                [
                    Attr("data-slot", "nav-tab"),
                    Class(tabClasses),
                    Attr("data-active", () => active() ? "true" : "false"),
                    Attr("aria-current", () => active() ? "page" : null),
                    tab.Icon is { } icon ? new BzIcon { Icon = icon }.Render() : Spread(),
                    Span(tab.Label),
                    tab.Count is null
                        ? Spread()
                        : Span(Attr("data-slot", "nav-tab-count"), Class("rounded-full bg-muted px-1.5 text-xs tabular-nums text-muted-foreground"), tab.Count),
                ];
                return selected is null
                    ? (Content)Link(tab.Href, body)
                    : A(Attr("href", "#"), On("click", _ => selected.Value = tab.Href, ListenerFlags.PreventDefault), Spread(body));
            }).ToArray()));
    }
}
