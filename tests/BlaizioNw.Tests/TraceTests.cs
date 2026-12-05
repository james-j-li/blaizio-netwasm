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
}
