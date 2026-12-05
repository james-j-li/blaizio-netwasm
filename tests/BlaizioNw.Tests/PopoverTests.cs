using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class PopoverTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Signal<bool>? open = null, bool anchor = false, Action<bool>? onChange = null)
    {
        var scripts = new FakeScripts();
        Content trigger = new BasePopoverTrigger { Attributes = [Id("t")], ChildContent = new Slot(() => "Open") };
        var app = new BasePopover
        {
            Open = open,
            OnOpenChange = onChange,
            ChildContent = new Slot(() => new Content[]
            {
                anchor ? new BasePopoverAnchor { Attributes = [Id("a")], ChildContent = new Slot(() => trigger) } : trigger,
                new BasePopoverContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BasePopoverTitle { ChildContent = new Slot(() => "Title") },
                        new BasePopoverClose { Attributes = [Id("x")], ChildContent = new Slot(() => "Close") },
                    }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void The_trigger_toggles_a_labelled_non_modal_dialog()
    {
        var (r, _) = Render();
        using (r)
        {
            var t = r.Find("#t");
            Assert.Equal("false", t.GetAttribute("aria-expanded"));
            Assert.Equal("dialog", t.GetAttribute("aria-haspopup"));
            Assert.Empty(r.FindAll("[role=dialog]"));

            r.Click(t);

            var dialog = r.Find("[role=dialog]");
            Assert.Equal("true", t.GetAttribute("aria-expanded"));
            Assert.Equal("open", t.GetAttribute("data-state"));
            Assert.Equal(dialog.GetAttribute("id"), t.GetAttribute("aria-controls"));
            Assert.Equal("Title", r.Find("#" + dialog.GetAttribute("aria-labelledby")).Text);
            Assert.Null(dialog.GetAttribute("aria-modal"));
            Assert.Null(dialog.GetAttribute("aria-describedby"));
            Assert.Equal("bottom", dialog.GetAttribute("data-side"));

            r.Click(t);

            Assert.Empty(r.FindAll("[role=dialog]"));
            Assert.Equal("false", t.GetAttribute("aria-expanded"));
        }
    }

    [Fact]
    public void It_is_positioned_against_the_trigger_and_follows_a_flip()
    {
        var (r, scripts) = Render();
        using (r)
        {
            r.Click(r.Find("#t"));

            var positioning = scripts.Find("positioning.createPositioning");
            var selector = BzJsonValue.Parse(positioning.Args.ToJson())[0].AsString()!;
            Assert.Equal("[data-bz-popover-anchor='" + r.Find("#t").GetAttribute("data-bz-popover-anchor") + "']", selector);
            Assert.Contains(scripts.Live, c => c.Name == "focusScope.createFocusScope");

            positioning.Callback("OnPlaced", "[\"top\",\"start\"]");

            Assert.Equal("top", r.Find("[role=dialog]").GetAttribute("data-side"));
            Assert.Equal("start", r.Find("[role=dialog]").GetAttribute("data-align"));
        }
    }

    [Fact]
    public void Escape_or_a_press_outside_closes_it_and_tells_the_caller()
    {
        var changes = new List<bool>();
        var (r, scripts) = Render(onChange: changes.Add);
        using (r)
        {
            r.Click(r.Find("#t"));
            scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");

            Assert.Empty(r.FindAll("[role=dialog]"));
            Assert.DoesNotContain(scripts.Live, c => c.Name.StartsWith("dismissableLayer", StringComparison.Ordinal));
            Assert.Equal([true, false], changes);
        }
    }

    [Fact]
    public void A_controlled_popover_opens_from_its_signal_and_its_close_button_writes_back()
    {
        var open = new Signal<bool>(false);
        var (r, _) = Render(open);
        using (r)
        {
            open.Value = true;
            Assert.Single(r.FindAll("[role=dialog]"));

            r.Click(r.Find("#x"));

            Assert.False(open.Value);
            Assert.Empty(r.FindAll("[role=dialog]"));
        }
    }

    [Fact]
    public void An_anchor_takes_the_positioning_hook_from_the_trigger()
    {
        var (r, _) = Render(anchor: true);
        using (r)
        {
            Assert.Null(r.Find("#t").GetAttribute("data-bz-popover-anchor"));
            Assert.NotNull(r.Find("#a").GetAttribute("data-bz-popover-anchor"));
        }
    }

    [Fact]
    public void A_caller_style_is_joined_to_the_hidden_until_placed_style()
    {
        var scripts = new FakeScripts();
        var app = new BasePopover
        {
            DefaultOpen = true,
            ChildContent = new Slot(() => new BasePopoverContent { Inline = true, Attributes = [Style("width:20rem")] }),
        };
        using var r = TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts));

        var style = r.Find("[role=dialog]").GetAttribute("style")!;
        Assert.Contains("visibility:hidden", style);
        Assert.Contains("width:20rem", style);
    }
}
