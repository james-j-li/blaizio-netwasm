using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>The navigation layer: route-aware links, the shell, routed tabs, the palette and the bottom bar.</summary>
public sealed class AppShellTests : IDisposable
{
    public AppShellTests() => Router.Install(new MemoryHistory(), "/");

    public void Dispose() => Router.Reset();

    private Router? _router;

    // The router belongs to the app, so each render installs its own, at the given path.
    private TestRenderer Render(Func<Node> app, FakeScripts? scripts = null, string path = "/") =>
        TestRenderer.Render(new Host(() =>
        {
            Router.Install(new MemoryHistory(), "/");
            _router = Router.Current!;
            _router.Navigate(path, true);
            return app();
        }), new Services().Add<IBzScripts>(scripts ?? new FakeScripts()));

    [Theory]
    [InlineData("/projects", "/projects", NavMatch.Prefix, true)]
    [InlineData("/projects/42", "/projects", NavMatch.Prefix, true)]
    [InlineData("/projects/42", "/projects", NavMatch.Exact, false)]
    [InlineData("/projectsx", "/projects", NavMatch.Prefix, false)]
    [InlineData("/projects", "/", NavMatch.Prefix, false)]
    [InlineData("/", "/", NavMatch.Prefix, true)]
    [InlineData("/settings?tab=1", "/settings", NavMatch.Exact, true)]
    public void A_link_is_active_on_its_page_and_below_it_unless_exact(string current, string href, NavMatch match, bool expected)
    {
        Router.Current!.Navigate(current);
        Assert.Equal(expected, BzNav.IsActive(href, match));
    }

    [Fact]
    public void Without_a_router_nothing_is_active()
    {
        Router.Reset();
        Assert.False(BzNav.IsActive("/"));
    }

    [Fact]
    public void Sidebar_rows_follow_navigation()
    {
        using var r = Render(() => new BzAppShell
        {
            Sidebar = new Slot(() => new BzSidebarContent
            {
                ChildContent = new Slot(() => new BzSidebarMenu
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSidebarNavItem { Href = "/", Label = "Home", Match = NavMatch.Exact },
                        new BzSidebarNavItem { Href = "/issues", Label = "Issues", Badge = "4" },
                    }),
                }),
            }),
            TopBar = new Slot(() => new BzTopBar { Start = new Slot(() => "Trail") }),
            ChildContent = new Slot(() => P("Page")),
        }.Render());

        var rows = r.FindAll("[data-sidebar=menu-button]");
        Assert.Equal(2, rows.Count);
        Assert.Equal("page", rows[0].GetAttribute("aria-current"));
        Assert.Equal("false", rows[1].GetAttribute("data-active"));
        Assert.Equal("a", rows[1].Tag);
        Assert.Equal("/issues", rows[1].GetAttribute("href"));
        Assert.Equal("4", r.Find("[data-sidebar=menu-badge]").Text);

        _router!.Navigate("/issues/12");
        Assert.Null(rows[0].GetAttribute("aria-current"));
        Assert.Equal("true", rows[1].GetAttribute("data-active"));

        // The top bar carries the sidebar toggle, then the caller's start content.
        Assert.EndsWith("Trail", r.Find("[data-slot=top-bar]").Text);
        Assert.NotNull(r.Find("[data-slot=top-bar] [data-sidebar=trigger]"));
        Assert.Equal("Page", r.Find("[data-slot=app-shell-content] p").Text);
    }

    [Fact]
    public void Routed_tabs_mark_the_open_page()
    {
        using var r = Render(() => new BzNavTabs
        {
            Items = [new("General", "/settings"), new("Billing", "/settings/billing", Count: "2")],
        }.Render(), path: "/settings/billing");

        var tabs = r.FindAll("[data-slot=nav-tab]");
        Assert.Equal("false", tabs[0].GetAttribute("data-active"));
        Assert.Equal("page", tabs[1].GetAttribute("aria-current"));
        Assert.Equal("2", r.Find("[data-slot=nav-tab-count]").Text);
    }

    [Fact]
    public void Local_tabs_switch_without_navigating()
    {
        var selected = new Signal<string>("a");
        using var r = Render(() => new BzNavTabs { Variant = NavTabsVariant.Pill, Selected = selected, Items = [new("A", "a"), new("B", "b")] }.Render());

        r.Click(r.FindAll("[data-slot=nav-tab]")[1]);
        Assert.Equal("b", selected.Value);
        Assert.Equal("true", r.FindAll("[data-slot=nav-tab]")[1].GetAttribute("data-active"));
        Assert.Equal("/", _router!.PathName);
    }

    [Fact]
    public void The_breadcrumb_trail_links_every_step_but_the_last()
    {
        using var r = Render(() => new BzBreadcrumbTrail { Steps = [new("Home", "/"), new("Projects", "/projects"), new("Atlas")] }.Render());
        Assert.Equal(2, r.FindAll("a").Count);
        Assert.Equal("Atlas", r.Find("[aria-current=page]").Text);
        Assert.Equal(2, r.FindAll("[data-slot=breadcrumb-separator]").Count);
    }

    [Fact]
    public void The_page_header_lays_out_title_description_actions_and_tabs()
    {
        using var r = Render(() => new BzPageHeader
        {
            Title = "Overview",
            Description = "Your workspace at a glance.",
            Actions = new Slot(() => new BzButton { ChildContent = new Slot(() => "New") }),
            Tabs = new Slot(() => new BzNavTabs { Items = [new("One", "/one")] }),
        }.Render());

        Assert.Equal("Overview", r.Find("h1").Text);
        Assert.Equal("Your workspace at a glance.", r.Find("[data-slot=page-header-description]").Text);
        Assert.Equal("New", r.Find("[data-slot=page-header-actions] button").Text);
        Assert.NotNull(r.Find("[data-slot=page-header] [data-slot=nav-tabs]"));
    }

    [Fact]
    public void The_palette_opens_with_its_hotkey_runs_a_command_and_lists_it_as_recent()
    {
        var scripts = new FakeScripts();
        var open = new Signal<bool>(false);
        var ran = 0;
        using var r = Render(() => Div(
            new BzSearchTrigger { Open = open },
            new BzCommandPalette
            {
                Open = open,
                Commands =
                [
                    new("Go to Issues", "Navigation") { Href = "/issues" },
                    new("Create issue", "Actions") { Run = () => ran++, Shortcut = "c" },
                ],
            }), scripts);

        Assert.Empty(r.FindAll("[data-slot=palette-item]"));
        scripts.Find("hotkeys.createHotkey").Callback("OnHotkey");
        Assert.True(open.Value);
        Assert.Equal(2, r.FindAll("[data-slot=palette-item]").Count);
        Assert.Empty(r.FindAll("[data-slot=palette-recent]"));

        r.Click(r.FindAll("[data-slot=palette-item]")[0]);
        Assert.False(open.Value);
        Assert.Equal("/issues", _router!.PathName);

        r.Click(r.Find("[data-slot=search-trigger]"));
        Assert.True(open.Value);
        Assert.Equal("Go to Issues", r.Find("[data-slot=palette-recent] [data-slot=palette-item]").Text);

        r.Click(r.FindAll("[data-slot=palette-item]").Last(e => e.Text.Contains("Create issue")));
        Assert.Equal(1, ran);
    }

    [Fact]
    public void The_bottom_bar_marks_the_open_page_and_keeps_five_items()
    {
        using var r = Render(() => new BzBottomNav
        {
            Items = [new("Home", "/", Match: NavMatch.Exact), new("Inbox", "/inbox"), new("C", "/c"), new("D", "/d"), new("E", "/e"), new("F", "/f")],
        }.Render(), path: "/inbox");

        var items = r.FindAll("[data-slot=bottom-nav-item]");
        Assert.Equal(5, items.Count);
        Assert.Equal("page", items[1].GetAttribute("aria-current"));
        Assert.Null(items[0].GetAttribute("aria-current"));
    }

    [Fact]
    public void The_scope_switcher_shows_the_selected_scope_and_switches()
    {
        var selected = new Signal<string>("b");
        ScopeOption? picked = null;
        using var r = Render(() => new BzScopeSwitcher
        {
            Scopes = [new("a", "Acme Inc", "Pro"), new("b", "Blaizio Labs", "Free")],
            Selected = selected,
            OnSelect = s => picked = s,
        }.Render());

        Assert.Equal("Blaizio Labs", r.Find("[data-slot=scope-name]").Text);
        Assert.Equal("BL", r.Find("[data-slot=scope-tile]").Text);
        r.Click(r.Find("[data-sidebar=menu-button]"));
        r.Click(r.Find("[data-scope=a]"));
        Assert.Equal("a", selected.Value);
        Assert.Equal("Acme Inc", picked?.Name);
        Assert.Equal("Acme Inc", r.Find("[data-slot=scope-name]").Text);
    }

    [Theory]
    [InlineData("Acme Inc", "AI")]
    [InlineData("blaizio", "BL")]
    [InlineData("x", "X")]
    [InlineData("", "?")]
    public void Scope_initials(string name, string expected) => Assert.Equal(expected, ScopeOption.InitialsOf(name));

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
