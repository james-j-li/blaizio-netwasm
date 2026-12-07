// Not in upstream Blaizio: the route-aware layer the app-shell components share. A link knows
// whether it points at the current page by reading NetWasm.UI's router, so a sidebar row, a tab or
// a bottom-bar item marks itself (aria-current="page", data-active) with no state of the app's own.
using System;
using NetWasm.UI;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a nav link decides it is the current page.</summary>
public enum NavMatch
{
    /// <summary>The current path is the link's path or below it (<c>/projects</c> is active on <c>/projects/42</c>).</summary>
    Prefix,

    /// <summary>The current path is exactly the link's path.</summary>
    Exact,
}

/// <summary>Route helpers for navigation components.</summary>
public static class BzNav
{
    /// <summary>
    /// Whether <paramref name="href"/> is the current page (tracked: read it in a binding and it
    /// follows navigation). <c>/</c> only matches itself, so a Home link is not active everywhere.
    /// Without a router, never.
    /// </summary>
    public static bool IsActive(string? href, NavMatch match = NavMatch.Prefix)
    {
        var router = Router.Current;
        if (router is null || string.IsNullOrEmpty(href))
        {
            return false;
        }

        // Reading the path is what subscribes the caller to navigation.
        var path = router.PathName;
        var target = Strip(href!);
        if (match == NavMatch.Exact || target == "/")
        {
            return string.Equals(Strip(path), target, StringComparison.Ordinal);
        }

        return router.IsActive(target, false);
    }

    /// <summary>Navigates in the app when there is a router; otherwise does nothing.</summary>
    public static void Go(string href) => Router.Current?.Navigate(href);

    private static string Strip(string path)
    {
        var cut = path.IndexOfAny(['?', '#']);
        var p = cut < 0 ? path : path.Substring(0, cut);
        return p.Length > 1 && p.EndsWith("/", StringComparison.Ordinal) ? p.TrimEnd('/') : p;
    }
}

/// <summary>
/// An in-app link (<c>&lt;a href&gt;</c> routed through the router) that marks itself while its
/// page is open: <c>aria-current="page"</c> and <c>data-active="true"</c>, so a class such as
/// <c>data-[active=true]:font-medium</c> styles it.
/// </summary>
public sealed class BzNavLink : Component
{
    public string Href { get; set; } = "/";

    public NavMatch Match { get; set; } = NavMatch.Prefix;

    /// <summary>Overrides the route check (a link that is active for other reasons).</summary>
    public Prop<bool>? Active { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (href, match, active) = (Href, Match, Active);
        Func<bool> isActive = active is { } a ? () => a.Value : () => BzNav.IsActive(href, match);
        return Link(href,
            Attr("data-slot", "nav-link"),
            Attr("data-active", () => isActive() ? "true" : "false"),
            Attr("aria-current", () => isActive() ? "page" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// One sidebar destination in a single line: a menu row that is an in-app link, with an optional
/// icon, a trailing count and a tooltip while the sidebar is collapsed to icons. It is active while
/// its page is open. Put it inside a <see cref="BzSidebarMenu"/>.
/// </summary>
public sealed class BzSidebarNavItem : Component
{
    public string Href { get; set; } = "/";

    public string Label { get; set; } = "";

    public Icon? Icon { get; set; }

    /// <summary>A count or short note at the trailing edge (unread, open issues).</summary>
    public string? Badge { get; set; }

    public NavMatch Match { get; set; } = NavMatch.Prefix;

    public SidebarMenuButtonSize Size { get; set; } = SidebarMenuButtonSize.Default;

    protected override Node Build()
    {
        var (href, label, icon, badge, match) = (Href, Label, Icon, Badge, Match);
        var attributes = Attributes;
        return new BzSidebarMenuItem
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzSidebarMenuButton
                {
                    Active = new Prop<bool>(() => BzNav.IsActive(href, match)),
                    Tooltip = label,
                    Size = Size,
                    RenderAs = new Slot<BzRenderProps>(p => Link(href, Spread(p.Attributes), Attr("data-slot-nav", ""), Splat(attributes),
                        icon is { } i ? new BzIcon { Icon = i }.Render() : Spread(),
                        Span(label))),
                },
                badge is null ? Spread() : new BzSidebarMenuBadge { ChildContent = new Slot(() => badge) }.Render(),
            }),
        }.Render();
    }
}

/// <summary>A step of a <see cref="BzBreadcrumbTrail"/>. The last step is the current page; leave its <c>Href</c> out.</summary>
public sealed record BreadcrumbStep(string Label, string? Href = null);

/// <summary>A breadcrumb from a list of steps: links up to the last, which is the current page.</summary>
public sealed class BzBreadcrumbTrail : Component
{
    public BreadcrumbStep[] Steps { get; set; } = [];

    protected override Node Build()
    {
        var steps = Steps;
        return new BzBreadcrumb
        {
            Attributes = Attributes,
            ChildContent = new Slot(() => new BzBreadcrumbList
            {
                ChildContent = new Slot(() =>
                {
                    var parts = new Content[Math.Max(0, (steps.Length * 2) - 1)];
                    for (var i = 0; i < steps.Length; i++)
                    {
                        var step = steps[i];
                        var last = i == steps.Length - 1;
                        if (i > 0)
                        {
                            parts[(i * 2) - 1] = new BzBreadcrumbSeparator();
                        }

                        parts[i * 2] = new BzBreadcrumbItem
                        {
                            Active = last,
                            ChildContent = new Slot(() => last || step.Href is null
                                ? (Content)Text(step.Label)
                                : new BzBreadcrumbLink { RenderAs = new Slot<BzRenderProps>(p => Link(step.Href!, Spread(p.Attributes), step.Label)) }),
                        };
                    }

                    return parts;
                }),
            }),
        }.Render();
    }
}
