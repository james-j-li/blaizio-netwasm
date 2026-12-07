// Not in upstream Blaizio: the layout an app is built in, composed from the Sidebar family. The
// shape follows today's product dashboards (Linear, Vercel, GitHub): a quiet sidebar that collapses
// to icons, a slim top bar with the trail and global actions, a page header whose actions always
// sit top-right, and a floating bottom bar on phones.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The whole app frame: a <see cref="BzSidebar"/> (collapsible to icons, a sheet on phones, Ctrl/Cmd+B
/// toggles it), a top bar, the page, and an optional mobile bottom bar. Put the sidebar's header,
/// content and footer parts in <see cref="Sidebar"/>, a <see cref="BzTopBar"/> in
/// <see cref="TopBar"/>, and the routed page in <see cref="ChildContent"/>.
/// </summary>
public sealed class BzAppShell : Component
{
    /// <summary>The sidebar's parts: <see cref="BzSidebarHeader"/>, <see cref="BzSidebarContent"/>, <see cref="BzSidebarFooter"/>.</summary>
    public Slot? Sidebar { get; set; }

    /// <summary>The bar across the top of the page, usually a <see cref="BzTopBar"/>.</summary>
    public Slot? TopBar { get; set; }

    /// <summary>A bar for phones, usually a <see cref="BzBottomNav"/>; it hides itself on wider screens.</summary>
    public Slot? BottomNav { get; set; }

    public Slot? ChildContent { get; set; }

    /// <summary>How the sidebar collapses on desktop. Defaults to an icon rail.</summary>
    public SidebarCollapsible CollapseMode { get; set; } = SidebarCollapsible.Icon;

    /// <summary><see cref="SidebarVariant.Inset"/> frames the page as a raised card beside the sidebar.</summary>
    public SidebarVariant Variant { get; set; } = SidebarVariant.Sidebar;

    public string SidebarWidth { get; set; } = "15rem";

    public bool DefaultOpen { get; set; } = true;

    /// <summary>Controlled expanded state of the sidebar.</summary>
    public Signal<bool>? Open { get; set; }

    protected override Node Build()
    {
        var (sidebar, topBar, bottomNav, child) = (Sidebar, TopBar, BottomNav, ChildContent);
        var (collapse, variant) = (CollapseMode, Variant);
        var attributes = Attributes;
        return new BzSidebarProvider
        {
            Width = SidebarWidth,
            DefaultOpen = DefaultOpen,
            Open = Open,
            Attributes = [Attr("data-slot", "app-shell"), Splat(attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzSidebar
                {
                    CollapseMode = collapse,
                    Variant = variant,
                    MobileTitle = "Navigation",
                    MobileDescription = "The app's main navigation.",
                    ChildContent = sidebar,
                },
                new BzSidebarInset
                {
                    Attributes = [Class("bz-app-shell-main min-w-0")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        topBar is null ? Spread() : topBar,
                        Div(Attr("data-slot", "app-shell-content"), Class("flex min-w-0 flex-1 flex-col" + (bottomNav is null ? "" : " pb-20 md:pb-0")),
                            child is null ? Spread() : child),
                        bottomNav is null ? Spread() : bottomNav,
                    }),
                },
            }),
        }.Render();
    }
}

/// <summary>
/// The slim bar across the top of the page: the sidebar toggle, then <see cref="Start"/> (a
/// breadcrumb), <see cref="ChildContent"/> in the middle, and <see cref="End"/> (search, alerts,
/// theme, account) on the trailing edge. Sticky, with a light blur over scrolled content.
/// </summary>
public sealed class BzTopBar : Component
{
    /// <summary>Show the sidebar toggle at the start. On by default; it does nothing outside an app shell.</summary>
    public bool ShowSidebarTrigger { get; set; } = true;

    public Slot? Start { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot? End { get; set; }

    protected override Node Build()
    {
        var context = Use(SidebarContext.Context);
        var trigger = ShowSidebarTrigger && context is not null;
        return Header(
            Attr("data-slot", "top-bar"),
            Primitive.Splat(Attributes,
                "bz-top-bar sticky top-0 z-20 flex h-12 shrink-0 items-center gap-2 border-b border-border/70 " +
                "bg-background/85 px-3 backdrop-blur-md md:px-4"),
            trigger
                ? Spread(
                    new BzSidebarTrigger { Attributes = [Class("-ms-1 text-muted-foreground hover:text-foreground")] }.Render(),
                    new BzSeparator { Orientation = Orientation.Vertical, Attributes = [Class("me-1 data-[orientation=vertical]:h-4")] }.Render())
                : Spread(),
            Div(Class("flex min-w-0 items-center gap-2"), Start is null ? Spread() : Start),
            Div(Class("flex min-w-0 flex-1 items-center justify-center gap-2"), ChildContent is null ? Spread() : ChildContent),
            Div(Class("flex shrink-0 items-center gap-1"), End is null ? Spread() : End));
    }
}

/// <summary>
/// The head of a page: an optional breadcrumb, the title and a line of description, small
/// <see cref="Meta"/> (status, owner) under it, <see cref="Actions"/> on the trailing edge, and
/// <see cref="Tabs"/> (a <see cref="BzNavTabs"/>) along the bottom.
/// </summary>
public sealed class BzPageHeader : Component
{
    public string Title { get; set; } = "";

    public string? Description { get; set; }

    public BreadcrumbStep[]? Breadcrumbs { get; set; }

    public Slot? Meta { get; set; }

    public Slot? Actions { get; set; }

    public Slot? Tabs { get; set; }

    protected override Node Build()
    {
        var (title, description, crumbs, meta, actions, tabs) = (Title, Description, Breadcrumbs, Meta, Actions, Tabs);
        return Div(
            Attr("data-slot", "page-header"),
            Primitive.Splat(Attributes, "bz-page-header flex flex-col gap-4" + (tabs is null ? "" : " border-b border-border/70")),
            crumbs is { Length: > 0 } ? new BzBreadcrumbTrail { Steps = crumbs }.Render() : Spread(),
            Div(Class("flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between"),
                Div(Class("flex min-w-0 flex-col gap-1"),
                    H1(Attr("data-slot", "page-header-title"), Class("bz-font-heading m-0 truncate text-2xl font-semibold tracking-tight text-foreground"), title),
                    description is null ? Spread() : P(Attr("data-slot", "page-header-description"), Class("m-0 text-sm text-muted-foreground"), description),
                    meta is null ? Spread() : Div(Class("mt-1 flex flex-wrap items-center gap-2 text-xs text-muted-foreground"), meta)),
                actions is null ? Spread() : Div(Attr("data-slot", "page-header-actions"), Class("flex shrink-0 flex-wrap items-center gap-2"), actions)),
            tabs is null ? Spread() : Div(Class("-mb-px"), tabs));
    }
}
