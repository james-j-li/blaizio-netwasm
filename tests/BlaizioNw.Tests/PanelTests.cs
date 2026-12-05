using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class PanelTests
{
    [Fact]
    public void Close_button_closes_the_panel_which_becomes_inert_and_says_so()
    {
        var changes = new List<bool>();
        using var r = TestRenderer.Render(new BzPanel
        {
            DefaultOpen = true,
            OnOpenChange = changes.Add,
            ChildContent = new Slot(() => new BzPanelClose { Attributes = [Id("x")] }),
        }, new Services().Add<IBzScripts>(new FakeScripts()));
        var panel = r.Find("aside[data-slot=panel]");
        Assert.Equal("open", panel.GetAttribute("data-state"));
        Assert.False(panel.HasAttribute("inert"));

        r.Click(r.Find("#x"));
        Assert.Equal("closed", panel.GetAttribute("data-state"));
        Assert.True(panel.HasAttribute("inert"));
        Assert.Equal([false], changes);
    }

    [Fact]
    public void A_resizable_panel_has_a_labelled_splitter_and_keeps_the_committed_size()
    {
        var scripts = new FakeScripts();
        double? committed = null;
        using var r = TestRenderer.Render(new BzPanel { DefaultOpen = true, Resizable = true, Side = PanelSide.Start, OnSizeChange = px => committed = px },
            new Services().Add<IBzScripts>(scripts));
        var handle = r.Find("[data-slot=panel-handle]");
        Assert.Equal("separator", handle.GetAttribute("role"));
        Assert.Equal("vertical", handle.GetAttribute("aria-orientation"));
        Assert.Equal("Resize panel", handle.GetAttribute("aria-label"));

        scripts.Find("panel.createPanelResize").Callback("OnResizeEnd", "[300.4]");
        Assert.Equal(300.4, committed);
        Assert.Equal("--panel-size:300px", r.Find("aside").GetAttribute("style"));
    }
}
