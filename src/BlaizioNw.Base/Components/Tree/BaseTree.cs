// Port of Blaizio.Base/Components/Tree (BaseTree, BaseTreeNode, BaseTreePanel and their helpers).
//
// What changed in the move from Blazor:
// - Build() runs once. The tree keeps its state in signals and every part of a row is a reactive
//   binding on them, so nothing re-renders. A structural change the tree cannot see (the caller
//   mutating its own lists, as TreeChange.Apply does) is picked up after OnMove / OnReceive, and by
//   Refresh() otherwise.
// - TreeNodeState is live rather than a snapshot: its properties are tracked reads, so a
//   NodeContent / IndicatorContent / CheckboxContent template binds to them (When(() => s.Loading ...)).
// - Controlled state is a Signal plus a default and an On...Change callback (PORTING.md), and the
//   Blazor EventCallbacks are Actions. The imperative API is synchronous (ExpandAll(), ...).
// - The children container is When(...).AnimateExit() (NetWasm.UI keeps it with data-state=closed
//   while the tree-up animation plays); ts/collapse.ts still publishes its height variable.
// - A virtualized tree whose rows are not ItemSize tall reports the mismatch on the console
//   instead of throwing through an error boundary (there is no DispatchExceptionAsync here).
// Left out: prerender/interactivity diagnostics, JSDisconnectedException handling.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>Where a dragged node lands relative to the drop target node.</summary>
public enum TreeDropPosition
{
    /// <summary>As the target's previous sibling.</summary>
    Before,

    /// <summary>As the target's next sibling.</summary>
    After,

    /// <summary>As a child of the target branch (appended to its children).</summary>
    Inside,
}

/// <summary>What happened to a tree node, as a <see cref="TreeAnnouncement"/> reports it.</summary>
public enum TreeAnnouncementKind
{
    /// <summary>Ctrl+Space picked the node up for a keyboard move.</summary>
    Grabbed,

    /// <summary>The node moved: an arrow key while it is held, or a pointer drop.</summary>
    Moved,

    /// <summary>Ctrl+Space or Enter put the held node down.</summary>
    Dropped,

    /// <summary>Escape ended the keyboard move.</summary>
    Cancelled,

    /// <summary>A rename was committed with new text.</summary>
    Renamed,

    /// <summary><c>LoadChildren</c> failed for the branch being opened, which stays closed.</summary>
    LoadFailed,
}

/// <summary>
/// What a tree's <c>Announcement</c> receives: a node that was picked up, moved, put down, renamed
/// or could not load its children, for what screen readers hear in the reader's language.
/// </summary>
public sealed class TreeAnnouncement
{
    internal TreeAnnouncement(TreeAnnouncementKind kind, string node)
    {
        Kind = kind;
        Node = node;
    }

    /// <summary>What happened to the node.</summary>
    public TreeAnnouncementKind Kind { get; }

    /// <summary>The node's text (its value when the tree no longer has it), and for a rename the new text.</summary>
    public string Node { get; }

    /// <summary>The English announcement, for example <c>Moved Reports.</c></summary>
    public string Message => Kind switch
    {
        TreeAnnouncementKind.Grabbed =>
            $"Grabbed {Node}. Use the arrow keys to move, Control Space or Enter to drop, Escape to cancel.",
        TreeAnnouncementKind.Moved => $"Moved {Node}.",
        TreeAnnouncementKind.Dropped => "Dropped.",
        TreeAnnouncementKind.Cancelled => "Move cancelled.",
        TreeAnnouncementKind.Renamed => $"Renamed to {Node}.",
        _ => $"Could not load {Node}.",
    };
}

/// <summary>
/// One committed tree move: the dragged node's value, the drop target's value, and where the node
/// lands relative to the target. Apply it to your own data with
/// <see cref="Apply{T}(IList{T}, Func{T, IList{T}?}, Func{T, string})"/>.
/// </summary>
public sealed record TreeChange
{
    /// <summary>The value of the node that was dragged.</summary>
    public string SourceValue { get; init; } = "";

    /// <summary>The drop target's value, or <see langword="null"/> for the tree's empty space (the end of the root level).</summary>
    public string? TargetValue { get; init; }

    /// <summary>Where the node lands relative to <see cref="TargetValue"/>.</summary>
    public TreeDropPosition Position { get; init; }

    /// <summary>The id of the tree the node was dragged out of.</summary>
    public string FromId { get; init; } = "";

    /// <summary>The id of the tree the node was dropped into.</summary>
    public string ToId { get; init; } = "";

    /// <summary>True when the node moved between two different trees (of the same Group).</summary>
    public bool IsCrossTree => !string.Equals(FromId, ToId, StringComparison.Ordinal);

    /// <summary>
    /// Applies a same-tree move to <paramref name="roots"/>. Returns <see langword="false"/>, leaving
    /// the data untouched, for a cross-tree change, an unknown source or target, a drop onto itself
    /// or into its own subtree, or an inside drop on a node with no child list.
    /// </summary>
    public bool Apply<T>(IList<T> roots, Func<T, IList<T>?> children, Func<T, string> value) =>
        !IsCrossTree && ApplyCore(roots, roots, children, value);

    /// <summary>Applies a move between two trees (or within one, when both lists are the same).</summary>
    public bool Apply<T>(IList<T> sourceRoots, IList<T> targetRoots, Func<T, IList<T>?> children, Func<T, string> value) =>
        ApplyCore(sourceRoots, targetRoots, children, value);

    private bool ApplyCore<T>(IList<T> sourceRoots, IList<T> targetRoots, Func<T, IList<T>?> children, Func<T, string> value)
    {
        if (SourceValue == TargetValue)
        {
            return false;
        }

        var source = Locate(sourceRoots, children, value, SourceValue);
        if (source is null)
        {
            return false;
        }

        var (sourceList, sourceIndex) = source.Value;
        var node = sourceList[sourceIndex];

        // A node can't land inside its own subtree (that would orphan it).
        if (TargetValue is not null && Locate(new List<T> { node }, children, value, TargetValue) is not null)
        {
            return false;
        }

        // Detach first, then locate the target - removal may shift the target's index.
        sourceList.RemoveAt(sourceIndex);

        if (TargetValue is null)
        {
            targetRoots.Add(node);
            return true;
        }

        var target = Locate(targetRoots, children, value, TargetValue);
        if (target is null)
        {
            sourceList.Insert(sourceIndex, node);
            return false;
        }

        var (targetList, targetIndex) = target.Value;
        switch (Position)
        {
            case TreeDropPosition.Before:
                targetList.Insert(targetIndex, node);
                break;
            case TreeDropPosition.After:
                targetList.Insert(targetIndex + 1, node);
                break;
            default:
                var kids = children(targetList[targetIndex]);
                if (kids is null)
                {
                    sourceList.Insert(sourceIndex, node);
                    return false;
                }

                kids.Add(node);
                break;
        }

        return true;
    }

    private static (IList<T> List, int Index)? Locate<T>(IList<T> list, Func<T, IList<T>?> children, Func<T, string> value, string target)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (string.Equals(value(list[i]), target, StringComparison.Ordinal))
            {
                return (list, i);
            }

            if (children(list[i]) is { } kids && Locate(kids, children, value, target) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}

/// <summary>A committed rename: the node, its value, and the text the user entered.</summary>
public sealed record TreeRename<TItem>(TItem Item, string Value, string Text);

/// <summary>
/// One tree node's state, handed to the node / indicator / checkbox templates. Every property but
/// <see cref="Item"/>, <see cref="Value"/> and <see cref="Depth"/> is a tracked read: bind to it
/// (<c>When(() =&gt; state.Loading, ...)</c>, <c>Text(() =&gt; state.Text)</c>) and the template follows.
/// </summary>
public sealed class TreeNodeState<TItem>
{
    private readonly BaseTree<TItem> _tree;
    private readonly Func<(int Pos, int Size)> _position;

    internal TreeNodeState(BaseTree<TItem> tree, TItem item, string value, int depth, Func<(int Pos, int Size)> position)
    {
        _tree = tree;
        Item = item;
        Value = value;
        Depth = depth;
        _position = position;
    }

    /// <summary>The caller's data item for this node.</summary>
    public TItem Item { get; }

    /// <summary>The node's unique value.</summary>
    public string Value { get; }

    /// <summary>Zero-based depth (root nodes are 0).</summary>
    public int Depth { get; }

    /// <summary>The node's display text.</summary>
    public string Text => _tree.TextOfTracked(Item);

    /// <summary>The node can hold children (it expands).</summary>
    public bool IsBranch => _tree.IsBranchOf(Item);

    /// <summary>The branch is expanded (as shown: a search opens the branches leading to a match).</summary>
    public bool Expanded => _tree.IsDisplayExpanded(Value);

    public bool Selected => _tree.IsSelected(Value);

    /// <summary>The node holds the tree's roving focus.</summary>
    public bool Focused => _tree.IsFocused(Value);

    public bool Disabled => _tree.IsDisabledNode(Item);

    /// <summary>The branch's children are being loaded (<c>LoadChildren</c>).</summary>
    public bool Loading => _tree.IsLoading(Value);

    /// <summary>The tri-state check (meaningful when the tree is <c>Checkable</c>).</summary>
    public CheckedState Checked => _tree.CheckStateOf(Item);

    /// <summary>One-based position among its siblings (aria-posinset).</summary>
    public int PosInSet => _position().Pos;

    /// <summary>Number of siblings at this level (aria-setsize).</summary>
    public int SetSize => _position().Size;

    public bool Renaming => _tree.IsRenaming(Value);

    /// <summary>The node is a direct hit of the active search.</summary>
    public bool Matched => _tree.IsSearchHit(Value);
}

/// <summary>
/// Headless tree view (the WAI-ARIA treeview pattern). Data-driven: give it <see cref="Items"/> plus
/// selectors (value / text / children) and it renders the hierarchy itself, with
/// <c>role=treeitem/group</c>, <c>aria-level/posinset/setsize</c> and a data-* contract the styled
/// layer dresses. It owns expansion, selection (single/multiple with ctrl/shift), tri-state
/// checkboxes (leaf-canonical), the roving focus, lazy loading and F2 rename, and drives the
/// keyboard in C#. Pointer drag-and-drop lives in ts/tree.ts and reports each drop as a
/// <see cref="TreeChange"/> for the caller to apply to its own data.
/// </summary>
public sealed class BaseTree<TItem> : Component
{
    // ---- data model ------------------------------------------------------------------------------

    /// <summary>The root nodes. A fixed list, or a getter (<c>new(() =&gt; items.Value)</c>) to follow a signal.</summary>
    public Prop<IReadOnlyList<TItem>> Items { get; set; }

    /// <summary>A node's unique, stable value (its identity for expansion, selection and moves).</summary>
    public Func<TItem, string> ValueSelector { get; set; } = item => item?.ToString() ?? "";

    /// <summary>A node's display text. Defaults to <c>ToString()</c>.</summary>
    public Func<TItem, string>? TextSelector { get; set; }

    /// <summary>A node's child list, or <see langword="null"/> for a leaf (a non-null, even empty, list makes a branch).</summary>
    public Func<TItem, IList<TItem>?>? ChildrenSelector { get; set; }

    /// <summary>Overrides branch detection, so a lazily loaded node reads as a branch before its children exist.</summary>
    public Func<TItem, bool>? HasChildrenSelector { get; set; }

    /// <summary>Marks nodes disabled (not selectable, checkable or draggable; still focusable).</summary>
    public Func<TItem, bool>? DisabledSelector { get; set; }

    // ---- expansion -------------------------------------------------------------------------------

    /// <summary>Controlled expanded values. Leave unset for uncontrolled.</summary>
    public Signal<IReadOnlyList<string>>? ExpandedValues { get; set; }

    public IReadOnlyList<string>? DefaultExpandedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnExpandedValuesChange { get; set; }

    /// <summary>Whether clicking a branch row toggles it (the indicator always does). Defaults to true.</summary>
    public bool ExpandOnClick { get; set; } = true;

    // ---- selection -------------------------------------------------------------------------------

    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    /// <summary>Controlled selected value (Single mode).</summary>
    public Signal<string?>? SelectedValue { get; set; }

    public string? DefaultSelectedValue { get; set; }

    public Action<string?>? OnSelectedValueChange { get; set; }

    /// <summary>Controlled selected values (Multiple mode).</summary>
    public Signal<IReadOnlyList<string>>? SelectedValues { get; set; }

    public IReadOnlyList<string>? DefaultSelectedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnSelectedValuesChange { get; set; }

    // ---- checkboxes ------------------------------------------------------------------------------

    /// <summary>
    /// A tri-state checkbox on every node. The checked list is leaf-canonical: it holds the checked
    /// leaf values; a branch's state is derived and checking it checks or clears its whole subtree.
    /// </summary>
    public bool Checkable { get; set; }

    public Signal<IReadOnlyList<string>>? CheckedValues { get; set; }

    public IReadOnlyList<string>? DefaultCheckedValues { get; set; }

    public Action<IReadOnlyList<string>>? OnCheckedValuesChange { get; set; }

    // ---- lazy loading ----------------------------------------------------------------------------

    /// <summary>Loads a branch's children on first expansion; they are cached and used wherever <see cref="ChildrenSelector"/> returns null.</summary>
    public Func<TItem, Task<IReadOnlyList<TItem>>>? LoadChildren { get; set; }

    /// <summary>Called with the node when <see cref="LoadChildren"/> throws (the branch stays collapsed).</summary>
    public Action<TItem>? OnLoadChildrenError { get; set; }

    // ---- rename ----------------------------------------------------------------------------------

    /// <summary>F2 (and a double-click) renames a node, except disabled ones and those <see cref="CanRename"/> opts out.</summary>
    public bool Renamable { get; set; }

    public Func<TItem, bool>? CanRename { get; set; }

    /// <summary>Called when a rename is committed (Enter or blur, non-empty changed text). Update your data here.</summary>
    public Action<TreeRename<TItem>>? OnRename { get; set; }

    public string RenameAriaLabel { get; set; } = "Rename";

    // ---- drag and drop ---------------------------------------------------------------------------

    /// <summary>Drag-and-drop of nodes, by pointer and by keyboard (Ctrl+Space grabs, arrows move, Ctrl+Space or Enter drops, Escape releases).</summary>
    public bool Draggable { get; set; }

    /// <summary>Nodes this returns false for are pinned (they remain drop targets).</summary>
    public Func<TItem, bool>? CanDrag { get; set; }

    /// <summary>A shared name that lets nodes be dragged between separate trees.</summary>
    public string? Group { get; set; }

    public bool AllowTransferOut { get; set; } = true;

    public bool AllowTransferIn { get; set; } = true;

    /// <summary>Hold the press this long (ms) before a drag can start.</summary>
    public double DragDelayMs { get; set; }

    /// <summary>Hovering a collapsed branch this long (ms) mid-drag expands it. Defaults to 700.</summary>
    public double HoverExpandDelayMs { get; set; } = 700;

    /// <summary>Classes for the script-positioned drop indicator.</summary>
    public string? DropIndicatorClass { get; set; }

    /// <summary>Final say over a drop. Return false to veto the move.</summary>
    public Func<TreeChange, bool>? CanDrop { get; set; }

    /// <summary>Called on the source tree for every committed drop. Apply it to your data.</summary>
    public Action<TreeChange>? OnMove { get; set; }

    /// <summary>Called on the receiving tree when a node from another tree is dropped into it.</summary>
    public Action<TreeChange>? OnReceive { get; set; }

    public Action<string>? OnDragStart { get; set; }

    public Action<string>? OnDragEnd { get; set; }

    // ---- misc ------------------------------------------------------------------------------------

    /// <summary>Stable tree id (generated when omitted). Reported as <see cref="TreeChange.FromId"/> / <see cref="TreeChange.ToId"/>.</summary>
    public string? Id { get; set; }

    /// <summary>Explicit reading direction (RTL swaps the expand/collapse arrows). Usually inherited.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Disables the whole tree.</summary>
    public bool Disabled { get; set; }

    /// <summary>Single printable keys jump focus to the next matching node. Defaults to true.</summary>
    public bool Typeahead { get; set; } = true;

    public string AriaLabel { get; set; } = "Tree";

    /// <summary>Words what screen readers hear for a grab, move, drop, cancel, rename or failed load.</summary>
    public Func<TreeAnnouncement, string>? Announcement { get; set; }

    /// <summary>Called with the newly focused node's value as the roving focus moves.</summary>
    public Action<string?>? OnFocusChange { get; set; }

    // ---- search ----------------------------------------------------------------------------------

    /// <summary>
    /// When non-empty, filters the tree to matching nodes (plus their ancestors) and opens the
    /// branches on the way. Clearing it restores the user's own expansion.
    /// </summary>
    public Prop<string?> Search { get; set; }

    /// <summary>How a node is tested against the search term. Defaults to a case-insensitive substring of its text.</summary>
    public Func<TItem, string, bool>? SearchMatch { get; set; }

    // ---- virtualization --------------------------------------------------------------------------

    /// <summary>
    /// Renders only the rows in (and around) the scroll viewport, over spacers sized from
    /// <see cref="ItemSize"/>; the visible nodes become one flat list of treeitems. Give the tree a
    /// fixed height and overflow. Cannot be combined with <see cref="Draggable"/>.
    /// </summary>
    public bool Virtualize { get; set; }

    /// <summary>The fixed row height (px) while virtualized. Defaults to 36.</summary>
    public double ItemSize { get; set; } = 36;

    /// <summary>Extra rows above and below the viewport while virtualized. Defaults to 8.</summary>
    public int Overscan { get; set; } = 8;

    // ---- templates and part classes --------------------------------------------------------------

    /// <summary>Replaces the row content after the indicator and checkbox.</summary>
    public Slot<TreeNodeState<TItem>>? NodeContent { get; set; }

    /// <summary>Content of the expand indicator span.</summary>
    public Slot<TreeNodeState<TItem>>? IndicatorContent { get; set; }

    /// <summary>Content of the checkbox span.</summary>
    public Slot<TreeNodeState<TItem>>? CheckboxContent { get; set; }

    public string? NodeClass { get; set; }

    public string? BranchClass { get; set; }

    public string? ContentClass { get; set; }

    public string? IndicatorClass { get; set; }

    public string? CheckboxClass { get; set; }

    public string? TextClass { get; set; }

    /// <summary>Truncated labels slide their hidden tail into view on hover (ts/marquee.ts).</summary>
    public bool MarqueeLabels { get; set; }

    public string? RenameInputClass { get; set; }

    // ---- state -----------------------------------------------------------------------------------

    internal readonly record struct FlatNode(
        TItem Item, string Value, int Depth, bool IsBranch, string? ParentValue, int PosInSet, int SetSize);

    private sealed class Visible
    {
        public readonly List<FlatNode> List = new();
        public readonly HashSet<string> Include = new(StringComparer.Ordinal);
        public readonly HashSet<string> Open = new(StringComparer.Ordinal);
        public readonly HashSet<string> Hit = new(StringComparer.Ordinal);
        public bool Searching;
    }

    // Bumped for every change the signals below do not carry: the caller's lists mutated, children
    // loaded, a load starting or ending. The port of StateHasChanged().
    private readonly Signal<int> _rev = new(0);
    private readonly Signal<string?> _focused = new(null);
    private readonly Signal<string?> _renaming = new(null);
    private readonly Signal<string?> _grabbed = new(null);
    private readonly Signal<string> _liveMessage = new("");
    private readonly Signal<double> _scrollTop = new(0);
    private readonly Signal<double> _viewportPx = new(0);
    private readonly Signal<string?> _scrollTarget = new(null);

    private Controllable<IReadOnlyList<string>> _expanded = null!;
    private Controllable<IReadOnlyList<string>> _checked = null!;
    private Controllable<string?>? _single;
    private Controllable<IReadOnlyList<string>>? _multiple;
    private Computed<Visible> _visible = null!;
    private Computed<string?> _tabStop = null!;

    private readonly HashSet<string> _loading = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IList<TItem>> _loaded = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Element> _elements = new(StringComparer.Ordinal);
    private string? _refocus;
    private string _renameDraft = "";
    private string? _anchor;
    private string _typeBuffer = "";
    private int _typeTick;
    private bool _rowHeightChecked;
    private Direction _direction;

    /// <summary>The resolved tree id (explicit <see cref="Id"/> or the generated one).</summary>
    public string ResolvedId { get; private set; } = "";

    private bool Multiple => SelectionMode == SelectionMode.Multiple;

    protected override Node Build()
    {
        if (Virtualize && Draggable)
        {
            throw new InvalidOperationException(
                "BaseTree: Virtualize and Draggable cannot be combined. Windowing only keeps the rows " +
                "near the viewport in the DOM, so a drag has no off-screen rows to hit-test or drop " +
                "against. Turn off one of them.");
        }

        ResolvedId = string.IsNullOrEmpty(Id) ? UseId("bz-tree") : Id!;
        _direction = Dir ?? BaseDirectionProvider.Current ?? Direction.Ltr;
        _expanded = new(ExpandedValues, DefaultExpandedValues ?? Array.Empty<string>(), OnExpandedValuesChange);
        _checked = new(CheckedValues, DefaultCheckedValues ?? Array.Empty<string>(), OnCheckedValuesChange);
        if (Multiple)
        {
            _multiple = new(SelectedValues, DefaultSelectedValues ?? Array.Empty<string>(), OnSelectedValuesChange);
        }
        else
        {
            _single = new(SelectedValue, DefaultSelectedValue, OnSelectedValueChange);
        }

        _visible = new Computed<Visible>(BuildVisible);
        _tabStop = new Computed<string?>(() =>
        {
            var list = _visible.Value.List;
            var focused = _focused.Value;
            return focused is not null && list.Exists(f => f.Value == focused) ? focused : list.Count > 0 ? list[0].Value : null;
        });

        var liveId = UseId("bz-tree-live");
        var attributes = Attributes;
        Element root = null!;
        Content[] rootAttrs =
        [
            Attr("id", ResolvedId),
            Attr("role", "tree"),
            Attr("data-slot", "tree"),
            Attr("aria-label", AriaLabel),
            Dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            Multiple ? Attr("aria-multiselectable", "true") : Spread(),
            Draggable ? Attr("data-draggable", "true") : Spread(),
            Disabled ? Spread(Attr("data-disabled", "true"), Attr("aria-disabled", "true")) : Spread(),
            Splat(attributes),
        ];

        root = Virtualize
            ? Div(Spread(rootAttrs), VirtualRows())
            : Div(Spread(rootAttrs), Each(() => RenderableRoots(), KeyOf, item => NodeView(item, 0, RenderableRoots)));

        AttachScripts(root);

        // Outside the role=tree element: a tree may only own treeitem/group children.
        return Contents.Of([], new Slot(() => new Content[]
        {
            root,
            Span(
                Id(liveId),
                Attr("role", "status"),
                Attr("aria-live", "polite"),
                Attr("aria-atomic", "true"),
                Style("position:absolute;border:0;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);white-space:nowrap;clip-path:inset(50%);"),
                Text(() => _liveMessage.Value)),
        }));
    }

    private void AttachScripts(Element root)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? tree = null;
        IBzScriptHandle? scroll = null;
        IBzScriptHandle? marquee = null;
        var callbacks = BzCallbacks.WithResult(OnScriptCall);
        OnMount(() =>
        {
            tree = scripts.Create("tree", "createTree", new BzArgs()
                .Element(root)
                .Ref(callbacks)
                .Object(o => o
                    .Name("id").String(ResolvedId)
                    .Name("group").String(Group)
                    .Name("disabled").Bool(Disabled)
                    .Name("dragEnabled").Bool(Draggable)
                    .Name("delayMs").Number(DragDelayMs)
                    .Name("hoverExpandMs").Number(HoverExpandDelayMs)
                    .Name("transferIn").Bool(AllowTransferIn)
                    .Name("transferOut").Bool(AllowTransferOut)
                    .Name("indicatorClass").String(DropIndicatorClass)));
            if (Virtualize)
            {
                scroll = scripts.Create("tree", "observeScroll", new BzArgs().Element(root).Ref(callbacks));
            }

            if (MarqueeLabels)
            {
                marquee = scripts.Create("marquee", "createMarquee", new BzArgs().Element(root));
            }
        });
        OnCleanup(() =>
        {
            scroll?.Dispose();
            tree?.Dispose();
            marquee?.Dispose();
        });
    }

    // The [JSInvokable] methods of upstream's BaseTree.
    private string? OnScriptCall(string method, BzJsonValue args)
    {
        switch (method)
        {
            case "OnVirtualScroll":
                if (Virtualize)
                {
                    var top = args[0].AsNumber();
                    var height = args[1].AsNumber();
                    if (Math.Abs(top - _scrollTop.Peek()) >= 0.5 || Math.Abs(height - _viewportPx.Peek()) >= 0.5)
                    {
                        _scrollTop.Value = top;
                        _viewportPx.Value = height;
                        _scrollTarget.Value = null;
                    }
                }

                return null;
            case "OnVirtualMeasure":
                var rowHeight = args[0].AsNumber();
                if (Virtualize && !_rowHeightChecked && rowHeight > 0)
                {
                    _rowHeightChecked = true;
                    if (Math.Abs(rowHeight - ItemSize) > 2)
                    {
                        Console.Error.WriteLine(
                            $"BaseTree: virtualized rows render {rowHeight:0.#}px tall but ItemSize is {ItemSize:0.#}px. " +
                            "Windowing sizes its spacers from ItemSize, so every row must be exactly that tall.");
                    }
                }

                return null;
            case "NotifyDragStart":
                OnDragStart?.Invoke(args[0].AsString() ?? "");
                return null;
            case "NotifyDragEnd":
                OnDragEnd?.Invoke(args[0].AsString() ?? "");
                return null;
            case "NotifyHoverExpand":
            {
                var value = args[0].AsString() ?? "";
                if (FindItem(value) is { } item && !IsExpandedRaw(value))
                {
                    _ = ToggleExpandAsync(item, value);
                }

                return null;
            }

            case "CanAcceptDrop":
                return CanDrop is null || CanDrop(ChangeFrom(args)) ? "true" : "false";
            case "NotifyMove":
            {
                var change = ChangeFrom(args);
                if (CanDrop is not null && !CanDrop(change))
                {
                    return null;
                }

                Announce(TreeAnnouncementKind.Moved, NodeText(change.SourceValue));
                OnMove?.Invoke(change);
                Refresh();
                return null;
            }

            case "NotifyReceiveMove":
            {
                var change = ChangeFrom(args);
                if (CanDrop is not null && !CanDrop(change))
                {
                    return null;
                }

                var carried = args[5].Items.Select(v => v.AsString()).OfType<string>().ToArray();
                if (carried.Length > 0)
                {
                    SetExpanded(_expanded.Signal.Peek().Union(carried, StringComparer.Ordinal).ToArray());
                }

                OnReceive?.Invoke(change);
                Refresh();
                return null;
            }

            default:
                return null;
        }
    }

    private TreeChange ChangeFrom(BzJsonValue args)
    {
        var from = args[3].AsString();
        var to = args[4].AsString();
        return new TreeChange
        {
            SourceValue = args[0].AsString() ?? "",
            TargetValue = args[1].AsString(),
            Position = args[2].AsString() switch
            {
                "before" => TreeDropPosition.Before,
                "inside" => TreeDropPosition.Inside,
                _ => TreeDropPosition.After,
            },
            FromId = string.IsNullOrEmpty(from) ? ResolvedId : from!,
            ToId = string.IsNullOrEmpty(to) ? ResolvedId : to!,
        };
    }

    // ---- derived state ---------------------------------------------------------------------------

    private IReadOnlyList<TItem> RootNodes => Items.Value ?? Array.Empty<TItem>();

    internal string TextOf(TItem item) => TextSelector?.Invoke(item) ?? item?.ToString() ?? "";

    internal string TextOfTracked(TItem item)
    {
        _ = _rev.Value;
        return TextOf(item);
    }

    /// <summary>
    /// The children of <paramref name="item"/> as the tree has them: those <c>LoadChildren</c> fetched,
    /// else what <c>ChildrenSelector</c> returns.
    /// </summary>
    public IList<TItem>? ChildrenOf(TItem item) => EffectiveChildrenOf(item);

    private IList<TItem>? EffectiveChildrenOf(TItem item) =>
        _loaded.TryGetValue(ValueSelector(item), out var loaded) ? loaded : ChildrenSelector?.Invoke(item);

    internal bool IsBranchOf(TItem item)
    {
        _ = _rev.Value;
        return HasChildrenSelector?.Invoke(item) ?? EffectiveChildrenOf(item) is not null;
    }

    internal bool IsDisabledNode(TItem item) => Disabled || (DisabledSelector?.Invoke(item) ?? false);

    private bool IsExpandedRaw(string value) => _expanded.Signal.Peek().Contains(value);

    private string? SearchQuery
    {
        get
        {
            var s = Search.Value;
            return string.IsNullOrWhiteSpace(s) ? null : s!.Trim();
        }
    }

    internal bool IsDisplayExpanded(string value)
    {
        var visible = _visible.Value;
        return visible.Searching ? visible.Open.Contains(value) : _expanded.Value.Contains(value);
    }

    internal bool IsSearchHit(string value)
    {
        var visible = _visible.Value;
        return visible.Searching && visible.Hit.Contains(value);
    }

    /// <summary>Whether the active search matched at least one node (always true when search is off). Tracked.</summary>
    public bool HasVisibleNodes
    {
        get
        {
            var visible = _visible.Value;
            return !visible.Searching || visible.Include.Count > 0;
        }
    }

    private bool IsSearchMatch(TItem item, string query) =>
        SearchMatch is not null
            ? SearchMatch(item, query)
            : CultureInfo.CurrentCulture.CompareInfo.IndexOf(TextOf(item), query, CompareOptions.IgnoreCase) >= 0;

    private IReadOnlyList<string> SelectedList() =>
        _multiple is not null ? _multiple.Value : _single!.Value is { } v ? new[] { v } : Array.Empty<string>();

    private IReadOnlyList<string> SelectedPeek() =>
        _multiple is not null ? _multiple.Signal.Peek() : _single!.Signal.Peek() is { } v ? new[] { v } : Array.Empty<string>();

    internal bool IsSelected(string value) => SelectedList().Contains(value);

    // Before any interaction the tab stop doubles as the focused node, so the focus treatment
    // appears the moment the tree is tabbed into.
    internal bool IsFocused(string value) => (_focused.Value ?? _tabStop.Value) == value;

    internal bool IsTabStop(string value) => _tabStop.Value == value;

    internal bool IsLoading(string value)
    {
        _ = _rev.Value;
        return _loading.Contains(value);
    }

    internal bool IsRenaming(string value) => _renaming.Value == value;

    internal bool IsGrabbed(string value) => _grabbed.Value == value;

    internal bool CanDragNode(TItem item) => Draggable && !IsDisabledNode(item) && (CanDrag?.Invoke(item) ?? true);

    internal CheckedState CheckStateOf(TItem item)
    {
        if (!Checkable)
        {
            return CheckedState.Unchecked;
        }

        var checkedValues = _checked.Value;
        if (!IsBranchOf(item))
        {
            return checkedValues.Contains(ValueSelector(item)) ? CheckedState.Checked : CheckedState.Unchecked;
        }

        var total = 0;
        var done = 0;
        CountLeaves(item, checkedValues, ref total, ref done);
        return total == 0 || done == 0 ? CheckedState.Unchecked : done == total ? CheckedState.Checked : CheckedState.Indeterminate;
    }

    private void CountLeaves(TItem item, IReadOnlyList<string> checkedValues, ref int total, ref int done)
    {
        if (EffectiveChildrenOf(item) is not { } kids)
        {
            return;
        }

        foreach (var kid in kids)
        {
            if (IsBranchOf(kid))
            {
                CountLeaves(kid, checkedValues, ref total, ref done);
            }
            else
            {
                total++;
                if (checkedValues.Contains(ValueSelector(kid)))
                {
                    done++;
                }
            }
        }
    }

    private string KeyOf(TItem item) => ValueSelector(item) + (IsBranchOf(item) ? "\u0001b" : "\u0001l");

    // ---- the flattened visible list ----------------------------------------------------------------

    private Visible BuildVisible()
    {
        _ = _rev.Value;
        var expanded = _expanded.Value;
        var query = SearchQuery;
        var roots = RootNodes;
        var v = new Visible { Searching = query is not null };
        if (query is not null)
        {
            foreach (var item in roots)
            {
                BuildSearch(item);
            }

            WalkSearch(roots, 0, null);
        }
        else
        {
            Walk(roots, 0, null);
        }

        return v;

        void Walk(IEnumerable<TItem> items, int depth, string? parent)
        {
            var list = items as IReadOnlyList<TItem> ?? items.ToList();
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                var value = ValueSelector(item);
                var branch = IsBranchOf(item);
                v.List.Add(new FlatNode(item, value, depth, branch, parent, i + 1, list.Count));
                if (branch && expanded.Contains(value) && EffectiveChildrenOf(item) is { Count: > 0 } kids)
                {
                    Walk(kids, depth + 1, value);
                }
            }
        }

        bool BuildSearch(TItem item)
        {
            var value = ValueSelector(item);
            var branch = IsBranchOf(item);
            var selfMatch = IsSearchMatch(item, query!);
            if (selfMatch)
            {
                v.Hit.Add(value);
            }

            var kidMatch = false;
            if (branch && EffectiveChildrenOf(item) is { } kids)
            {
                foreach (var kid in kids)
                {
                    kidMatch |= BuildSearch(kid);
                }
            }

            if (selfMatch || kidMatch)
            {
                v.Include.Add(value);
            }

            if (branch && kidMatch)
            {
                v.Open.Add(value);
            }

            return selfMatch || kidMatch;
        }

        void WalkSearch(IEnumerable<TItem> items, int depth, string? parent)
        {
            var included = items.Where(i => v.Include.Contains(ValueSelector(i))).ToList();
            for (var i = 0; i < included.Count; i++)
            {
                var item = included[i];
                var value = ValueSelector(item);
                var branch = IsBranchOf(item);
                v.List.Add(new FlatNode(item, value, depth, branch, parent, i + 1, included.Count));
                if (branch && v.Open.Contains(value) && EffectiveChildrenOf(item) is { Count: > 0 } kids)
                {
                    WalkSearch(kids, depth + 1, value);
                }
            }
        }
    }

    private List<FlatNode> VisiblePeek() => _visible.Value.List;

    private IReadOnlyList<TItem> RenderableRoots()
    {
        var visible = _visible.Value;
        var roots = RootNodes;
        return visible.Searching ? roots.Where(r => visible.Include.Contains(ValueSelector(r))).ToList() : roots.ToList();
    }

    private IReadOnlyList<TItem> RenderableChildren(TItem item)
    {
        var visible = _visible.Value;
        if (EffectiveChildrenOf(item) is not { } kids)
        {
            return Array.Empty<TItem>();
        }

        return visible.Searching ? kids.Where(k => visible.Include.Contains(ValueSelector(k))).ToList() : kids.ToList();
    }

    private TItem? FindItem(string value)
    {
        return Find(RootNodes);

        TItem? Find(IEnumerable<TItem> items)
        {
            foreach (var item in items)
            {
                if (ValueSelector(item) == value)
                {
                    return item;
                }

                if (EffectiveChildrenOf(item) is { } kids && Find(kids) is { } hit)
                {
                    return hit;
                }
            }

            return default;
        }
    }

    internal string NodeText(string value) => FindItem(value) is { } item ? TextOf(item) : value;

    private void Announce(TreeAnnouncementKind kind, string node)
    {
        var announcement = new TreeAnnouncement(kind, node);
        _liveMessage.Value = Announcement?.Invoke(announcement) is { Length: > 0 } text ? text : announcement.Message;
    }

    // ---- rendering -------------------------------------------------------------------------------

    private Node NodeView(TItem item, int depth, Func<IReadOnlyList<TItem>> siblings)
    {
        var value = ValueSelector(item);
        var position = new Computed<(int, int)>(() =>
        {
            var list = siblings();
            var index = 0;
            for (; index < list.Count; index++)
            {
                if (ValueSelector(list[index]) == value)
                {
                    break;
                }
            }

            return (index + 1, list.Count);
        });
        var state = new TreeNodeState<TItem>(this, item, value, depth, () => position.Value);
        return IsBranchOf(item) ? Branch(state) : Leaf(state);
    }

    private Element Branch(TreeNodeState<TItem> state)
    {
        var item = state.Item;
        var value = state.Value;
        var depth = state.Depth;
        Func<IReadOnlyList<TItem>> kids = () => RenderableChildren(item);
        var initiallyOpen = state.Expanded;
        var first = true;
        var wrapper = Div(
            TreeItemAttrs(state),
            Attr("data-part", "branch"),
            Attr("data-state", () => Primitive.OpenState(state.Expanded)),
            Attr("aria-expanded", () => Primitive.Aria(state.Expanded)),
            BranchClass is null ? Spread() : Class(BranchClass),
            Attr("aria-busy", () => state.Loading ? "true" : null),
            On("keydown", e => HandleNodeKeyDown(item, value, e), ListenerFlags.StopPropagation),
            Div(
                Attr("data-part", "branch-control"),
                Attr("data-tree-row", ""),
                Attr("data-branch", ""),
                Attr("data-value", value),
                Attr("data-depth", depth.ToString(CultureInfo.InvariantCulture)),
                Attr("data-state", () => Primitive.OpenState(state.Expanded)),
                Style("--depth: " + depth.ToString(CultureInfo.InvariantCulture)),
                NodeClass is null ? Spread() : Class(NodeClass),
                DragFlags(state),
                StateFlags(state),
                On("click", e => HandleRowClick(item, value, e), ListenerFlags.StopPropagation),
                On("dblclick", () => HandleRowDoubleClick(item, value), ListenerFlags.StopPropagation),
                Row(state)),
            When(
                () => state.Expanded,
                () =>
                {
                    var instant = first && initiallyOpen;
                    first = false;
                    return Panel(depth, instant, kids);
                })
                .AnimateExit());
        Register(value, wrapper);
        return wrapper;
    }

    // The children container: rendered on expand, kept with data-state="closed" while the style's
    // close animation plays. A panel already open when first rendered carries data-instant so the
    // style skips the enter animation.
    private Element Panel(int depth, bool instant, Func<IReadOnlyList<TItem>> kids)
    {
        var panel = Div(
            Attr("role", "group"),
            Attr("data-part", "branch-content"),
            Attr("data-depth", depth.ToString(CultureInfo.InvariantCulture)),
            Style("--depth: " + depth.ToString(CultureInfo.InvariantCulture)),
            ContentClass is null ? Spread() : Class(ContentClass),
            instant ? Attr("data-instant", "") : Spread(),
            Each(kids, KeyOf, kid => NodeView(kid, depth + 1, kids)));
        var scripts = BzScripts.Current;
        IBzScriptHandle? collapse = null;
        OnMount(() => collapse = scripts.Create("collapse", "createCollapse", new BzArgs()
            .Element(panel)
            .Ref(new BzCallbacks((_, _) => { }))));
        OnCleanup(() => collapse?.Dispose());
        return panel;
    }

    private Element Leaf(TreeNodeState<TItem> state)
    {
        var item = state.Item;
        var value = state.Value;
        var leaf = Div(
            TreeItemAttrs(state),
            Attr("data-part", "item"),
            Attr("data-tree-row", ""),
            NodeClass is null ? Spread() : Class(NodeClass),
            DragFlags(state),
            On("keydown", e => HandleNodeKeyDown(item, value, e), ListenerFlags.StopPropagation),
            On("click", e => HandleRowClick(item, value, e), ListenerFlags.StopPropagation),
            On("dblclick", () => HandleRowDoubleClick(item, value), ListenerFlags.StopPropagation),
            Row(state));
        Register(value, leaf);
        return leaf;
    }

    // Windowed mode: one element is both the treeitem and its row.
    private Element FlatRow(FlatNode f)
    {
        var position = f.PosInSet;
        var size = f.SetSize;
        var state = new TreeNodeState<TItem>(this, f.Item, f.Value, f.Depth, () => (position, size));
        var item = f.Item;
        var value = f.Value;
        var row = Div(
            TreeItemAttrs(state),
            Attr("data-tree-row", ""),
            f.IsBranch
                ? Spread(
                    Attr("data-part", "branch-control"),
                    Attr("data-branch", ""),
                    Attr("data-state", () => Primitive.OpenState(state.Expanded)),
                    Attr("aria-expanded", () => Primitive.Aria(state.Expanded)),
                    Attr("aria-busy", () => state.Loading ? "true" : null))
                : Attr("data-part", "item"),
            DragFlags(state),
            NodeClass is null ? Spread() : Class(NodeClass),
            On("keydown", e => HandleNodeKeyDown(item, value, e), ListenerFlags.StopPropagation),
            On("click", e => HandleRowClick(item, value, e), ListenerFlags.StopPropagation),
            On("dblclick", () => HandleRowDoubleClick(item, value), ListenerFlags.StopPropagation),
            Row(state));
        Register(value, row);
        return row;
    }

    private Content VirtualRows()
    {
        var range = new Computed<(int Start, int End, int Total)>(() =>
        {
            var total = _visible.Value.List.Count;
            if (total == 0)
            {
                return (0, 0, 0);
            }

            var rowH = ItemSize > 0 ? ItemSize : 36;
            var viewport = _viewportPx.Value > 0 ? _viewportPx.Value : 480;
            var visible = (int)Math.Ceiling(viewport / rowH) + 1;
            var first = (int)Math.Floor(_scrollTop.Value / rowH);
            // After the list got shorter the last reported offset can point past the end: keep the
            // window on the list's end.
            first = Math.Min(first, Math.Max(0, total - visible));
            // A focus move to a row outside the window recentres it, so the row exists to take focus.
            if (_scrollTarget.Value is { } target)
            {
                var fi = _visible.Value.List.FindIndex(x => x.Value == target);
                if (fi >= 0 && (fi < first || fi >= first + visible))
                {
                    first = Math.Max(0, fi - (visible / 2));
                }
            }

            return (Math.Max(0, first - Overscan), Math.Min(total, first + visible + Overscan), total);
        });
        var size = ItemSize;
        return Spread(
            When(() => range.Value.Start > 0, () => Div(
                Attr("aria-hidden", "true"),
                Style(() => "height: " + Px(range.Value.Start * size) + "; flex: 0 0 auto;"))),
            Each(
                () =>
                {
                    var (start, end, _) = range.Value;
                    var list = _visible.Value.List;
                    return list.GetRange(start, end - start);
                },
                f => f.Value,
                FlatRow),
            When(() => range.Value.End < range.Value.Total, () => Div(
                Attr("aria-hidden", "true"),
                Style(() => "height: " + Px((range.Value.Total - range.Value.End) * size) + "; flex: 0 0 auto;"))));
    }

    private static string Px(double value) => value.ToString(CultureInfo.InvariantCulture) + "px";

    private void Register(string value, Element element)
    {
        _elements[value] = element;
        OnMount(() =>
        {
            if (_refocus == value)
            {
                _refocus = null;
                element.Focus();
            }
        });
        OnCleanup(() =>
        {
            if (_elements.TryGetValue(value, out var existing) && ReferenceEquals(existing, element))
            {
                _elements.Remove(value);
                if (_grabbed.Peek() == value)
                {
                    _grabbed.Value = null; // a grabbed node that left the tree is released
                }
            }
        });
    }

    // The attributes every treeitem (branch wrapper, leaf, flat row) shares.
    private Content TreeItemAttrs(TreeNodeState<TItem> state)
    {
        var depth = state.Depth.ToString(CultureInfo.InvariantCulture);
        return Spread(
            Attr("role", "treeitem"),
            Attr("data-tree-node", ""),
            Attr("data-value", state.Value),
            Attr("data-depth", depth),
            Attr("aria-level", (state.Depth + 1).ToString(CultureInfo.InvariantCulture)),
            Attr("aria-posinset", () => state.PosInSet.ToString(CultureInfo.InvariantCulture)),
            Attr("aria-setsize", () => state.SetSize.ToString(CultureInfo.InvariantCulture)),
            Attr("tabindex", () => IsTabStop(state.Value) ? "0" : "-1"),
            Style("--depth: " + depth),
            SelectionMode != SelectionMode.None ? Attr("aria-selected", () => state.Disabled ? null : Primitive.Aria(state.Selected)) : Spread(),
            Checkable ? Attr("aria-checked", () => CheckedAria(state.Checked)) : Spread(),
            Attr("aria-disabled", () => state.Disabled ? "true" : null),
            StateFlags(state));
    }

    private Content DragFlags(TreeNodeState<TItem> state) => Spread(
        Draggable && !CanDragNode(state.Item) ? Attr("data-drag-disabled", "") : Spread(),
        Attr("data-grabbed", () => state.Value == _grabbed.Value ? "" : null));

    private static Content StateFlags(TreeNodeState<TItem> state) => Spread(
        Attr("data-selected", () => state.Selected ? "" : null),
        Attr("data-focus", () => state.Focused ? "" : null),
        Attr("data-disabled", () => state.Disabled ? "" : null),
        Attr("data-loading", () => state.Loading ? "" : null),
        Attr("data-renaming", () => state.Renaming ? "" : null),
        Attr("data-checked", () => state.Checked == CheckedState.Checked ? "" : null),
        Attr("data-indeterminate", () => state.Checked == CheckedState.Indeterminate ? "" : null));

    private static string CheckedAria(CheckedState state) => state switch
    {
        CheckedState.Checked => "true",
        CheckedState.Indeterminate => "mixed",
        _ => "false",
    };

    // The row content: indicator + checkbox + text, the rename input, or the caller's template.
    private Content Row(TreeNodeState<TItem> state)
    {
        var item = state.Item;
        var value = state.Value;
        var indicator = Span(
            Attr("data-part", "indicator"),
            Attr("aria-hidden", "true"),
            IndicatorClass is null ? Spread() : Class(IndicatorClass),
            Attr("data-state", () => state.IsBranch ? Primitive.OpenState(state.Expanded) : null),
            Attr("data-leaf", () => state.IsBranch ? null : ""),
            Attr("data-loading", () => state.Loading ? "" : null),
            Attr("data-disabled", () => state.Disabled ? "" : null),
            On("click", () =>
            {
                if (IsBranchOf(item))
                {
                    SetFocusedValue(value);
                    _ = ToggleExpandAsync(item, value);
                }
            }, ListenerFlags.StopPropagation),
            IndicatorContent?.With(state) ?? Spread());

        Content checkbox = !Checkable
            ? Spread()
            : Span(
                Attr("data-part", "checkbox"),
                Attr("role", "checkbox"),
                Attr("aria-checked", () => CheckedAria(state.Checked)),
                // Named after its node: the glyph span has no text of its own.
                Attr("aria-label", () => state.Text),
                Attr("tabindex", "-1"),
                Attr("data-state", () => state.Checked.ToAttribute()),
                CheckboxClass is null ? Spread() : Class(CheckboxClass),
                Attr("data-disabled", () => state.Disabled ? "" : null),
                Attr("aria-disabled", () => state.Disabled ? "true" : null),
                On("click", () => _ = ToggleCheckedAsync(item, value), ListenerFlags.StopPropagation),
                CheckboxContent?.With(state) ?? Spread());

        var content = When(() => state.Renaming, () => RenameInput(item, value), () => NodeContent is { } slot
            ? Span(Style("display:contents"), slot.With(state))
            : TextSpan(state));
        return Spread(indicator, checkbox, content);
    }

    private Element TextSpan(TreeNodeState<TItem> state) => Span(
        Attr("data-part", "text"),
        TextClass is null ? Spread() : Class(TextClass),
        MarqueeLabels ? Attr("data-bz-marquee", "") : Spread(),
        Attr("data-disabled", () => state.Disabled ? "" : null),
        Attr("data-selected", () => state.Selected ? "" : null),
        Each(() => Segments(state), s => s.Index, s => s.Match
            ? El("mark", Attr("data-part", "tree-match"), s.Text)
            : new TextNode(s.Text)));

    private readonly record struct Segment(int Index, string Text, bool Match);

    // The text split around the active search term, so the matches can be wrapped in <mark>.
    private IReadOnlyList<Segment> Segments(TreeNodeState<TItem> state)
    {
        var text = state.Text;
        var query = SearchQuery;
        if (!state.Matched || string.IsNullOrEmpty(query))
        {
            return new[] { new Segment(0, text, false) };
        }

        var list = new List<Segment>();
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        var pos = 0;
        var idx = compare.IndexOf(text, query!, CompareOptions.IgnoreCase);
        while (idx >= 0)
        {
            if (idx > pos)
            {
                list.Add(new Segment(list.Count, text.Substring(pos, idx - pos), false));
            }

            list.Add(new Segment(list.Count, text.Substring(idx, query!.Length), true));
            pos = idx + query.Length;
            idx = pos < text.Length ? compare.IndexOf(text, query, pos, CompareOptions.IgnoreCase) : -1;
        }

        if (pos < text.Length)
        {
            list.Add(new Segment(list.Count, text.Substring(pos), false));
        }

        return list;
    }

    private Element RenameInput(TItem item, string value)
    {
        var input = Input(
            Attr("data-part", "rename-input"),
            Attr("type", "text"),
            Attr("aria-label", RenameAriaLabel),
            RenameInputClass is null ? Spread() : Class(RenameInputClass),
            Value(_renameDraft),
            OnInput(e => _renameDraft = e.Value ?? ""),
            On("keydown", e =>
            {
                if (e.Key == "Enter")
                {
                    CommitRename(item, value);
                }
                else if (e.Key == "Escape")
                {
                    CancelRename(value);
                }
            }, ListenerFlags.StopPropagation),
            On("blur", () => CommitRename(item, value)),
            On("click", () => { }, ListenerFlags.StopPropagation),
            On("dblclick", () => { }, ListenerFlags.StopPropagation));
        // Put the caret in the box the moment it appears.
        OnMount(() =>
        {
            input.Focus();
            input.Select();
        });
        return input;
    }

    // ---- expansion -------------------------------------------------------------------------------

    private async Task ToggleExpandAsync(TItem item, string value)
    {
        if (!IsBranchOf(item) || IsDisabledNode(item) || _loading.Contains(value))
        {
            return;
        }

        if (IsExpandedRaw(value))
        {
            SetExpanded(_expanded.Signal.Peek().Where(v => v != value).ToArray());
            return;
        }

        if (!await EnsureChildrenLoadedAsync(item, value))
        {
            return;
        }

        Scheduler.Batch(() => SetExpanded(_expanded.Signal.Peek().Concat(new[] { value }).ToArray()));
    }

    // Loads a lazy branch's children once. False when the load failed: the failure is announced
    // and reported, and the caller stops there.
    private async Task<bool> EnsureChildrenLoadedAsync(TItem item, string value)
    {
        if (LoadChildren is null || EffectiveChildrenOf(item) is not null)
        {
            return true;
        }

        _loading.Add(value);
        _rev.Value++;
        IReadOnlyList<TItem>? loaded;
        try
        {
            loaded = await LoadChildren(item);
        }
        catch
        {
            Scheduler.Batch(() =>
            {
                _loading.Remove(value);
                _rev.Value++;
                Announce(TreeAnnouncementKind.LoadFailed, TextOf(item));
                OnLoadChildrenError?.Invoke(item);
            });
            return false;
        }

        Scheduler.Batch(() =>
        {
            _loaded[value] = loaded?.ToList() ?? new List<TItem>();
            _loading.Remove(value);
            _rev.Value++;
        });
        return true;
    }

    private void SetExpanded(IReadOnlyList<string> next) => _expanded.Set(next);

    // ---- selection -------------------------------------------------------------------------------

    private void SetSelection(IReadOnlyList<string> next)
    {
        if (_multiple is not null)
        {
            _multiple.Set(next);
        }
        else
        {
            _single!.Set(next.Count > 0 ? next[0] : null);
        }
    }

    private void ToggleSelection(string value)
    {
        var current = SelectedPeek();
        SetSelection(current.Contains(value) ? current.Where(v => v != value).ToArray() : current.Concat(new[] { value }).ToArray());
    }

    private void SelectRange(string from, string to)
    {
        var visible = VisiblePeek();
        var a = visible.FindIndex(f => f.Value == from);
        var b = visible.FindIndex(f => f.Value == to);
        if (a < 0 || b < 0)
        {
            return;
        }

        if (a > b)
        {
            (a, b) = (b, a);
        }

        var next = new List<string>();
        for (var i = a; i <= b; i++)
        {
            if (!IsDisabledNode(visible[i].Item))
            {
                next.Add(visible[i].Value);
            }
        }

        SetSelection(next);
    }

    // ---- checkboxes ------------------------------------------------------------------------------

    private async Task ToggleCheckedAsync(TItem item, string value)
    {
        if (!Checkable || IsDisabledNode(item))
        {
            return;
        }

        var branch = IsBranchOf(item);
        if (branch)
        {
            // The checked list holds leaves: a branch whose children were never loaded has nothing to
            // check yet, so fetch them first (the branch stays collapsed).
            if (_loading.Contains(value) || !await EnsureChildrenLoadedAsync(item, value))
            {
                return;
            }
        }

        Scheduler.Batch(() =>
        {
            var set = new HashSet<string>(_checked.Signal.Peek(), StringComparer.Ordinal);
            if (!branch)
            {
                if (!set.Add(value))
                {
                    set.Remove(value);
                }
            }
            else
            {
                var leaves = new List<string>();
                CollectEnabledLeaves(item, leaves);
                if (leaves.Count == 0)
                {
                    return;
                }

                if (leaves.TrueForAll(set.Contains))
                {
                    set.ExceptWith(leaves);
                }
                else
                {
                    set.UnionWith(leaves);
                }
            }

            _checked.Set(set.ToArray());
        });
    }

    private void CollectEnabledLeaves(TItem item, List<string> leaves)
    {
        if (EffectiveChildrenOf(item) is not { } kids)
        {
            return;
        }

        foreach (var kid in kids)
        {
            if (IsDisabledNode(kid))
            {
                continue;
            }

            if (IsBranchOf(kid))
            {
                CollectEnabledLeaves(kid, leaves);
            }
            else
            {
                leaves.Add(ValueSelector(kid));
            }
        }
    }

    // ---- pointer ---------------------------------------------------------------------------------

    private void HandleRowClick(TItem item, string value, DomEvent e)
    {
        if (Disabled)
        {
            return;
        }

        SetFocusedValue(value);
        RequestFocus(value); // most browsers focus the treeitem natively; this covers the rest
        var disabled = IsDisabledNode(item);
        if (!disabled && SelectionMode != SelectionMode.None)
        {
            if (Multiple && e.Shift && _anchor is not null)
            {
                SelectRange(_anchor, value);
            }
            else if (Multiple && (e.Ctrl || e.Meta))
            {
                ToggleSelection(value);
                _anchor = value;
            }
            else
            {
                SetSelection(new[] { value });
                _anchor = value;
            }
        }

        if (!disabled && ExpandOnClick && IsBranchOf(item))
        {
            _ = ToggleExpandAsync(item, value);
        }
    }

    // A double-click starts an inline rename on renamable nodes, like F2.
    private void HandleRowDoubleClick(TItem item, string value)
    {
        if (Disabled)
        {
            return;
        }

        SetFocusedValue(value);
        StartRename(item, value);
    }

    // ---- keyboard --------------------------------------------------------------------------------

    private void HandleNodeKeyDown(TItem item, string value, DomEvent e)
    {
        if (Disabled)
        {
            return;
        }

        var rtl = _direction == Direction.Rtl;
        var expandKey = rtl ? "ArrowLeft" : "ArrowRight";
        var collapseKey = rtl ? "ArrowRight" : "ArrowLeft";

        // While a node is keyboard-grabbed the arrows move it instead of moving focus.
        if (_grabbed.Peek() is not null)
        {
            HandleGrabbedKey(e.Key, expandKey, collapseKey);
            return;
        }

        if (e.Key == " " && (e.Ctrl || e.Meta))
        {
            Grab(item, value);
            return;
        }

        var visible = VisiblePeek();
        var index = visible.FindIndex(f => f.Value == value);
        if (index < 0)
        {
            return;
        }

        var node = visible[index];
        switch (e.Key)
        {
            case "ArrowDown":
                MoveFocus(index + 1, e.Shift);
                break;
            case "ArrowUp":
                MoveFocus(index - 1, e.Shift);
                break;
            case "Home":
                MoveFocus(0, false);
                break;
            case "End":
                MoveFocus(visible.Count - 1, false);
                break;
            case var k when k == expandKey:
                if (node.IsBranch && !IsExpandedRaw(value))
                {
                    _ = ToggleExpandAsync(item, value);
                }
                else if (node.IsBranch)
                {
                    MoveFocus(index + 1, false);
                }

                break;
            case var k when k == collapseKey:
                if (node.IsBranch && IsExpandedRaw(value))
                {
                    _ = ToggleExpandAsync(item, value);
                }
                else if (node.ParentValue is { } parent)
                {
                    var parentIndex = visible.FindIndex(f => f.Value == parent);
                    if (parentIndex >= 0)
                    {
                        MoveFocus(parentIndex, false);
                    }
                }

                break;
            case "Enter":
                Activate(item, value);
                break;
            case " ":
                // Space toggles: the check with checkboxes, the node's own selection in Multiple
                // mode, else it activates.
                if (Checkable)
                {
                    _ = ToggleCheckedAsync(item, value);
                }
                else if (Multiple && !IsDisabledNode(item))
                {
                    ToggleSelection(value);
                    _anchor = value;
                }
                else
                {
                    Activate(item, value);
                }

                break;
            case "*":
                ExpandSiblings(node.ParentValue);
                break;
            case "F2":
                StartRename(item, value);
                break;
            case "a" or "A" when Multiple && (e.Ctrl || e.Meta):
                SelectAll();
                break;
            default:
                if (Typeahead && e.Key.Length == 1 && e.Key != " " && !e.Ctrl && !e.Meta && !e.Alt)
                {
                    TypeaheadTo(e.Key, index);
                }

                break;
        }
    }

    private void Activate(TItem item, string value)
    {
        if (IsDisabledNode(item))
        {
            return;
        }

        if (SelectionMode != SelectionMode.None)
        {
            SetSelection(new[] { value });
            _anchor = value;
        }

        if (ExpandOnClick && IsBranchOf(item))
        {
            _ = ToggleExpandAsync(item, value);
        }
    }

    private void MoveFocus(int index, bool extend)
    {
        var visible = VisiblePeek();
        if (visible.Count == 0)
        {
            return;
        }

        index = Math.Max(0, Math.Min(index, visible.Count - 1));
        var target = visible[index];
        if (target.Value == _focused.Peek())
        {
            return;
        }

        SetFocusedValue(target.Value);
        RequestFocus(target.Value);
        if (extend && Multiple && !IsDisabledNode(target.Item) && !SelectedPeek().Contains(target.Value))
        {
            SetSelection(SelectedPeek().Concat(new[] { target.Value }).ToArray());
        }
    }

    private void ExpandSiblings(string? parentValue)
    {
        var current = _expanded.Signal.Peek();
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        foreach (var node in VisiblePeek())
        {
            if (node.ParentValue == parentValue && node.IsBranch && !IsDisabledNode(node.Item))
            {
                next.Add(node.Value);
            }
        }

        if (next.Count != current.Count)
        {
            SetExpanded(next.ToArray());
        }
    }

    private void TypeaheadTo(string key, int fromIndex)
    {
        var now = Environment.TickCount;
        _typeBuffer = now - _typeTick > 500 ? key : _typeBuffer + key;
        _typeTick = now;

        var visible = VisiblePeek();
        // The same character again cycles through the nodes that start with it; any other growing
        // buffer narrows from the focused node.
        var cycling = _typeBuffer.ToLowerInvariant().Replace(key.ToLowerInvariant(), "").Length == 0;
        var search = cycling ? key : _typeBuffer;
        var start = cycling ? fromIndex + 1 : fromIndex;
        for (var step = 0; step < visible.Count; step++)
        {
            var node = visible[(start + step) % visible.Count];
            if (TextOf(node.Item).StartsWith(search, StringComparison.CurrentCultureIgnoreCase))
            {
                MoveFocus(visible.FindIndex(f => f.Value == node.Value), false);
                return;
            }
        }
    }

    private void SetFocusedValue(string? value)
    {
        if (_focused.Peek() == value)
        {
            return;
        }

        _focused.Value = value;
        OnFocusChange?.Invoke(value);
    }

    private void RequestFocus(string value)
    {
        if (Virtualize)
        {
            _scrollTarget.Value = value;
        }

        // After this handler's DOM updates: a row the update moves (a keyboard move) or creates (a
        // recentred window, a closed rename box) would otherwise lose the focus again.
        _refocus = value;
        OnMount(() =>
        {
            if (_refocus == value && _elements.TryGetValue(value, out var element))
            {
                _refocus = null;
                element.Focus();
            }
        });
    }

    // ---- keyboard drag ---------------------------------------------------------------------------

    private void Grab(TItem item, string value)
    {
        if (!CanDragNode(item) || OnMove is null)
        {
            return;
        }

        _grabbed.Value = value;
        Announce(TreeAnnouncementKind.Grabbed, TextOf(item));
    }

    private void Release(bool cancelled)
    {
        if (_grabbed.Peek() is not { } value)
        {
            return;
        }

        _grabbed.Value = null;
        RequestFocus(value);
        Announce(cancelled ? TreeAnnouncementKind.Cancelled : TreeAnnouncementKind.Dropped, NodeText(value));
    }

    private void HandleGrabbedKey(string key, string expandKey, string collapseKey)
    {
        switch (key)
        {
            case "Escape":
                Release(cancelled: true);
                return;
            case " ":
            case "Enter":
                Release(cancelled: false);
                return;
        }

        var grabbed = _grabbed.Peek();
        var visible = VisiblePeek();
        var index = visible.FindIndex(f => f.Value == grabbed);
        if (index < 0)
        {
            Release(cancelled: true);
            return;
        }

        var node = visible[index];

        // A grabbed node's visible descendants sit right below it (depth-first order).
        var subtreeEnd = index + 1;
        while (subtreeEnd < visible.Count && visible[subtreeEnd].Depth > node.Depth)
        {
            subtreeEnd++;
        }

        TreeChange? change = null;
        if (key == "ArrowUp" && index > 0)
        {
            change = MakeChange(node.Value, visible[index - 1].Value, TreeDropPosition.Before);
        }
        else if (key == "ArrowDown" && subtreeEnd < visible.Count)
        {
            change = MakeChange(node.Value, visible[subtreeEnd].Value, TreeDropPosition.After);
        }
        else if (key == expandKey && index > 0)
        {
            // Step into the branch just above (its parent would be a no-op).
            var above = visible[index - 1];
            if (above.IsBranch && above.Value != node.ParentValue && !IsDisabledNode(above.Item))
            {
                change = MakeChange(node.Value, above.Value, TreeDropPosition.Inside);
                if (!IsExpandedRaw(above.Value))
                {
                    SetExpanded(_expanded.Signal.Peek().Concat(new[] { above.Value }).ToArray());
                }
            }
        }
        else if (key == collapseKey && node.ParentValue is { } parent)
        {
            change = MakeChange(node.Value, parent, TreeDropPosition.After);
        }

        if (change is null || (CanDrop is not null && !CanDrop(change)))
        {
            return;
        }

        Announce(TreeAnnouncementKind.Moved, TextOf(node.Item));
        OnMove?.Invoke(change);
        Refresh();
        RequestFocus(node.Value);
    }

    private TreeChange MakeChange(string source, string? target, TreeDropPosition position) =>
        new() { SourceValue = source, TargetValue = target, Position = position, FromId = ResolvedId, ToId = ResolvedId };

    // ---- rename ----------------------------------------------------------------------------------

    private void StartRename(TItem item, string value)
    {
        if (!Renamable || IsDisabledNode(item) || CanRename?.Invoke(item) == false || _renaming.Peek() == value)
        {
            return;
        }

        _renameDraft = TextOf(item);
        _renaming.Value = value;
    }

    private void CommitRename(TItem item, string value)
    {
        if (_renaming.Peek() != value)
        {
            return;
        }

        var text = _renameDraft.Trim();
        _renaming.Value = null;
        if (text.Length > 0 && text != TextOf(item))
        {
            Announce(TreeAnnouncementKind.Renamed, text);
            OnRename?.Invoke(new TreeRename<TItem>(item, value, text));
            _rev.Value++;
        }

        RequestFocus(value);
    }

    private void CancelRename(string value)
    {
        if (_renaming.Peek() != value)
        {
            return;
        }

        _renaming.Value = null;
        RequestFocus(value);
    }

    // ---- public imperative API -------------------------------------------------------------------

    /// <summary>Re-reads the caller's data: call after changing the lists the tree shows.</summary>
    public void Refresh() => _rev.Value++;

    /// <summary>Expands every loaded branch.</summary>
    public void ExpandAll()
    {
        var next = new HashSet<string>(_expanded.Signal.Peek(), StringComparer.Ordinal);
        Collect(RootNodes);
        SetExpanded(next.ToArray());

        void Collect(IEnumerable<TItem> items)
        {
            foreach (var item in items)
            {
                if (EffectiveChildrenOf(item) is not { } kids)
                {
                    continue;
                }

                next.Add(ValueSelector(item));
                Collect(kids);
            }
        }
    }

    /// <summary>Collapses every branch.</summary>
    public void CollapseAll() => SetExpanded(Array.Empty<string>());

    /// <summary>Expands the given branch values (in addition to what is already expanded).</summary>
    public void Expand(IEnumerable<string> values) =>
        SetExpanded(_expanded.Signal.Peek().Union(values, StringComparer.Ordinal).ToArray());

    /// <summary>Collapses the given branch values.</summary>
    public void Collapse(IEnumerable<string> values)
    {
        var drop = new HashSet<string>(values, StringComparer.Ordinal);
        SetExpanded(_expanded.Signal.Peek().Where(v => !drop.Contains(v)).ToArray());
    }

    /// <summary>Selects every visible, enabled node (Multiple mode only).</summary>
    public void SelectAll()
    {
        if (Multiple)
        {
            SetSelection(VisiblePeek().Where(f => !IsDisabledNode(f.Item)).Select(f => f.Value).ToArray());
        }
    }

    /// <summary>Clears the selection.</summary>
    public void ClearSelection() => SetSelection(Array.Empty<string>());

    /// <summary>Moves the roving focus (and DOM focus) to the node with the given value, if visible.</summary>
    public void FocusNode(string value)
    {
        var index = VisiblePeek().FindIndex(f => f.Value == value);
        if (index >= 0)
        {
            MoveFocus(index, false);
        }
    }
}
