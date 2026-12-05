using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class DropdownMenuTests
{
    private sealed record Menu(TestRenderer R, FakeScripts Scripts, Signal<bool> Open, List<string> Selected, Signal<bool> Checked, Signal<string?> Radio);

    private static Menu Render(bool preventSelectClose = false)
    {
        var scripts = new FakeScripts();
        var open = new Signal<bool>(false);
        var selected = new List<string>();
        var check = new Signal<bool>(false);
        var radio = new Signal<string?>("a");
        var app = new BaseDropdownMenu
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseDropdownMenuTrigger { Attributes = [Attr("data-test", "t")], ChildContent = new Slot(() => "Open") },
                new BaseDropdownMenuContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BaseDropdownMenuGroup
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BaseDropdownMenuLabel { ChildContent = new Slot(() => "Account") },
                                new BaseDropdownMenuItem
                                {
                                    Attributes = [Attr("data-test", "profile")],
                                    OnSelect = e =>
                                    {
                                        selected.Add("profile");
                                        if (preventSelectClose)
                                        {
                                            e.PreventDefault();
                                        }
                                    },
                                    ChildContent = new Slot(() => "Profile"),
                                },
                                new BaseDropdownMenuItem { Attributes = [Attr("data-test", "off")], Disabled = true, OnSelect = _ => selected.Add("off"), ChildContent = new Slot(() => "Off") },
                            }),
                        },
                        new BaseDropdownMenuSeparator(),
                        new BaseDropdownMenuCheckboxItem
                        {
                            Attributes = [Attr("data-test", "check")],
                            Checked = check,
                            Indicator = new Slot(() => Span(Attr("data-test", "tick"))),
                            ChildContent = new Slot(() => "Check"),
                        },
                        new BaseDropdownMenuRadioGroup
                        {
                            Value = radio,
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BaseDropdownMenuRadioItem { Attributes = [Attr("data-test", "ra")], Value = "a", ChildContent = new Slot(() => "A") },
                                new BaseDropdownMenuRadioItem { Attributes = [Attr("data-test", "rb")], Value = "b", ChildContent = new Slot(() => "B") },
                            }),
                        },
                        new BaseDropdownMenuSub
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BaseDropdownMenuSubTrigger { Attributes = [Attr("data-test", "st")], ChildContent = new Slot(() => "More") },
                                new BaseDropdownMenuSubContent
                                {
                                    Attributes = [Attr("data-test", "sc")],
                                    ChildContent = new Slot(() => new BaseDropdownMenuItem
                                    {
                                        Attributes = [Attr("data-test", "deep")],
                                        OnSelect = _ => selected.Add("deep"),
                                        ChildContent = new Slot(() => "Deep"),
                                    }),
                                },
                            }),
                        },
                    }),
                },
            }),
        };
        return new Menu(TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, open, selected, check, radio);
    }

    private static void PointerClick(TestRenderer r, TestElement el) => r.Dispatch(el, new DomEvent("click", clientX: 10, clientY: 10));

    // Where ts/menu.js is told to place focus as the newest surface opens.
    private static string InitialFocus(FakeScripts scripts)
    {
        var json = scripts.Live.Last(c => c.Name == "menu.createMenu").Args.ToJson();
        return json.Contains("\"initialFocus\":\"first\"") ? "first" : json.Contains("\"initialFocus\":\"last\"") ? "last" : "none";
    }

    [Fact]
    public void The_trigger_says_what_it_opens_and_the_menu_is_named_by_it()
    {
        var m = Render();
        using (m.R)
        {
            var t = m.R.Find("[data-test=t]");
            Assert.Equal("menu", t.GetAttribute("aria-haspopup"));
            Assert.Equal("false", t.GetAttribute("aria-expanded"));
            Assert.Equal("closed", t.GetAttribute("data-state"));
            Assert.Empty(m.R.FindAll("[role=menu]"));

            PointerClick(m.R, t);

            var menu = m.R.Find("[role=menu]");
            Assert.Equal("true", t.GetAttribute("aria-expanded"));
            Assert.Equal("open", t.GetAttribute("data-state"));
            Assert.Equal(menu.GetAttribute("id"), t.GetAttribute("aria-controls"));
            Assert.Equal(t.GetAttribute("id"), menu.GetAttribute("aria-labelledby"));
            Assert.Equal("vertical", menu.GetAttribute("aria-orientation"));
        }
    }

    [Fact]
    public void A_pointer_opens_onto_the_surface_and_the_keyboard_onto_an_item()
    {
        var m = Render();
        using (m.R)
        {
            var t = m.R.Find("[data-test=t]");
            PointerClick(m.R, t);
            Assert.Equal("none", InitialFocus(m.Scripts));
            PointerClick(m.R, t);
            Assert.False(m.Open.Value);

            m.R.Click(t); // Enter / Space: a click with no pointer position
            Assert.Equal("first", InitialFocus(m.Scripts));
            m.Open.Value = false;

            m.R.KeyDown(t, "ArrowUp");
            Assert.True(m.Open.Value);
            Assert.Equal("last", InitialFocus(m.Scripts));
        }
    }

    [Fact]
    public void Selecting_an_item_closes_the_menu_unless_the_handler_prevents_it()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            m.R.Click(m.R.Find("[data-test=profile]"));
            Assert.Equal(["profile"], m.Selected);
            Assert.False(m.Open.Value);
            Assert.Empty(m.R.FindAll("[role=menu]"));
        }

        var kept = Render(preventSelectClose: true);
        using (kept.R)
        {
            kept.Open.Value = true;
            kept.R.Click(kept.R.Find("[data-test=profile]"));
            Assert.True(kept.Open.Value);
        }
    }

    [Fact]
    public void A_disabled_item_says_so_and_does_nothing()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            var off = m.R.Find("[data-test=off]");
            Assert.Equal("true", off.GetAttribute("aria-disabled"));
            Assert.True(off.HasAttribute("data-disabled"));
            m.R.Click(off);
            Assert.Empty(m.Selected);
            Assert.True(m.Open.Value);
        }
    }

    [Fact]
    public void A_group_is_named_by_its_label()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            var group = m.R.Find("[data-bz-menu-group]");
            Assert.Equal("Account", m.R.Find("#" + group.GetAttribute("aria-labelledby")).Text);
        }
    }

    [Fact]
    public void A_checkbox_item_toggles_and_shows_its_indicator_only_while_checked()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            var item = m.R.Find("[data-test=check]");
            Assert.Equal("menuitemcheckbox", item.GetAttribute("role"));
            Assert.Equal("false", item.GetAttribute("aria-checked"));
            Assert.Empty(m.R.FindAll("[data-test=tick]"));

            m.R.Click(item);

            Assert.True(m.Checked.Value);
            m.Open.Value = true;
            item = m.R.Find("[data-test=check]");
            Assert.Equal("true", item.GetAttribute("aria-checked"));
            Assert.Equal("checked", item.GetAttribute("data-state"));
            Assert.Single(m.R.FindAll("[data-test=tick]"));
        }
    }

    [Fact]
    public void A_radio_item_becomes_the_one_checked()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            Assert.Equal("true", m.R.Find("[data-test=ra]").GetAttribute("aria-checked"));
            m.R.Click(m.R.Find("[data-test=rb]"));
            Assert.Equal("b", m.Radio.Value);
            m.Open.Value = true;
            Assert.Equal("false", m.R.Find("[data-test=ra]").GetAttribute("aria-checked"));
            Assert.Equal("true", m.R.Find("[data-test=rb]").GetAttribute("aria-checked"));
        }
    }

    [Fact]
    public void Escape_tab_and_an_outside_press_close_it()
    {
        var m = Render();
        using (m.R)
        {
            foreach (var key in new[] { "Escape", "Tab" })
            {
                m.Open.Value = true;
                m.R.KeyDown(m.R.Find("[role=menu]"), key);
                Assert.False(m.Open.Value);
            }

            m.Open.Value = true;
            m.Scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");
            Assert.False(m.Open.Value);
            Assert.DoesNotContain(m.Scripts.Live, c => c.Name != "menu.guardTrigger");
        }
    }

    [Fact]
    public void A_submenu_opens_from_its_trigger_and_an_item_in_it_closes_the_whole_menu()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            var st = m.R.Find("[data-test=st]");
            Assert.Equal("menu", st.GetAttribute("aria-haspopup"));
            Assert.Equal("false", st.GetAttribute("aria-expanded"));
            Assert.Empty(m.R.FindAll("[data-test=sc]"));

            m.R.KeyDown(st, "ArrowRight");

            var sc = m.R.Find("[data-test=sc]");
            Assert.Equal("true", st.GetAttribute("aria-expanded"));
            Assert.Equal(sc.GetAttribute("id"), st.GetAttribute("aria-controls"));
            Assert.Equal("first", InitialFocus(m.Scripts));

            m.R.Click(m.R.Find("[data-test=deep]"));

            Assert.Equal(["deep"], m.Selected);
            Assert.False(m.Open.Value);
        }
    }

    [Fact]
    public void Hovering_a_sub_trigger_opens_its_submenu_and_the_script_can_close_it()
    {
        var m = Render();
        using (m.R)
        {
            m.Open.Value = true;
            var st = m.R.Find("[data-test=st]");
            var root = m.Scripts.Find("menu.createMenu");
            root.Callback("OnSubHovered", "[\"" + st.GetAttribute("data-bz-dropdown-menu-sub-anchor") + "\"]");
            Assert.Single(m.R.FindAll("[data-test=sc]"));

            var sub = m.Scripts.Live.Last(c => c.Name == "menu.createMenu");
            sub.Callback("OnSubCloseRequested");

            Assert.Empty(m.R.FindAll("[data-test=sc]"));
            Assert.True(m.Open.Value);
        }
    }
}
