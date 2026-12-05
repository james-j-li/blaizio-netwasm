using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

[Collection("Timers")]
public class HoverCardTests
{
    private static Node Card(string id) => new BaseHoverCard
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BaseHoverCardTrigger { Attributes = [Id(id), Href("#")], ChildContent = new Slot(() => "@jane") },
            new BaseHoverCardContent { Inline = true, Attributes = [Attr("data-card", id)], ChildContent = new Slot(() => "Jane Doe") },
        }),
    }.Render();

    private static (TestRenderer r, FakeScripts scripts) Render(params string[] ids)
    {
        var scripts = new FakeScripts();
        var r = TestRenderer.Render(new Host(() => Div([.. ids.Select(id => (Content)Card(id))])),
            new Services().Add<IBzScripts>(scripts).Add(new HoverCardCoordinator()));
        return (r, scripts);
    }

    [Fact]
    public void It_opens_after_the_hover_delay_and_stays_open_while_the_pointer_crosses_onto_it()
    {
        using var timers = new ManualTimers();
        var (r, _) = Render("t");
        using (r)
        {
            var t = r.Find("#t");
            Assert.Equal("a", t.Tag.ToLowerInvariant());

            r.Dispatch(t, new DomEvent("pointerenter"));
            Assert.Empty(r.FindAll("[data-card=t]"));
            timers.Elapse();
            Assert.Equal("open", t.GetAttribute("data-state"));

            // Leave the trigger, enter the card before the close delay runs out.
            r.Dispatch(t, new DomEvent("pointerleave"));
            r.Dispatch(r.Find("[data-card=t]"), new DomEvent("pointerenter"));
            timers.Elapse();
            Assert.Single(r.FindAll("[data-card=t]"));

            r.Dispatch(r.Find("[data-card=t]"), new DomEvent("pointerleave"));
            timers.Elapse();
            Assert.Empty(r.FindAll("[data-card=t]"));
        }
    }

    [Fact]
    public void Escape_or_a_press_outside_dismisses_it_at_once()
    {
        using var timers = new ManualTimers();
        var (r, scripts) = Render("t");
        using (r)
        {
            r.Focus(r.Find("#t"));
            timers.Elapse();
            Assert.Single(r.FindAll("[data-card=t]"));

            scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");

            Assert.Empty(r.FindAll("[data-card=t]"));
        }
    }

    [Fact]
    public void Opening_a_second_card_closes_the_one_still_lingering()
    {
        using var timers = new ManualTimers();
        var (r, _) = Render("a", "b");
        using (r)
        {
            r.Dispatch(r.Find("#a"), new DomEvent("pointerenter"));
            timers.Elapse();
            r.Dispatch(r.Find("#a"), new DomEvent("pointerleave"));   // close delay pending
            r.Dispatch(r.Find("#b"), new DomEvent("pointerenter"));
            timers.Elapse(100);   // b's open delay runs out; a's close delay (200) has not


            Assert.Empty(r.FindAll("[data-card=a]"));
            Assert.Single(r.FindAll("[data-card=b]"));
        }
    }

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
