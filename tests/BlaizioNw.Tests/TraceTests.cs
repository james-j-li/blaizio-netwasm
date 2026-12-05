using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class TraceTests
{
    [Fact]
    public void A_trace_line_follows_a_streaming_status()
    {
        var status = new Signal<TraceStatus>(TraceStatus.Running);
        using var r = TestRenderer.Render(new BzTraceLine
        {
            Status = status,
            ChildContent = new Slot(() => new BzTraceStatusIcon()),
        });
        Assert.Equal("running", r.Find("[data-slot=trace-line]").GetAttribute("data-status"));
        Assert.Single(r.FindAll(".animate-spin"));
        status.Value = TraceStatus.Done;
        Assert.Null(r.Find("[data-slot=trace-line]").GetAttribute("data-status"));
        Assert.Empty(r.FindAll(".animate-spin"));
        Assert.Equal("true", r.Find("[data-slot=trace-status-icon]").GetAttribute("aria-hidden"));
    }

    private static BzTraceCollapsible Row(Signal<bool> running) => new()
    {
        AutoOpen = running,
        ChildContent = new Slot(() => new Content[]
        {
            new BzTraceCollapsibleTrigger
            {
                ChildContent = new Slot(() => new BzTraceLine { ChildContent = new Slot(() => new BzTraceTitle { ChildContent = new Slot(() => "Ran tests") }) }),
            },
            new BzTraceCollapsibleContent { ChildContent = new Slot(() => Span(Id("detail"), "3 passed")) },
        }),
    };

    [Fact]
    public void A_collapsible_row_follows_auto_open_until_the_reader_toggles_it()
    {
        var running = new Signal<bool>(true);
        using var r = TestHost.Render(Row(running));
        var trigger = r.Find("[data-slot=trace-collapsible-trigger]");
        Assert.Equal("BUTTON", trigger.Tag.ToUpperInvariant());
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        Assert.Single(r.FindAll("#detail"));
        Assert.Single(r.FindAll("[data-slot=trace-collapsible-trigger] [data-slot=trace-icon] svg"));

        running.Value = false;
        Assert.Equal("false", r.Find("[data-slot=trace-collapsible-trigger]").GetAttribute("aria-expanded"));

        // The reader opens it: from now on the stream no longer moves it.
        r.Click(r.Find("[data-slot=trace-collapsible-trigger]"));
        Assert.Equal("true", r.Find("[data-slot=trace-collapsible-trigger]").GetAttribute("aria-expanded"));
        running.Value = true;
        running.Value = false;
        Assert.Equal("true", r.Find("[data-slot=trace-collapsible-trigger]").GetAttribute("aria-expanded"));
        Assert.Equal("open", r.Find("[data-slot=trace-collapsible]").GetAttribute("data-state"));
    }

    [Fact]
    public void A_controlled_row_ignores_auto_open()
    {
        var open = new Signal<bool>(false);
        var changes = new List<bool>();
        using var r = TestHost.Render(new BzTraceCollapsible
        {
            Open = open,
            AutoOpen = true,
            OnOpenChange = changes.Add,
            ChildContent = new Slot(() => new BzTraceCollapsibleTrigger { ChildContent = new Slot(() => "Step") }),
        });
        Assert.Equal("false", r.Find("button").GetAttribute("aria-expanded"));
        r.Click(r.Find("button"));
        Assert.True(open.Value);
        Assert.Equal([true], changes);
    }
}
