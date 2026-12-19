// Port of Blaizio.Base/Components/Table/BaseWindowVirtualizer.razor and VirtualWindow.cs, which upstream
// keeps beside the data table (BzVirtualizer and BzDataTable both sit on it). Here it lives with the
// Virtualizer family; a Table port should use this one rather than add a second. The window is a
// signal the host renders from (ChildContent receives it), so a scroll re-renders only the rows that
// enter or leave. Left out: RequiresInteractivity (static rendering).
using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// The slice of rows a <see cref="BaseWindowVirtualizer"/> currently wants rendered, plus the spacer
/// heights that stand in for the rows above and below it.
/// </summary>
/// <param name="Start">Index of the first row to render (inclusive).</param>
/// <param name="End">Index just past the last row to render (exclusive).</param>
/// <param name="PaddingTop">Pixel height of the spacer standing in for rows <c>[0, Start)</c>.</param>
/// <param name="PaddingBottom">Pixel height of the spacer standing in for rows <c>[End, Count)</c>.</param>
/// <param name="Measured">Whether the script has sized the viewport and reported a real range yet.</param>
public readonly record struct VirtualWindow(int Start, int End, double PaddingTop, double PaddingBottom, bool Measured = false)
{
    /// <summary>The number of rows in the window.</summary>
    public int Length => End - Start;

    /// <summary>The rendered row indices, in order.</summary>
    public IEnumerable<int> Indices
    {
        get
        {
            for (var i = Start; i < End; i++)
            {
                yield return i;
            }
        }
    }
}

/// <summary>
/// Headless window virtualizer: renders only the rows whose vertical span intersects the viewport and
/// hands the host the current <see cref="VirtualWindow"/> to render. There is NO height restriction -
/// the page itself scrolls (or a container named by <see cref="Viewport"/>); the spacers keep the scroll
/// height exact. ts/virtualizer.ts reads Count/ItemSize/Overscan/Dynamic live off this element's
/// data-attributes and reports ranges back. The host tags each row with <c>data-bz-virtual-index</c>.
/// </summary>
public sealed class BaseWindowVirtualizer : Component
{
    private readonly Signal<VirtualWindow> _window = new(default);
    private IBzScriptHandle? _script;
    private int? _pendingScrollIndex;
    private int _lastCount = -1;

    /// <summary>
    /// Total number of rows (may be live). A larger count is read as rows appended at the end: the
    /// window and measured heights are kept. A smaller count starts over from the top.
    /// </summary>
    public Prop<int> Count { get; set; }

    /// <summary>Row height in pixels: exact in fixed mode, the estimate in <see cref="Dynamic"/> mode. Defaults to 40.</summary>
    public double ItemSize { get; set; } = 40;

    /// <summary>Extra rows to render above and below the viewport. Defaults to 4.</summary>
    public int Overscan { get; set; } = 4;

    /// <summary>Measure each rendered row (variable heights) instead of assuming <see cref="ItemSize"/>.</summary>
    public bool Dynamic { get; set; }

    /// <summary>CSS selector for the scroll container to track; the window scrolls when unset.</summary>
    public string? Viewport { get; set; }

    /// <summary>The element the rows live in - <c>tbody</c> inside a table. Defaults to <c>div</c>.</summary>
    public string Element { get; set; } = "div";

    /// <summary>Rows to render before the script has measured the viewport. Defaults to 30.</summary>
    public int InitialCount { get; set; } = 30;

    /// <summary>Row index to scroll to once the script attaches (one-shot).</summary>
    public int? InitialItemIndex { get; set; }

    /// <summary>The reading direction, written as <c>dir</c> when set.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Renders the current window (tracked): the host emits the two spacers and the visible rows.</summary>
    public Slot<IReadOnlySignal<VirtualWindow>>? ChildContent { get; set; }

    /// <summary>The slice of rows currently requested, with its spacer heights.</summary>
    public IReadOnlySignal<VirtualWindow> Window => _window;

    private double EffectiveRowHeight => ItemSize > 0 ? ItemSize : 40;

    protected override Node Build()
    {
        var count = Count;

        // Seeded before the rows below are built, so the first render has them: seeded after (by the effect
        // alone), they came one update later, and a prerendered or server-rendered page (written after that
        // update) no longer matched the first render, so hydration replaced every row.
        OnCount(count.Value);
        var root = El(
            Element,
            Attr("data-bz-virtualizer", ""),
            Attr("data-bz-virtual-count", () => count.Value.ToString(CultureInfo.InvariantCulture)),
            Attr("data-bz-virtual-row-height", EffectiveRowHeight.ToString(CultureInfo.InvariantCulture)),
            Attr("data-bz-virtual-overscan", Overscan.ToString(CultureInfo.InvariantCulture)),
            Dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            Dynamic ? Attr("data-bz-virtual-dynamic", "true") : Spread(),
            string.IsNullOrEmpty(Viewport) ? Spread() : Attr("data-bz-virtual-viewport", Viewport),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent.With(_window));

        // Re-seed on a Count change (e.g. filtering); the script refines it.
        _ = new Effect(() => OnCount(count.Value));

        var scripts = BzScripts.Current;
        OnMount(() =>
        {
            _script = scripts.Create("virtualizer", "createVirtualizer", new BzArgs()
                .Element(root)
                .Ref(new BzCallbacks((method, args) =>
                {
                    if (method == "OnRangeChanged")
                    {
                        // The script has sized the viewport - the window is real from here on.
                        ApplyRange(args[0].AsInt(), args[1].AsInt(), args[2].AsNumber(), args[3].AsNumber(), measured: true);
                    }
                })));

            // A pre-attach ScrollToIndex call wins over the one-shot InitialItemIndex.
            if ((_pendingScrollIndex ?? InitialItemIndex) is { } initial)
            {
                _pendingScrollIndex = null;
                _script.Invoke("scrollToIndex", new BzArgs().Number(initial));
            }
        });
        OnCleanup(() =>
        {
            _script?.Dispose();
            _script = null;
        });
        return root;
    }

    /// <summary>Instantly scrolls the tracked viewport so the row at <paramref name="index"/> aligns with its top.</summary>
    public void ScrollToIndex(int index)
    {
        if (_script is null)
        {
            _pendingScrollIndex = index;
            return;
        }

        _script.Invoke("scrollToIndex", new BzArgs().Number(index));
    }

    private void OnCount(int count)
    {
        var last = _lastCount;
        if (count == last)
        {
            return;
        }

        _lastCount = count;
        var window = _window.Peek();

        // Rows added to a list that already had some: keep the window where it is (resetting would
        // blank the viewport and drop every measured height), and let the script grow the spacer.
        if (last > 0 && count > last)
        {
            OnMount(() => _script?.Invoke("grow"));
            return;
        }

        var end = Math.Min(count, Math.Max(0, InitialCount));
        _window.Value = Fixed(0, end, count, window.Measured);
        if (last >= 0)
        {
            // A real change, not the first render: the script re-reads the geometry after the update.
            OnMount(() => _script?.Invoke("refresh"));
        }
    }

    // Clamp the reported range, then trust the measured spacers (dynamic) or derive them from ItemSize.
    internal void ApplyRange(int start, int end, double paddingTop, double paddingBottom, bool measured)
    {
        var count = Math.Max(0, _lastCount);
        end = Math.Max(0, Math.Min(end, count));
        start = Math.Max(0, Math.Min(start, end));
        _window.Value = paddingTop < 0 || paddingBottom < 0
            ? Fixed(start, end, count, measured)
            : new VirtualWindow(start, end, paddingTop, paddingBottom, measured);
    }

    private VirtualWindow Fixed(int start, int end, int count, bool measured) =>
        new(start, end, start * EffectiveRowHeight, Math.Max(0, count - end) * EffectiveRowHeight, measured);
}
