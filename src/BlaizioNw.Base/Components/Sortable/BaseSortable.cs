// Port of Blaizio.Base/Components/Sortable (BaseSortable, BaseSortableItem, BaseSortableHandle and the
// SortableAnimation / SortableAnnouncement / SortableChange / SortableOrientation / SortableStrategy /
// SortableSwapMode types). The cascaded group becomes a SortableContext of signals; an item's Index and
// Disabled are props (live getters), so the roving tab stop is a computed over them. The after-render
// "settle" and refocus passes run from OnMount, which a handler queues for after the DOM update.
// Left out: RequiresInteractivity (static rendering), JSDisconnectedException handling (no circuit).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>The motion preset for drag previews and drop settling. Whatever the setting, a user whose
/// OS asks for reduced motion (<c>prefers-reduced-motion: reduce</c>) gets instant snaps.</summary>
public enum SortableAnimation
{
    /// <summary>A quick decelerating glide (the default).</summary>
    Dynamic,

    /// <summary>A springy glide with a little overshoot.</summary>
    Spring,

    /// <summary>No motion - items snap instantly.</summary>
    None,
}

/// <summary>The axis (or plane) the items are laid out on - it decides how a drag's target slot is computed.</summary>
public enum SortableOrientation
{
    /// <summary>A single top-to-bottom column; the target slot is picked from the pointer's Y.</summary>
    Vertical,

    /// <summary>A single left-to-right (RTL-aware) row; the target slot is picked from the pointer's X.</summary>
    Horizontal,

    /// <summary>A wrapping grid; the target slot is the item whose centre is nearest the pointer (2-D).</summary>
    Grid,
}

/// <summary>How a drop rearranges the list.</summary>
public enum SortableStrategy
{
    /// <summary>The dragged item is re-inserted at the drop position; the items in between shift.</summary>
    Sort,

    /// <summary>The dragged item and the item it is dropped on trade places. Only meaningful within one list.</summary>
    Swap,
}

/// <summary>How the pending move is previewed while dragging.</summary>
public enum SortableSwapMode
{
    /// <summary>Live preview: items slide out of the way (or the swap partner trades places) as you hover.</summary>
    Swap,

    /// <summary>Nothing moves until release - the action happens on drop. Pair with <c>ShowPlaceholder</c>.</summary>
    Drop,
}

/// <summary>What a key press did to a sortable item, as a <see cref="SortableAnnouncement"/> reports it.</summary>
public enum SortableAnnouncementKind
{
    /// <summary>Space or Enter picked the item up.</summary>
    Grabbed,

    /// <summary>An arrow key, Home or End moved the held item to a new place.</summary>
    Moved,

    /// <summary>Space or Enter put the held item down.</summary>
    Dropped,

    /// <summary>Escape put the held item back where it was picked up.</summary>
    Cancelled,
}

/// <summary>
/// What a sortable list's <c>Announcement</c> receives: an item the keyboard just picked up, moved,
/// put down or put back, for what screen readers hear in the reader's language.
/// </summary>
public sealed class SortableAnnouncement
{
    internal SortableAnnouncement(SortableAnnouncementKind kind, int position, int count)
    {
        Kind = kind;
        Position = position;
        Count = count;
    }

    /// <summary>What happened to the item.</summary>
    public SortableAnnouncementKind Kind { get; }

    /// <summary>The item's place, counting from 1 (for <see cref="SortableAnnouncementKind.Cancelled"/>, the place it went back to).</summary>
    public int Position { get; }

    /// <summary>How many items the list has.</summary>
    public int Count { get; }

    /// <summary>The English announcement, for example <c>Moved to position 2 of 5.</c></summary>
    public string Message => Kind switch
    {
        SortableAnnouncementKind.Grabbed =>
            $"Grabbed item {Position} of {Count}. Use the arrow keys to move, space to drop, escape to cancel.",
        SortableAnnouncementKind.Moved => $"Moved to position {Position} of {Count}.",
        SortableAnnouncementKind.Dropped => $"Dropped at position {Position} of {Count}.",
        _ => "Move cancelled.",
    };
}

/// <summary>
/// A committed drag: what moved, where it landed, and how (<see cref="Strategy"/>). Raised by
/// <c>OnReorder</c> on drop and after each keyboard step; apply it to your own data with <see cref="Apply{T}(IList{T})"/>.
/// <see cref="To"/> is the destination index <i>after</i> the move (remove-then-insert).
/// </summary>
public sealed record SortableChange
{
    /// <summary>The item's index in the list it was dragged from.</summary>
    public int From { get; init; }

    /// <summary>The index the item lands at in the destination list (remove-then-insert convention).</summary>
    public int To { get; init; }

    /// <summary>The source container's id.</summary>
    public string? FromId { get; init; }

    /// <summary>The destination container's id. Equals <see cref="FromId"/> for a same-list drag.</summary>
    public string? ToId { get; init; }

    /// <summary>Whether this was a reorder or a swap.</summary>
    public SortableStrategy Strategy { get; init; }

    /// <summary>True when the item moved between two different lists (a cross-list transfer).</summary>
    public bool IsCrossList => FromId is not null && ToId is not null && FromId != ToId;

    /// <summary>Applies this change to a single list in place. No-op when <see cref="IsCrossList"/>.</summary>
    public void Apply<T>(IList<T> list)
    {
        if (IsCrossList)
        {
            return;
        }

        Apply(list, list);
    }

    /// <summary>
    /// Applies this change across a source and destination list (the same instance for both to reorder
    /// within one list). Silently ignores out-of-range indices so a stale event can't throw.
    /// </summary>
    public void Apply<T>(IList<T> source, IList<T> destination)
    {
        if (source is null || destination is null)
        {
            return;
        }

        if (From < 0 || From >= source.Count)
        {
            return;
        }

        var sameList = ReferenceEquals(source, destination);
        if (Strategy == SortableStrategy.Swap)
        {
            if (To < 0 || To >= destination.Count || (sameList && From == To))
            {
                return;
            }

            (source[From], destination[To]) = (destination[To], source[From]);
            return;
        }

        var item = source[From];
        source.RemoveAt(From);
        var to = Math.Max(0, Math.Min(To, destination.Count));
        destination.Insert(to, item);
    }
}

/// <summary>One registered item, as the group sees it.</summary>
internal sealed class SortableItemState
{
    public SortableItemState(string itemId, Prop<int> index, Prop<bool> disabled)
    {
        ItemId = itemId;
        Index = index;
        Disabled = disabled;
    }

    public string ItemId { get; }

    public Prop<int> Index { get; }

    public Prop<bool> Disabled { get; }

    public Element? Element { get; set; }
}

/// <summary>What a <see cref="BaseSortable"/> shares with its items: registration, the grab and the tab stop.</summary>
internal sealed class SortableContext
{
    internal static readonly Context<SortableContext> Context = new("BlaizioNw.Sortable");

    private readonly Signal<IReadOnlyList<SortableItemState>> _items = new(Array.Empty<SortableItemState>());

    public SortableContext(BaseSortable owner)
    {
        Owner = owner;
        TabStop = new Computed<int>(ResolveTabStop);
    }

    public BaseSortable Owner { get; }

    public Signal<SortableItemState?> Grabbed { get; } = new(null);

    public Signal<int> ActiveIndex { get; } = new(0);

    public Computed<int> TabStop { get; }

    public IReadOnlyList<SortableItemState> Items => _items.Peek();

    public void Register(SortableItemState item)
    {
        var next = new List<SortableItemState>(_items.Peek()) { item };
        _items.Value = next;
    }

    public void Unregister(SortableItemState item)
    {
        var next = new List<SortableItemState>(_items.Peek());
        next.Remove(item);
        _items.Value = next;
        if (ReferenceEquals(Grabbed.Peek(), item))
        {
            Grabbed.Value = null;
        }
    }

    public SortableItemState? Find(string itemId)
    {
        foreach (var item in _items.Peek())
        {
            if (item.ItemId == itemId)
            {
                return item;
            }
        }

        return null;
    }

    public SortableItemState? AtIndex(int index)
    {
        foreach (var item in _items.Peek())
        {
            if (item.Index.Value == index)
            {
                return item;
            }
        }

        return null;
    }

    // A disabled item cannot hold the tab stop, so when the active index points at one the stop moves
    // to the nearest enabled item, the following one on a tie. Without this a list whose active item is
    // disabled has no tab stop and Tab skips it whole.
    private int ResolveTabStop()
    {
        var items = _items.Value;
        if (items.Count == 0)
        {
            return -1;
        }

        var wanted = Math.Max(0, Math.Min(ActiveIndex.Value, items.Count - 1));
        var best = -1;
        var bestDistance = int.MaxValue;
        foreach (var item in items)
        {
            if (item.Disabled.Value)
            {
                continue;
            }

            var index = item.Index.Value;
            var distance = (Math.Abs(index - wanted) * 2) + (index < wanted ? 1 : 0);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = index;
            }
        }

        return best;
    }
}

/// <summary>
/// Headless drag-and-drop list. Renders its <see cref="BaseSortableItem"/> children in the order the
/// consumer gives them; the pointer drag lives in ts/sortable.ts, which moves elements with transforms
/// only and reports the resulting move back as a <see cref="SortableChange"/> - the consumer applies it
/// to its own data and the list re-renders. Keyboard reordering (grab with Space, move with the arrows,
/// drop with Space, cancel with Esc) is driven here, for the keys ts/sortable.ts forwards: only those
/// pressed on an item itself or its handle, never keys typed into a control inside an item.
/// </summary>
public sealed class BaseSortable : Component
{
    private const string VisuallyHidden =
        "position:absolute;border:0;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);white-space:nowrap;clip-path:inset(50%);";

    private readonly Signal<string> _liveMessage = new("");
    private SortableContext _ctx = null!;
    private IBzScriptHandle? _script;
    private int _grabOrigin;

    /// <summary>Stable container id (auto-generated when omitted). Reported as <see cref="SortableChange.FromId"/>/<see cref="SortableChange.ToId"/>.</summary>
    public string? Id { get; set; }

    public SortableStrategy Strategy { get; set; } = SortableStrategy.Sort;

    public SortableOrientation Orientation { get; set; } = SortableOrientation.Vertical;

    /// <summary>A shared name that lets items be dragged between separate lists.</summary>
    public string? Group { get; set; }

    /// <summary>Disables all dragging (pointer and keyboard). May be live.</summary>
    public Prop<bool> Disabled { get; set; }

    /// <summary>Duration (ms) of the shift/settle animation. Defaults to 200.</summary>
    public double AnimationMs { get; set; } = 200;

    /// <summary>For <see cref="SortableOrientation.Grid"/>: how many columns, so Up/Down keyboard moves jump a whole row.</summary>
    public int? Columns { get; set; }

    /// <summary>Whether items can be reordered within this list. Defaults to true.</summary>
    public bool AllowSorting { get; set; } = true;

    public bool AllowTransferOut { get; set; } = true;

    public bool AllowTransferIn { get; set; } = true;

    /// <summary>Hold the press this long (ms) before a drag can start. Defaults to 0.</summary>
    public double DragDelayMs { get; set; }

    /// <summary>Constrains the dragged item's motion to the list's axis (vertical/horizontal only).</summary>
    public bool LockAxis { get; set; }

    public SortableSwapMode SwapMode { get; set; } = SortableSwapMode.Swap;

    /// <summary>Shows a marker where the dragged item will land.</summary>
    public bool ShowPlaceholder { get; set; }

    /// <summary>CSS classes for the placeholder marker.</summary>
    public string? PlaceholderClass { get; set; }

    public SortableAnimation Animation { get; set; } = SortableAnimation.Dynamic;

    /// <summary>Raised on every committed move - a pointer drop or a keyboard step.</summary>
    public Action<SortableChange>? OnReorder { get; set; }

    /// <summary>Raised on the RECEIVING list when an item from another list is dropped into it.</summary>
    public Action<SortableChange>? OnReceive { get; set; }

    /// <summary>Raised with the item's index when a drag or keyboard grab begins.</summary>
    public Action<int>? OnDragStart { get; set; }

    /// <summary>Raised with the item's index when a drag ends or a keyboard grab is dropped/cancelled.</summary>
    public Action<int>? OnDragEnd { get; set; }

    /// <summary>What screen readers call each item, in place of its role. Defaults to "sortable item".</summary>
    public string ItemRoleDescription { get; set; } = "sortable item";

    /// <summary>Words what screen readers hear while the keyboard moves an item; the English message while unset.</summary>
    public Func<SortableAnnouncement, string>? Announcement { get; set; }

    public Slot? ChildContent { get; set; }

    /// <summary>The resolved container id (explicit <see cref="Id"/> or the generated one).</summary>
    public string ResolvedId { get; private set; } = string.Empty;

    protected override Node Build()
    {
        ResolvedId = string.IsNullOrEmpty(Id) ? UseId("bz-sortable") : Id!;
        _ctx = new SortableContext(this);
        Provide(SortableContext.Context, _ctx);
        var liveId = UseId("bz-sortable-live");
        var disabled = Disabled;
        var root = Div(
            Attr("id", ResolvedId),
            Attr("data-slot", "sortable"),
            Attr("data-orientation", Lower(Orientation)),
            Attr("data-strategy", Lower(Strategy)),
            string.IsNullOrEmpty(Group) ? Spread() : Attr("data-group", Group),
            Attr("data-disabled", () => disabled.Value ? "true" : null),
            Attr("aria-disabled", () => disabled.Value ? "true" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent,
            Span(
                Attr("id", liveId),
                Attr("role", "status"),
                Attr("aria-live", "assertive"),
                Attr("aria-atomic", "true"),
                Style(VisuallyHidden),
                Text(() => _liveMessage.Value)));

        var scripts = BzScripts.Current;
        OnMount(() => _script = scripts.Create("sortable", "createSortable", new BzArgs()
            .Element(root)
            .Ref(new BzCallbacks(OnScriptCall))
            .Object(o => o
                .Name("id").String(ResolvedId)
                .Name("strategy").String(Lower(Strategy))
                .Name("orientation").String(Lower(Orientation))
                .Name("group").String(Group)
                .Name("animationMs").Number(AnimationMs)
                .Name("disabled").Bool(disabled.Value)
                .Name("sort").Bool(AllowSorting)
                .Name("transferOut").Bool(AllowTransferOut)
                .Name("transferIn").Bool(AllowTransferIn)
                .Name("delayMs").Number(DragDelayMs)
                .Name("lockAxis").Bool(LockAxis)
                .Name("swapMode").String(Lower(SwapMode))
                .Name("placeholder").Bool(ShowPlaceholder)
                .Name("placeholderClass").String(PlaceholderClass)
                .Name("animation").String(Lower(Animation)))));
        OnCleanup(() =>
        {
            _script?.Dispose();
            _script = null;
        });

        // The options above are sent once; Disabled is the one that must follow the prop, or a list
        // disabled after it rendered keeps dragging by pointer.
        if (disabled.IsReactive)
        {
            bool? sent = null;
            _ = new Effect(() =>
            {
                var now = disabled.Value;
                if (sent is { } s && s != now)
                {
                    _script?.Invoke("setDisabled", new BzArgs().Bool(now));
                }

                sent = now;
            });
        }

        return root;
    }

    private static string Lower<T>(T value)
        where T : struct, Enum => value.ToString().ToLowerInvariant();

    private bool IsDisabled => Disabled.Value;

    // The [JSInvokable] methods of upstream's BaseSortable.
    private void OnScriptCall(string method, BzJsonValue args)
    {
        switch (method)
        {
            case "NotifyItemKeyDown":
                // An id the group no longer knows (removed while the key was in flight) is ignored.
                if (_ctx.Find(args[0].AsString() ?? "") is { } item)
                {
                    HandleItemKeyDown(item, args[1].AsString() ?? "");
                }

                break;
            case "NotifyDragStart":
                OnDragStart?.Invoke(args[0].AsInt());
                break;
            case "NotifyDragEnd":
                OnDragEnd?.Invoke(args[0].AsInt());
                break;
            case "NotifyReorder":
                OnReorder?.Invoke(ChangeFrom(args));
                // Hand the transforms over once the consumer's update has patched the DOM.
                OnMount(() => _script?.Invoke("settle"));
                break;
            case "NotifyReceive":
                OnReceive?.Invoke(ChangeFrom(args));
                break;
        }
    }

    private SortableChange ChangeFrom(BzJsonValue args) => new()
    {
        From = args[0].AsInt(),
        To = args[1].AsInt(),
        FromId = args[2].AsString() is { Length: > 0 } from ? from : ResolvedId,
        ToId = args[3].AsString() is { Length: > 0 } to ? to : ResolvedId,
        Strategy = args[4].AsBool() ? SortableStrategy.Swap : SortableStrategy.Sort,
    };

    // ---- keyboard reordering ------------------------------------------------------------------

    // Prev/next keys per orientation; grid moves Up/Down by a whole row (Columns).
    internal void HandleItemKeyDown(SortableItemState item, string key)
    {
        if (IsDisabled || item.Disabled.Value)
        {
            return;
        }

        var count = _ctx.Items.Count;
        if (count == 0)
        {
            return;
        }

        var grabbed = ReferenceEquals(_ctx.Grabbed.Peek(), item);
        var stride = Orientation == SortableOrientation.Grid ? Math.Max(1, Columns ?? 1) : 1;
        switch (key)
        {
            case " ":
            case "Enter":
                if (grabbed)
                {
                    Drop(item);
                }
                else if (AllowSorting)
                {
                    // Keyboard moves are same-list; nothing to grab for when sorting is off.
                    Grab(item);
                }

                break;
            case "Escape":
                if (grabbed)
                {
                    MoveTo(item, _grabOrigin);
                    Release(item, cancelled: true);
                }

                break;
            case "ArrowUp" when Orientation != SortableOrientation.Horizontal:
                Step(item, grabbed, -stride);
                break;
            case "ArrowDown" when Orientation != SortableOrientation.Horizontal:
                Step(item, grabbed, +stride);
                break;
            case "ArrowLeft" when Orientation != SortableOrientation.Vertical:
                Step(item, grabbed, -1);
                break;
            case "ArrowRight" when Orientation != SortableOrientation.Vertical:
                Step(item, grabbed, +1);
                break;
            case "Home":
                if (grabbed)
                {
                    MoveTo(item, 0);
                }
                else
                {
                    FocusIndex(0, +1);
                }

                break;
            case "End":
                if (grabbed)
                {
                    MoveTo(item, count - 1);
                }
                else
                {
                    FocusIndex(count - 1, -1);
                }

                break;
        }
    }

    private void Step(SortableItemState item, bool grabbed, int delta)
    {
        if (grabbed)
        {
            MoveTo(item, item.Index.Value + delta);
        }
        else
        {
            FocusIndex(item.Index.Value + delta, delta);
        }
    }

    private void Grab(SortableItemState item)
    {
        var index = item.Index.Value;
        _ctx.Grabbed.Value = item;
        _grabOrigin = index;
        _ctx.ActiveIndex.Value = index;
        Announce(SortableAnnouncementKind.Grabbed, index, _ctx.Items.Count);
        OnDragStart?.Invoke(index);
    }

    private void Drop(SortableItemState item)
    {
        Announce(SortableAnnouncementKind.Dropped, item.Index.Value, _ctx.Items.Count);
        Release(item, cancelled: false);
    }

    private void Release(SortableItemState item, bool cancelled)
    {
        var index = item.Index.Value;
        _ctx.Grabbed.Value = null;
        if (cancelled)
        {
            Announce(SortableAnnouncementKind.Cancelled, _grabOrigin, _ctx.Items.Count);
        }

        Refocus(item);
        OnDragEnd?.Invoke(index);
    }

    // Commit a keyboard move: clamp, emit a Sort change, keep focus on the moved item.
    private void MoveTo(SortableItemState item, int target)
    {
        var count = _ctx.Items.Count;
        target = Math.Max(0, Math.Min(target, count - 1));
        var from = item.Index.Value;
        if (target == from)
        {
            return;
        }

        _ctx.ActiveIndex.Value = target;
        Refocus(item);
        Announce(SortableAnnouncementKind.Moved, target, count);
        OnReorder?.Invoke(new SortableChange
        {
            From = from,
            To = target,
            FromId = ResolvedId,
            ToId = ResolvedId,
            Strategy = SortableStrategy.Sort,
        });
    }

    private void Announce(SortableAnnouncementKind kind, int index, int count)
    {
        var announcement = new SortableAnnouncement(kind, index + 1, count);
        _liveMessage.Value = Announcement?.Invoke(announcement) is { Length: > 0 } text ? text : announcement.Message;
    }

    // Move the roving tab stop (no reorder) and focus that item. Disabled items are stepped over in
    // the direction of travel; with nothing enabled that way, focus stays put.
    private void FocusIndex(int index, int direction)
    {
        index = Math.Max(0, Math.Min(index, _ctx.Items.Count - 1));
        var step = direction < 0 ? -1 : 1;
        SortableItemState? target;
        while ((target = _ctx.AtIndex(index)) is { } t && t.Disabled.Value)
        {
            index += step;
        }

        if (target is null)
        {
            return;
        }

        _ctx.ActiveIndex.Value = index;
        Refocus(target);
    }

    // After this handler's DOM updates: an item the consumer's reorder moves would lose focus again.
    private void Refocus(SortableItemState item) => OnMount(() => item.Element?.Focus());
}

/// <summary>
/// One draggable item in a <see cref="BaseSortable"/>. Supplies the item marker, the roving tab stop and
/// the id the keyboard contract routes by. <see cref="Index"/> is the item's position in the consumer's
/// list - keep it in sync with the data (pass a getter) so keyboard moves land correctly.
/// </summary>
public sealed class BaseSortableItem : Component
{
    /// <summary>The item's position in the consumer's list.</summary>
    public Prop<int> Index { get; set; }

    /// <summary>The item can't be dragged or grabbed, and keyboard focus steps over it.</summary>
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = Use(SortableContext.Context);
        var itemId = UseId("bz-sortable-item");
        var state = new SortableItemState(itemId, Index, Disabled);
        ctx.Register(state);
        OnCleanup(() => ctx.Unregister(state));
        var disabled = Disabled;
        var index = Index;
        var element = Div(
            Attr("data-slot", "sortable-item"),
            Attr("data-sortable-item", ""),
            Attr("data-sortable-item-id", itemId),
            Attr("aria-roledescription", ctx.Owner.ItemRoleDescription),
            Attr("aria-grabbed", () => Primitive.Aria(ReferenceEquals(ctx.Grabbed.Value, state))),
            Attr("tabindex", () => disabled.Value ? "-1" : ctx.TabStop.Value == index.Value ? "0" : "-1"),
            Attr("data-disabled", () => disabled.Value ? "true" : null),
            Attr("data-sortable-disabled", () => disabled.Value ? "" : null),
            Attr("data-grabbed", () => ReferenceEquals(ctx.Grabbed.Value, state) ? "true" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        state.Element = element;
        return element;
    }
}

/// <summary>
/// An optional drag handle inside a <see cref="BaseSortableItem"/>: when an item contains one,
/// ts/sortable.ts only starts a pointer drag from the handle. Purely a marker.
/// </summary>
public sealed class BaseSortableHandle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "sortable-handle"),
        Attr("data-sortable-handle", ""),
        Attr("aria-hidden", "true"),
        Splat(Attributes),
        ChildContent is null ? Spread() : ChildContent);
}
