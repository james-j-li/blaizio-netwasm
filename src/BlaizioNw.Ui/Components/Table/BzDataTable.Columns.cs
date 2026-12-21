// Port of Blaizio.Ui/Components/Table's column layout: Width / MinWidth / MaxWidth / Fill, Pinned,
// ResizableColumns, ReorderableColumns, LiveReorder, ColumnWidths / ColumnOrder and
// ColumnAnnouncement (with DataTablePin and DataTableColumnAnnouncement beside them). The script is
// upstream's ts/dataTable.ts createColumns, unchanged: it measures, lays the widths out, keeps the
// pinned offsets and runs every drag and key; .NET keeps the state and hears of a finished resize or
// move once.
//
// Beyond upstream: the script leaves a touch on a header to the table's own scrolling (a drag to
// move a column takes a mouse or a pen), so a phone gets a column menu instead: on a coarse pointer
// each resizable or movable header carries a 44px button with Move earlier / later, Wider /
// Narrower and Reset width, which go through the same state as the drags and keys.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Where a <see cref="BzDataTable{TItem}"/> column stays while the rows scroll sideways.</summary>
public enum DataTablePin
{
    /// <summary>Scrolls with the rest of the row (the default).</summary>
    None,

    /// <summary>
    /// Stays at the start edge, with the other start columns: the left in a left-to-right page, the
    /// right in a right-to-left one. A table with row selection keeps the checkbox column there too.
    /// </summary>
    Start,

    /// <summary>Stays at the end edge, with the other end columns: the right in a left-to-right page, the left in a right-to-left one.</summary>
    End,
}

/// <summary>What a key press did to a column, as a <see cref="DataTableColumnAnnouncement"/> reports it.</summary>
public enum DataTableColumnAnnouncementKind
{
    /// <summary>The column took a new width (Alt+Shift+Left / Right, or Alt+Shift+Enter to fit).</summary>
    Resized,

    /// <summary>The column moved one place (Ctrl+Shift+Left / Right).</summary>
    Moved,

    /// <summary>The column could not move further that way: the end of its group, or a column that stays put.</summary>
    CannotMove,
}

/// <summary>
/// What a <see cref="BzDataTable{TItem}"/>'s <c>ColumnAnnouncement</c> receives: a column a key
/// press just resized or moved, for what screen readers hear in the reader's language.
/// </summary>
public sealed class DataTableColumnAnnouncement
{
    internal DataTableColumnAnnouncement(DataTableColumnAnnouncementKind kind, string column, int width, int position, int count)
    {
        Kind = kind;
        Column = column;
        Width = width;
        Position = position;
        Count = count;
    }

    /// <summary>What happened to the column.</summary>
    public DataTableColumnAnnouncementKind Kind { get; }

    /// <summary>The column's title (its key when it has none).</summary>
    public string Column { get; }

    /// <summary>The column's new width in pixels (<see cref="DataTableColumnAnnouncementKind.Resized"/>).</summary>
    public int Width { get; }

    /// <summary>The column's new place among the columns in view, counting from 1 (<see cref="DataTableColumnAnnouncementKind.Moved"/>).</summary>
    public int Position { get; }

    /// <summary>How many columns are in view, the selection column left out (<see cref="DataTableColumnAnnouncementKind.Moved"/>).</summary>
    public int Count { get; }

    /// <summary>The English announcement, for example <c>Name moved to column 2 of 5</c>.</summary>
    public string Message => Kind switch
    {
        DataTableColumnAnnouncementKind.Moved => $"{Column} moved to column {Position} of {Count}",
        DataTableColumnAnnouncementKind.CannotMove => $"{Column} cannot move further",
        _ => $"{Column}: {Width} pixels",
    };
}

public sealed partial class BzDataTable<TItem>
{
    /// <summary>
    /// Let users resize columns: drag the end edge of a header, double-click it to fit the content,
    /// or press Alt+Shift+Left / Right on a focused header (Alt+Shift+Enter fits). On a touch screen
    /// the header's column menu has Wider, Narrower and Reset width. A column's <c>MinWidth</c> and
    /// <c>MaxWidth</c> still hold, and <c>Resizable</c> opts one out. Keep what users choose with
    /// <see cref="ColumnWidths"/>.
    /// </summary>
    public bool ResizableColumns { get; set; }

    /// <summary>
    /// Let users move columns: drag a header to a new place, or press Ctrl+Shift+Left / Right on a
    /// focused header (on a touch screen, the header's column menu). Pinned columns move among their
    /// own group, and a column whose <c>Reorderable</c> is off stays put. Keep the order with
    /// <see cref="ColumnOrder"/>, and set <see cref="LiveReorder"/> to move the column itself while
    /// it is dragged.
    /// </summary>
    public bool ReorderableColumns { get; set; }

    /// <summary>
    /// How a dragged header shows where its column will go (with <see cref="ReorderableColumns"/>).
    /// Off (the default): a label with the column's title follows the pointer and a line marks the
    /// gap it will drop into. On: the whole column follows the pointer and the columns it passes
    /// slide out of its way. Either way the order is reported once, on release, and Escape puts
    /// everything back.
    /// </summary>
    public bool LiveReorder { get; set; }

    /// <summary>
    /// Controlled column widths in pixels, by column key: the columns a user resized. A width here
    /// replaces the column's own <c>Width</c> (kept within its <c>MinWidth</c> and <c>MaxWidth</c>);
    /// set it to <see langword="null"/> to go back to the columns' own widths.
    /// </summary>
    public Signal<IReadOnlyDictionary<string, double>?>? ColumnWidths { get; set; }

    /// <summary>Initial column widths when uncontrolled (see <see cref="ColumnWidths"/>).</summary>
    public IReadOnlyDictionary<string, double>? DefaultColumnWidths { get; set; }

    /// <summary>Raised when a user finishes resizing a column, with every width set so far.</summary>
    public Action<IReadOnlyDictionary<string, double>?>? OnColumnWidthsChange { get; set; }

    /// <summary>
    /// Controlled column order: column keys, first to last; <see langword="null"/> is the declared
    /// order. Keys that name no column are ignored, and a column the list leaves out keeps its
    /// declared place. Pinned columns still sit at their edge.
    /// </summary>
    public Signal<IReadOnlyList<string>?>? ColumnOrder { get; set; }

    /// <summary>Initial column order when uncontrolled (see <see cref="ColumnOrder"/>).</summary>
    public IReadOnlyList<string>? DefaultColumnOrder { get; set; }

    /// <summary>Raised when a user moves a column, with every column key in the new order (hidden columns included).</summary>
    public Action<IReadOnlyList<string>?>? OnColumnOrderChange { get; set; }

    /// <summary>
    /// Words what screen readers hear after a key resizes or moves a column: a new width, a new
    /// place, or no room to move. The context names the change (<c>Kind</c>), the column
    /// (<c>Column</c>, its title), its new <c>Width</c> or its <c>Position</c> among <c>Count</c>
    /// columns, and the English announcement (<c>Message</c>), used while this is unset.
    /// </summary>
    public Func<DataTableColumnAnnouncement, string>? ColumnAnnouncement { get; set; }

    /// <summary>The accessible name of a header's column menu (touch screens), from the column's title. Defaults to "{title} column options".</summary>
    public Func<string, string>? ColumnMenuAriaLabel { get; set; }

    /// <summary>The column menu's item that moves the column one place toward the start. Defaults to "Move earlier".</summary>
    public string ColumnMoveEarlierLabel { get; set; } = "Move earlier";

    /// <summary>The column menu's item that moves the column one place toward the end. Defaults to "Move later".</summary>
    public string ColumnMoveLaterLabel { get; set; } = "Move later";

    /// <summary>The column menu's item that widens the column. Defaults to "Wider".</summary>
    public string ColumnWiderLabel { get; set; } = "Wider";

    /// <summary>The column menu's item that narrows the column. Defaults to "Narrower".</summary>
    public string ColumnNarrowerLabel { get; set; } = "Narrower";

    /// <summary>The column menu's item that forgets the width a user chose. Defaults to "Reset width".</summary>
    public string ColumnResetWidthLabel { get; set; } = "Reset width";

    // The narrowest any column gets when it names no MinWidth (the script uses the same floor).
    private const double ColumnFloor = 32;

    // How far one press of the column menu's Wider or Narrower goes.
    private const double ColumnMenuStep = 40;

    private const string SelectPinInset = "inset-inline-start:0px";

    private static readonly IReadOnlyDictionary<string, double> NoWidths = new Dictionary<string, double>();

    private Controllable<IReadOnlyDictionary<string, double>?> _widths = null!;
    private Controllable<IReadOnlyList<string>?> _order = null!;
    private Computed<List<IGridColumn<TItem>>> _arranged = null!;
    private Computed<ColumnFrame?> _frame = null!;
    private IBzScriptHandle? _columnsScript;
    private string? _columnsSignature;

    // Whether this table uses any column feature at all. Fixed for its life: a table that uses none
    // renders exactly as before (no colgroup, no per-cell attributes, no script).
    private bool _columnLayout;

    // Whether any column is pinned: only then does every body cell carry the pin attributes.
    private bool _anyPinned;

    // What one state of the columns means for the markup. Null when the table uses no column feature.
    private sealed class ColumnFrame
    {
        // The script lays the widths out (a colgroup is rendered, the cells clip).
        public bool Sized { get; init; }

        // The selection column stays at the start edge, before the start columns.
        public bool PinSelect { get; init; }

        public Dictionary<string, ColumnPlace> Places { get; init; } = null!;
    }

    // One visible column: its pin ("start" / "end"), the inset that keeps it there, the group's inner
    // edge, and the switches. Movable: reorderable with somewhere to go (the grab cursor).
    private sealed record ColumnPlace(string? Pin, string? Inset, string? Edge, bool Resizable, bool Reorderable, bool Movable);

    private void SetUpColumns()
    {
        _widths = new Controllable<IReadOnlyDictionary<string, double>?>(ColumnWidths, DefaultColumnWidths, OnColumnWidthsChange);
        _order = new Controllable<IReadOnlyList<string>?>(ColumnOrder, DefaultColumnOrder, OnColumnOrderChange);
        _anyPinned = _columns.Exists(c => c.Pinned is DataTablePin.Start or DataTablePin.End);
        _columnLayout = ResizableColumns || ReorderableColumns || _anyPinned || ColumnWidths is not null ||
            DefaultColumnWidths is { Count: > 0 } ||
            _columns.Exists(c => c.Width is not null || c.MinWidth is not null || c.MaxWidth is not null || c.Fill);
        var columns = _columns;
        _arranged = new Computed<List<IGridColumn<TItem>>>(() => Arrange(columns, _order.Value));
        _frame = new Computed<ColumnFrame?>(() => _columnLayout ? BuildFrame(_visible.Value, _widths.Value) : null);
    }

    // The display order, always worked out from the declared one (so it never drifts). The order
    // reshuffles the columns it names among the places those columns hold, so a column it leaves out
    // keeps its declared place. Then the pins: start columns first, end columns last.
    internal static List<IGridColumn<TItem>> Arrange(List<IGridColumn<TItem>> declared, IReadOnlyList<string>? order)
    {
        var columns = declared;
        if (order is { Count: > 0 })
        {
            var rank = new Dictionary<string, int>(order.Count, StringComparer.Ordinal);
            for (var i = 0; i < order.Count; i++) rank.TryAdd(order[i], i);
            var listed = columns.Where(c => rank.ContainsKey(c.Key)).OrderBy(c => rank[c.Key]).ToList();
            columns = [.. columns];
            var next = 0;
            for (var i = 0; i < columns.Count && next < listed.Count; i++)
            {
                if (rank.ContainsKey(columns[i].Key)) columns[i] = listed[next++];
            }
        }

        if (columns.Exists(c => c.Pinned is DataTablePin.Start or DataTablePin.End))
        {
            columns =
            [
                .. columns.Where(c => c.Pinned == DataTablePin.Start),
                .. columns.Where(c => c.Pinned is not (DataTablePin.Start or DataTablePin.End)),
                .. columns.Where(c => c.Pinned == DataTablePin.End),
            ];
        }
        return columns;
    }

    // Whether the script lays out the widths: any sizing on a column, a width a user chose, or resizing.
    private bool ColumnsSized(IReadOnlyDictionary<string, double>? widths) =>
        ResizableColumns || widths is { Count: > 0 } ||
        _columns.Exists(c => c.Width is not null || c.MinWidth is not null || c.MaxWidth is not null || c.Fill);

    private ColumnFrame BuildFrame(List<IGridColumn<TItem>> columns, IReadOnlyDictionary<string, double>? widths)
    {
        var count = columns.Count;
        var pin = new string?[count];
        var inset = new string?[count];
        var edge = new string?[count];
        var resizable = new bool[count];
        var reorderable = new bool[count];
        var pinSelect = Selectable && columns.Exists(c => c.Pinned == DataTablePin.Start);

        // The columns arrive grouped (Arrange): start ones first, end ones last. Offsets count from
        // each edge: the first start column (or the selection column) sits at 0.
        var fromStart = pinSelect ? 1 : 0;
        var lastStart = -1;
        for (var c = 0; c < count; c++)
        {
            resizable[c] = ResizableColumns && columns[c].Resizable;
            reorderable[c] = ReorderableColumns && columns[c].Reorderable;
            if (columns[c].Pinned != DataTablePin.Start) continue;
            pin[c] = "start";
            inset[c] = PinInset("start", fromStart++);
            lastStart = c;
        }
        var fromEnd = 0;
        var firstEnd = -1;
        for (var c = count - 1; c >= 0; c--)
        {
            if (columns[c].Pinned != DataTablePin.End) continue;
            pin[c] = "end";
            inset[c] = PinInset("end", fromEnd++);
            firstEnd = c;
        }
        if (lastStart >= 0) edge[lastStart] = "start";
        if (firstEnd >= 0) edge[firstEnd] = "end";

        var places = new Dictionary<string, ColumnPlace>(count, StringComparer.Ordinal);
        for (var c = 0; c < count; c++)
        {
            var movable = reorderable[c] &&
                ((c > 0 && reorderable[c - 1] && pin[c - 1] == pin[c]) ||
                 (c + 1 < count && reorderable[c + 1] && pin[c + 1] == pin[c]));
            places[columns[c].Key] = new ColumnPlace(pin[c], inset[c], edge[c], resizable[c], reorderable[c], movable);
        }

        return new ColumnFrame { Sized = ColumnsSized(widths), PinSelect = pinSelect, Places = places };
    }

    // The k-th pinned cell from an edge sits past the widths of the ones before it, which the script
    // measures and writes onto the table as --bz-pin-s<k> / --bz-pin-e<k>.
    private static string PinInset(string side, int k) => k == 0
        ? $"inset-inline-{side}:0px"
        : $"inset-inline-{side}:var(--bz-pin-{side[0]}{k.ToString(CultureInfo.InvariantCulture)},0px)";

    private ColumnPlace? PlaceOf(string key) =>
        _frame.Value is { } frame && frame.Places.TryGetValue(key, out var place) ? place : null;

    // The width a column starts at: the one a user chose, else its own Width, within its bounds.
    private static double? EffectiveWidth(IGridColumn<TItem> column, IReadOnlyDictionary<string, double>? widths)
    {
        double? width = widths is { } chosen && chosen.TryGetValue(column.Key, out var user) ? user : column.Width;
        return width is { } w ? ClampWidth(column, w) : null;
    }

    // MaxWidth wins over a MinWidth above it.
    internal static double ClampWidth(IGridColumn<TItem> column, double width)
    {
        var min = column.MinWidth ?? ColumnFloor;
        if (width < min) width = min;
        if (column.MaxWidth is { } max && width > max) width = max;
        return width;
    }

    // MARK: rendering

    // One col per column: the script writes the widths here, so rows the virtualizer adds later take
    // them with no work of their own.
    private Content RenderColumnGroup()
    {
        if (!_columnLayout) return Spread();
        return When(() => _frame.Value?.Sized == true, () => El("colgroup",
            Selectable ? El("col", Class("bz-table-col")) : Spread(),
            Each(() => _visible.Value, c => c.Key, col => El("col", Class("bz-table-col"),
                Attr("style", () => EffectiveWidth(col, _widths.Value) is { } w ? "width:" + Px(w) : null)))));
    }

    private Node RenderLaidOutHead(IGridColumn<TItem> col)
    {
        var key = col.Key;
        var focusable = col.Header is null && !col.Sortable;
        Element? th = null;
        th = El("th",
            Attr("data-slot", "table-head"),
            Attr("scope", "col"),
            Attr("class", () => Tw.Merge("bz-table-head group/table-head", _frame.Value?.Sized == true ? "bz-table-head-fixed" : null, ColumnClass(col, header: true))),
            Attr("aria-sort", () => AriaSort(col)),
            Attr("data-bz-column", key),
            Attr("data-pinned", () => PlaceOf(key)?.Pin),
            Attr("style", () => PlaceOf(key)?.Inset),
            Attr("data-pin-backdrop", () => !StickyHeader && PlaceOf(key)?.Pin is not null ? "" : null),
            Attr("data-pinned-edge", () => PlaceOf(key)?.Edge),
            Attr("data-resizable", () => PlaceOf(key)?.Resizable == true ? "" : null),
            Attr("data-reorderable", () => PlaceOf(key)?.Reorderable == true ? "" : null),
            Attr("data-movable", () => PlaceOf(key)?.Movable == true ? "" : null),
            // The keys act on a focused header: one with no sort button gets a tab stop of its own (an
            // editable table's cursor reaches every header already).
            Attr("tabindex", () => _editing ? HeadTabStopValue(key)
                : focusable && PlaceOf(key) is { } p && (p.Resizable || p.Reorderable) ? "0" : null),
            When(() => _frame.Value?.Sized == true,
                // A laid-out column can be narrower than its header: the title truncates inside this
                // row, and the sort icon and the menu keep their place.
                () => Div(Class("bz-table-head-content"), col.Align is "center" or "end" ? Attr("data-align", col.Align) : Spread(),
                    RenderHeader(col), RenderColumnMenu(col, () => th)),
                () => Contents.Of([], new Slot(() => new Content[] { RenderHeader(col), RenderColumnMenu(col, () => th) }))),
            // The drag handle on the end edge; the keys live on the header itself.
            When(() => PlaceOf(key)?.Resizable == true,
                () => Span(Class("bz-table-resizer"), Attr("data-bz-resizer", ""), Attr("aria-hidden", "true"))));
        return th;
    }

    // The touch screen's way to resize and move: a menu on the header, shown only for a coarse
    // pointer (a mouse drags and a keyboard has its keys). Its items are worked out as it opens.
    private Content RenderColumnMenu(IGridColumn<TItem> col, Func<Element?> head)
    {
        if (!ResizableColumns && !ReorderableColumns) return Spread();
        var key = col.Key;
        var title = col.Title ?? key;
        var label = ColumnMenuAriaLabel?.Invoke(title) is { Length: > 0 } l ? l : title + " column options";

        Content[] Items()
        {
            var place = PlaceOf(key);
            var (earlier, later) = MoveTargets(key);
            var items = new List<Content>();
            if (place?.Reorderable == true)
            {
                items.Add(MenuItem(ColumnMoveEarlierLabel, earlier is null, () => MoveColumn(key, -1), "earlier"));
                items.Add(MenuItem(ColumnMoveLaterLabel, later is null, () => MoveColumn(key, 1), "later"));
            }
            if (place?.Resizable == true)
            {
                items.Add(MenuItem(ColumnWiderLabel, false, () => StepWidth(key, head(), ColumnMenuStep), "wider"));
                items.Add(MenuItem(ColumnNarrowerLabel, false, () => StepWidth(key, head(), -ColumnMenuStep), "narrower"));
                var chosen = _widths.Signal.Peek() is { } w && w.ContainsKey(key);
                items.Add(MenuItem(ColumnResetWidthLabel, !chosen, () => ResetWidth(key), "reset"));
            }
            return items.ToArray();
        }

        return When(() => PlaceOf(key) is { } p && (p.Resizable || p.Movable), () => new BzDropdownMenu
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Splat(p.Attributes),
                        Attr("type", "button"),
                        Attr("aria-label", label),
                        Attr("data-slot", "data-table-column-menu"),
                        Class("bz-data-table-column-menu hidden size-11 shrink-0 items-center justify-center rounded-md text-muted-foreground outline-none hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 pointer-coarse:inline-flex"),
                        new BzIcon { Icon = BzGlyphs.DotsVertical, Attributes = [Class("size-4")] })),
                },
                new BzDropdownMenuContent { Attributes = [Class("w-44")], ChildContent = new Slot(Items) },
            }),
        }.Render());
    }

    private static Content MenuItem(string label, bool disabled, Action run, string action) =>
        new BzDropdownMenuItem
        {
            Disabled = disabled,
            OnSelect = _ => run(),
            Attributes = [Attr("data-column-action", action), Class("pointer-coarse:min-h-11")],
            ChildContent = new Slot(() => label),
        };

    private Content PinAttributes(string key) =>
        !_anyPinned
            ? Spread()
            : Spread(
                Attr("data-pinned", () => PlaceOf(key)?.Pin),
                Attr("style", () => PlaceOf(key)?.Inset),
                Attr("data-pinned-edge", () => PlaceOf(key)?.Edge));

    private Content SelectPinAttributes(bool header) =>
        !_anyPinned
            ? Spread()
            : Spread(
                Attr("data-pinned", () => _frame.Value?.PinSelect == true ? "start" : null),
                Attr("style", () => _frame.Value?.PinSelect == true ? SelectPinInset : null),
                header ? Attr("data-pin-backdrop", () => !StickyHeader && _frame.Value?.PinSelect == true ? "" : null) : Spread());

    // MARK: the script

    private void MountColumns(Element root)
    {
        if (!_columnLayout) return;
        var scripts = BzScripts.Current;
        _ = new Effect(() =>
        {
            var snapshot = ColumnsSnapshot();
            if (_columnsScript is null || snapshot.Signature == _columnsSignature) return;
            _columnsSignature = snapshot.Signature;
            _columnsScript.Invoke("update", new BzArgs().Object(w => snapshot.Write(w)));
        });
        OnMount(() =>
        {
            var snapshot = ColumnsSnapshot();
            _columnsSignature = snapshot.Signature;
            _columnsScript = scripts.Create("dataTable", "createColumns", new BzArgs()
                .Element(root)
                .Ref(BzCallbacks.WithResult((method, args) =>
                {
                    switch (method)
                    {
                        case "ColumnResized":
                            ColumnResized(args[0].AsString() ?? "", args[1].AsNumber(double.NaN));
                            return null;
                        case "ColumnsReordered":
                            var keys = new List<string>();
                            var list = args[0];
                            for (var i = 0; i < list.Count; i++) keys.Add(list[i].AsString() ?? "");
                            ColumnsReordered(keys);
                            return null;
                        case "ColumnAnnouncementText":
                            var text = ColumnAnnouncementText(args[0].AsString() ?? "", args[1].AsString() ?? "", args[2].AsInt(), args[3].AsInt());
                            return new BzJsonWriter().String(text).ToString();
                        default:
                            return null;
                    }
                }))
                .Object(w => snapshot.Write(w)));
        });
        OnCleanup(() =>
        {
            _columnsScript?.Dispose();
            _columnsScript = null;
        });
    }

    // The script follows whatever .NET answers a report with, even a controlled caller keeping the
    // old width: send the columns again although nothing may have changed.
    private void ResendColumns()
    {
        if (_columnsScript is null) return;
        var snapshot = ColumnsSnapshot();
        _columnsSignature = snapshot.Signature;
        _columnsScript.Invoke("update", new BzArgs().Object(w => snapshot.Write(w)));
    }

    private sealed record ColumnSpec(string Key, string Title, double? Width, double? Min, double? Max, bool Fill, string? Pin, bool Resizable, bool Reorderable);

    private sealed class ColumnsState(bool sized, bool selectable, bool hasRows, bool live, bool announce, List<ColumnSpec> columns)
    {
        public string Signature { get; } = Json(sized, selectable, hasRows, live, announce, columns);

        public void Write(BzJsonWriter w) => WriteBody(w, sized, selectable, hasRows, live, announce, columns);

        private static string Json(bool sized, bool selectable, bool hasRows, bool live, bool announce, List<ColumnSpec> columns)
        {
            var w = new BzJsonWriter().BeginObject();
            WriteBody(w, sized, selectable, hasRows, live, announce, columns);
            return w.EndObject().ToString();
        }

        private static void WriteBody(BzJsonWriter w, bool sized, bool selectable, bool hasRows, bool live, bool announce, List<ColumnSpec> columns)
        {
            w.Name("sized").Bool(sized).Name("selectable").Bool(selectable).Name("hasRows").Bool(hasRows)
                .Name("live").Bool(live).Name("announce").Bool(announce).Name("columns").BeginArray();
            foreach (var c in columns)
            {
                w.BeginObject().Name("key").String(c.Key).Name("title").String(c.Title);
                Optional(w.Name("width"), c.Width);
                Optional(w.Name("min"), c.Min);
                Optional(w.Name("max"), c.Max);
                w.Name("fill").Bool(c.Fill).Name("pin");
                if (c.Pin is null) w.NullValue();
                else w.String(c.Pin);
                w.Name("resizable").Bool(c.Resizable).Name("reorderable").Bool(c.Reorderable).EndObject();
            }
            w.EndArray();
        }

        private static void Optional(BzJsonWriter w, double? value)
        {
            if (value is { } v) w.Number(v);
            else w.NullValue();
        }
    }

    // What the script is told: the visible columns and their widths, bounds, pins and switches.
    private ColumnsState ColumnsSnapshot()
    {
        var columns = _visible.Value;
        var frame = _frame.Value;
        var widths = _widths.Value;
        var hasRows = (Virtualize && !Paged ? _view.Value : _rendered.Value).Count > 0;
        var specs = new List<ColumnSpec>(columns.Count);
        foreach (var col in columns)
        {
            var place = frame is not null && frame.Places.TryGetValue(col.Key, out var p) ? p : null;
            specs.Add(new ColumnSpec(col.Key, col.Title ?? col.Key, frame is null ? null : EffectiveWidth(col, widths),
                col.MinWidth, col.MaxWidth, col.Fill, place?.Pin, place?.Resizable == true, place?.Reorderable == true));
        }
        return new ColumnsState(frame?.Sized == true, Selectable, hasRows, LiveReorder, ColumnAnnouncement is not null, specs);
    }

    // MARK: what users do

    /// <summary>
    /// A user finished resizing a column (a drag, a double-click fit, a run of Alt+Shift+arrow
    /// presses, or the column menu): stores the width and raises <see cref="OnColumnWidthsChange"/>.
    /// </summary>
    internal void ColumnResized(string key, double width)
    {
        var column = _columns.Find(c => c.Key == key);
        if (column is not null && double.IsFinite(width))
        {
            var next = new Dictionary<string, double>(_widths.Signal.Peek() ?? NoWidths, StringComparer.Ordinal)
            {
                [key] = ClampWidth(column, Math.Round(width)),
            };
            _widths.Set(next);
        }
        ResendColumns();
    }

    /// <summary>
    /// A user moved a column (a drop, a Ctrl+Shift+arrow press, or the column menu), with the visible
    /// columns' keys in their new order: stores the order, hidden columns keeping their places, and
    /// raises <see cref="OnColumnOrderChange"/>.
    /// </summary>
    internal void ColumnsReordered(IReadOnlyList<string> visibleOrder)
    {
        var visible = _visible.Peek();
        var known = visible.Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal);
        if (visibleOrder.Count == visible.Count && known.SequenceEqual(visibleOrder.OrderBy(k => k, StringComparer.Ordinal), StringComparer.Ordinal))
        {
            var onScreen = visible.Select(c => c.Key).ToHashSet(StringComparer.Ordinal);
            var next = new List<string>(_columns.Count);
            var v = 0;
            foreach (var column in _arranged.Peek())
                next.Add(onScreen.Contains(column.Key) ? visibleOrder[v++] : column.Key);
            _order.Set(next);
        }
        ResendColumns();
    }

    /// <summary>What screen readers hear after a key resized or moved a column, while <see cref="ColumnAnnouncement"/> is set.</summary>
    internal string ColumnAnnouncementText(string change, string key, int value, int count)
    {
        var title = _columns.Find(c => c.Key == key) is { } column && !string.IsNullOrEmpty(column.Title) ? column.Title! : key;
        var announcement = change switch
        {
            "moved" => new DataTableColumnAnnouncement(DataTableColumnAnnouncementKind.Moved, title, 0, value, count),
            "blocked" => new DataTableColumnAnnouncement(DataTableColumnAnnouncementKind.CannotMove, title, 0, 0, 0),
            _ => new DataTableColumnAnnouncement(DataTableColumnAnnouncementKind.Resized, title, value, 0, 0),
        };
        return ColumnAnnouncement?.Invoke(announcement) is { Length: > 0 } text ? text : announcement.Message;
    }

    // The neighbours a column can trade places with: inside its pin group, among the reorderable
    // columns next to it (the script's range() walks the same run).
    internal (string? Earlier, string? Later) MoveTargets(string key)
    {
        var visible = _visible.Peek();
        var from = visible.FindIndex(c => c.Key == key);
        if (from < 0 || !ReorderableColumns || !visible[from].Reorderable) return (null, null);
        bool Fits(int i) => i >= 0 && i < visible.Count && visible[i].Reorderable && visible[i].Pinned == visible[from].Pinned;
        return (Fits(from - 1) ? visible[from - 1].Key : null, Fits(from + 1) ? visible[from + 1].Key : null);
    }

    internal void MoveColumn(string key, int direction)
    {
        var (earlier, later) = MoveTargets(key);
        if ((direction < 0 ? earlier : later) is null) return;
        var keys = _visible.Peek().Select(c => c.Key).ToList();
        var from = keys.IndexOf(key);
        keys.RemoveAt(from);
        keys.Insert(from + Math.Sign(direction), key);
        ColumnsReordered(keys);
    }

    private void StepWidth(string key, Element? head, double step)
    {
        var column = _columns.Find(c => c.Key == key);
        if (column is null) return;
        double current;
        try
        {
            current = head?.GetRect().Width ?? 0;
        }
        catch (NotSupportedException)
        {
            current = 0;
        }
        if (current <= 0) current = EffectiveWidth(column, _widths.Signal.Peek()) ?? ColumnFloor * 4;
        ColumnResized(key, current + step);
    }

    internal void ResetWidth(string key)
    {
        if (_widths.Signal.Peek() is not { } widths || !widths.ContainsKey(key)) return;
        var next = new Dictionary<string, double>(widths, StringComparer.Ordinal);
        next.Remove(key);
        _widths.Set(next.Count == 0 ? null : next);
        ResendColumns();
    }
}
