using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ResizableTests
{
    private static BasePanelGroup Group(List<IReadOnlyList<double>> layouts, Signal<bool>? showThird = null) => new()
    {
        OnLayout = layouts.Add,
        ChildContent = new Slot(() => new Content[]
        {
            new BasePanel { DefaultSize = 30, MinSize = 20, Collapsible = true, Attributes = [Id("a")] },
            new BaseResizeHandle { AriaLabel = "Resize", Attributes = [Id("h")] },
            new BasePanel { Attributes = [Id("b")] },
            showThird is null ? Spread() : When(() => showThird.Value, () => new BasePanel { DefaultSize = 20, Attributes = [Id("c")] }.Render()),
        }),
    };

    [Fact]
    public void Panels_are_seeded_and_the_handle_mirrors_the_panel_before_it()
    {
        using var r = TestHost.Render(Group([]));

        Assert.Equal("30", r.Find("#a").GetAttribute("data-panel-size"));
        Assert.Equal("70", r.Find("#b").GetAttribute("data-panel-size"));
        var handle = r.Find("#h");
        Assert.Equal("separator", handle.GetAttribute("role"));
        Assert.Equal("vertical", handle.GetAttribute("aria-orientation"));
        Assert.Equal("30", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("20", handle.GetAttribute("aria-valuemin"));
        Assert.StartsWith("flex:30 1 0px", r.Find("#a").GetAttribute("style"));
    }

    [Fact]
    public void Arrow_keys_resize_and_home_collapses_a_collapsible_panel()
    {
        var layouts = new List<IReadOnlyList<double>>();
        using var r = TestHost.Render(Group(layouts));

        r.KeyDown(r.Find("#h"), "ArrowRight");
        Assert.Equal("40", r.Find("#h").GetAttribute("aria-valuenow"));
        Assert.Equal("60", r.Find("#b").GetAttribute("data-panel-size"));
        Assert.Equal([40d, 60d], layouts[^1]);

        r.KeyDown(r.Find("#h"), "ArrowUp"); // not this group's axis
        Assert.Equal("40", r.Find("#h").GetAttribute("aria-valuenow"));

        r.KeyDown(r.Find("#h"), "Home");
        Assert.Equal("0", r.Find("#a").GetAttribute("data-panel-size"));
        Assert.Equal("true", r.Find("#a").GetAttribute("data-collapsed"));
        Assert.Equal("100", r.Find("#b").GetAttribute("data-panel-size"));
    }

    [Fact]
    public void A_drag_moves_space_from_its_start_and_snaps_a_small_panel_shut()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Group([]), scripts);
        var drag = scripts.Find("resizable.createResizeHandle");

        drag.Callback("OnDragStart");
        drag.Callback("OnDrag", "[5]");
        drag.Callback("OnDrag", "[10]");
        Assert.Equal("40", r.Find("#a").GetAttribute("data-panel-size"));

        drag.Callback("OnDrag", "[-21]"); // 9: below half of min 20, collapses
        Assert.Equal("0", r.Find("#a").GetAttribute("data-panel-size"));
        drag.Callback("OnDrag", "[-15]"); // 15: above half, held at min
        Assert.Equal("20", r.Find("#a").GetAttribute("data-panel-size"));
        drag.Callback("OnDragEnd");
    }

    [Fact]
    public void A_panel_that_appears_later_takes_its_size_out_of_the_others()
    {
        var show = new Signal<bool>(false);
        var layouts = new List<IReadOnlyList<double>>();
        using var r = TestHost.Render(Group(layouts, show));

        show.Value = true;
        Assert.Equal("20", r.Find("#c").GetAttribute("data-panel-size"));
        Assert.Equal("24", r.Find("#a").GetAttribute("data-panel-size"));
        Assert.Equal("56", r.Find("#b").GetAttribute("data-panel-size"));

        show.Value = false;
        Assert.Equal("30", r.Find("#a").GetAttribute("data-panel-size"));
        Assert.Equal("70", r.Find("#b").GetAttribute("data-panel-size"));
    }
}
