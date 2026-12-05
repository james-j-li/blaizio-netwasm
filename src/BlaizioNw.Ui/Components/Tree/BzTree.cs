// Port of Blaizio.Ui/Components/Tree (BzTree, TreeGuides).
// The search box is a plain <input> wearing BzInputText's classes (bz-input): InputText belongs to
// another port group, and the box needs nothing of it but its look. The imperative API is
// synchronous, as BaseTree's is.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a <see cref="BzTree{TItem}"/> draws the guide lines connecting each branch to its children.</summary>
public enum TreeGuides
{
    /// <summary>No guide lines: indentation alone conveys the hierarchy.</summary>
    None,

    /// <summary>A straight vertical line along each branch's children (the default).</summary>
    Lines,

    /// <summary>
    /// Full connectors: the vertical line hangs under the parent's chevron and curves into a
    /// horizontal run toward every child. Uses a wider default indent (1.75rem).
    /// </summary>
    Connectors,
}

/// <summary>
/// Styled tree view: <see cref="BaseTree{TItem}"/> with indented rows, a rotating chevron,
/// tri-state checkboxes, guide lines, a themed drop indicator, and an optional search box.
/// </summary>
public sealed class BzTree<TItem> : Component
{
    public Prop<IReadOnlyList<TItem>> Items { get; set; }

    public Func<TItem, string> ValueSelector { get; set; } = item => item?.ToString() ?? "";

    public Func<TItem, string>? TextSelector { get; set; }

    public Func<TItem, IList<TItem>?>? ChildrenSelector { get; set; }

    public Func<TItem, bool>? HasChildrenSelector { get; set; }

    public Func<TItem, bool>? DisabledSelector { get; set; }

    public Signal<IReadOnlyList<string>>? ExpandedValues { get; set; }

    public IReadOnlyList<string>? DefaultExpandedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnExpandedValuesChange { get; set; }

    public bool ExpandOnClick { get; set; } = true;

    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    public Signal<string?>? SelectedValue { get; set; }

    public string? DefaultSelectedValue { get; set; }

    public Action<string?>? OnSelectedValueChange { get; set; }

    public Signal<IReadOnlyList<string>>? SelectedValues { get; set; }

    public IReadOnlyList<string>? DefaultSelectedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnSelectedValuesChange { get; set; }

    public bool Checkable { get; set; }

    public Signal<IReadOnlyList<string>>? CheckedValues { get; set; }

    public IReadOnlyList<string>? DefaultCheckedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnCheckedValuesChange { get; set; }

    public Func<TItem, Task<IReadOnlyList<TItem>>>? LoadChildren { get; set; }

    public Action<TItem>? OnLoadChildrenError { get; set; }

    public bool Renamable { get; set; }

    public Func<TItem, bool>? CanRename { get; set; }

    public Action<TreeRename<TItem>>? OnRename { get; set; }

    public string RenameAriaLabel { get; set; } = "Rename";

    /// <summary>A truncated label slides its hidden tail into view while hovered.</summary>
    public bool Marquee { get; set; }

    public bool Draggable { get; set; }

    public Func<TItem, bool>? CanDrag { get; set; }

    public string? Group { get; set; }

    public bool AllowTransferOut { get; set; } = true;

    public bool AllowTransferIn { get; set; } = true;

    public double DragDelayMs { get; set; }

    public double HoverExpandDelayMs { get; set; } = 700;

    public string? DropIndicatorClass { get; set; }

    public Func<TreeChange, bool>? CanDrop { get; set; }

    public Action<TreeChange>? OnMove { get; set; }

    public Action<TreeChange>? OnReceive { get; set; }

    public Action<string>? OnDragStart { get; set; }

    public Action<string>? OnDragEnd { get; set; }

    public string? Id { get; set; }

    public Direction? Dir { get; set; }

    public bool Disabled { get; set; }

    public bool Typeahead { get; set; } = true;

    public string AriaLabel { get; set; } = "Tree";

    public Func<TreeAnnouncement, string>? Announcement { get; set; }

    public Action<string?>? OnFocusChange { get; set; }

    public Slot<TreeNodeState<TItem>>? NodeContent { get; set; }

    public Slot<TreeNodeState<TItem>>? IndicatorContent { get; set; }

    public Slot<TreeNodeState<TItem>>? CheckboxContent { get; set; }

    public TreeGuides Guides { get; set; } = TreeGuides.Lines;

    /// <summary>A search box above the tree filters it to matching nodes and highlights the matches.</summary>
    public bool Searchable { get; set; }

    public string SearchPlaceholder { get; set; } = "Search…";

    /// <summary>Controlled search text; leave unset for the box to own it.</summary>
    public Signal<string>? Search { get; set; }

    public Action<string>? OnSearchChange { get; set; }

    public Func<TItem, string, bool>? SearchMatch { get; set; }

    public string SearchEmptyText { get; set; } = "No matches.";

    public bool Virtualize { get; set; }

    public double ItemSize { get; set; } = 36;

    /// <summary>Indent per depth level (any CSS length). Defaults to 1.25rem.</summary>
    public string? Indent { get; set; }

    public string? NodeClass { get; set; }

    public string? IndicatorClass { get; set; }

    public string? ContentClass { get; set; }

    private BaseTree<TItem>? _base;

    public void ExpandAll() => _base?.ExpandAll();

    public void CollapseAll() => _base?.CollapseAll();

    public void Expand(IEnumerable<string> values) => _base?.Expand(values);

    public void Collapse(IEnumerable<string> values) => _base?.Collapse(values);

    public void SelectAll() => _base?.SelectAll();

    public void ClearSelection() => _base?.ClearSelection();

    public void FocusNode(string value) => _base?.FocusNode(value);

    /// <summary>Re-reads your data after you changed the lists the tree shows.</summary>
    public void Refresh() => _base?.Refresh();

    protected override Node Build()
    {
        var search = new Controllable<string>(Search, "", OnSearchChange);
        var indent = Indent ?? (Guides == TreeGuides.Connectors && !Virtualize ? "1.75rem" : null);
        var guideClasses = Virtualize ? null : Guides switch
        {
            TreeGuides.Lines => GuideContentClasses,
            TreeGuides.Connectors => ConnectorContentClasses,
            _ => null,
        };

        _base = new BaseTree<TItem>
        {
            Items = Items,
            Search = new Prop<string?>(() => search.Value),
            SearchMatch = SearchMatch,
            Virtualize = Virtualize,
            ItemSize = ItemSize,
            ValueSelector = ValueSelector,
            TextSelector = TextSelector,
            ChildrenSelector = ChildrenSelector,
            HasChildrenSelector = HasChildrenSelector,
            DisabledSelector = DisabledSelector,
            ExpandedValues = ExpandedValues,
            DefaultExpandedValues = DefaultExpandedValues,
            OnExpandedValuesChange = OnExpandedValuesChange,
            ExpandOnClick = ExpandOnClick,
            SelectionMode = SelectionMode,
            SelectedValue = SelectedValue,
            DefaultSelectedValue = DefaultSelectedValue,
            OnSelectedValueChange = OnSelectedValueChange,
            SelectedValues = SelectedValues,
            DefaultSelectedValues = DefaultSelectedValues,
            OnSelectedValuesChange = OnSelectedValuesChange,
            Checkable = Checkable,
            CheckedValues = CheckedValues,
            DefaultCheckedValues = DefaultCheckedValues,
            OnCheckedValuesChange = OnCheckedValuesChange,
            LoadChildren = LoadChildren,
            OnLoadChildrenError = OnLoadChildrenError,
            Renamable = Renamable,
            CanRename = CanRename,
            OnRename = OnRename,
            RenameAriaLabel = RenameAriaLabel,
            Draggable = Draggable,
            CanDrag = CanDrag,
            Group = Group,
            AllowTransferOut = AllowTransferOut,
            AllowTransferIn = AllowTransferIn,
            DragDelayMs = DragDelayMs,
            HoverExpandDelayMs = HoverExpandDelayMs,
            DropIndicatorClass = DropIndicatorClass ?? DefaultDropIndicatorClasses,
            CanDrop = CanDrop,
            OnMove = OnMove,
            OnReceive = OnReceive,
            OnDragStart = OnDragStart,
            OnDragEnd = OnDragEnd,
            Id = Id,
            Dir = Dir,
            Disabled = Disabled,
            Typeahead = Typeahead,
            AriaLabel = AriaLabel,
            Announcement = Announcement,
            OnFocusChange = OnFocusChange,
            NodeContent = NodeContent,
            IndicatorContent = IndicatorContent ?? new Slot<TreeNodeState<TItem>>(DefaultIndicator),
            CheckboxContent = CheckboxContent ?? new Slot<TreeNodeState<TItem>>(DefaultCheckbox),
            NodeClass = Tw.Merge(NodeClasses, Draggable ? DraggableNodeClasses : null, Virtualize ? VirtualizedRowClasses : null, NodeClass),
            BranchClass = BranchClasses,
            ContentClass = Tw.Merge(ContentBaseClasses, guideClasses, ContentClass),
            IndicatorClass = Tw.Merge(IndicatorClasses, IndicatorClass),
            CheckboxClass = CheckboxClasses,
            TextClass = TextClasses,
            MarqueeLabels = Marquee,
            RenameInputClass = RenameInputClasses,
            Attributes =
            [
                Class(Tw.Merge(BaseClasses, Virtualize ? VirtualizedRootClasses : null)),
                indent is null ? Spread() : Style("--bz-tree-indent: " + indent),
                Splat(Attributes),
            ],
        };
        var tree = _base;
        var searchable = Searchable;
        var placeholder = SearchPlaceholder;
        var empty = SearchEmptyText;

        return Contents.Of([], new Slot(() => new Content[]
        {
            searchable
                ? Div(
                    Class("bz-tree-search relative mb-2 w-full"),
                    new BzIcon { Icon = BzGlyphs.Search, Attributes = [Class("text-muted-foreground pointer-events-none absolute start-2.5 top-1/2 size-4 -translate-y-1/2")] },
                    Input(
                        Attr("type", "search"),
                        Attr("data-slot", "input"),
                        Attr("placeholder", placeholder),
                        Attr("aria-label", placeholder),
                        Class(InputClasses + " ps-8 pe-2 [&::-webkit-search-cancel-button]:appearance-none"),
                        Value(() => search.Value),
                        OnInput(e => search.Set(e.Value ?? ""))))
                : Spread(),
            tree,
            searchable
                ? When(
                    () => !string.IsNullOrWhiteSpace(search.Value) && !tree.HasVisibleNodes,
                    () => P(Class("text-muted-foreground mt-2 px-2 py-6 text-center text-sm"), Text(empty)))
                : Spread(),
        }));
    }

    // Chevron for branches (spinner while lazily loading); leaves keep the slot for alignment.
    private static Content DefaultIndicator(TreeNodeState<TItem> state) =>
        Spread(
            When(() => state.Loading, () => new BzIcon { Icon = BzGlyphs.Loader2, Attributes = [Class("size-4 animate-spin")] }.Render()),
            When(() => !state.Loading && state.IsBranch, () => new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-4")] }.Render()));

    // Check / minus glyphs driven purely off the checkbox span's data-state.
    private static Content DefaultCheckbox(TreeNodeState<TItem> state) =>
        Spread(
            new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-3 hidden group-data-[state=checked]/tree-check:block")] },
            new BzIcon { Icon = BzGlyphs.Minus, Attributes = [Class("size-3 hidden group-data-[state=indeterminate]/tree-check:block")] });

    private const string InputClasses =
        "bz-input w-full min-w-0 outline-none file:inline-flex file:border-0 file:bg-transparent " +
        "file:text-foreground placeholder:text-muted-foreground disabled:pointer-events-none " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    private const string BaseClasses =
        "bz-tree group/tree flex w-full flex-col gap-px text-sm outline-none";

    private const string NodeClasses =
        "bz-tree-node group/tree-row relative flex min-w-0 items-center gap-1.5 rounded-md px-2 py-1.5 " +
        "ms-[calc(var(--depth)*var(--bz-tree-indent,1.25rem))] " +
        "outline-none select-none transition-colors cursor-default " +
        "hover:bg-accent/60 " +
        "data-[selected]:bg-accent data-[selected]:text-accent-foreground " +
        "data-[selected]:hover:bg-accent/80 data-[selected]:focus-visible:bg-accent/80 " +
        "focus-visible:bg-accent/60 [.bz-tree-branch:focus-visible>&]:bg-accent/60 " +
        "[.bz-tree-branch:focus-visible>&]:data-[selected]:bg-accent/80 " +
        "[[data-bz-tree-drag]_&:not([data-selected])]:hover:bg-transparent " +
        "[[data-bz-tree-drag]_&[data-selected]]:hover:bg-accent " +
        "data-[disabled]:opacity-50 data-[disabled]:hover:bg-transparent " +
        "data-[dragging]:opacity-40 " +
        "data-[grabbed]:ring-2 data-[grabbed]:ring-primary data-[grabbed]:bg-primary/10 " +
        "data-[renaming]:bg-accent/40";

    private const string DraggableNodeClasses =
        "touch-none cursor-grab active:cursor-grabbing " +
        "data-[drag-disabled]:cursor-default data-[drag-disabled]:active:cursor-default";

    private const string BranchClasses =
        "bz-tree-branch group/tree-branch relative outline-none data-[dragging]:opacity-40";

    private const string ContentBaseClasses =
        "bz-tree-content overflow-hidden " +
        "data-[state=open]:animate-tree-down data-[state=closed]:animate-tree-up " +
        "data-[state=open]:data-[instant]:animate-none";

    private const string GuideContentClasses =
        "relative " +
        "before:absolute before:inset-y-0.5 before:border-s before:border-border " +
        "before:start-[calc(1rem+var(--depth)*var(--bz-tree-indent,1.25rem))]";

    private const string ConnectorContentClasses =
        "relative " +
        "[&>[data-part=branch]:not(:last-child)]:after:absolute [&>[data-part=branch]:not(:last-child)]:after:inset-y-0 " +
        "[&>[data-part=branch]:not(:last-child)]:after:border-s [&>[data-part=branch]:not(:last-child)]:after:border-muted-foreground/40 " +
        "[&>[data-part=branch]:not(:last-child)]:after:start-[calc(1rem+(var(--depth)-1)*var(--bz-tree-indent,1.25rem))] " +
        "[&>[data-part=item]:not(:last-child)]:after:absolute [&>[data-part=item]:not(:last-child)]:after:inset-y-0 " +
        "[&>[data-part=item]:not(:last-child)]:after:border-s [&>[data-part=item]:not(:last-child)]:after:border-muted-foreground/40 " +
        "[&>[data-part=item]:not(:last-child)]:after:start-[calc(1rem-var(--bz-tree-indent,1.25rem))] " +
        "[&_[data-tree-row]]:before:absolute [&_[data-tree-row]]:before:top-0 [&_[data-tree-row]]:before:h-1/2 " +
        "[&_[data-tree-row]]:before:start-[calc(1rem-var(--bz-tree-indent,1.25rem))] " +
        "[&_[data-tree-row]]:before:w-[calc(var(--bz-tree-indent,1.25rem)-1rem-6px)] " +
        "[&_[data-tree-row]]:before:border-b [&_[data-tree-row]]:before:border-muted-foreground/40 " +
        "[&>[data-part=item]:last-child]:before:border-s [&>[data-part=item]:last-child]:before:rounded-es-[6px] " +
        "[&>[data-part=branch]:last-child>[data-part=branch-control]]:before:border-s " +
        "[&>[data-part=branch]:last-child>[data-part=branch-control]]:before:rounded-es-[6px]";

    private const string IndicatorClasses =
        "bz-tree-indicator flex size-4 shrink-0 items-center justify-center text-muted-foreground " +
        "transition-transform duration-150 motion-reduce:transition-none " +
        "rtl:-scale-x-100 data-[state=open]:rotate-90 data-[state=open]:rtl:scale-x-100 " +
        "data-[loading]:rotate-0 data-[leaf]:w-1.5";

    private const string CheckboxClasses =
        "bz-tree-checkbox group/tree-check box-border flex size-4 shrink-0 items-center justify-center rounded-[4px] " +
        "border border-input shadow-xs transition-colors outline-none " +
        "data-[state=checked]:border-primary data-[state=checked]:bg-primary data-[state=checked]:text-primary-foreground " +
        "data-[state=indeterminate]:border-primary data-[state=indeterminate]:bg-primary data-[state=indeterminate]:text-primary-foreground " +
        "data-[disabled]:cursor-not-allowed";

    private const string TextClasses =
        "truncate [&_[data-part=tree-match]]:rounded-[3px] [&_[data-part=tree-match]]:bg-primary/25 " +
        "[&_[data-part=tree-match]]:px-0.5 [&_[data-part=tree-match]]:text-inherit";

    // box-border: upstream counts on Tailwind's preflight for border-box sizing, which blaizio.css
    // leaves out; a fixed height with padding is only exact in border-box.
    private const string VirtualizedRowClasses = "h-9 shrink-0 box-border";

    private const string VirtualizedRootClasses = "gap-0";

    private const string RenameInputClasses =
        "box-border h-6 min-w-0 flex-1 rounded-sm border border-input bg-background px-1.5 text-sm " +
        "outline-none focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/50";

    private const string DefaultDropIndicatorClasses =
        "rounded-full bg-primary " +
        "data-[variant=inside]:rounded-md data-[variant=inside]:bg-primary/10 " +
        "data-[variant=inside]:ring-2 data-[variant=inside]:ring-primary data-[variant=inside]:ring-inset";
}
