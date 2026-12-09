using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// A page of the ERP example: its sidebar row, bottom-bar slot, palette command, breadcrumb and route,
/// all from this one record. <see cref="Path"/> is relative to <see cref="ErpExample.Base"/> ("" is the
/// overview); <see cref="Nested"/> pages have routes of their own under them.
/// </summary>
internal sealed record ErpPage(string Label, string Path, Icon Icon, string Group, Func<Node> Build)
{
    /// <summary>Shown in the phone's bottom bar (keep it to four: the fifth slot is More).</summary>
    public bool Bottom { get; init; }

    /// <summary>The page routes below itself (/settings/*, /invoices/{id}).</summary>
    public bool Nested { get; init; }

    /// <summary>A count or note on the sidebar row.</summary>
    public string? Badge { get; init; }

    /// <summary>A line for the More page and the palette.</summary>
    public string Summary { get; init; } = "";

    public string Href => ErpExample.P(Path);

    public string Pattern => Path.Length == 0 ? "/" : "/" + Path + (Nested ? "/*" : "");

    public NavMatch Match => Path.Length == 0 ? NavMatch.Exact : NavMatch.Prefix;
}

/// <summary>
/// /examples/erp: an ERP for a made-up wholesaler, Northwind Trading AS, built only from BlaizioNw. The
/// shell (company switcher, grouped sidebar, top bar, Ctrl/Cmd+K palette, notifications, presets and a
/// phone bottom bar with More) is built once; the pages under it are nested routes. Every page is listed
/// in <see cref="Pages"/>: add a record there and it gets a sidebar row, a palette command, a breadcrumb
/// and a route.
/// </summary>
internal static class ErpExample
{
    public const string Base = "/examples/erp";

    public static string P(string page) => page.Length == 0 ? Base : Base + "/" + page;

    /// <summary>The sidebar's groups, in order. A page names one of these.</summary>
    public static readonly string[] Groups = ["Finance", "Reports", "Analysis", "Workspace", "Company"];

    /// <summary>Every page of the example, in sidebar order within its group.</summary>
    public static readonly ErpPage[] Pages =
    [
        new("Overview", "", ErpIcons.Home, "Finance", ErpFinancePages.Overview) { Bottom = true, Summary = "Key figures, revenue against cost and the month-end close." },
        new("General ledger", "ledger", ErpIcons.Ledger, "Finance", ErpFinancePages.Ledger) { Summary = "Every posting of the year, grouped, filtered and charted." },
        new("Invoices", "invoices", ErpIcons.Invoice, "Finance", ErpSalesPages.Invoices) { Bottom = true, Nested = true, Badge = "Overdue", Summary = "Customer invoices, their status and how late they are." },
        new("Profit and loss", "pnl", ErpIcons.Report, "Reports", ErpFinancePages.Pnl) { Summary = "The income statement by month, quarter and year to date." },
        new("Balance sheet", "balance", ErpIcons.Scale, "Reports", ErpFinancePages.Balance) { Summary = "Assets, liabilities and equity, with the key ratios." },
        new("Cash flow", "cashflow", ErpIcons.Cash, "Reports", ErpFinancePages.Cashflow) { Summary = "The bank balance by day and the 13-week forecast." },
        new("Statistics", "stats", ErpIcons.Stats, "Analysis", ErpStatsPage.Build) { Bottom = true, Summary = "Up to a million postings, analysed as you filter." },
        new("Budget vs actual", "budget", ErpIcons.Target, "Analysis", ErpSalesPages.Budget) { Summary = "Each department's spend against its budget, editable." },
        new("Mail", "mail", BzGlyphs.Mail, "Workspace", ErpMailPage.Build) { Bottom = true, Nested = true, Summary = "The finance inbox: customers, vendors, and replies the assistant drafts." },
        new("Notes", "notes", ErpIcons.Notes, "Workspace", ErpNotesPage.Build) { Nested = true, Summary = "Working notes in Markdown, with a scripted writing assistant." },
        new("What's new", "whats-new", BzGlyphs.Gift, "Workspace", ErpWhatsNewPage.Build) { Summary = "Northwind ERP's release notes, and the next release drafted." },
        new("Settings", "settings", ErpIcons.Settings, "Company", ErpSalesPages.Settings) { Nested = true, Summary = "Company details, accounting rules and notifications." },
    ];

    /// <summary>The bottom bar's last slot: a page listing every page that is not in the bar.</summary>
    public static readonly ErpPage More = new("More", "more", ErpIcons.More, "", ErpSalesPages.More);

    public static Node Build()
    {
        SiteJs.SetTitle("ERP example - BlaizioNw");
        Capture();
        var palette = new Signal<bool>(false);
        var notifications = new Signal<IReadOnlyList<NotificationItem>>(Notifications);

        return Div(Id("erp-example"),
            new BzAppShell
            {
                Sidebar = new Slot(Sidebar),
                TopBar = new Slot(() => new Content[]
                {
                    new BzBanner
                    {
                        Dismissible = true,
                        Attributes = [Id("erp-banner")],
                        Title = "Example app.",
                        ChildContent = new Slot(() => "An ERP built only from BlaizioNw components, with its data made in your browser."),
                        Action = new Slot(() => Link("/components", Class("font-medium text-primary underline-offset-4 hover:underline"), "Browse components")),
                    },
                    TopBar(palette, notifications),
                }),
                BottomNav = new Slot(() => new BzBottomNav
                {
                    Items = [.. Pages.Where(p => p.Bottom).Select(p => new NavTab(Short(p), p.Href, p.Icon, Match: p.Match)), new NavTab(More.Label, More.Href, More.Icon)],
                }),
                ChildContent = new Slot(() => Div(Class("mx-auto flex w-full max-w-7xl min-w-0 flex-col gap-6 px-4 py-6 md:px-8 md:py-8"),
                    Routes(NotFound, [.. Pages.Append(More).Select(p => Route(p.Pattern, _ => p.Build()))]))),
            },
            new BzCommandPalette { Open = palette, Commands = Commands() },
            ErpAssistant.Sheet());
    }

    /// <summary>A bottom-bar label: the page's name, shortened where it would not fit.</summary>
    private static string Short(ErpPage p) => p.Path switch
    {
        "ledger" => "Ledger",
        "stats" => "Statistics",
        _ => p.Label,
    };

    private static Node NotFound() => new BzEmpty
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzEmptyHeader
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzEmptyTitle { ChildContent = new Slot(() => "Page not found") },
                    new BzEmptyDescription { ChildContent = new Slot(() => "This page is not part of the ERP example.") },
                }),
            },
            new BzEmptyContent { ChildContent = new Slot(() => Link(Base, Class("text-sm font-medium text-primary"), "Back to Overview")) },
        }),
    }.Render();

    private static Content[] Sidebar() =>
    [
        new BzSidebarHeader
        {
            ChildContent = new Slot(() => new BzScopeSwitcher
            {
                Scopes = [new("nw-no", ErpData.Company, "FY 2026 · NOK"), new("nw-se", "Northwind Sverige AB", "FY 2026 · SEK"), new("nw-hold", "Northwind Holding AS", "Consolidated")],
                Attributes = [Id("erp-company")],
            }),
        },
        new BzSidebarContent
        {
            ChildContent = new Slot(() => Groups.Select(g => Group(g, Pages.Where(p => p.Group == g).Select(p => (Content)new BzSidebarNavItem
            {
                Href = p.Href,
                Label = p.Label,
                Icon = p.Icon,
                Match = p.Match,
                Badge = p.Badge == "Overdue" ? ErpData.Invoices.Count(i => i.Status == "Overdue").ToString(System.Globalization.CultureInfo.InvariantCulture) : p.Badge,
            }).ToArray())).Append(Group("Help", new BzSidebarNavItem { Href = "/components", Label = "Component docs", Icon = ErpIcons.Book })).ToArray()),
        },
        new BzSidebarFooter
        {
            ChildContent = new Slot(() => new BzUserMenu
            {
                Name = "Ingrid Solberg",
                Email = "ingrid@northwind.no",
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuItem { OnSelect = _ => BzNav.Go(P("settings")), ChildContent = new Slot(() => "Company settings") },
                    new BzDropdownMenuSeparator(),
                    new BzDropdownMenuItem { OnSelect = _ => BzNav.Go(DashboardExample.Base), ChildContent = new Slot(() => "Dashboard example") },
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
            [.. Pages.Append(More).Select(p => Route(p.Pattern, _ => Crumbs(p.Label)))])),
        End = new Slot(() => new Content[]
        {
            // Hidden through wrappers: a caller's `hidden` does not beat a component's own display class.
            Div(Class("hidden md:inline-flex"),
                new BzSearchTrigger { Open = palette, Attributes = [Id("erp-search"), Class("md:w-56 lg:w-64")] }),
            new BzSearchTrigger { Open = palette, Compact = true, Attributes = [Class("md:hidden")] },
            Div(Class("hidden lg:inline-flex"), new BzPresetSwitcher()),
            ErpAssistant.TopBarButton(),
            new BzWhatsNew
            {
                Changelog = ErpWhatsNewPage.Changelog,
                LatestSeen = ErpWhatsNewPage.Seen,
                Label = "",
                Attributes = [Id("erp-whats-new")],
            },
            new BzNotificationCenter { Items = notifications, Attributes = [Id("erp-notifications")] },
            new BzThemeToggle(),
        }),
    }.Render();

    private static Node Crumbs(string page) => new BzBreadcrumbTrail
    {
        Attributes = [Class("hidden sm:block")],
        Steps = [new("Northwind Trading", Base), new(page)],
    }.Render();

    private static PaletteCommand[] Commands() =>
    [
        .. Pages.Select(p => new PaletteCommand(p.Label, "Go to") { Href = p.Href, Icon = p.Icon, Hint = p.Summary.Length > 0 ? p.Group : null }),
        new("New invoice", "Actions") { Href = P("invoices"), Icon = BzGlyphs.Plus, Hint = "Invoices" },
        new("Analyse a million postings", "Actions") { Href = P("stats"), Icon = ErpIcons.Stats, Hint = "Statistics" },
        new("Close November", "Actions") { Href = P(""), Icon = BzGlyphs.Check, Hint = "Month-end checklist" },
        new("Ask the assistant", "Actions") { Run = () => ErpAssistant.Open.Value = true, Icon = BzGlyphs.Sparkles, Hint = "Scripted AI" },
        new("Compose an email", "Actions") { Href = P("mail"), Icon = BzGlyphs.Pencil, Hint = "Mail" },
        new("Accounting settings", "Go to") { Href = P("settings/accounting"), Hint = "Settings" },
        new("Toggle light or dark", "Preferences") { Run = ToggleTheme, Icon = BzGlyphs.Moon },
        new("Use the Nova palette", "Preferences") { Run = () => ThemePresets.Set(ThemePresets.Nova, Scripts) },
        new("Use the Nova Calm palette", "Preferences") { Run = () => ThemePresets.Set(ThemePresets.Calm, Scripts) },
        new("Dashboard example", "Help") { Href = DashboardExample.Base, Hint = "Another example app" },
        new("Component docs", "Help") { Href = "/components", Hint = "BlaizioNw" },
    ];

    private static readonly NotificationItem[] Notifications =
    [
        new("e1", "Bank file imported", "DNB operating account · 214 transactions matched", "12m ago") { Tone = StatusTone.Success, Href = P("cashflow") },
        new("e2", ErpData.Invoices.Count(i => i.Status == "Overdue").ToString(System.Globalization.CultureInfo.InvariantCulture) + " invoices are past due", "Overdue receivables need a reminder run", "1h ago") { Tone = StatusTone.Warning, Href = P("invoices") },
        new("e3", "Marketing is over budget", "Advertising, year to date", "Yesterday") { Tone = StatusTone.Danger, Href = P("budget") },
        new("e4", "VAT return for Sep-Oct filed", Time: "Mon", Read: true),
    ];

    // Commands run outside a build, so they use the services captured while the palette was built.
    private static IBzScripts Scripts = BzScripts.None;
    private static ThemeService? Theme;

    private static void ToggleTheme() =>
        Theme?.SetTheme(Theme.Resolved.Peek() == "dark" ? "light" : "dark");

    private static void Capture()
    {
        Scripts = BzScripts.Current;
        Theme = ThemeService.Current;
    }
}
