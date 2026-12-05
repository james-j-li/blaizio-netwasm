using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SidebarSection
{
    public const string Title = "Sidebar";

    // The gallery page has no CSS reset (an app's preflight would do this), so lists keep bullets.
    private static Content NoBullets => Style("list-style:none;margin:0;padding-inline-start:0");

    public static Node Build()
    {
        var open = new Signal<bool>(true);
        var active = new Signal<string>("Inbox");
        var search = new Signal<string>("");

        Content Row(string label, Icon icon, string? badge = null) => new BzSidebarMenuItem
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzSidebarMenuButton
                {
                    Tooltip = label,
                    Active = new Prop<bool>(() => active.Value == label),
                    OnClick = () => active.Value = label,
                    Attributes = [Attr("data-testid", "row-" + label.ToLowerInvariant())],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, Span(Text(label)) }),
                },
                badge is null ? Spread() : new BzSidebarMenuBadge { ChildContent = new Slot(() => badge) },
            }),
        };

        // The transform makes this box the containing block of the sidebar's fixed panel, so the
        // demo stays inside the section instead of covering the page.
        return Div(
            Style("position:relative;height:26rem;overflow:hidden;transform:translateZ(0);border:1px solid var(--border);border-radius:0.75rem"),
            Attr("id", "sidebar-demo"),
            new BzSidebarProvider
            {
                Open = open,
                PersistState = false,
                Attributes = [Style("min-height:0;height:100%")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSidebar
                    {
                        CollapseMode = SidebarCollapsible.Icon,
                        Attributes = [Style("height:100%")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSidebarHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzSidebarInput { Value = search, Placeholder = "Search", Attributes = [Id("sidebar-search")] },
                                }),
                            },
                            new BzSidebarContent
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzSidebarGroup
                                    {
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzSidebarGroupLabel { ChildContent = new Slot(() => "Mail") },
                                            new BzSidebarGroupAction { Attributes = [Attr("aria-label", "New folder")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Plus }) },
                                            new BzSidebarGroupContent
                                            {
                                                ChildContent = new Slot(() => new BzSidebarMenu
                                                {
                                                    Attributes = [NoBullets],
                                                    ChildContent = new Slot(() => new Content[]
                                                    {
                                                        Row("Inbox", BzGlyphs.Menu2, "24"),
                                                        Row("Search", BzGlyphs.Search),
                                                        Row("Settings", BzGlyphs.DotsVertical),
                                                        new BzSidebarMenuItem
                                                        {
                                                            ChildContent = new Slot(() => new Content[]
                                                            {
                                                                new BzSidebarMenuButton { Tooltip = "Folders", ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.ChevronDown }, Span(Text("Folders")) }) },
                                                                new BzSidebarMenuAction { ShowOnHover = true, Attributes = [Attr("aria-label", "More")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Dots }) },
                                                                new BzSidebarMenuSub
                                                                {
                                                                    Attributes = [Style("list-style:none;margin-block:0")],
                                                                    ChildContent = new Slot(() => new Content[]
                                                                    {
                                                                        new BzSidebarMenuSubItem { ChildContent = new Slot(() => new BzSidebarMenuSubButton { Attributes = [Attr("href", "#work")], ChildContent = new Slot(() => Span(Text("Work"))) }) },
                                                                        new BzSidebarMenuSubItem { ChildContent = new Slot(() => new BzSidebarMenuSubButton { Active = true, Attributes = [Attr("href", "#home")], ChildContent = new Slot(() => Span(Text("Home"))) }) },
                                                                    }),
                                                                },
                                                            }),
                                                        },
                                                        new BzSidebarMenuItem { ChildContent = new Slot(() => new BzSidebarMenuSkeleton { ShowIcon = true }) },
                                                    }),
                                                }),
                                            },
                                        }),
                                    },
                                }),
                            },
                            new BzSidebarSeparator(),
                            new BzSidebarFooter
                            {
                                ChildContent = new Slot(() => new BzSidebarMenu
                                {
                                    Attributes = [NoBullets],
                                    ChildContent = new Slot(() => Row("Account", BzGlyphs.Circle)),
                                }),
                            },
                            new BzSidebarRail(),
                        }),
                    },
                    new BzSidebarInset
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            El("header", Style("display:flex;align-items:center;gap:0.5rem;padding:0.5rem;border-bottom:1px solid var(--border)"),
                                new BzSidebarTrigger { Attributes = [Id("sidebar-trigger")] },
                                Span(Id("sidebar-state"), Text(() => open.Value ? "expanded" : "collapsed"))),
                            Div(Style("padding:1rem"), Span(Id("sidebar-active"), Text(() => active.Value)), Text(" "), Span(Id("sidebar-query"), Text(() => search.Value))),
                        }),
                    },
                }),
            });
    }
}
