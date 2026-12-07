using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /examples/dashboard: a whole product app built only from BlaizioNw. The app shell (workspace
/// switcher, routed sidebar, top bar, Ctrl/Cmd+K palette, "?" shortcuts, notifications, the preset
/// switcher and a phone bottom bar) is built once; the pages under it are nested routes, so moving
/// between them keeps the shell, its state and the open sidebar.
/// </summary>
internal static class DashboardExample
{
    public const string Base = "/examples/dashboard";

    private static string P(string page) => page.Length == 0 ? Base : Base + "/" + page;

    public static Node Build()
    {
        SiteJs.SetTitle("Dashboard example - BlaizioNw");
        Capture();
        var palette = new Signal<bool>(false);
        var shortcuts = new Signal<bool>(false);
        var notifications = new Signal<IReadOnlyList<NotificationItem>>(DashboardData.Notifications);

        return Div(Id("dashboard-example"),
            new BzAppShell
            {
                Sidebar = new Slot(() => Sidebar(shortcuts)),
                TopBar = new Slot(() => new Content[]
                {
                    new BzBanner
                    {
                        Dismissible = true,
                        Attributes = [Id("example-banner")],
                        Title = "Example app.",
                        ChildContent = new Slot(() => "Every piece of this page is a BlaizioNw component, written in C#."),
                        Action = new Slot(() => Link("/components", Class("font-medium text-primary underline-offset-4 hover:underline"), "Browse components")),
                    },
                    TopBar(palette, notifications),
                }),
                BottomNav = new Slot(() => new BzBottomNav
                {
                    Items =
                    [
                        new("Overview", P(""), DashboardIcons.Home, Match: NavMatch.Exact),
                        new("Issues", P("issues"), DashboardIcons.Issues),
                        new("Projects", P("projects"), DashboardIcons.Folder),
                        new("Activity", P("activity"), DashboardIcons.Activity),
                        new("Settings", P("settings"), DashboardIcons.Settings),
                    ],
                }),
                ChildContent = new Slot(() => Div(Class("mx-auto flex w-full max-w-6xl flex-col gap-6 px-4 py-6 md:px-8 md:py-8"),
                    Routes(
                        NotFound,
                        Route("/", _ => DashboardPages.Overview()),
                        Route("/issues", _ => DashboardPages.Issues()),
                        Route("/projects", _ => DashboardPages.Projects()),
                        Route("/activity", _ => DashboardPages.Activity()),
                        Route("/settings/*", _ => DashboardPages.Settings())))),
            },
            new BzCommandPalette { Open = palette, Commands = Commands(shortcuts) },
            new BzShortcutsDialog
            {
                Open = shortcuts,
                Groups =
                [
                    new("General", [new("mod+k", "Open the command palette"), new("mod+b", "Collapse or expand the sidebar"), new("shift+?", "Show keyboard shortcuts")]),
                    new("In lists", [new("up", "Previous item"), new("down", "Next item"), new("enter", "Open")]),
                ],
            });
    }

    private static Node NotFound() => new BzEmpty
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzEmptyHeader
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzEmptyTitle { ChildContent = new Slot(() => "Page not found") },
                    new BzEmptyDescription { ChildContent = new Slot(() => "This page is not part of the example.") },
                }),
            },
            new BzEmptyContent { ChildContent = new Slot(() => Link(Base, Class("text-sm font-medium text-primary"), "Back to Overview")) },
        }),
    }.Render();

    private static Content[] Sidebar(Signal<bool> shortcuts) =>
    [
        new BzSidebarHeader
        {
            ChildContent = new Slot(() => new BzScopeSwitcher
            {
                Scopes = [new("acme", "Acme Inc", "Pro plan"), new("labs", "Blaizio Labs", "Free plan"), new("north", "Northwind", "Enterprise")],
                OnAdd = () => { },
                Attributes = [Id("scope-switcher")],
            }),
        },
        new BzSidebarContent
        {
            ChildContent = new Slot(() => new Content[]
            {
                Group("Platform",
                    new BzSidebarNavItem { Href = P(""), Label = "Overview", Icon = DashboardIcons.Home, Match = NavMatch.Exact },
                    new BzSidebarNavItem { Href = P("issues"), Label = "Issues", Icon = DashboardIcons.Issues, Badge = "12" },
                    new BzSidebarNavItem { Href = P("projects"), Label = "Projects", Icon = DashboardIcons.Folder },
                    new BzSidebarNavItem { Href = P("activity"), Label = "Activity", Icon = DashboardIcons.Activity }),
                Group("Workspace",
                    new BzSidebarNavItem { Href = P("settings"), Label = "Settings", Icon = DashboardIcons.Settings },
                    new BzSidebarNavItem { Href = "/components", Label = "Component docs", Icon = DashboardIcons.Book }),
            }),
        },
        new BzSidebarFooter
        {
            ChildContent = new Slot(() => new BzUserMenu
            {
                Name = "Ada Lovelace",
                Email = "ada@acme.dev",
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuItem { OnSelect = _ => BzNav.Go(P("settings")), ChildContent = new Slot(() => "Account settings") },
                    new BzDropdownMenuItem
                    {
                        OnSelect = _ => shortcuts.Value = true,
                        ChildContent = new Slot(() => new Content[] { Span("Keyboard shortcuts"), new BzDropdownMenuShortcut { ChildContent = new Slot(() => "?") } }),
                    },
                    new BzDropdownMenuSeparator(),
                    new BzDropdownMenuItem { OnSelect = _ => BzNav.Go("/"), ChildContent = new Slot(() => "Back to BlaizioNw") },
                }),
            }),
        },
        new BzSidebarRail(),
    ];

    private static Content Group(string label, params Content[] rows) => new BzSidebarGroup
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzSidebarGroupLabel { ChildContent = new Slot(() => label) },
            new BzSidebarGroupContent { ChildContent = new Slot(() => new BzSidebarMenu { ChildContent = new Slot(() => rows) }) },
        }),
    };

    private static Node TopBar(Signal<bool> palette, Signal<IReadOnlyList<NotificationItem>> notifications) => new BzTopBar
    {
        // The trail follows the page: nested routes, relative to the example's base.
        Start = new Slot(() => Routes(
            () => Crumbs("Not found"),
            Route("/", _ => Crumbs("Overview")),
            Route("/issues", _ => Crumbs("Issues")),
            Route("/projects", _ => Crumbs("Projects")),
            Route("/activity", _ => Crumbs("Activity")),
            Route("/settings/*", _ => Crumbs("Settings")))),
        End = new Slot(() => new Content[]
        {
            // A caller's `hidden` does not beat a component's own display class (Tw.Merge joins classes,
            // it does not resolve conflicts), so the parts that only show on wider screens sit in a
            // wrapper that does the hiding. Left visible, they pushed the page wider than a phone.
            Div(Class("hidden md:inline-flex"),
                new BzSearchTrigger { Open = palette, Attributes = [Id("dashboard-search"), Class("md:w-56 lg:w-64")] }),
            new BzSearchTrigger { Open = palette, Compact = true, Attributes = [Class("md:hidden")] },
            Div(Class("hidden lg:inline-flex"), new BzPresetSwitcher()),
            new BzNotificationCenter { Items = notifications, Attributes = [Id("dashboard-notifications")] },
            new BzThemeToggle(),
        }),
    }.Render();

    private static Node Crumbs(string page) => new BzBreadcrumbTrail
    {
        Attributes = [Class("hidden sm:block")],
        Steps = [new("Acme Inc", Base), new(page)],
    }.Render();

    private static PaletteCommand[] Commands(Signal<bool> shortcuts) =>
    [
        new("Overview", "Go to") { Href = P(""), Icon = DashboardIcons.Home },
        new("Issues", "Go to") { Href = P("issues"), Icon = DashboardIcons.Issues },
        new("Projects", "Go to") { Href = P("projects"), Icon = DashboardIcons.Folder },
        new("Activity", "Go to") { Href = P("activity"), Icon = DashboardIcons.Activity },
        new("Settings", "Go to") { Href = P("settings"), Icon = DashboardIcons.Settings },
        new("Billing", "Go to") { Href = P("settings/billing"), Hint = "Settings" },
        new("Create issue", "Actions") { Href = P("issues"), Icon = BzGlyphs.Plus, Shortcut = "c" },
        new("Invite a teammate", "Actions") { Href = P("settings/members"), Hint = "Members" },
        new("Toggle light or dark", "Preferences") { Run = ToggleTheme, Icon = BzGlyphs.Moon },
        new("Use the Nova palette", "Preferences") { Run = () => ThemePresets.Set(ThemePresets.Nova, Scripts) },
        new("Use the Nova Calm palette", "Preferences") { Run = () => ThemePresets.Set(ThemePresets.Calm, Scripts) },
        new("Keyboard shortcuts", "Help") { Run = () => shortcuts.Value = true, Shortcut = "shift+?" },
        new("Component docs", "Help") { Href = "/components", Hint = "BlaizioNw" },
    ];

    // Commands run outside a build, so they use the services captured while the palette was built.
    private static IBzScripts Scripts = BzScripts.None;
    private static ThemeService? Theme;

    private static void ToggleTheme() =>
        Theme?.SetTheme(Theme.Resolved.Peek() == "dark" ? "light" : "dark");

    /// <summary>Captures the app's script bridge and theme for the palette's preference commands. Call while building.</summary>
    public static void Capture()
    {
        Scripts = BzScripts.Current;
        Theme = ThemeService.Current;
    }

    internal static string Number(double value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
