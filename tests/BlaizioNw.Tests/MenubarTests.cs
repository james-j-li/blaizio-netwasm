using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class MenubarTests
{
    private static (TestRenderer r, FakeScripts scripts, Signal<string?> value) Render()
    {
        var scripts = new FakeScripts();
        var value = new Signal<string?>(null);
        Content Menu(string key) => new BaseMenubarMenu
        {
            Value = key,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseMenubarTrigger { Attributes = [Attr("data-test", key)], ChildContent = new Slot(() => key) },
                new BaseMenubarContent
                {
                    Attributes = [Attr("data-test", key + "-content")],
                    ChildContent = new Slot(() => new BaseDropdownMenuItem { Attributes = [Attr("data-test", key + "-item")], ChildContent = new Slot(() => "Item") }),
                },
            }),
        };
        var app = new BaseMenubar
        {
            Value = value,
            AriaLabel = "Application",
            ChildContent = new Slot(() => new Content[] { Menu("file"), Menu("edit") }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, value);
    }

    [Fact]
    public void The_bar_is_a_named_menubar_of_roving_menuitems()
    {
        var (r, scripts, _) = Render();
        using (r)
        {
            var bar = r.Find("[role=menubar]");
            Assert.Equal("Application", bar.GetAttribute("aria-label"));
            Assert.True(bar.HasAttribute("data-bz-menubar"));
            Assert.Equal("true", bar.GetAttribute("data-bz-menubar-loop"));
            var file = r.Find("[data-test=file]");
            Assert.Equal("menuitem", file.GetAttribute("role"));
            Assert.True(file.HasAttribute("data-bz-roving-item"));
            Assert.Contains(scripts.Live, c => c.Name == "rovingFocus.createRovingFocus");
        }
    }

    [Fact]
    public void One_menu_is_open_at_a_time_and_hover_switches_once_one_is()
    {
        var (r, _, value) = Render();
        using (r)
        {
            r.Dispatch(r.Find("[data-test=edit]"), new DomEvent("pointerenter"));
            Assert.Null(value.Value);

            r.Dispatch(r.Find("[data-test=file]"), new DomEvent("click", clientX: 5, clientY: 5));
            Assert.Equal("file", value.Value);
            Assert.Equal("true", r.Find("[data-test=file]").GetAttribute("aria-expanded"));

            r.Dispatch(r.Find("[data-test=edit]"), new DomEvent("pointerenter"));

            Assert.Equal("edit", value.Value);
            Assert.Empty(r.FindAll("[data-test=file-content]"));
            Assert.Single(r.FindAll("[data-test=edit-content]"));
            Assert.Equal("false", r.Find("[data-test=file]").GetAttribute("aria-expanded"));
        }
    }

    [Fact]
    public void A_tap_that_switches_menus_does_not_close_the_one_it_opened()
    {
        var (r, _, value) = Render();
        using (r)
        {
            value.Value = "file";
            var edit = r.Find("[data-test=edit]");
            r.Dispatch(edit, new DomEvent("pointerenter"));
            r.Dispatch(edit, new DomEvent("touchstart"));
            r.Dispatch(edit, new DomEvent("click", clientX: 5, clientY: 5));
            Assert.Equal("edit", value.Value);

            // With a mouse (no touchstart) the click after a hover-switch toggles it shut, as upstream.
            value.Value = "file";
            r.Dispatch(edit, new DomEvent("pointerleave"));
            r.Dispatch(edit, new DomEvent("pointerenter"));
            r.Dispatch(edit, new DomEvent("click", clientX: 5, clientY: 5));
            Assert.Null(value.Value);
        }
    }

    [Fact]
    public void Selecting_an_item_or_escape_closes_the_bar()
    {
        var (r, scripts, value) = Render();
        using (r)
        {
            r.KeyDown(r.Find("[data-test=file]"), "ArrowDown");
            Assert.Equal("file", value.Value);
            Assert.Contains("\"initialFocus\":\"first\"", scripts.Live.Last(c => c.Name == "menu.createMenu").Args.ToJson());
            r.Click(r.Find("[data-test=file-item]"));
            Assert.Null(value.Value);

            value.Value = "edit";
            r.KeyDown(r.Find("[data-test=edit-content]"), "Escape");
            Assert.Null(value.Value);
            Assert.Contains("menu.focusTrigger", scripts.Calls);
        }
    }

    [Fact]
    public void A_stale_close_from_a_menu_that_lost_the_bar_leaves_the_open_one_alone()
    {
        var (r, scripts, value) = Render();
        using (r)
        {
            value.Value = "file";
            var fileLayer = scripts.Find("dismissableLayer.createDismissableLayer");
            value.Value = "edit";
            // The file menu's layer is gone; a close from the edit menu's own layer still works.
            Assert.DoesNotContain(fileLayer, scripts.Live);
            scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");
            Assert.Null(value.Value);
        }
    }
}
