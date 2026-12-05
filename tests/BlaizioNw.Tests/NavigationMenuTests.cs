using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class NavigationMenuTests
{
    private static TestRenderer Render(Signal<string?> open, FakeScripts scripts, bool viewport = false, Signal<string>? chose = null) =>
        TestRenderer.Render(
            new BzNavigationMenu
            {
                Value = open,
                Viewport = viewport,
                ChildContent = new Slot(() => new BzNavigationMenuList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        Item("a", chose),
                        Item("b", chose),
                        new BzNavigationMenuItem
                        {
                            ChildContent = new Slot(() => new BzNavigationMenuLink
                            {
                                OnClick = () => { if (chose is not null) { chose.Value = "top"; } },
                                Attributes = [Attr("data-test", "top")],
                                ChildContent = new Slot(() => "Top"),
                            }),
                        },
                        new BzNavigationMenuArrow(),
                    }),
                }),
            },
            new Services().Add<IBzScripts>(scripts));

    private static Content Item(string id, Signal<string>? chose) => new BzNavigationMenuItem
    {
        Value = id,
        ChildContent = new Slot(() => new Content[]
        {
            new BzNavigationMenuTrigger { Attributes = [Attr("data-test", "t-" + id)], ChildContent = new Slot(() => id) },
            new BzNavigationMenuContent
            {
                Attributes = [Attr("data-test", "c-" + id)],
                ChildContent = new Slot(() => new BzNavigationMenuLink
                {
                    OnClick = () => { if (chose is not null) { chose.Value = id; } },
                    Attributes = [Attr("data-test", "l-" + id)],
                    ChildContent = new Slot(() => "Link " + id),
                }),
            },
        }),
    };

    [Fact]
    public void A_click_opens_the_panel_under_its_item_and_a_second_closes_it()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>(null);
        using var r = Render(open, scripts);
        var trigger = r.Find("[data-test=t-a]");
        Assert.Equal("closed", trigger.GetAttribute("data-state"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Empty(r.FindAll("[data-test=c-a]"));
        Assert.Equal("false", r.Find("[data-slot=navigation-menu]").GetAttribute("data-viewport"));
        Assert.Single(scripts.Live, c => c.Name == "navigationMenu.createNavMenu");

        r.Click(trigger);
        Assert.Equal("a", open.Value);
        Assert.Equal("open", trigger.GetAttribute("data-state"));
        Assert.Single(r.FindAll("[data-slot=navigation-menu-item] [data-test=c-a]"));

        r.Click(trigger);
        Assert.Equal("", open.Value);
        Assert.Empty(r.FindAll("[data-test=c-a]"));
    }

    [Fact]
    public void Hover_opens_and_the_click_that_follows_does_not_close()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>(null);
        using var r = Render(open, scripts);
        var trigger = r.Find("[data-test=t-a]");
        r.Dispatch(trigger, new DomEvent("pointerenter"));
        Assert.Equal("a", open.Value);
        r.Click(trigger);
        Assert.Equal("a", open.Value);

        // Moving to the next trigger switches at once; leaving the menu closes.
        r.Dispatch(r.Find("[data-test=t-b]"), new DomEvent("pointerenter"));
        Assert.Equal("b", open.Value);
        r.Dispatch(r.Find("[data-slot=navigation-menu]"), new DomEvent("pointerleave"));
        Assert.Equal("", open.Value);
    }

    [Fact]
    public void A_lifted_finger_does_not_close_the_panel()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>("a");
        using var r = Render(open, scripts);
        var root = r.Find("[data-slot=navigation-menu]");
        r.Dispatch(root, new DomEvent("touchstart"));
        r.Dispatch(root, new DomEvent("pointerleave"));
        Assert.Equal("a", open.Value);
    }

    [Fact]
    public void Choosing_a_link_closes_and_runs_its_handler_and_escape_closes()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>("b");
        var chose = new Signal<string>("none");
        using var r = Render(open, scripts, chose: chose);
        var link = r.Find("[data-test=l-b]");
        Assert.Equal("navigation-menu-link", link.GetAttribute("data-slot"));
        Assert.Equal("false", link.GetAttribute("data-active"));
        r.Click(link);
        Assert.Equal("", open.Value);
        Assert.Equal("b", chose.Value);

        open.Value = "a";
        r.KeyDown(r.Find("[data-test=t-a]"), "Escape");
        Assert.Equal("", open.Value);
    }

    [Fact]
    public void An_outside_press_reported_by_the_script_closes()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>("a");
        using var r = Render(open, scripts);
        scripts.Find("navigationMenu.createNavMenu").Callback("CloseFromOutside");
        Assert.Equal("", open.Value);
    }

    [Fact]
    public void The_viewport_shows_the_open_panel_and_slides_the_next_one_in()
    {
        var scripts = new FakeScripts();
        var open = new Signal<string?>(null);
        using var r = Render(open, scripts, viewport: true);
        Assert.Equal("true", r.Find("[data-slot=navigation-menu]").GetAttribute("data-viewport"));
        Assert.Empty(r.FindAll("[data-slot=navigation-menu-viewport]"));

        r.Click(r.Find("[data-test=t-a]"));
        Assert.Single(r.FindAll("[data-slot=navigation-menu-viewport] [data-test=c-a]"));
        Assert.Null(r.Find("[data-test=c-a]").GetAttribute("data-motion"));
        // The panel is built under the root, yet its link still knows it sits in a panel.
        r.Dispatch(r.Find("[data-test=l-a]"), new DomEvent("pointerenter"));
        Assert.Equal("a", open.Value);

        r.Click(r.Find("[data-test=t-b]"));
        Assert.Single(r.FindAll("[data-slot=navigation-menu-viewport]"));
        Assert.Empty(r.FindAll("[data-test=c-a]"));
        Assert.Equal("from-end", r.Find("[data-test=c-b]").GetAttribute("data-motion"));

        r.Click(r.Find("[data-test=t-a]"));
        Assert.Equal("from-start", r.Find("[data-test=c-a]").GetAttribute("data-motion"));

        // A top-level link closes the panel on hover.
        r.Dispatch(r.Find("[data-test=top]"), new DomEvent("pointerenter"));
        Assert.Equal("", open.Value);
        Assert.Empty(r.FindAll("[data-slot=navigation-menu-viewport]"));
    }

    [Fact]
    public void The_arrow_is_decorative_and_starts_hidden()
    {
        var scripts = new FakeScripts();
        using var r = Render(new Signal<string?>(null), scripts);
        var arrow = r.Find("[data-slot=navigation-menu-arrow]");
        Assert.Equal("true", arrow.GetAttribute("aria-hidden"));
        Assert.Equal("hidden", arrow.GetAttribute("data-state"));
    }
}
