using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class VirtualizerTests
{
    private static Node Row(VirtualItem<int> ctx) => Div(Spread(ctx.Attributes), Class("row"), Text("Item " + ctx.Item));

    private static TestRenderer Render(BzVirtualizer<int> list, out FakeScripts scripts)
    {
        scripts = new FakeScripts();
        return TestRenderer.Render(list, new Services().Add<IBzScripts>(scripts));
    }

    private static string[] Rows(TestRenderer r) => r.FindAll(".row").Select(e => e.Text).ToArray();

    private static string[] Spacers(TestRenderer r) =>
        r.FindAll("[data-bz-virtualizer] [aria-hidden=true]").Select(e => e.GetAttribute("style") ?? "").ToArray();

    [Fact]
    public void Renders_a_seed_window_then_the_range_the_script_reports()
    {
        var items = new Signal<IReadOnlyList<int>>(Enumerable.Range(0, 100).ToArray());
        using var r = Render(new BzVirtualizer<int> { Items = items, ChildContent = Row }, out var scripts);
        var root = r.Find("[data-bz-virtualizer]");
        Assert.Equal("100", root.GetAttribute("data-bz-virtual-count"));
        Assert.Equal("40", root.GetAttribute("data-bz-virtual-row-height"));
        Assert.Equal(30, Rows(r).Length);

        scripts.Find("virtualizer.createVirtualizer").Callback("OnRangeChanged", "[10,20,-1,-1]");
        Scheduler.Flush();
        Assert.Equal(Enumerable.Range(10, 10).Select(i => "Item " + i), Rows(r));
        Assert.Equal(["height:400px", "height:3200px"], Spacers(r));
        var first = r.Find("[data-bz-virtual-index='10']");
        Assert.Equal("height:40px", first.GetAttribute("style"));

        // Appending keeps the window; a smaller list starts over at the top.
        items.Value = Enumerable.Range(0, 150).ToArray();
        Scheduler.Flush();
        Assert.Equal("Item 10", Rows(r)[0]);
        Assert.Equal("150", root.GetAttribute("data-bz-virtual-count"));
        Assert.Contains("grow", scripts.Find("virtualizer.createVirtualizer").Invoked);
        items.Value = Enumerable.Range(0, 5).ToArray();
        Scheduler.Flush();
        Assert.Equal(5, Rows(r).Length);
        Assert.Contains("refresh", scripts.Find("virtualizer.createVirtualizer").Invoked);
    }

    // A prerendered or server-rendered page is written after the first update and adopted by the browser's first
    // render, before it: the seed rows must be built with the list, not one update later (then hydration would
    // replace every row). The order of builds tells: the rows come before whatever follows the list.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_seed_rows_are_in_the_first_render_not_one_update_later(bool provider)
    {
        var order = new List<string>();
        var items = new Signal<IReadOnlyList<int>>(Enumerable.Range(0, 3).ToArray());
        var calls = 0;
        var app = new Probe(() => Div(
            new BzVirtualizer<int>
            {
                // A provider that answers at once (the data is in memory).
                Items = provider ? new Prop<IReadOnlyList<int>>(Array.Empty<int>()) : items,
                ItemsProvider = provider
                    ? request =>
                    {
                        calls++;
                        return new ValueTask<VirtualizerResult<int>>(new VirtualizerResult<int>(
                            Enumerable.Range(request.StartIndex, Math.Max(0, Math.Min(request.Count, 3 - request.StartIndex))).ToArray(), 3));
                    }
                    : null,
                ChildContent = ctx =>
                {
                    order.Add("row " + ctx.Item);
                    return Row(ctx);
                },
            },
            new Probe(() =>
            {
                order.Add("next");
                return Span();
            })));
        using var r = TestRenderer.Render(app, new Services().Add<IBzScripts>(new FakeScripts()));
        Assert.Equal(["row 0", "row 1", "row 2", "next"], order);
        Assert.Equal(provider ? 1 : 0, calls);
    }

    private sealed class Probe(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }

    [Fact]
    public void Load_more_fires_once_near_the_end_and_rearms_when_the_list_grows()
    {
        var items = new Signal<IReadOnlyList<int>>(Enumerable.Range(0, 40).ToArray());
        var calls = 0;
        var pending = new TaskCompletionSource();
        using var r = Render(new BzVirtualizer<int>
        {
            Items = items,
            ChildContent = Row,
            OnLoadMore = () =>
            {
                calls++;
                return pending.Task;
            },
        }, out var scripts);
        var script = scripts.Find("virtualizer.createVirtualizer");
        script.Callback("OnRangeChanged", "[0,10,-1,-1]");
        Assert.Equal(0, calls);
        script.Callback("OnRangeChanged", "[25,35,-1,-1]");
        script.Callback("OnRangeChanged", "[26,36,-1,-1]");
        Scheduler.Flush();
        Assert.Equal(1, calls);
        // The skeleton tail shows while the fetch is in flight.
        Assert.Equal(3, r.FindAll("[data-slot=skeleton]").Count);
        items.Value = Enumerable.Range(0, 80).ToArray();
        pending.SetResult();
        Scheduler.Flush();
        Assert.Empty(r.FindAll("[data-slot=skeleton]"));
        script.Callback("OnRangeChanged", "[65,75,-1,-1]");
        Assert.Equal(2, calls);
    }

    [Fact]
    public void A_provider_is_asked_for_windows_and_placeholders_fill_the_gaps()
    {
        var requests = new List<VirtualizerRequest>();
        using var r = Render(new BzVirtualizer<int>
        {
            ItemsProvider = request =>
            {
                requests.Add(request);
                var slice = Enumerable.Range(request.StartIndex, Math.Min(request.Count, 1000 - request.StartIndex)).ToArray();
                return new ValueTask<VirtualizerResult<int>>(new VirtualizerResult<int>(slice, 1000));
            },
            ChildContent = Row,
        }, out var scripts);
        Scheduler.Flush();
        Assert.Equal(new VirtualizerRequest(0, 45, requests[0].CancellationToken), requests[0]);
        Assert.Equal("1000", r.Find("[data-bz-virtualizer]").GetAttribute("data-bz-virtual-count"));
        Assert.Equal("Item 0", Rows(r)[0]);

        scripts.Find("virtualizer.createVirtualizer").Callback("OnRangeChanged", "[500,510,-1,-1]");
        Scheduler.Flush();
        Assert.Equal(new VirtualizerRequest(492, 26, requests[1].CancellationToken), requests[1]);
        Assert.Equal("Item 500", Rows(r)[0]);
    }

    [Fact]
    public void Empty_and_loading_states()
    {
        var loading = new Signal<bool>(true);
        using var r = Render(new BzVirtualizer<int>
        {
            Loading = loading,
            ChildContent = Row,
            EmptyContent = new Slot(() => P(Class("empty"), "Nothing here")),
        }, out _);
        Assert.Equal(8, r.FindAll("[data-slot=skeleton]").Count);
        Assert.Empty(r.FindAll(".empty"));
        loading.Value = false;
        Scheduler.Flush();
        Assert.Empty(r.FindAll("[data-slot=skeleton]"));
        Assert.Equal("Nothing here", r.Find(".empty").Text);
    }

    [Fact]
    public void Max_height_wraps_the_list_in_a_focusable_scroll_box_it_tracks()
    {
        using var r = Render(new BzVirtualizer<int> { Items = new[] { 1, 2 }, MaxHeight = "10rem", ChildContent = Row }, out _);
        var box = r.Find("[data-slot=virtualizer-viewport]");
        Assert.Equal("0", box.GetAttribute("tabindex"));
        Assert.Equal("max-height:10rem;overflow:auto", box.GetAttribute("style"));
        Assert.Equal("#" + box.GetAttribute("id"), r.Find("[data-bz-virtualizer]").GetAttribute("data-bz-virtual-viewport"));
    }
}
