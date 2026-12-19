using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

[Collection("Timers")]
public class SidebarTests
{
    private static Node Layout(Signal<bool>? open = null, bool persist = true, Action? onRow = null, Signal<bool>? disabled = null) => new BzSidebarProvider
    {
        Open = open,
        PersistState = persist,
        ChildContent = new Slot(() => new Content[]
        {
            new BzSidebar
            {
                CollapseMode = SidebarCollapsible.Icon,
                ChildContent = new Slot(() => new BzSidebarMenu
                {
                    ChildContent = new Slot(() => new BzSidebarMenuItem
                    {
                        ChildContent = new Slot(() => new BzSidebarMenuButton
                        {
                            Tooltip = "Inbox",
                            Active = true,
                            Disabled = disabled ?? new Signal<bool>(false),
                            OnClick = onRow,
                            Attributes = [Id("row")],
                            ChildContent = new Slot(() => Span(Text("Inbox"))),
                        }),
                    }),
                }),
            },
            new BzSidebarInset { ChildContent = new Slot(() => new BzSidebarTrigger { Attributes = [Id("trigger")] }) },
        }),
    }.Render();

    private static (TestRenderer r, FakeScripts scripts) Render(Func<Node> app)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(new Host(app), new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void The_trigger_collapses_the_panel_to_icons_and_the_choice_is_persisted()
    {
        var (r, scripts) = Render(() => Layout());
        using (r)
        {
            var panel = r.Find("[data-slot=sidebar]");
            Assert.Equal("expanded", panel.GetAttribute("data-state"));
            Assert.Equal("", panel.GetAttribute("data-collapsible"));

            r.Click(r.Find("#trigger"));

            Assert.Equal("collapsed", panel.GetAttribute("data-state"));
            Assert.Equal("icon", panel.GetAttribute("data-collapsible"));
            Assert.Contains("sidebar.setCookie", scripts.Calls);
        }
    }

    // Whether the viewport is a phone's is a reading of the page: read on mount, so the first render (what a
    // prerendered or server-rendered page has) is the desktop panel, and a phone turns it into the sheet after.
    [Fact]
    public async Task A_phone_viewport_is_read_on_mount_not_while_building()
    {
        var was = BrowserReadings.MatchMedia;
        BrowserReadings.MatchMedia = _ => true;
        try
        {
            var page = await NetWasm.UI.Server.ServerRenderer.RenderAsync(
                () => new Host(() => Layout()),
                new NetWasm.UI.Server.ServerRenderOptions { Path = "/" });
            Assert.Contains("data-slot=\"sidebar-gap\"", page.Html);

            var (r, _) = Render(() => Layout());
            using (r)
            {
                Assert.Empty(r.FindAll("[data-slot=sidebar-gap]"));
            }
        }
        finally
        {
            BrowserReadings.MatchMedia = was;
        }
    }

    [Fact]
    public void A_controlled_sidebar_follows_its_signal_and_writes_no_cookie()
    {
        var open = new Signal<bool>(true);
        var (r, scripts) = Render(() => Layout(open));
        using (r)
        {
            r.Click(r.Find("#trigger"));
            Assert.False(open.Peek());

            open.Value = true;
            Assert.Equal("expanded", r.Find("[data-slot=sidebar]").GetAttribute("data-state"));
            Assert.DoesNotContain("sidebar.setCookie", scripts.Calls);
        }
    }

    [Fact]
    public void Ctrl_or_cmd_b_toggles_it()
    {
        var (r, scripts) = Render(() => Layout(persist: false));
        using (r)
        {
            var hotkey = scripts.Find("hotkeys.createHotkey");
            Assert.Equal("mod+b", hotkey.Args.ToJson().Split('"')[1]);
            hotkey.Callback("OnHotkey");
            Assert.Equal("collapsed", r.Find("[data-slot=sidebar]").GetAttribute("data-state"));
        }
    }

    [Fact]
    public void Below_the_breakpoint_it_becomes_a_sheet_that_the_trigger_opens()
    {
        var (r, scripts) = Render(() => Layout(persist: false));
        using (r)
        {
            scripts.Find("sidebar.observeMobile").Callback("OnMobileChanged", "[true]");
            Assert.Empty(r.FindAll("[data-slot=sidebar-container]"));
            Assert.Empty(r.FindAll("[data-mobile=true]"));

            r.Click(r.Find("#trigger"));

            var sheet = r.Find("[data-mobile=true]");
            Assert.Equal("dialog", sheet.GetAttribute("role"));
            Assert.Contains("--sidebar-width:18rem", sheet.GetAttribute("style"));
            Assert.NotNull(r.Find("[data-mobile=true] #row"));
        }
    }

    [Fact]
    public void A_menu_button_says_it_is_the_current_page_and_does_nothing_while_disabled()
    {
        var clicks = 0;
        var disabled = new Signal<bool>(false);
        var (r, _) = Render(() => Layout(onRow: () => clicks++, disabled: disabled));
        using (r)
        {
            var row = r.Find("#row");
            Assert.Equal("page", row.GetAttribute("aria-current"));
            Assert.Equal("true", row.GetAttribute("data-active"));
            Assert.Equal("sidebar-menu-button", row.GetAttribute("data-slot"));

            r.Click(row);
            disabled.Value = true;
            Assert.True(row.HasAttribute("disabled"));
            r.Click(row);
            Assert.Equal(1, clicks);
        }
    }

    [Fact]
    public void The_tooltip_shows_only_while_collapsed_to_icons()
    {
        using var timers = new ManualTimers();
        var (r, _) = Render(() => Layout(persist: false));
        using (r)
        {
            r.Dispatch(r.Find("#row"), new DomEvent("pointerenter"));
            timers.Elapse();
            Assert.Empty(r.FindAll("[role=tooltip]"));
            r.Dispatch(r.Find("#row"), new DomEvent("pointerleave"));

            r.Click(r.Find("#trigger"));
            r.Dispatch(r.Find("#row"), new DomEvent("pointerenter"));
            timers.Elapse();
            Assert.Equal("Inbox", r.Find("[role=tooltip]").Text);
        }
    }

    [Fact]
    public void The_input_binds_its_value()
    {
        var value = new Signal<string>("");
        var (r, _) = Render(() => new BzSidebarInput { Value = value, Attributes = [Id("q")] }.Render());
        using (r)
        {
            r.Input(r.Find("#q"), "inbox");
            Assert.Equal("inbox", value.Peek());
            Assert.Equal("input", r.Find("#q").GetAttribute("data-sidebar"));
            Assert.Equal("sidebar-input", r.Find("#q").GetAttribute("data-slot"));
            Assert.Contains("bz-input", r.Find("#q").GetAttribute("class"));
        }
    }

    [Fact]
    public void The_separator_and_the_skeleton_are_the_shared_components_tagged_for_the_sidebar()
    {
        var (r, _) = Render(() => NetWasm.UI.Html.Div(
            new BzSidebarSeparator { Attributes = [Id("sep")] },
            new BzSidebarMenuSkeleton { ShowIcon = true, Attributes = [Id("sk")] }));
        using (r)
        {
            var sep = r.Find("#sep");
            Assert.Equal("sidebar-separator", sep.GetAttribute("data-slot"));
            Assert.Equal("separator", sep.GetAttribute("data-sidebar"));
            Assert.Equal("none", sep.GetAttribute("role"));
            Assert.Contains("bg-sidebar-border", sep.GetAttribute("class"));

            var bars = r.FindAll("#sk [data-slot=skeleton]");
            Assert.Equal(["menu-skeleton-icon", "menu-skeleton-text"], bars.Select(b => b.GetAttribute("data-sidebar")!).ToArray());
            Assert.StartsWith("--skeleton-width:", bars[1].GetAttribute("style"));
        }
    }

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
