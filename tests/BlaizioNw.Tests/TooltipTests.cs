using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

[Collection("Timers")]
public class TooltipTests
{
    private static Node Tooltip(string id, int? delay = null) => new BaseTooltip
    {
        DelayDuration = delay,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseTooltipTrigger { Attributes = [Id(id)], ChildContent = new Slot(() => "Save") },
            new BaseTooltipContent { Inline = true, Attributes = [Attr("data-for", id)], ChildContent = new Slot(() => "Saves the file") },
        }),
    }.Render();

    private static TestRenderer Render(Func<Node> app) =>
        TestRenderer.Render(new Host(app), new Services().Add<IBzScripts>(new FakeScripts()));

    [Fact]
    public void Hovering_opens_it_after_the_delay_and_leaving_closes_it()
    {
        using var timers = new ManualTimers();
        using var r = Render(() => Tooltip("t", delay: 250));
        var t = r.Find("#t");

        r.Dispatch(t, new DomEvent("pointerenter"));
        Assert.Empty(r.FindAll("[role=tooltip]"));
        Assert.Equal([250], timers.Pending);

        timers.Elapse();

        var tip = r.Find("[role=tooltip]");
        Assert.Equal("Saves the file", tip.Text);
        Assert.Equal(tip.GetAttribute("id"), t.GetAttribute("aria-describedby"));

        r.Dispatch(t, new DomEvent("pointerleave"));

        Assert.Empty(r.FindAll("[role=tooltip]"));
        Assert.Null(t.GetAttribute("aria-describedby"));
    }

    [Fact]
    public void Leaving_before_the_delay_cancels_the_open()
    {
        using var timers = new ManualTimers();
        using var r = Render(() => Tooltip("t"));

        r.Dispatch(r.Find("#t"), new DomEvent("pointerenter"));
        r.Dispatch(r.Find("#t"), new DomEvent("pointerleave"));
        timers.Elapse();

        Assert.Empty(r.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void Keyboard_focus_opens_it_at_once_but_a_press_does_not_and_escape_closes_it()
    {
        using var timers = new ManualTimers();
        using var r = Render(() => Tooltip("t"));
        var t = r.Find("#t");

        // A press: the hint is dismissed, and the focus it moves to the trigger does not reopen it.
        r.Dispatch(t, new DomEvent("pointerdown"));
        r.Focus(t);
        Assert.Empty(r.FindAll("[role=tooltip]"));
        r.Dispatch(t, new DomEvent("focusout"));

        // Tab onto it.
        r.KeyDown(t, "Tab");
        r.Focus(t);
        Assert.Single(r.FindAll("[role=tooltip]"));

        r.KeyDown(t, "Escape");
        Assert.Empty(r.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void Inside_a_provider_the_next_tooltip_opens_without_the_delay()
    {
        using var timers = new ManualTimers();
        using var r = Render(() => new BaseTooltipProvider
        {
            ChildContent = new Slot(() => new Content[] { Tooltip("a"), Tooltip("b") }),
        }.Render());

        r.Dispatch(r.Find("#a"), new DomEvent("pointerenter"));
        timers.Elapse();
        Assert.Single(r.FindAll("[data-for=a]"));

        r.Dispatch(r.Find("#a"), new DomEvent("pointerleave"));
        r.Dispatch(r.Find("#b"), new DomEvent("pointerenter"));

        Assert.Single(r.FindAll("[data-for=b]"));
    }

    [Fact]
    public void A_disabled_tooltip_never_opens()
    {
        using var timers = new ManualTimers();
        using var r = Render(() => new BaseTooltip
        {
            Disabled = true,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseTooltipTrigger { Attributes = [Id("t")] },
                new BaseTooltipContent { Inline = true, ChildContent = new Slot(() => "x") },
            }),
        }.Render());

        r.Dispatch(r.Find("#t"), new DomEvent("pointerenter"));
        timers.Elapse();
        r.KeyDown(r.Find("#t"), "Tab");
        r.Focus(r.Find("#t"));

        Assert.Empty(r.FindAll("[role=tooltip]"));
    }

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => Div(build());
    }
}

[CollectionDefinition("Timers", DisableParallelization = true)]
public sealed class TimersCollection;
