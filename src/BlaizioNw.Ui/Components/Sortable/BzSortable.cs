// Port of Blaizio.Ui/Components/Sortable (BzSortable, BzSortableItem, BzSortableHandle, BzSortableList).
// @bind-Items becomes a Signal the list writes the reordered copy back to; an item's Index is a getter
// over that signal. Left out: BzCursor.From (turning an icon into a cursor value) - Cursor and
// GrabbingCursor still take any CSS cursor value.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled drag-and-drop list - wraps <see cref="BaseSortable"/> and lays its items out along the chosen
/// Orientation (a column, a row, or a wrapping grid). Compose <see cref="BzSortableItem"/> children, or use
/// <see cref="BzSortableList{TItem}"/> to bind a list. Handle OnReorder with <c>change.Apply(list)</c>.
/// </summary>
public sealed class BzSortable : Component
{
    // The JS-positioned drop marker: a dashed tinted box in the gap, or (data-variant=line) a solid
    // primary insertion bar for Drop mode. Position/size are inline (JS-owned); this is just the look.
    internal const string DefaultPlaceholderClass =
        "rounded-lg border-2 border-dashed border-primary/40 bg-primary/5 " +
        "data-[variant=line]:rounded-full data-[variant=line]:border-0 data-[variant=line]:bg-primary";

    // gap + per-orientation display. Grid columns are left to the consumer (add grid-cols-N via Class).
    private const string BaseClasses =
        "bz-sortable gap-2 " +
        "data-[orientation=vertical]:flex data-[orientation=vertical]:flex-col " +
        "data-[orientation=horizontal]:flex data-[orientation=horizontal]:flex-row data-[orientation=horizontal]:flex-wrap " +
        "data-[orientation=grid]:grid data-[orientation=grid]:grid-cols-3";

    public string? Id { get; set; }

    public SortableStrategy Strategy { get; set; } = SortableStrategy.Sort;

    public SortableOrientation Orientation { get; set; } = SortableOrientation.Vertical;

    public string? Group { get; set; }

    public Prop<bool> Disabled { get; set; }

    public double AnimationMs { get; set; } = 200;

    public int? Columns { get; set; }

    public bool AllowSorting { get; set; } = true;

    public bool AllowTransferOut { get; set; } = true;

    public bool AllowTransferIn { get; set; } = true;

    public double DragDelayMs { get; set; }

    public bool LockAxis { get; set; }

    public SortableSwapMode SwapMode { get; set; } = SortableSwapMode.Swap;

    /// <summary>Shows a themed marker where the item will land (a dashed box, or an insertion bar in Drop mode).</summary>
    public bool ShowPlaceholder { get; set; }

    /// <summary>Override the placeholder's classes.</summary>
    public string? PlaceholderClass { get; set; }

    public SortableAnimation Animation { get; set; } = SortableAnimation.Dynamic;

    public Action<SortableChange>? OnReorder { get; set; }

    public Action<SortableChange>? OnReceive { get; set; }

    public Action<int>? OnDragStart { get; set; }

    public Action<int>? OnDragEnd { get; set; }

    public string ItemRoleDescription { get; set; } = "sortable item";

    public Func<SortableAnnouncement, string>? Announcement { get; set; }

    /// <summary>The resting cursor for every item (any CSS cursor value). Defaults to the OS grab hand.</summary>
    public string? Cursor { get; set; }

    /// <summary>The cursor while pressing/dragging, for every item. Defaults to the OS grabbing hand.</summary>
    public string? GrabbingCursor { get; set; }

    public Slot? ChildContent { get; set; }

    // The cursor variables inherit, so setting them here restyles every item (and handle) inside.
    internal static string? CursorStyle(string? cursor, string? grabbing) => (cursor, grabbing) switch
    {
        (null, null) => null,
        (var c, null) => $"--bz-sortable-cursor: {c}",
        (null, var g) => $"--bz-sortable-cursor-grabbing: {g}",
        var (c, g) => $"--bz-sortable-cursor: {c}; --bz-sortable-cursor-grabbing: {g}",
    };

    protected override Node Build() => new BaseSortable
    {
        Id = Id,
        Strategy = Strategy,
        Orientation = Orientation,
        Group = Group,
        Disabled = Disabled,
        AnimationMs = AnimationMs,
        Columns = Columns,
        AllowSorting = AllowSorting,
        AllowTransferOut = AllowTransferOut,
        AllowTransferIn = AllowTransferIn,
        DragDelayMs = DragDelayMs,
        LockAxis = LockAxis,
        SwapMode = SwapMode,
        ShowPlaceholder = ShowPlaceholder,
        PlaceholderClass = PlaceholderClass ?? DefaultPlaceholderClass,
        Animation = Animation,
        OnReorder = OnReorder,
        OnReceive = OnReceive,
        OnDragStart = OnDragStart,
        OnDragEnd = OnDragEnd,
        ItemRoleDescription = ItemRoleDescription,
        Announcement = Announcement,
        Attributes =
        [
            Class(BaseClasses),
            CursorStyle(Cursor, GrabbingCursor) is { } style ? Style(style) : Spread(),
            Splat(Attributes),
        ],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// Styled sortable item - a card surface that responds to data-dragging, data-grabbed and data-disabled.
/// Keep Index in sync with the item's position in your data. Put a <see cref="BzSortableHandle"/> inside
/// to restrict dragging to the grip.
/// </summary>
public sealed class BzSortableItem : Component
{
    private const string BaseClasses =
        "bz-sortable-item group/sortable-item relative flex items-center gap-3 rounded-lg border bg-card text-card-foreground " +
        "px-3 py-2.5 text-sm shadow-sm outline-none select-none touch-none " +
        "transition-[box-shadow,opacity,background-color,border-color] motion-reduce:transition-none " +
        // grab cursor on the whole card - grabbing from the moment of the press - unless a handle owns the drag
        "cursor-[var(--bz-sortable-cursor,grab)] active:cursor-[var(--bz-sortable-cursor-grabbing,grabbing)] " +
        "has-[[data-sortable-handle]]:cursor-auto has-[[data-sortable-handle]]:active:cursor-auto " +
        "focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/50 " +
        "data-[dragging]:cursor-[var(--bz-sortable-cursor-grabbing,grabbing)] data-[dragging]:shadow-lg data-[dragging]:opacity-90 " +
        // keyboard-grabbed: unmistakably different from the plain focus ring
        "data-[grabbed]:border-primary data-[grabbed]:bg-primary/10 data-[grabbed]:ring-2 data-[grabbed]:ring-primary data-[grabbed]:shadow-md " +
        "data-[disabled]:cursor-default data-[disabled]:active:cursor-default data-[disabled]:opacity-50";

    /// <summary>The item's position in your list (a getter, so keyboard moves and focus track the data).</summary>
    public Prop<int> Index { get; set; }

    /// <summary>Pins the item so it can't be dragged, grabbed, or displaced.</summary>
    public Prop<bool> Disabled { get; set; }

    public string? Cursor { get; set; }

    public string? GrabbingCursor { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSortableItem
    {
        Index = Index,
        Disabled = Disabled,
        Attributes =
        [
            Class(BaseClasses),
            BzSortable.CursorStyle(Cursor, GrabbingCursor) is { } style ? Style(style) : Spread(),
            Splat(Attributes),
        ],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// Styled drag handle - a grip the user presses to start a drag. Defaults to a vertical grip icon; pass
/// your own ChildContent to replace it.
/// </summary>
public sealed class BzSortableHandle : Component
{
    private const string BaseClasses =
        "bz-sortable-handle inline-flex shrink-0 items-center justify-center text-muted-foreground/70 " +
        "touch-none transition-colors hover:text-foreground " +
        "cursor-[var(--bz-sortable-cursor,grab)] active:cursor-[var(--bz-sortable-cursor-grabbing,grabbing)] " +
        "group-data-[dragging]/sortable-item:cursor-[var(--bz-sortable-cursor-grabbing,grabbing)]";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSortableHandle
    {
        Attributes = [Class(BaseClasses), Splat(Attributes)],
        ChildContent = ChildContent ?? new Slot(() => new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-4")] }),
    }.Render();
}

/// <summary>
/// The data-driven face of <see cref="BzSortable"/>. Bind Items and give it an ItemContent template; it
/// renders one keyed <see cref="BzSortableItem"/> per element and, on a same-list move, writes the
/// reordered copy back to <see cref="Items"/> (and raises <see cref="ItemsChanged"/>). A cross-list
/// transfer is forwarded as-is through OnReorder for the parent to coordinate.
/// </summary>
public sealed class BzSortableList<TItem> : Component
{
    /// <summary>The list to reorder; committed same-list moves are written back to it.</summary>
    public Signal<IReadOnlyList<TItem>> Items { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Raised with the reordered list after a same-list move.</summary>
    public Action<IReadOnlyList<TItem>>? ItemsChanged { get; set; }

    /// <summary>The template for one item's content.</summary>
    public Slot<TItem>? ItemContent { get; set; }

    /// <summary>Picks a stable key for an item. Defaults to the item itself.</summary>
    public Func<TItem, object>? KeySelector { get; set; }

    /// <summary>Marks individual items as pinned (non-draggable).</summary>
    public Func<TItem, bool>? DisabledSelector { get; set; }

    /// <summary>Prepend a drag handle to each item so only the grip starts a drag.</summary>
    public bool Handle { get; set; }

    /// <summary>Extra classes for each item.</summary>
    public string? ItemClass { get; set; }

    public string? Id { get; set; }

    public SortableStrategy Strategy { get; set; } = SortableStrategy.Sort;

    public SortableOrientation Orientation { get; set; } = SortableOrientation.Vertical;

    public string? Group { get; set; }

    public bool Disabled { get; set; }

    public double AnimationMs { get; set; } = 200;

    public int? Columns { get; set; }

    public bool AllowSorting { get; set; } = true;

    public bool AllowTransferOut { get; set; } = true;

    public bool AllowTransferIn { get; set; } = true;

    public double DragDelayMs { get; set; }

    public bool LockAxis { get; set; }

    public SortableSwapMode SwapMode { get; set; } = SortableSwapMode.Swap;

    public bool ShowPlaceholder { get; set; }

    public string? PlaceholderClass { get; set; }

    public SortableAnimation Animation { get; set; } = SortableAnimation.Dynamic;

    public string? Cursor { get; set; }

    public string? GrabbingCursor { get; set; }

    /// <summary>Raised for every committed move - after the same-list apply, or as-is for a cross-list transfer.</summary>
    public Action<SortableChange>? OnReorder { get; set; }

    public Action<SortableChange>? OnReceive { get; set; }

    public Action<int>? OnDragStart { get; set; }

    public Action<int>? OnDragEnd { get; set; }

    public string ItemRoleDescription { get; set; } = "sortable item";

    public Func<SortableAnnouncement, string>? Announcement { get; set; }

    protected override Node Build()
    {
        var items = Items;
        var key = KeySelector;
        var disabled = Disabled;
        var disabledSelector = DisabledSelector;
        var handle = Handle;
        var itemClass = ItemClass;
        var content = ItemContent;
        return new BzSortable
        {
            Id = Id,
            Strategy = Strategy,
            Orientation = Orientation,
            Group = Group,
            Disabled = Disabled,
            AnimationMs = AnimationMs,
            Columns = Columns,
            AllowSorting = AllowSorting,
            AllowTransferOut = AllowTransferOut,
            AllowTransferIn = AllowTransferIn,
            DragDelayMs = DragDelayMs,
            LockAxis = LockAxis,
            SwapMode = SwapMode,
            ShowPlaceholder = ShowPlaceholder,
            PlaceholderClass = PlaceholderClass,
            Animation = Animation,
            Cursor = Cursor,
            GrabbingCursor = GrabbingCursor,
            OnReorder = HandleReorder,
            OnReceive = OnReceive,
            OnDragStart = OnDragStart,
            OnDragEnd = OnDragEnd,
            ItemRoleDescription = ItemRoleDescription,
            Announcement = Announcement,
            Attributes = Attributes,
            ChildContent = new Slot(() => Each(
                () => items.Value,
                item => key?.Invoke(item) ?? item!,
                item => new BzSortableItem
                {
                    Index = new Prop<int>(() => IndexOf(items.Value, item)),
                    Disabled = disabled || (disabledSelector?.Invoke(item) ?? false),
                    Attributes = itemClass is null ? [] : [Class(itemClass)],
                    ChildContent = new Slot(() => Spread(
                        handle ? new BzSortableHandle().Render() : Spread(),
                        content is null ? Spread() : content.With(item))),
                }.Render())),
        }.Render();
    }

    private static int IndexOf(IReadOnlyList<TItem> list, TItem item)
    {
        var comparer = EqualityComparer<TItem>.Default;
        for (var i = 0; i < list.Count; i++)
        {
            if (comparer.Equals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    private void HandleReorder(SortableChange change)
    {
        if (!change.IsCrossList)
        {
            var next = new List<TItem>(Items.Peek());
            change.Apply(next);
            Items.Value = next;
            ItemsChanged?.Invoke(next);
        }

        OnReorder?.Invoke(change);
    }
}
