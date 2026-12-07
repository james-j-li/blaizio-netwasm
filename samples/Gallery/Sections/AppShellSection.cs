using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

/// <summary>
/// The app frame: workspace switcher, sidebar rows, top bar with trail, search, alerts and account,
/// and a page header with tabs. Rows here are local buttons; in an app, BzSidebarNavItem rows are
/// links that follow the router (see the Dashboard example on the website).
/// </summary>
internal static class AppShellSection
{
    public const string Title = "App Shell";

    private static readonly Icon Home = new("""<path d="M5 12l-2 0l9 -9l9 9l-2 0" /><path d="M5 12v7a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-7" />""", IconKind.Outline);
    private static readonly Icon Inbox = new("""<path d="M4 6a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-12" /><path d="M4 13h3l3 3h4l3 -3h3" />""", IconKind.Outline);
    private static readonly Icon Folder = new("""<path d="M5 4h4l3 3h7a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-11a2 2 0 0 1 2 -2" />""", IconKind.Outline);

    public static Node Build()
    {
        var active = new Signal<string>("Overview");
        var tab = new Signal<string>("activity");
        var paletteOpen = new Signal<bool>(false);

        Content Row(string label, Icon icon, string? badge = null) => new BzSidebarMenuItem
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzSidebarMenuButton
                {
                    Tooltip = label,
                    Active = new Prop<bool>(() => active.Value == label),
                    OnClick = () => active.Value = label,
                    Attributes = [Attr("data-testid", "shell-row-" + label.ToLowerInvariant())],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, Span(label) }),
                },
                badge is null ? Spread() : new BzSidebarMenuBadge { ChildContent = new Slot(() => badge) },
            }),
        };

        // The transform makes this box the containing block of the sidebar's fixed panel, so the
        // demo stays inside the section instead of covering the page.
        return Div(
            Attr("id", "app-shell-demo"),
            Style("position:relative;height:30rem;overflow:hidden;transform:translateZ(0);border:1px solid var(--border);border-radius:0.75rem"),
            new BzAppShell
            {
                DefaultOpen = true,
                Attributes = [Style("min-height:0;height:100%")],
                Sidebar = new Slot(() => new Content[]
                {
                    new BzSidebarHeader
                    {
                        ChildContent = new Slot(() => new BzScopeSwitcher
                        {
                            Scopes = [new("acme", "Acme Inc", "Pro plan"), new("labs", "Blaizio Labs", "Free")],
                            OnAdd = () => { },
                        }),
                    },
                    new BzSidebarContent
                    {
                        ChildContent = new Slot(() => new BzSidebarGroup
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzSidebarGroupLabel { ChildContent = new Slot(() => "Workspace") },
                                new BzSidebarMenu
                                {
                                    Attributes = [Style("list-style:none;margin:0;padding:0")],
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        Row("Overview", Home),
                                        Row("Inbox", Inbox, "4"),
                                        Row("Projects", Folder),
                                    }),
                                },
                            }),
                        }),
                    },
                    new BzSidebarFooter
                    {
                        ChildContent = new Slot(() => new BzUserMenu
                        {
                            Name = "Ada Lovelace",
                            Email = "ada@example.com",
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzDropdownMenuItem { ChildContent = new Slot(() => "Profile") },
                                new BzDropdownMenuItem { ChildContent = new Slot(() => "Sign out") },
                            }),
                        }),
                    },
                }),
                TopBar = new Slot(() => new BzTopBar
                {
                    Start = new Slot(() => Span(Id("shell-active"), Class("text-sm font-medium"), Text(() => active.Value))),
                    End = new Slot(() => new Content[]
                    {
                        new BzSearchTrigger { Open = paletteOpen, Compact = true },
                        new BzNotificationCenter
                        {
                            Items = new Signal<IReadOnlyList<NotificationItem>>(new[]
                            {
                                new NotificationItem("1", "Build failed on main", "web · 2 minutes ago") { Tone = StatusTone.Danger },
                                new NotificationItem("2", "Grace invited you to Atlas"),
                            }),
                        },
                        new BzUserMenu { Name = "Ada Lovelace", Email = "ada@example.com", Compact = true },
                    }),
                }),
                ChildContent = new Slot(() => Div(Class("flex flex-col gap-4 p-4"),
                    new BzPageHeader
                    {
                        Title = "Overview",
                        Description = "Everything happening in Acme Inc.",
                        Actions = new Slot(() => new BzButton { Size = ButtonSize.Sm, ChildContent = new Slot(() => "New project") }),
                        Tabs = new Slot(() => new BzNavTabs { Selected = tab, Items = [new("Activity", "activity"), new("Insights", "insights"), new("Members", "members", Count: "8")] }),
                    },
                    P(Class("m-0 text-sm text-muted-foreground"), Text(() => "Tab: " + tab.Value)))),
            },
            new BzCommandPalette
            {
                Open = paletteOpen,
                Hotkey = null,
                Commands = [new("Overview", "Go to") { Run = () => active.Value = "Overview" }, new("Inbox", "Go to") { Run = () => active.Value = "Inbox" }],
            });
    }
}
