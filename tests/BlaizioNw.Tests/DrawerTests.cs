using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class DrawerTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Signal<bool> open, bool preventDismiss = false, Signal<double>? snap = null)
    {
        var scripts = new FakeScripts();
        var app = new BzDrawer
        {
            Open = open,
            PreventDismiss = preventDismiss,
            ChildContent = new Slot(() => new Content[]
            {
                new BzDrawerTrigger { Attributes = [Id("t")], ChildContent = new Slot(() => "Open") },
                new BzDrawerContent
                {
                    Inline = true,
                    SnapPoints = snap is null ? null : [0.5, 1],
                    SnapPoint = snap,
                    ChildContent = new Slot(() => new BzDrawerTitle { ChildContent = new Slot(() => "Goal") }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void A_bottom_drawer_has_a_handle_and_a_drag_past_the_threshold_closes_it()
    {
        var open = new Signal<bool>(false);
        var (r, scripts) = Render(open);
        using (r)
        {
            r.Click(r.Find("#t"));

            var content = r.Find("[role=dialog]");
            Assert.Equal("bottom", content.GetAttribute("data-side"));
            Assert.Single(r.FindAll("[data-slot=drawer-handle]"));
            Assert.Equal(content.GetAttribute("id"), r.Find("[data-slot=dialog-overlay]").GetAttribute("data-drawer-overlay"));

            var answer = scripts.Find("drawerDrag.createDrawerDrag").Callback("OnDragDismiss");

            Assert.Equal("true", answer);
            Assert.False(open.Value);
            Assert.DoesNotContain(scripts.Live, c => c.Name.StartsWith("drawerDrag", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void A_locked_drawer_refuses_the_drag_and_hides_its_corner_close_button()
    {
        var open = new Signal<bool>(true);
        var (r, scripts) = Render(open, preventDismiss: true);
        using (r)
        {
            Assert.Equal("false", scripts.Find("drawerDrag.createDrawerDrag").Callback("OnDragDismiss"));
            Assert.True(open.Value);
            Assert.Empty(r.FindAll(".bz-drawer-close"));
        }
    }

    [Fact]
    public void Dragging_between_snaps_writes_the_snap_back_and_closing_restores_the_first_one()
    {
        var open = new Signal<bool>(false);
        var snap = new Signal<double>(0.5);
        var (r, scripts) = Render(open, snap: snap);
        using (r)
        {
            open.Value = true;
            Assert.NotNull(r.Find("[role=dialog]").GetAttribute("data-snap"));
            var drag = scripts.Find("drawerDrag.createDrawerDrag");
            Assert.Contains("open", drag.Invoked);

            drag.Callback("OnSnapChanged", "[1]");
            Assert.Equal(1, snap.Value);

            open.Value = false;
            Assert.Equal(0.5, snap.Value);
        }
    }
}
