// Port of Blaizio.Ui/Components/Virtualizer (BzVirtualizer, VirtualItem, VirtualizerItemsProvider).
// The templates that must be one element in the row list (ChildContent, Placeholder, Spacer) are Funcs
// returning a node; VirtualItem.Attributes is a Content[] to Splat on the item's root. Items is live
// (a Prop), so appending re-renders only the new rows. Rows are keyed by index and item, so a row
// rebuilds when its data changes. Left out: DispatchExceptionAsync (a failing provider or OnLoadMore is
// written to Console.Error), and BzSkeleton is not ported yet, so the default skeleton rows draw its
// markup (data-slot=skeleton, bz-skeleton shimmer-block) directly.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// What a <see cref="BzVirtualizer{TItem}"/> hands its item template for one rendered item: the data, its
/// index in the full list, and the attributes to put on the item's root element (the
/// <c>data-bz-virtual-index</c> marker and, in fixed mode, the item height). Give your own style as
/// Splat's baseStyle (<c>Splat(ctx.Attributes, null, "padding:...")</c>): a second Style() would replace the height.
/// In Dynamic mode there is no height, so Spread them and use Style() as usual.
/// </summary>
public readonly record struct VirtualItem<TItem>(TItem Item, int Index, Content[] Attributes);

/// <summary>The query for one window of items: return <see cref="Count"/> items from <see cref="StartIndex"/>.</summary>
public sealed record VirtualizerRequest(int StartIndex, int Count, CancellationToken CancellationToken);

/// <summary>One window of items, plus the data set's total count (which sizes the scroll range).</summary>
public sealed record VirtualizerResult<TItem>(IReadOnlyList<TItem> Items, int TotalCount);

/// <summary>Supplies a <see cref="BzVirtualizer{TItem}"/> with items on demand, one window at a time.</summary>
public delegate ValueTask<VirtualizerResult<TItem>> VirtualizerItemsProvider<TItem>(VirtualizerRequest request);

/// <summary>
/// Renders only the items whose vertical span intersects the viewport, so a list of thousands stays light
/// in the DOM. Virtualizes against the PAGE by default; set <see cref="MaxHeight"/> to scroll inside a
/// box, or point <see cref="Viewport"/> at your own scroll container. One data source, never both:
/// <see cref="Items"/> (+ optional <see cref="OnLoadMore"/>) where you own the list, or
/// <see cref="ItemsProvider"/> where the virtualizer fetches each window, constant memory.
/// </summary>
public sealed class BzVirtualizer<TItem> : Component
{
    // The default loading band: item-sized skeleton rows, widths cycling so the column reads as content.
    private static readonly string[] SkeletonWidths = ["w-3/5", "w-4/5", "w-1/2", "w-2/3"];

    // First provider request, before any window geometry exists.
    private const int SeedCount = 30;

    private readonly Signal<int> _totalCount = new(0);
    private readonly Signal<bool> _providerLoaded = new(false);
    private readonly Signal<bool> _loadingMore = new(false);
    private readonly Signal<(IReadOnlyList<TItem> Items, int Start)> _slice = new((Array.Empty<TItem>(), 0));
    private BaseWindowVirtualizer? _engine;
    private bool _moreRequested;
    private int _lastCount;
    private string? _lastFetchKey;
    private CancellationTokenSource? _fetchCts;
    private VirtualWindow _lastWindow;

    /// <summary>The full list - the "you own the list" source. May be live.</summary>
    public Prop<IReadOnlyList<TItem>> Items { get; set; } = new(Array.Empty<TItem>());

    /// <summary>The windowed source - the virtualizer asks for each window. Never with <see cref="Items"/>.</summary>
    public VirtualizerItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>The template for one item; Splat <c>context.Attributes</c> on its root element.</summary>
    public Func<VirtualItem<TItem>, Node>? ChildContent { get; set; }

    /// <summary>The spacer for the off-screen items, given its height (a getter, read it reactively). Defaults to a div.</summary>
    public Func<Func<double>, Node>? Spacer { get; set; }

    /// <summary>What to render when there are no items.</summary>
    public Slot? EmptyContent { get; set; }

    /// <summary>The items are on their way: renders <see cref="LoadingContent"/> (skeleton rows) instead of <see cref="EmptyContent"/>.</summary>
    public Prop<bool> Loading { get; set; }

    public Slot? LoadingContent { get; set; }

    /// <summary>Raised once when the window comes within <see cref="LoadMoreOffset"/> items of the end; append to Items.</summary>
    public Func<Task>? OnLoadMore { get; set; }

    public int LoadMoreOffset { get; set; } = 10;

    public Slot? LoadMoreContent { get; set; }

    /// <summary>A row whose provider data is still on its way, given its index. Defaults to a skeleton row.</summary>
    public Func<int, Node>? Placeholder { get; set; }

    /// <summary>The element the items + spacers live in. Defaults to <c>div</c>.</summary>
    public string Element { get; set; } = "div";

    public double ItemSize { get; set; } = 40;

    public bool Dynamic { get; set; }

    public int Overscan { get; set; } = 4;

    public int? InitialItemIndex { get; set; }

    public string? Viewport { get; set; }

    /// <summary>Wrap the items in a scroll box of this CSS height (e.g. <c>"24rem"</c>).</summary>
    public string? MaxHeight { get; set; }

    /// <summary>Extra classes for the scroll box <see cref="MaxHeight"/> creates.</summary>
    public string? ViewportClass { get; set; }

    private bool ProviderDriven => ItemsProvider is not null;

    /// <summary>Instantly scrolls to the item at <paramref name="index"/> (top-aligned, clamped).</summary>
    public void ScrollToIndex(int index) => _engine?.ScrollToIndex(index);

    /// <summary>Re-requests the current window from <see cref="ItemsProvider"/>. No-op in Items mode.</summary>
    public Task RefreshDataAsync()
    {
        if (!ProviderDriven)
        {
            return Task.CompletedTask;
        }

        _lastFetchKey = null;
        return FetchAsync(_lastWindow.Start, _lastWindow.End);
    }

    protected override Node Build()
    {
        if (ItemsProvider is not null && Items.Value.Count > 0)
        {
            throw new InvalidOperationException(
                "BzVirtualizer takes ONE data source: Items (you own the list, optionally growing it " +
                "with OnLoadMore) or ItemsProvider (the virtualizer fetches each window, constant " +
                "memory). Unset one of them.");
        }

        if (ItemsProvider is not null && OnLoadMore is not null)
        {
            throw new InvalidOperationException(
                "OnLoadMore belongs to the Items source - it appends batches to a list you own. An " +
                "ItemsProvider fetches by window and never needs a load-more signal. Remove OnLoadMore, " +
                "or drop ItemsProvider and manage Items yourself.");
        }

        var items = Items;
        var count = ProviderDriven ? new Prop<int>(() => _totalCount.Value) : new Prop<int>(() => items.Value.Count);

        // The load-more latch re-arms when the list grows.
        _ = new Effect(() =>
        {
            var n = items.Value.Count;
            if (n != _lastCount)
            {
                _lastCount = n;
                _moreRequested = false;
            }
        });

        // Provider mode boots itself with a seed request. Asked before the rows are built, a provider that answers at
        // once (data in memory) fills the first render: asked by the first window (after them), its rows came one
        // update later, and a prerendered or server-rendered page (written after that update) no longer matched
        // the first render. The first window then finds the request made and does not repeat it.
        if (ProviderDriven)
        {
            _ = FetchAsync(0, 0);
        }

        _engine = new BaseWindowVirtualizer
        {
            Element = Element,
            Count = count,
            ItemSize = ItemSize,
            Dynamic = Dynamic,
            Overscan = Overscan,
            InitialItemIndex = InitialItemIndex,
            Viewport = ScrollId is { } id ? "#" + id : Viewport,
            Attributes = Attributes,
            ChildContent = new Slot<IReadOnlySignal<VirtualWindow>>(window => RenderWindow(window, count)),
        };
        var engine = _engine.Render();

        // A request still in flight when the list goes away is cancelled, so its result is not written.
        OnCleanup(() => _fetchCts?.Cancel());
        if (ScrollId is null)
        {
            return engine;
        }

        // tabindex: Chromium won't keyboard-scroll a scroll box that can't take focus.
        return Div(
            Attr("id", ScrollId),
            Attr("data-slot", "virtualizer-viewport"),
            Attr("tabindex", "0"),
            Class(Tw.Merge("bz-virtualizer-viewport scrollbar-thin outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring/50", ViewportClass)),
            Style($"max-height:{MaxHeight};overflow:auto"),
            engine);
    }

    private string? _scrollId;

    private string? ScrollId => string.IsNullOrEmpty(MaxHeight) ? null : _scrollId ??= UseId("bz-virtualizer");

    private Content[] RenderWindow(IReadOnlySignal<VirtualWindow> window, Prop<int> count)
    {
        // Fetch/load-more scheduling follows the window.
        _ = new Effect(() => OnWindow(window.Value));

        var spacer = Spacer ?? DefaultSpacer;
        var placeholder = Placeholder ?? DefaultPlaceholder;
        var child = ChildContent;
        var loading = Loading;
        var empty = EmptyContent;
        var loadingContent = LoadingContent;
        var loadMoreContent = LoadMoreContent;
        return
        [
            When(
                () => count.Value == 0,
                () => Contents.Of([], new Slot(() => When(
                    () => ProviderDriven ? !_providerLoaded.Value : loading.Value,
                    () => Contents.Of([], loadingContent ?? new Slot(() => SkeletonRows(8))),
                    () => Contents.Of([], empty))))),
            When(() => count.Value > 0, () => spacer(() => window.Value.PaddingTop)),
            Each(
                () =>
                {
                    var w = window.Value;
                    var total = count.Value;
                    var rows = new List<Row>(Math.Max(0, w.End - w.Start));
                    if (total == 0)
                    {
                        return rows;
                    }

                    var (slice, start) = ProviderDriven ? _slice.Value : (Items.Value, 0);
                    for (var i = w.Start; i < w.End && i < total; i++)
                    {
                        var has = !ProviderDriven || (i >= start && i < start + slice.Count);
                        rows.Add(has ? new Row(i, true, slice[i - start]) : new Row(i, false, default));
                    }

                    return rows;
                },
                row => row,
                row => row.Has && child is not null
                    ? child(new VirtualItem<TItem>(row.Item!, row.Index, ItemAttributes(row.Index)))
                    : placeholder(row.Index)),
            When(() => count.Value > 0, () => spacer(() => window.Value.PaddingBottom)),
            When(() => _loadingMore.Value, () => Contents.Of([], loadMoreContent ?? new Slot(() => SkeletonRows(3)))),
        ];
    }

    private void OnWindow(VirtualWindow w)
    {
        _lastWindow = w;
        if (ProviderDriven)
        {
            if (_totalCount.Peek() == 0 && !_providerLoaded.Peek())
            {
                // Provider mode boots itself: the first (still-empty) window asks for a seed (already asked when
                // the list was built, so FetchAsync drops the repeat while that request is in flight).
                _ = FetchAsync(0, 0);
                return;
            }

            var (slice, start) = _slice.Peek();
            if (w.Measured && (w.Start < start || w.End > start + slice.Count))
            {
                _ = FetchAsync(w.Start, w.End);
            }
        }
        else if (w.Measured && w.End >= Items.Value.Count - LoadMoreOffset && !_moreRequested && OnLoadMore is not null)
        {
            _ = FireLoadMoreAsync();
        }
    }

    // De-duplicates the identical range, cancels a superseded request, and keeps the previous slice
    // rendered until the new one lands.
    private async Task FetchAsync(int start, int end)
    {
        if (ItemsProvider is null)
        {
            return;
        }

        if (end <= start)
        {
            end = start + SeedCount;
        }

        var pad = Math.Max((end - start) / 2, 8);
        var total = _totalCount.Peek();
        start = Math.Max(0, start - pad);
        end = total > 0 ? Math.Min(total, end + pad) : end + pad;

        var key = start + ":" + end;
        if (key == _lastFetchKey)
        {
            return;
        }

        _lastFetchKey = key;
        _fetchCts?.Cancel();
        var cts = _fetchCts = new CancellationTokenSource();
        try
        {
            var result = await ItemsProvider(new VirtualizerRequest(start, end - start, cts.Token));
            if (cts.IsCancellationRequested)
            {
                return;
            }

            Scheduler.Batch(() =>
            {
                _slice.Value = (result.Items, start);
                _totalCount.Value = result.TotalCount;
                _providerLoaded.Value = true;
            });
        }
        catch when (cts.IsCancellationRequested)
        {
            // Superseded - the newer request owns the state.
        }
        catch (Exception ex)
        {
            // Forget the range so the same window can be asked for again.
            _lastFetchKey = null;
            Console.Error.WriteLine("BzVirtualizer: the ItemsProvider failed. " + ex);
        }
    }

    private async Task FireLoadMoreAsync()
    {
        if (_moreRequested || OnLoadMore is null)
        {
            return;
        }

        _moreRequested = true;
        _loadingMore.Value = true;
        try
        {
            await OnLoadMore();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("BzVirtualizer: OnLoadMore failed. " + ex);
        }
        finally
        {
            _loadingMore.Value = false;
        }
    }

    private Content[] ItemAttributes(int index) =>
        Dynamic
            ? [Attr("data-bz-virtual-index", index.ToString(CultureInfo.InvariantCulture))]
            : [Attr("data-bz-virtual-index", index.ToString(CultureInfo.InvariantCulture)), Style("height:" + Px(ItemSize))];

    private static Node DefaultSpacer(Func<double> height) =>
        Div(Attr("aria-hidden", "true"), Style(() => "height:" + Px(height())));

    private Node DefaultPlaceholder(int index) =>
        Div(Spread(ItemAttributes(index)), Attr("aria-hidden", "true"), Class("flex items-center px-3"), Skeleton(index));

    private Content[] SkeletonRows(int count)
    {
        var rows = new Content[count];
        for (var i = 0; i < count; i++)
        {
            rows[i] = Div(Attr("aria-hidden", "true"), Class("flex items-center px-3"), Style("height:" + Px(ItemSize)), Skeleton(i));
        }

        return rows;
    }

    // BzSkeleton's markup (Shimmer animation) with the row's width class.
    private static Node Skeleton(int i) => Div(
        Attr("data-slot", "skeleton"),
        Attr("data-animation", "shimmer"),
        Class("bz-skeleton shimmer-block dark:[--bz-shimmer-highlight:color-mix(in_srgb,currentColor_8%,transparent)] h-4 " + SkeletonWidths[i % SkeletonWidths.Length]));

    private static string Px(double value) => value.ToString("0.###", CultureInfo.InvariantCulture) + "px";

    private readonly record struct Row(int Index, bool Has, TItem? Item);
}
