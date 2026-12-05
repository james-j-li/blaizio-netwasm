using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ContextMenuTests
{
    private static (TestRenderer r, FakeScripts scripts, Signal<bool> open, List<string> selected) Render()
    {
        var scripts = new FakeScripts();
        var open = new Signal<bool>(false);
        var selected = new List<string>();
        var app = new BaseContextMenu
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseContextMenuTrigger { Attributes = [Attr("data-test", "area")], ChildContent = new Slot(() => "Right click") },
                new BaseContextMenuContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new BaseDropdownMenuItem
                    {
                        Attributes = [Attr("data-test", "item")],
                        OnSelect = _ => selected.Add("item"),
                        ChildContent = new Slot(() => "Item"),
                    }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, open, selected);
    }

    [Fact]
    public void A_right_click_opens_the_menu_at_the_pointer()
    {
        var (r, scripts, open, _) = Render();
        using (r)
        {
            var marker = r.Find("[data-bz-context-menu-anchor]");
            Assert.Equal("true", marker.GetAttribute("aria-hidden"));
            Assert.Empty(r.FindAll("[role=menu]"));

            r.Dispatch(r.Find("[data-test=area]"), new DomEvent("contextmenu", button: 2, clientX: 120, clientY: 80));

            Assert.True(open.Value);
            Assert.Contains("left:120px;top:80px", marker.GetAttribute("style"));
            var menu = r.Find("[role=menu]");
            Assert.Null(menu.GetAttribute("aria-labelledby"));
            // Positioned against the marker, and closed by a page scroll.
            var anchor = "[data-bz-context-menu-anchor='" + marker.GetAttribute("data-bz-context-menu-anchor") + "']";
            Assert.Contains(anchor.Replace("'", "\\u0027"), scripts.Find("positioning.createPositioning").Args.ToJson().Replace("'", "\\u0027"));
            Assert.Contains("\"dismissOnScroll\":true", scripts.Find("dismissableLayer.createDismissableLayer").Args.ToJson());
        }
    }

    [Fact]
    public void Selecting_an_item_or_escape_closes_it()
    {
        var (r, _, open, selected) = Render();
        using (r)
        {
            r.Dispatch(r.Find("[data-test=area]"), new DomEvent("contextmenu", button: 2, clientX: 5, clientY: 5));
            r.Click(r.Find("[data-test=item]"));
            Assert.Equal(["item"], selected);
            Assert.False(open.Value);

            r.Dispatch(r.Find("[data-test=area]"), new DomEvent("contextmenu", button: 2, clientX: 5, clientY: 5));
            r.KeyDown(r.Find("[role=menu]"), "Escape");
            Assert.False(open.Value);
            Assert.Empty(r.FindAll("[role=menu]"));
        }
    }
}
