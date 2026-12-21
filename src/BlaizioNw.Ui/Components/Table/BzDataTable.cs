// Port of Blaizio.Ui/Components/Table: BzDataTable, its columns (BzColumnBase, BzPropertyColumn,
// BzTemplateColumn, DataTableColumn, IGridColumn) and the small types beside them (SortState,
// SortDirection, DataTableSort, DataTableItemsProvider, DataTableSelection, DataTableCell).
// The virtualized body is BzVirtualizer over Base's BaseWindowVirtualizer, as upstream.
// Column layout (Width/MinWidth/MaxWidth/Fill, Pinned, ResizableColumns, ReorderableColumns,
// LiveReorder, ColumnWidths/ColumnOrder, ColumnAnnouncement over ts/dataTable.ts createColumns) is
// ported in BzDataTable.Columns.cs, with a column menu of BlaizioNw's own for touch.
//
// Left out / changed for NetWasm:
// - Child column registration (CascadingValue + Register/Unregister/ColumnChanged and its render
//   cap) is replaced by configuration objects, as in BzChart: the column components go in
//   ChildColumns and render nothing; data columns go in Columns, drawn first, as upstream.
// - BzPropertyColumn.Property is a Func, not an Expression: compiling an expression in WebAssembly
//   means the interpreter, once per cell read. So the Title does not fall back to the member name;
//   give a Title (or a ColumnKey).
// - Editing (Editable columns, EditMode Cell / Row / Dialog / Drawer over ts/dataTable.ts createGrid,
//   BzEditActionsColumn, the editor host and the form) is ported in BzDataTable.Editing.cs and the
//   files beside it. BzPropertyColumn has no member expression to compile a setter or read
//   DataAnnotations from: an editable column takes a Setter (without one the write is OnEdit's, as
//   upstream does for records) and its rules in Validate.
// - The large-list console warning (a development aid) and DispatchExceptionAsync: a failing
//   ItemsProvider is written to Console.Error.
// - Items is a live list (Prop<IReadOnlyList<TItem>>) instead of an IEnumerable re-read per render.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Which way a <see cref="BzDataTable{TItem}"/> column is sorted.</summary>
public enum SortDirection
{
    /// <summary>Smallest first (A→Z, 0→9, earliest→latest).</summary>
    Ascending,

    /// <summary>Largest first (Z→A, 9→0, latest→earliest).</summary>
    Descending,
}

/// <summary>
/// The active sort of a <see cref="BzDataTable{TItem}"/>: which column (by <paramref name="ColumnKey"/>)
/// and which way. A <see langword="null"/> sort means the rows are in their natural order.
/// </summary>
public sealed record SortState(string ColumnKey, SortDirection Direction)
{
    /// <summary>The opposite direction (for toggling).</summary>
    public SortState Flipped =>
        this with { Direction = Direction == SortDirection.Ascending ? SortDirection.Descending : SortDirection.Ascending };
}

/// <summary>
/// A multi-key sort for a <see cref="BzDataTable{TItem}"/> column: a primary key plus any number of
/// tie-breakers: <c>DataTableSort&lt;Person&gt;.By(p =&gt; p.LastName).ThenBy(p =&gt; p.FirstName)</c>.
/// The chain is the column's ascending order; the header flips the whole chain for descending.
/// </summary>
public sealed class DataTableSort<T>
{
    private readonly (Func<T, object?> Key, bool Descending)[] _steps;

    private DataTableSort((Func<T, object?> Key, bool Descending)[] steps) => _steps = steps;

    public static DataTableSort<T> By(Func<T, object?> keySelector) => new([(keySelector, false)]);

    public static DataTableSort<T> ByDescending(Func<T, object?> keySelector) => new([(keySelector, true)]);

    public DataTableSort<T> ThenBy(Func<T, object?> keySelector) => new([.. _steps, (keySelector, false)]);

    public DataTableSort<T> ThenByDescending(Func<T, object?> keySelector) => new([.. _steps, (keySelector, true)]);

    internal int Compare(T a, T b)
    {
        foreach (var (key, descending) in _steps)
        {
            var cmp = Comparer<object?>.Default.Compare(key(a), key(b));
            if (cmp != 0) return descending ? -cmp : cmp;
        }
        return 0;
    }
}

/// <summary>
/// The query a <see cref="BzDataTable{TItem}"/> sends its <see cref="DataTableItemsProvider{TItem}"/>:
/// the slice and the active sort and search to apply at the source. The token is cancelled when a
/// newer request supersedes this one.
/// </summary>
public sealed record DataTableRequest<TItem>(int StartIndex, int Count, SortState? Sort, string? Filter, CancellationToken CancellationToken);

/// <summary>One window of rows, plus the total across all pages after filtering (sizes the pager).</summary>
public sealed record DataTableResult<TItem>(IReadOnlyList<TItem> Items, int TotalCount);

/// <summary>Supplies a <see cref="BzDataTable{TItem}"/> with rows on demand: sorting, searching and paging happen at the source.</summary>
public delegate ValueTask<DataTableResult<TItem>> DataTableItemsProvider<TItem>(DataTableRequest<TItem> request);

/// <summary>What a table's <c>SelectionSummaryContent</c> receives: the selected rows among those in view.</summary>
public sealed class DataTableSelection
{
    internal DataTableSelection(int selected, int total)
    {
        Selected = selected;
        Total = total;
    }

    /// <summary>The selected rows among those in view.</summary>
    public int Selected { get; }

    /// <summary>The rows in view: every row the search leaves, or the current page's rows when paging.</summary>
    public int Total { get; }
}

/// <summary>
/// The state of one cell as the table knows it in .NET, handed to a column's <c>CellContent</c>.
/// The cursor is not part of it: it lives in the browser (moving it never calls .NET), and the cell
/// shows it to CSS instead (<c>data-active</c> on the cell, styled through <c>group/table-cell</c>).
/// </summary>
/// <param name="IsEditing">An edit is open on the cell's row.</param>
/// <param name="Error">Why the cell's last value was refused, or <see langword="null"/>.</param>
/// <param name="Pending">A save of the cell's value is still running.</param>
internal readonly record struct DataTableCellState(bool IsEditing, string? Error, bool Pending);

/// <summary>
/// What a <see cref="BzTemplateColumn{TItem}"/>'s <c>CellContent</c> receives: the row and the
/// cell's state. A cell of an editable table also carries <c>data-active</c> while it holds the
/// keyboard cursor and the class <c>group/table-cell</c>, so a template can follow the cursor in
/// CSS alone, for example <c>group-data-active/table-cell:underline</c>.
/// </summary>
public class DataTableCell<TItem>
{
    internal DataTableCell(TItem item, DataTableCellState state = default)
    {
        Item = item;
        IsEditing = state.IsEditing;
        Error = state.Error;
        Pending = state.Pending;
    }

    /// <summary>The row.</summary>
    public TItem Item { get; }

    /// <summary>
    /// An edit is open on the cell's row: one of its cells (Cell mode), the whole row (Row mode) or
    /// its form (Dialog and Drawer modes).
    /// </summary>
    public bool IsEditing { get; }

    /// <summary>Why the cell's last value was refused (a failed paste, a rejected save), or <see langword="null"/>.</summary>
    public string? Error { get; }

    /// <summary>A save of the cell's value is still running: <c>OnEdit</c> has not returned yet.</summary>
    public bool Pending { get; }
}

/// <summary>
/// What a <see cref="BzPropertyColumn{TItem, TProp}"/>'s <c>CellContent</c> receives: the row, the
/// property's value (and its text as the cell shows it), and the cell's state.
/// </summary>
public sealed class DataTableCell<TItem, TValue> : DataTableCell<TItem>
{
    private readonly Func<TValue, string> _format;

    internal DataTableCell(TItem item, DataTableCellState state, TValue value, Func<TValue, string> format)
        : base(item, state)
    {
        Value = value;
        _format = format;
    }

    /// <summary>The property's value for this row.</summary>
    public TValue Value { get; }

    /// <summary>The value as the column shows it by default: its <c>Format</c> applied in the current culture.</summary>
    public string Text => _format(Value);
}

/// <summary>The grid's view of a column, whichever way it was declared.</summary>
internal interface IGridColumn<TItem>
{
    string Key { get; }
    string? Title { get; }
    bool Sortable { get; }
    bool Searchable { get; }
    bool DefaultHidden { get; }
    string Align { get; }
    string? HeaderClass { get; }
    string? CellClass { get; }
    Slot? Header { get; }
    bool EdgeToEdge { get; }
    double? Width { get; }
    double? MinWidth { get; }
    double? MaxWidth { get; }
    bool Fill { get; }
    DataTablePin Pinned { get; }
    bool Resizable { get; }
    bool Reorderable { get; }

    /// <summary>
    /// Whether the column's cells hold controls that act on their row's edit (Save, Cancel): the
    /// keyboard grid treats them as part of that edit (<c>data-bz-edit-actions</c>).
    /// </summary>
    bool EditActions { get; }

    /// <summary>Whether the column only shows while rows edit as a whole (Row, Dialog and Drawer modes): the built-in edit actions column.</summary>
    bool RowEditsOnly { get; }

    /// <summary>Extra classes for the column's cells' frame (the edit actions column is as narrow as its buttons).</summary>
    string? FrameClass { get; }

    /// <summary>Whether the column's cell template shows the cell's state (a <c>CellContent</c>), so a state change builds it again.</summary>
    bool UsesCellState { get; }

    /// <summary>Renders the cell for one row, given the cell's state (what a <c>CellContent</c> template sees).</summary>
    Content RenderCell(TItem item, DataTableCellState state);
    int Compare(TItem a, TItem b);
    string? GetText(TItem item);

    /// <summary>The column's editing surface, or <see langword="null"/> when the column is read-only.</summary>
    IGridEditor<TItem>? Editor { get; }
}

/// <summary>
/// A column defined in data, for <see cref="BzDataTable{TItem}.Columns"/>. Set <see cref="SortBy"/> to
/// make it sortable and <see cref="Text"/> to include it in search.
/// </summary>
public sealed class DataTableColumn<TItem>
{
    /// <summary>Header label and visibility-menu label.</summary>
    public string? Title { get; set; }

    /// <summary>Stable id for sort and visibility state. Defaults to <see cref="Title"/>.</summary>
    public string? Key { get; set; }

    /// <summary>Renders the cell for a row.</summary>
    public Slot<TItem> Cell { get; set; } = new(_ => Spread());

    /// <summary>Custom header content; when unset the <see cref="Title"/> text is rendered.</summary>
    public Slot? Header { get; set; }

    public Func<TItem, object?>? SortBy { get; set; }

    /// <summary>A multi-key sort; overrides <see cref="SortBy"/>.</summary>
    public DataTableSort<TItem>? Sort { get; set; }

    public Func<TItem, string?>? Text { get; set; }

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>.</summary>
    public string Align { get; set; } = "start";

    /// <summary>Start the column hidden (the visibility menu shows it again).</summary>
    public bool Hidden { get; set; }

    public string? HeaderClass { get; set; }

    public string? CellClass { get; set; }

    /// <summary>Drop the cells' padding, so the content spans each cell edge to edge.</summary>
    public bool EdgeToEdge { get; set; }

    /// <summary>The starting width in pixels; unset, the column sizes to its content (or fills, see <see cref="Fill"/>).</summary>
    public double? Width { get; set; }

    /// <summary>The narrowest the column gets, in pixels (a user's resize included).</summary>
    public double? MinWidth { get; set; }

    /// <summary>The widest the column gets, in pixels (a user's resize included).</summary>
    public double? MaxWidth { get; set; }

    /// <summary>Takes the room the other columns leave in the row, kept between <see cref="MinWidth"/> and <see cref="MaxWidth"/>.</summary>
    public bool Fill { get; set; }

    /// <summary>Keeps the column at the start or end edge while the rows scroll sideways.</summary>
    public DataTablePin Pinned { get; set; }

    /// <summary>Whether a user can resize the column when the table's <c>ResizableColumns</c> is on. Defaults to <see langword="true"/>.</summary>
    public bool Resizable { get; set; } = true;

    /// <summary>Whether a user can move the column when the table's <c>ReorderableColumns</c> is on. Defaults to <see langword="true"/>.</summary>
    public bool Reorderable { get; set; } = true;
}

internal sealed class DataTableColumnAdapter<TItem>(DataTableColumn<TItem> def, int ordinal) : IGridColumn<TItem>
{
    public string Key => !string.IsNullOrEmpty(def.Key) ? def.Key! : def.Title ?? $"col-{ordinal}";
    public string? Title => def.Title;
    public bool Sortable => def.Sort is not null || def.SortBy is not null;
    public bool Searchable => def.Text is not null;
    public bool DefaultHidden => def.Hidden;
    public string Align => def.Align;
    public string? HeaderClass => def.HeaderClass;
    public string? CellClass => def.CellClass;
    public Slot? Header => def.Header;
    public bool EdgeToEdge => def.EdgeToEdge;
    public double? Width => def.Width;
    public double? MinWidth => def.MinWidth;
    public double? MaxWidth => def.MaxWidth;
    public bool Fill => def.Fill;
    public DataTablePin Pinned => def.Pinned;
    public bool Resizable => def.Resizable;
    public bool Reorderable => def.Reorderable;
    public bool EditActions => false;
    public bool RowEditsOnly => false;
    public string? FrameClass => null;
    public bool UsesCellState => false;
    public IGridEditor<TItem>? Editor => null;
    public Content RenderCell(TItem item, DataTableCellState state) => def.Cell.With(item);
    public string? GetText(TItem item) => def.Text?.Invoke(item);

    public int Compare(TItem a, TItem b) =>
        def.Sort is { } sort ? sort.Compare(a, b)
        : def.SortBy is { } by ? Comparer<object?>.Default.Compare(by(a), by(b))
        : 0;
}

/// <summary>
/// A column of a <see cref="BzDataTable{TItem}"/>, declared in <see cref="BzDataTable{TItem}.ChildColumns"/>.
/// It renders nothing itself: the table reads it to build the header and the cells.
/// </summary>
public abstract class BzColumnBase<TItem> : IGridColumn<TItem>
{
    /// <summary>Header label and column-visibility-menu label.</summary>
    public string? Title { get; set; }

    /// <summary>Stable id for this column's sort and visibility state. Defaults to the title.</summary>
    public string? ColumnKey { get; set; }

    /// <summary>Offer a sort toggle on the header (needs a comparison: a property, a SortBy or a Sort).</summary>
    public bool Sortable { get; set; }

    /// <summary>A multi-key sort; overrides the column's single-key sort.</summary>
    public DataTableSort<TItem>? Sort { get; set; }

    /// <summary>Whether the column starts visible. Defaults to <see langword="true"/>.</summary>
    public bool Visible { get; set; } = true;

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>.</summary>
    public string Align { get; set; } = "start";

    public string? HeaderClass { get; set; }

    public string? CellClass { get; set; }

    /// <summary>Custom header content; when unset the <see cref="Title"/> text is rendered.</summary>
    public Slot? HeaderContent { get; set; }

    /// <summary>Drop the cells' padding, so the content spans each cell edge to edge (it then pads itself).</summary>
    public bool EdgeToEdge { get; set; }

    /// <summary>
    /// The starting width in pixels. Unset, the column sizes to its content, or takes the room left
    /// in the row with <see cref="Fill"/>. A width the user drags to (see the table's
    /// <c>ResizableColumns</c> and <c>ColumnWidths</c>) replaces it.
    /// </summary>
    public double? Width { get; set; }

    /// <summary>The narrowest the column gets, in pixels (a user's resize included).</summary>
    public double? MinWidth { get; set; }

    /// <summary>The widest the column gets, in pixels (a user's resize included).</summary>
    public double? MaxWidth { get; set; }

    /// <summary>
    /// Takes the room the other columns leave in the row (shared between the Fill columns), kept
    /// between <see cref="MinWidth"/> and <see cref="MaxWidth"/>. The other columns then keep
    /// their own widths instead of stretching.
    /// </summary>
    public bool Fill { get; set; }

    /// <summary>
    /// Keeps the column at the start or the end edge while the rows scroll sideways (start and end
    /// flip in a right-to-left page). Pinned columns sit before (or after) the others.
    /// </summary>
    public DataTablePin Pinned { get; set; }

    /// <summary>Whether a user can resize this column when the table's <c>ResizableColumns</c> is on. Defaults to <see langword="true"/>.</summary>
    public bool Resizable { get; set; } = true;

    /// <summary>
    /// Whether a user can move this column when the table's <c>ReorderableColumns</c> is on.
    /// Defaults to <see langword="true"/>; off, the column stays in its place.
    /// </summary>
    public bool Reorderable { get; set; } = true;

    private string? _fallbackKey;

    /// <summary>The table the column belongs to, set as the table builds.</summary>
    internal BzDataTable<TItem>? Grid { get; set; }

    string IGridColumn<TItem>.Key =>
        !string.IsNullOrEmpty(ColumnKey) ? ColumnKey! : Title ?? FallbackKey ?? (_fallbackKey ??= "col-" + Guid.NewGuid().ToString("N").Substring(0, 8));
    string? IGridColumn<TItem>.Title => Title;
    bool IGridColumn<TItem>.Sortable => Sortable && (Sort is not null || CanSort);
    bool IGridColumn<TItem>.Searchable => HasText;
    bool IGridColumn<TItem>.DefaultHidden => !Visible;
    string IGridColumn<TItem>.Align => Align;
    string? IGridColumn<TItem>.HeaderClass => HeaderClass;
    string? IGridColumn<TItem>.CellClass => CellClass;
    Slot? IGridColumn<TItem>.Header => HeaderFragment;
    bool IGridColumn<TItem>.EdgeToEdge => EdgeToEdge;
    double? IGridColumn<TItem>.Width => Width;
    double? IGridColumn<TItem>.MinWidth => MinWidth;
    double? IGridColumn<TItem>.MaxWidth => MaxWidth;
    bool IGridColumn<TItem>.Fill => Fill;
    DataTablePin IGridColumn<TItem>.Pinned => Pinned;
    bool IGridColumn<TItem>.Resizable => Resizable;
    bool IGridColumn<TItem>.Reorderable => Reorderable;
    bool IGridColumn<TItem>.EditActions => HoldsEditActions;
    bool IGridColumn<TItem>.RowEditsOnly => RowEditsOnly;
    string? IGridColumn<TItem>.FrameClass => FrameClass;
    bool IGridColumn<TItem>.UsesCellState => UsesCellState;
    IGridEditor<TItem>? IGridColumn<TItem>.Editor => GridEditor;
    Content IGridColumn<TItem>.RenderCell(TItem item, DataTableCellState state) => RenderCell(item, state);
    int IGridColumn<TItem>.Compare(TItem a, TItem b) => Sort is { } sort ? sort.Compare(a, b) : CanSort ? CompareCore(a, b) : 0;
    string? IGridColumn<TItem>.GetText(TItem item) => GetTextCore(item);

    /// <summary>The column's editing surface, when it edits.</summary>
    internal virtual IGridEditor<TItem>? GridEditor => null;

    /// <summary>Whether the column's controls act on their row's edit.</summary>
    internal virtual bool HoldsEditActions => false;

    /// <summary>Whether the column only shows while rows edit as a whole.</summary>
    internal virtual bool RowEditsOnly => false;

    /// <summary>Extra classes for the cells' frame.</summary>
    internal virtual string? FrameClass => null;

    /// <summary>Whether the cell template shows the cell's state.</summary>
    internal virtual bool UsesCellState => false;

    /// <summary>The key used when the column has neither a ColumnKey nor a Title.</summary>
    internal virtual string? FallbackKey => null;

    /// <summary>The header's content, or <see langword="null"/> for the title.</summary>
    internal virtual Slot? HeaderFragment => HeaderContent;

    private protected abstract Content RenderCell(TItem item, DataTableCellState state);
    private protected abstract bool CanSort { get; }
    private protected abstract int CompareCore(TItem a, TItem b);
    private protected abstract string? GetTextCore(TItem item);
    private protected abstract bool HasText { get; }
}

/// <summary>
/// A free-form column: the cell is whatever <see cref="ChildContent"/> renders for the row. Give
/// <see cref="SortBy"/> (and Sortable) to sort it and <see cref="Text"/> to search it.
/// <see cref="CellContent"/> also sees the cell's state (<c>IsEditing</c>, <c>Error</c>,
/// <c>Pending</c>). <see cref="EditActions"/> makes the column's controls part of their row's edit:
/// your own Edit / Save / Cancel buttons calling the table's BeginEditAsync, CommitEditAsync and
/// CancelEditAsync.
/// </summary>
public sealed class BzTemplateColumn<TItem> : BzColumnBase<TItem>
{
    /// <summary>The cell content for a row.</summary>
    public Slot<TItem>? ChildContent { get; set; }

    /// <summary>The cell content with the cell as its argument; takes the place of <see cref="ChildContent"/>.</summary>
    public Slot<DataTableCell<TItem>>? CellContent { get; set; }

    public Func<TItem, object?>? SortBy { get; set; }

    public Func<TItem, string?>? Text { get; set; }

    /// <summary>
    /// The column holds controls that act on their row's edit, such as your own Edit, Save and Cancel
    /// buttons: in an editable table a press on one keeps the row's editors open until its click runs,
    /// and Tab from the row's last editor reaches them (<c>data-bz-edit-actions</c> on the cells).
    /// </summary>
    public bool EditActions { get; set; }

    internal override bool HoldsEditActions => EditActions;

    internal override bool UsesCellState => CellContent is not null;

    private protected override Content RenderCell(TItem item, DataTableCellState state) =>
        CellContent is { } content ? content.With(new DataTableCell<TItem>(item, state))
        : ChildContent is { } child ? child.With(item)
        : Spread();

    private protected override bool CanSort => SortBy is not null;

    private protected override int CompareCore(TItem a, TItem b) =>
        SortBy is { } by ? Comparer<object?>.Default.Compare(by(a), by(b)) : 0;

    private protected override string? GetTextCore(TItem item) => Text?.Invoke(item);

    private protected override bool HasText => Text is not null;
}

/// <summary>
/// A column bound to a value of the row. Sorting and search use the value; the cell renders it
/// (with <see cref="Format"/>), or <see cref="ChildContent"/>.
/// <see cref="Editable"/> makes the cell editable in the table's <c>EditMode</c> with a control
/// picked from the value's type: a text box, a number field, a pick list (an enum, or
/// <see cref="Options"/>), a checkbox, a date or a time field. <see cref="Editor"/> picks another
/// control where it fits (a Switch for a bool, say); <see cref="EditorContent"/> swaps in any
/// control. Values parse in the current culture, pass <see cref="Validate"/>, then go through the
/// <see cref="Setter"/> (without one, the table's <c>OnEdit</c> applies the change).
/// </summary>
public sealed class BzPropertyColumn<TItem, TProp> : BzColumnBase<TItem>
{
    /// <summary>The bound value, e.g. <c>p =&gt; p.Name</c>. Drives the cell, sorting and search.</summary>
    public Func<TItem, TProp>? Property { get; set; }

    /// <summary>A format string for <see cref="IFormattable"/> values (e.g. <c>"C"</c>, <c>"yyyy-MM-dd"</c>).</summary>
    public string? Format { get; set; }

    /// <summary>
    /// Custom cell content; when unset the formatted value is rendered. The column keeps its sort,
    /// search and editor: an editable column shows the template while the cell is idle, and a bool
    /// column shows it instead of its checkbox.
    /// </summary>
    public Slot<TItem>? ChildContent { get; set; }

    /// <summary>
    /// Custom cell content with the row, the value and its text, and the cell's state
    /// (<c>IsEditing</c>, <c>Error</c>, <c>Pending</c>); takes the place of <see cref="ChildContent"/>.
    /// </summary>
    public Slot<DataTableCell<TItem, TProp>>? CellContent { get; set; }

    /// <summary>
    /// Lets the table edit this column (see <c>EditMode</c> on the table) with the control
    /// <see cref="Editor"/> names: by default a text box for text and ids, a number field for
    /// numbers, a pick list for an enum, a checkbox for a bool, a date field for a <c>DateTime</c>
    /// and a time field for a <c>TimeSpan</c>. Other types need an <see cref="EditorContent"/>.
    /// </summary>
    public bool Editable { get; set; }

    /// <summary>
    /// Writes a committed value to the row, e.g. <c>(p, v) =&gt; p.Name = v</c>: the port's stand-in
    /// for upstream's setter compiled from the property expression. Without one (a record, an
    /// <c>init</c> property) the table's <c>OnEdit</c> must apply the change.
    /// </summary>
    public Action<TItem, TProp>? Setter { get; set; }

    /// <summary>
    /// The control an <see cref="Editable"/> column edits with, in its cells, an open row and the
    /// dialog. <see cref="DataTableEditor.Auto"/> (the default) picks it from the value's type;
    /// name another where it fits the type, for example <see cref="DataTableEditor.Switch"/> for a
    /// bool, or <see cref="DataTableEditor.Text"/> to type a number as plain text.
    /// </summary>
    public DataTableEditor Editor { get; set; }

    /// <summary>
    /// The values a pick list offers, for a column of any type: setting it makes the editor a
    /// <see cref="DataTableEditor.Select"/>. Each option reads as its cell does (the
    /// <see cref="Format"/>, or the value's text), and a typed or pasted value must match one.
    /// </summary>
    public IEnumerable<TProp>? Options { get; set; }

    /// <summary>
    /// The label of the blank option a nullable enum's pick list starts with, which empties the
    /// cell. Defaults to "None".
    /// </summary>
    public string NoneLabel { get; set; } = "None";

    /// <summary>
    /// Your own editor control for this column, replacing the built-in one. Start it from
    /// <c>context.Value</c>, write changes back to it, and spread <c>context.Attributes</c> onto it;
    /// a pick-style control can commit as soon as it changes with <c>context.Commit()</c>. Used in
    /// the cell, the row and the form editors alike (<c>context.InDialog</c> tells them apart).
    /// </summary>
    public Slot<DataTableCellEditor<TItem, TProp>>? EditorContent { get; set; }

    /// <summary>
    /// A rule the new value must pass before it is committed: return an error message, or
    /// <see langword="null"/> when the value is fine.
    /// </summary>
    public Func<TProp, string?>? Validate { get; set; }

    private PropertyEditor? _editor;
    private DataTableEditor _kind;
    private DataTableEditorOption<TProp>[] _options = [];

    internal override IGridEditor<TItem>? GridEditor => Editable && Property is not null ? _editor ??= Resolve() : null;

    internal override bool UsesCellState => CellContent is not null;

    private protected override Content RenderCell(TItem item, DataTableCellState state)
    {
        if (CellContent is { } content && Property is { } property)
            return content.With(new DataTableCell<TItem, TProp>(item, state, property(item), FormatOne));
        return ChildContent is { } child ? child.With(item) : Text(FormatValue(item));
    }

    private protected override bool CanSort => Property is not null;

    private protected override int CompareCore(TItem a, TItem b) =>
        Property is { } p ? Comparer<TProp>.Default.Compare(p(a), p(b)) : 0;

    private protected override string? GetTextCore(TItem item) => Property is null ? null : FormatValue(item);

    private protected override bool HasText => Property is not null;

    private string FormatValue(TItem item) => Property is { } p ? FormatOne(p(item)) : string.Empty;

    private string FormatOne(TProp value)
    {
        if (value is null) return string.Empty;
        return !string.IsNullOrEmpty(Format) && value is IFormattable formattable
            ? formattable.ToString(Format, CultureInfo.CurrentCulture)
            : value.ToString() ?? string.Empty;
    }

    // MARK: the editor: which control, and the options of a pick list

    // Resolved once, the first time the table asks (a column is configuration: it does not change
    // after the table builds). A misconfigured column throws here, as the table builds.
    private PropertyEditor Resolve()
    {
        _kind = ResolveKind();
        _options = BuildOptions();
        if (_kind == DataTableEditor.Auto && EditorContent is null)
            throw new InvalidOperationException(
                $"The {Title ?? "property"} column is Editable, but a {CellText<TProp>.Type.Name} value has no built-in editor. Give the column an EditorContent.");
        return new PropertyEditor(this);
    }

    private DataTableEditor ResolveKind()
    {
        if (Editor == DataTableEditor.Auto) return Infer();
        if (!Fits(Editor))
            throw new InvalidOperationException(
                $"The {Title ?? "property"} column's Editor is {Editor}, which does not fit a {CellText<TProp>.Type.Name} value. {FitHint(Editor)}");
        return Editor;
    }

    private DataTableEditor Infer()
    {
        var type = CellText<TProp>.Type;
        if (Options is not null) return DataTableEditor.Select;
        if (type == typeof(bool)) return DataTableEditor.Checkbox;
        if (IsPlainEnum) return DataTableEditor.Select;
        if (IsNumber) return DataTableEditor.Number;
        if (type == typeof(DateTime)) return DataTableEditor.Date;
        if (type == typeof(TimeSpan)) return DataTableEditor.Time;
        return CellText<TProp>.Kind == CellEditorKind.None ? DataTableEditor.Auto : DataTableEditor.Text;
    }

    private bool Fits(DataTableEditor editor) => editor switch
    {
        DataTableEditor.Text => CellText<TProp>.Kind != CellEditorKind.None,
        DataTableEditor.Number => IsNumber,
        DataTableEditor.Select => Options is not null || IsPlainEnum,
        DataTableEditor.Checkbox or DataTableEditor.Switch => CellText<TProp>.Type == typeof(bool),
        DataTableEditor.Date => CellText<TProp>.Type == typeof(DateTime),
        DataTableEditor.Time => CellText<TProp>.Type == typeof(TimeSpan),
        _ => true,
    };

    private static string FitHint(DataTableEditor editor) => editor switch
    {
        DataTableEditor.Text => "A text box needs a value that parses from text: text, numbers, dates, times or ids.",
        DataTableEditor.Number => "A number field takes int, long, short, float, double or decimal.",
        DataTableEditor.Select => "A pick list takes an enum, or any type given Options.",
        DataTableEditor.Checkbox or DataTableEditor.Switch => "It takes a bool.",
        DataTableEditor.Date => "A date field takes DateTime.",
        DataTableEditor.Time => "A time field takes TimeSpan.",
        _ => "",
    };

    // GetTypeCode reports an enum as its underlying integer type: rule enums out first.
    private static bool IsNumber =>
        !CellText<TProp>.Type.IsEnum && System.Type.GetTypeCode(CellText<TProp>.Type) is TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64
            or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

    private static bool IsPlainEnum =>
        CellText<TProp>.Type.IsEnum && !CellText<TProp>.Type.IsDefined(typeof(FlagsAttribute), inherit: false);

    // A pick list's options: the Options given (keyed by position), or an enum's names (a nullable
    // enum leads with a blank one).
    private DataTableEditorOption<TProp>[] BuildOptions()
    {
        if (_kind != DataTableEditor.Select) return [];
        var options = new List<DataTableEditorOption<TProp>>();
        if (Options is { } given)
        {
            foreach (var value in given)
                options.Add(new(options.Count.ToString(CultureInfo.InvariantCulture), FormatOne(value), value));
            return options.ToArray();
        }
        foreach (var choice in CellText<TProp>.Choices())
        {
            if (choice.Length == 0)
                options.Add(new(string.Empty, string.Empty, default!));
            else if (CellText<TProp>.TryParse(choice, out var value, out _, choice))
                options.Add(new(choice, choice, value));
        }
        return options.ToArray();
    }

    // The table's boxed view of this column's value. Reads Validate and EditorContent live.
    private sealed class PropertyEditor(BzPropertyColumn<TItem, TProp> column) : IGridEditor<TItem>
    {
        public DataTableEditor Kind => column._kind;
        public bool HasTemplate => column.EditorContent is not null;
        public bool HasDisplayTemplate => column.ChildContent is not null || column.CellContent is not null;
        public bool CanWrite => column.Setter is not null;
        public Type ValueType => typeof(TProp);
        public bool AllowsNull => !typeof(TProp).IsValueType || CellText<TProp>.AllowsNull;

        public object? Read(TItem item) => column.Property!(item);

        public string Format(object? value) => value is TProp typed ? CellText<TProp>.Format(typed) : string.Empty;

        public bool TryParse(string? text, string displayName, Func<CellParseError, string>? messages, out object? value,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out string? error)
        {
            // A pick list over Options takes one of its options, matched by label.
            if (column.Options is not null && column._kind == DataTableEditor.Select)
            {
                if (TryMatchOption(text ?? string.Empty, prefix: false, out value))
                {
                    error = null;
                    return true;
                }
                error = new CellParseError(CellParseErrorKind.Choice, displayName, column._options.Select(o => o.Label).ToArray())
                    .Describe(messages);
                return false;
            }

            var ok = CellText<TProp>.TryParse(text, out var parsed, out error, displayName, messages: messages);
            value = parsed;
            return ok;
        }

        public bool TryMatchOption(string text, bool prefix, out object? value)
        {
            var wanted = text.Trim();
            foreach (var option in column._options)
            {
                if (!string.Equals(option.Label, wanted, StringComparison.CurrentCultureIgnoreCase)) continue;
                value = option.Value;
                return true;
            }
            if (prefix && wanted.Length > 0)
            {
                foreach (var option in column._options)
                {
                    if (!option.Label.StartsWith(wanted, StringComparison.CurrentCultureIgnoreCase)) continue;
                    value = option.Value;
                    return true;
                }
            }
            value = null;
            return false;
        }

        public string? Validate(TItem item, object? value, string displayName) => column.Validate?.Invoke(Unbox(value));

        public void Write(TItem item, object? value) => column.Setter!(item, Unbox(value));

        public bool TryGetClearValue(out object? value)
        {
            var ok = CellText<TProp>.TryGetClearValue(out var cleared);
            value = cleared;
            return ok;
        }

        public bool ValuesEqual(object? a, object? b) => CellText<TProp>.ValuesEqual(Unbox(a), Unbox(b));

        public Node RenderControl(DataTableEditorRequest request) =>
            DataTableEditorHost<TProp>.Render(request, column._kind, column._options, CellText<TProp>.InputMode, column.NoneLabel);

        public Node RenderTemplate(
            TItem item,
            string columnKey,
            string? title,
            string? error,
            bool inDialog,
            DataTableEditActivation activation,
            Content[] attributes,
            Func<object?> read,
            Action<object?> write,
            Func<Task> commit,
            Func<Task> cancel)
        {
            var context = new DataTableCellEditor<TItem, TProp>(
                item, columnKey, title, error, inDialog, activation, attributes,
                () => Unbox(read()), value => write(value), commit, cancel);
            return Contents.Of([], new Slot(() => column.EditorContent!.With(context)));
        }

        private static TProp Unbox(object? value) => value is TProp typed ? typed : default!;
    }
}

/// <summary>
/// A data grid on the styled Table parts: single-column sorting (a header click cycles ascending,
/// descending, off), a search across the searchable columns, a column-visibility menu, row
/// selection, paging, a server-side <see cref="ItemsProvider"/>, and window virtualization with no
/// height restriction (<see cref="Virtualize"/>: the body renders only the rows in view while the
/// page itself scrolls, or the box when <see cref="MaxHeight"/> is set).
/// </summary>
public sealed partial class BzDataTable<TItem> : Component
{
    /// <summary>The rows, in natural order (live). Not used with <see cref="ItemsProvider"/>.</summary>
    public Prop<IReadOnlyList<TItem>> Items { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Fetches rows at the source instead: sorting, searching and paging happen there.</summary>
    public DataTableItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>Columns defined as data, drawn before <see cref="ChildColumns"/>.</summary>
    public IReadOnlyList<DataTableColumn<TItem>>? Columns { get; set; }

    /// <summary>The column components (<see cref="BzPropertyColumn{TItem, TProp}"/>, <see cref="BzTemplateColumn{TItem}"/>), in order.</summary>
    public IReadOnlyList<BzColumnBase<TItem>>? ChildColumns { get; set; }

    public Signal<SortState?>? Sort { get; set; }

    public SortState? DefaultSort { get; set; }

    public Action<SortState?>? OnSortChange { get; set; }

    /// <summary>Shows the search box in the toolbar.</summary>
    public bool Searchable { get; set; }

    public string SearchPlaceholder { get; set; } = "Search...";

    /// <summary>Search only the column with this key, instead of every searchable column.</summary>
    public string? SearchColumn { get; set; }

    public Signal<string?>? Search { get; set; }

    public string? DefaultSearch { get; set; }

    public Action<string?>? OnSearchChange { get; set; }

    /// <summary>Shows the column-visibility menu in the toolbar.</summary>
    public bool ColumnToggle { get; set; }

    public string ColumnToggleLabel { get; set; } = "Columns";

    /// <summary>A checkbox column, a select-all header and a selection summary.</summary>
    public bool Selectable { get; set; }

    public Signal<IReadOnlyCollection<TItem>>? SelectedItems { get; set; }

    public Action<IReadOnlyCollection<TItem>>? OnSelectedItemsChange { get; set; }

    /// <summary>Identifies a row for selection when the items are not the same objects from one list to the next.</summary>
    public Func<TItem, object>? RowKey { get; set; }

    public bool ShowSelectionSummary { get; set; } = true;

    /// <summary>The summary's words: by default "N of M row(s) selected.".</summary>
    public Slot<DataTableSelection>? SelectionSummaryContent { get; set; }

    public string SelectAllAriaLabel { get; set; } = "Select all rows";

    public string SelectRowAriaLabel { get; set; } = "Select row";

    /// <summary>Render only the rows in view. Paging and virtualizing are alternatives: a paged table renders its page.</summary>
    public bool Virtualize { get; set; }

    /// <summary>Row height in pixels (exact, or the estimate with <see cref="DynamicRowHeight"/>). Defaults to 48.</summary>
    public double ItemSize { get; set; } = 48;

    public bool DynamicRowHeight { get; set; }

    public int Overscan { get; set; } = 6;

    /// <summary>Keeps the header row in view while the rows scroll.</summary>
    public bool StickyHeader { get; set; }

    /// <summary>A CSS length: the table scrolls inside a box this tall (and virtualizes against it).</summary>
    public string? MaxHeight { get; set; }

    public string ContainerAriaLabel { get; set; } = "Table";

    /// <summary>Rows per page; 0 (the default) does not page.</summary>
    public int PageSize { get; set; }

    /// <summary>The current page, 1-based.</summary>
    public Signal<int>? Page { get; set; }

    public int DefaultPage { get; set; } = 1;

    public Action<int>? OnPageChange { get; set; }

    public string PaginationAriaLabel { get; set; } = "pagination";

    public string PaginationPreviousLabel { get; set; } = "Previous";

    public string PaginationPreviousAriaLabel { get; set; } = "Go to previous page";

    public string PaginationNextLabel { get; set; } = "Next";

    public string PaginationNextAriaLabel { get; set; } = "Go to next page";

    public string PaginationEllipsisAriaLabel { get; set; } = "More pages";

    public Func<int, string>? PaginationPageAriaLabel { get; set; }

    /// <summary>Extra toolbar content, before the column menu.</summary>
    public Slot? Toolbar { get; set; }

    public Slot? FooterContent { get; set; }

    public Slot? Caption { get; set; }

    /// <summary>Shown in place of the rows when there are none. Defaults to "No results.".</summary>
    public Slot? EmptyContent { get; set; }

    /// <summary>Shown while an <see cref="ItemsProvider"/> loads with no rows yet; skeleton rows by default.</summary>
    public Slot? LoadingContent { get; set; }

    /// <summary>A click anywhere on a row outside its controls.</summary>
    public Action<TItem>? OnRowClick { get; set; }

    public Func<TItem, string?>? RowClass { get; set; }

    private static readonly string[] SkeletonWidths = ["w-3/5", "w-4/5", "w-1/2", "w-2/3"];
    private static readonly string SelectCellClasses = Tw.Merge("bz-table-cell", "bz-table-select-cell");

    private List<IGridColumn<TItem>> _columns = [];
    private Controllable<SortState?> _sort = null!;
    private Controllable<string?> _filter = null!;
    private Controllable<int> _page = null!;
    private Controllable<IReadOnlyCollection<TItem>> _selected = null!;
    private IEqualityComparer<TItem> _rowComparer = EqualityComparer<TItem>.Default;
    private readonly Signal<HashSet<string>> _hidden = new([]);
    private Computed<HashSet<TItem>> _selectedSet = null!;
    private Computed<IReadOnlyList<TItem>> _view = null!;
    private Computed<IReadOnlyList<TItem>> _rendered = null!;
    private Computed<List<IGridColumn<TItem>>> _visible = null!;
    private Computed<int> _pageCount = null!;
    private Computed<int> _currentPage = null!;

    // Server-driven state.
    private readonly Signal<IReadOnlyList<TItem>> _serverRows = new(Array.Empty<TItem>());
    private readonly Signal<int> _totalCount = new(0);
    private readonly Signal<bool> _loading = new(false);
    private string? _lastLoadKey;
    private CancellationTokenSource? _loadCts;

    private IBzScriptHandle? _rowClicks;

    private bool Paged => PageSize > 0;

    private bool ServerDriven => ItemsProvider is not null;

    private bool Scrollable => !string.IsNullOrEmpty(MaxHeight);

    private bool RowsClickable => Selectable || OnRowClick is not null;

    private bool ShowToolbar => Searchable || ColumnToggle || Toolbar is not null;

    /// <summary>The rows in view, in order: the filtered and sorted rows (or the provider's), before paging.</summary>
    internal IReadOnlyList<TItem> View => _view.Value;

    protected override Node Build()
    {
        _rowComparer = RowKey is { } key ? new KeyComparer(key) : EqualityComparer<TItem>.Default;
        _columns = [];
        if (Columns is { Count: > 0 })
        {
            for (var i = 0; i < Columns.Count; i++) _columns.Add(new DataTableColumnAdapter<TItem>(Columns[i], i));
        }
        if (ChildColumns is not null)
        {
            foreach (var column in ChildColumns) column.Grid = this;
            _columns.AddRange(ChildColumns);
        }
        // Whether any column edits, settled once: a misconfigured editable column throws here.
        _editing = _columns.Exists(c => c.Editor is not null);
        _hidden.Value = new HashSet<string>(_columns.Where(c => c.DefaultHidden).Select(c => c.Key));
        SetUpColumns();

        _sort = new Controllable<SortState?>(Sort, DefaultSort, OnSortChange);
        _filter = new Controllable<string?>(Search, DefaultSearch, OnSearchChange);
        _page = new Controllable<int>(Page, DefaultPage, OnPageChange);
        _selected = new Controllable<IReadOnlyCollection<TItem>>(SelectedItems, Array.Empty<TItem>(), OnSelectedItemsChange);
        _selectedSet = new Computed<HashSet<TItem>>(() => new HashSet<TItem>(_selected.Value ?? Array.Empty<TItem>(), _rowComparer));
        _visible = new Computed<List<IGridColumn<TItem>>>(() =>
        {
            var hidden = _hidden.Value;
            // An edit actions column (BzEditActionsColumn) shows while rows edit as a whole: Row,
            // Dialog and Drawer modes, with something to edit.
            var rowEdits = EditMode != DataTableEditMode.Cell && _editing;
            return _arranged.Value.Where(c => !hidden.Contains(c.Key) && (rowEdits || !c.RowEditsOnly)).ToList();
        });

        var items = Items;
        _view = new Computed<IReadOnlyList<TItem>>(() =>
        {
            if (ServerDriven) return _serverRows.Value;
            var (source, query, sort) = (items.Value, _filter.Value, _sort.Value);
            // While OnEdit runs, the parent's new list keeps the rows where they are (BzDataTable.Editing.cs).
            var view = KeepOrder(source) ?? Pipeline(source, query, sort);
            _heldView = view;
            return view;
        });
        _pageCount = new Computed<int>(() =>
        {
            var total = ServerDriven ? _totalCount.Value : _view.Value.Count;
            return Paged && total > 0 ? (int)Math.Ceiling((double)total / PageSize) : 1;
        });
        _currentPage = new Computed<int>(() =>
        {
            var page = _page.Value < 1 ? 1 : _page.Value;
            return ServerDriven ? page : Math.Min(page, _pageCount.Value);
        });
        _rendered = new Computed<IReadOnlyList<TItem>>(() =>
        {
            var view = _view.Value;
            if (!Paged || ServerDriven) return view;
            var start = (_currentPage.Value - 1) * PageSize;
            return start >= view.Count ? Array.Empty<TItem>() : view.Skip(start).Take(PageSize).ToList();
        });

        if (ServerDriven)
        {
            // Fetch whenever the request changes: the page, the sort or the search.
            _ = new Effect(() =>
            {
                var start = Paged ? (_currentPage.Value - 1) * PageSize : 0;
                var count = Paged ? PageSize : int.MaxValue;
                var sort = _sort.Value;
                var filter = _filter.Value;
                _ = LoadAsync(start, count, sort, filter);
            });
        }

        var scrollId = Scrollable || Virtualize ? UseId("bz-dt-scroll") : null;
        var editing = _editing;
        if (editing) _gridId = UseId("bz-dt-grid");

        var root = Div(
            Attr("data-slot", "data-table"),
            Primitive.Splat(Attributes, "bz-data-table"),
            ShowToolbar ? RenderToolbar() : Spread(),
            new BzTable
            {
                ContainerClass = Scrollable ? "bz-table-container-scroll" : Virtualize ? "bz-table-container-virtual" : null,
                ContainerId = Scrollable ? scrollId : null,
                ContainerStyle = Scrollable ? $"max-height:{MaxHeight}" : null,
                // An editable table is a keyboard grid: its cells are the tab stop (ts/dataTable.ts
                // roves it), so the scroll container stops being one.
                ContainerFocusable = (Scrollable || Virtualize) && !editing,
                ContainerAriaLabel = ContainerAriaLabel,
                Attributes = editing ? GridAttributes() : [],
                ChildContent = new Slot(() => new Content[]
                {
                    Caption is null ? Spread() : new BzTableCaption { ChildContent = Caption },
                    RenderColumnGroup(),
                    RenderHeaderRow(),
                    Virtualize && !Paged ? RenderVirtualBody(scrollId!) : RenderBody(),
                    FooterContent is null ? Spread() : new BzTableFooter { ChildContent = FooterContent },
                }),
            },
            Paged
                ? When(() => _pageCount.Value > 1, () => Div(Class("bz-data-table-pagination flex justify-end pt-4"), RenderPagination()))
                : Spread(),
            Selectable && ShowSelectionSummary ? RenderSelectionSummary() : Spread(),
            // Edit outcomes for screen readers: a rejected value, a failed save. Always rendered, so
            // the region exists before its text changes.
            editing ? Div(Class("bz-data-table-live"), Attr("role", "status"), Attr("aria-live", "polite"), Text(() => _liveMessage.Value ?? "")) : Spread(),
            editing && EditMode == DataTableEditMode.Dialog ? RenderEditDialog() : Spread(),
            editing && EditMode == DataTableEditMode.Drawer ? RenderEditDrawer() : Spread());

        MountColumns(root);
        MountGrid(root);
        var scripts = BzScripts.Current;
        if (RowsClickable)
        {
            OnMount(() => _rowClicks = scripts.Create("dataTable", "createRowClicks", new BzArgs()
                .Element(root)
                .Ref(new BzCallbacks((method, args) =>
                {
                    if (method == "HandleRowClick") HandleRowClick(args[0].AsInt());
                }))));
        }
        OnCleanup(() =>
        {
            _rowClicks?.Dispose();
            _rowClicks = null;
            _loadCts?.Cancel();
        });
        return root;
    }

    // MARK: the pipeline: filter, then sort

    private IReadOnlyList<TItem> Pipeline(IReadOnlyList<TItem>? source, string? query, SortState? sort)
    {
        IEnumerable<TItem> rows = source ?? Array.Empty<TItem>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var targets = (string.IsNullOrEmpty(SearchColumn)
                ? _columns.Where(c => c.Searchable)
                : _columns.Where(c => c.Key == SearchColumn)).ToList();
            if (targets.Count > 0)
            {
                rows = rows.Where(item =>
                    targets.Any(c => (c.GetText(item) ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));
            }
        }

        if (sort is not null && _columns.FirstOrDefault(c => c.Key == sort.ColumnKey && c.Sortable) is { } col)
        {
            var comparer = Comparer<TItem>.Create((a, b) => col.Compare(a, b));
            rows = sort.Direction == SortDirection.Ascending ? rows.OrderBy(x => x, comparer) : rows.OrderByDescending(x => x, comparer);
        }

        return rows.ToList();
    }

    // Fetches the current window: de-duplicates identical requests and cancels a superseded one, so
    // a stale response never overwrites a newer page.
    private async Task LoadAsync(int start, int count, SortState? sort, string? filter)
    {
        if (ItemsProvider is null) return;

        var key = string.Join("\u0001", start, count, sort?.ColumnKey, sort?.Direction, filter);
        if (key == _lastLoadKey) return;
        _lastLoadKey = key;

        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        _loading.Value = true;

        var pastLastPage = false;
        try
        {
            var result = await ItemsProvider(new DataTableRequest<TItem>(start, count, sort, filter, cts.Token));
            if (cts.IsCancellationRequested) return;
            Scheduler.Batch(() =>
            {
                _serverRows.Value = result.Items;
                _totalCount.Value = result.TotalCount;
                _loading.Value = false;
            });
            // The source may have shrunk under the requested page: move to the last one.
            pastLastPage = Paged && result.TotalCount > 0 && _currentPage.Value > _pageCount.Value;
        }
        catch when (cts.IsCancellationRequested)
        {
            // Superseded: the newer request owns the loading flag and the result.
        }
        catch (Exception ex)
        {
            // Forget the key so the same request can run again.
            _lastLoadKey = null;
            _loading.Value = false;
            Console.Error.WriteLine("BzDataTable: the ItemsProvider failed. " + ex);
        }

        if (pastLastPage) _page.Set(_pageCount.Value);
    }

    /// <summary>
    /// Requests the current page again from <see cref="ItemsProvider"/>, after the data behind it
    /// changed. No-op with <see cref="Items"/>: there you own the list.
    /// </summary>
    public Task RefreshDataAsync()
    {
        if (!ServerDriven) return Task.CompletedTask;
        _lastLoadKey = null;
        var start = Paged ? (_currentPage.Value - 1) * PageSize : 0;
        return LoadAsync(start, Paged ? PageSize : int.MaxValue, _sort.Signal.Peek(), _filter.Signal.Peek());
    }

    // MARK: sorting, searching, paging

    private void ToggleSort(IGridColumn<TItem> col)
    {
        if (!col.Sortable) return;
        var current = _sort.Signal.Peek();
        SortState? next =
            current is null || current.ColumnKey != col.Key ? new SortState(col.Key, SortDirection.Ascending)
            : current.Direction == SortDirection.Ascending ? current with { Direction = SortDirection.Descending }
            : null;
        _sort.Set(next);
    }

    private string? AriaSort(IGridColumn<TItem> col)
    {
        if (!col.Sortable) return null;
        if (_sort.Value is not { } s || s.ColumnKey != col.Key) return "none";
        return s.Direction == SortDirection.Ascending ? "ascending" : "descending";
    }

    private Icon SortIcon(IGridColumn<TItem> col) =>
        _sort.Value is { } s && s.ColumnKey == col.Key
            ? s.Direction == SortDirection.Ascending ? BzGlyphs.ArrowUp : BzGlyphs.ArrowDown
            : BzGlyphs.Selector;

    private void OnSearchChanged(string? value) =>
        Scheduler.Batch(() =>
        {
            _filter.Set(value);
            _page.Set(1); // a new search starts on the first page
        });

    private void GoToPage(int page)
    {
        var clamped = Math.Max(1, Math.Min(page, _pageCount.Value));
        if (clamped == _currentPage.Value) return;
        _page.Set(clamped);
    }

    // 1, the last page, and a window around the current page; 0 stands in for an ellipsis.
    internal static List<int> PageTokens(int total, int current)
    {
        var pages = new List<int> { 1 };
        var start = Math.Max(2, current - 1);
        var end = Math.Min(total - 1, current + 1);
        if (start > 2) pages.Add(0);
        for (var p = start; p <= end; p++) pages.Add(p);
        if (end < total - 1) pages.Add(0);
        if (total > 1) pages.Add(total);
        return pages;
    }

    private string PageAriaLabel(int page) =>
        PaginationPageAriaLabel?.Invoke(page) is { Length: > 0 } label ? label : $"Go to page {page}";

    // MARK: selection

    private bool IsSelected(TItem item) => _selectedSet.Value.Contains(item);

    private bool AllSelected(IReadOnlyList<TItem> rows) => rows.Count > 0 && rows.All(IsSelected);

    private CheckedState SelectAllState()
    {
        var rows = _rendered.Value;
        return AllSelected(rows) ? CheckedState.Checked : rows.Any(IsSelected) ? CheckedState.Indeterminate : CheckedState.Unchecked;
    }

    private void ToggleRow(TItem item)
    {
        var set = new HashSet<TItem>(_selectedSet.Value, _rowComparer);
        if (!set.Add(item)) set.Remove(item);
        _selected.Set(set.ToList());
    }

    private void ToggleAll()
    {
        var set = new HashSet<TItem>(_selectedSet.Value, _rowComparer);
        var rows = _rendered.Value;
        if (AllSelected(rows))
        {
            foreach (var item in rows) set.Remove(item);
        }
        else
        {
            foreach (var item in rows) set.Add(item);
        }
        _selected.Set(set.ToList());
    }

    internal void HandleRowClick(int index)
    {
        var rows = Virtualize && !Paged ? _view.Value : _rendered.Value;
        if (index < 0 || index >= rows.Count) return;
        var item = rows[index];
        if (Selectable) ToggleRow(item);
        OnRowClick?.Invoke(item);
    }

    private void SetColumnVisible(string key, bool visible)
    {
        var hidden = new HashSet<string>(_hidden.Peek());
        if (visible) hidden.Remove(key);
        else hidden.Add(key);
        _hidden.Value = hidden;
    }

    // MARK: rendering

    private int ColSpan() => _visible.Value.Count + (Selectable ? 1 : 0);

    private static string ColumnClass(IGridColumn<TItem> col, bool header)
    {
        var align = col.Align switch
        {
            "center" => "text-center",
            "end" => "text-end",
            _ => null,
        };
        return Tw.Merge(align, header ? col.HeaderClass : col.CellClass);
    }

    private static string CellClass(IGridColumn<TItem> col) =>
        Tw.Merge("bz-table-cell", col.EdgeToEdge ? "bz-table-cell-edge" : null, col.FrameClass, ColumnClass(col, header: false));

    // Cell mode: the hovered cell takes the row's hover tint too. One class on the body, not one per cell.
    private bool BodyHover => _editing && EditMode == DataTableEditMode.Cell;

    private Content[] GridAttributes() =>
    [
        Attr("role", "grid"),
        // Only part of the rows is in the page (virtualized or paged): say how many there are.
        Virtualize || Paged
            ? Attr("aria-rowcount", () => ((ServerDriven ? _totalCount.Value : _view.Value.Count) + 1).ToString(CultureInfo.InvariantCulture))
            : Spread(),
    ];

    // An editable table with no rows: the first header cell is the grid's tab stop.
    private Content HeadTabStop(string? key) => !_editing ? Spread() : Attr("tabindex", () => HeadTabStopValue(key));

    private string? HeadTabStopValue(string? key) =>
        (Virtualize && !Paged ? _view.Value : _rendered.Value).Count == 0 &&
        (key is null ? Selectable : !Selectable && _visible.Value.Count > 0 && _visible.Value[0].Key == key)
            ? "0"
            : null;

    private Node RenderToolbar()
    {
        Content search = Spread();
        if (Searchable)
        {
            // The box follows the search state, which a caller may own.
            var text = new Signal<string>(_filter.Signal.Peek() ?? "");
            _ = new Effect(() => text.Value = _filter.Value ?? "");
            search = new BzInputText
            {
                Type = "search",
                Value = text,
                OnValueChange = v => OnSearchChanged(v),
                Placeholder = SearchPlaceholder,
                Attributes = [Class("bz-data-table-search"), Attr("aria-label", SearchPlaceholder)],
            };
        }

        return Div(Class("bz-data-table-toolbar"),
            search,
            Div(Class("bz-data-table-toolbar-end"),
                Toolbar is null ? Spread() : Toolbar,
                ColumnToggle ? RenderColumnToggle() : Spread()));
    }

    private Node RenderColumnToggle()
    {
        var label = ColumnToggleLabel;
        // Built each time the menu opens: a component instance is placed once.
        Content[] Items() => _columns.Where(c => !string.IsNullOrEmpty(c.Title)).Select(col =>
        {
            var key = col.Key;
            var shown = new Signal<bool>(!_hidden.Peek().Contains(key));
            _ = new Effect(() => shown.Value = !_hidden.Value.Contains(key));
            return (Content)new BzDropdownMenuCheckboxItem
            {
                Checked = shown,
                OnCheckedChange = v => SetColumnVisible(key, v),
                OnSelect = e => e.PreventDefault(),
                ChildContent = new Slot(() => col.Title!),
            };
        }).ToArray();

        return new BzDropdownMenu
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Attributes = [Class("bz-data-table-columns-trigger"), Splat(p.Attributes)],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzIcon { Icon = BzGlyphs.Adjustments, Attributes = [Class("size-4")] },
                            Span(label),
                        }),
                    }),
                },
                new BzDropdownMenuContent { Attributes = [Class("w-44")], ChildContent = new Slot(Items) },
            }),
        }.Render();
    }

    private Content RenderHeaderRow() =>
        new BzTableHeader
        {
            Attributes = StickyHeader ? [Class("bz-table-sticky")] : [],
            ChildContent = new Slot(() => new BzTableRow
            {
                ChildContent = new Slot(() => new Content[]
                {
                    Selectable ? RenderSelectAll() : Spread(),
                    Each(() => _visible.Value, c => c.Key, col => _columnLayout ? RenderLaidOutHead(col) : new BzTableHead
                    {
                        Attributes = [Class(ColumnClass(col, header: true)), Attr("aria-sort", () => AriaSort(col)), HeadTabStop(col.Key)],
                        ChildContent = new Slot(() => RenderHeader(col)),
                    }.Render()),
                }),
            }),
        };

    private Content RenderSelectAll()
    {
        var state = new Signal<CheckedState>(CheckedState.Unchecked);
        _ = new Effect(() => state.Value = SelectAllState());
        return new BzTableHead
        {
            Attributes = [Class("bz-table-select-cell"), SelectPinAttributes(header: true), HeadTabStop(null)],
            ChildContent = new Slot(() => new BzCheckbox
            {
                Checked = state,
                OnCheckedChange = _ => ToggleAll(),
                Attributes = [Attr("aria-label", SelectAllAriaLabel)],
            }),
        };
    }

    private Content RenderHeader(IGridColumn<TItem> col)
    {
        if (col.Header is { } custom) return custom;
        var title = col.Title ?? "";
        if (!col.Sortable) return Span(Class("truncate"), title);
        return Button(Attr("type", "button"), Class("bz-table-sort-button"), Attr("data-bz-sort", ""), OnClick(() => ToggleSort(col)),
            Span(Class("truncate"), title),
            Each<Icon, Icon>(() => [SortIcon(col)], i => i, i => new BzIcon { Icon = i, Attributes = [Class("bz-table-sort-icon")] }.Render()));
    }

    private Content RenderBody()
    {
        // Rows keyed by identity (and occurrence, so a list may hold the same value twice); a
        // row's index is looked up, so a re-sort moves rows instead of rebuilding them.
        var keyed = new Computed<IReadOnlyList<(object? Key, TItem Item)>>(() =>
        {
            var rows = _rendered.Value;
            var seen = new Dictionary<object, int>();
            var list = new List<(object? Key, TItem Item)>(rows.Count);
            foreach (var item in rows)
            {
                var identity = RowIdentity(item) ?? NullKey;
                seen[identity] = seen.TryGetValue(identity, out var n) ? n + 1 : 0;
                // With a RowKey a replaced record (an edit's answer) keeps the row's place but builds
                // its cells again, from the new record.
                list.Add((RowKey is null ? (identity, seen[identity]) : (identity, seen[identity], (object?)item ?? NullKey), item));
            }
            return list;
        });
        var positions = new Computed<Dictionary<object, int>>(() =>
        {
            var map = new Dictionary<object, int>();
            var rows = keyed.Value;
            for (var i = 0; i < rows.Count; i++) map[rows[i].Key!] = i;
            return map;
        });

        return new BzTableBody
        {
            Attributes = BodyHover ? [Class("bz-table-body-hover")] : [],
            ChildContent = new Slot(() => new Content[]
            {
                When(() => _rendered.Value.Count == 0, EmptyRow),
                Each(() => keyed.Value, r => r.Key!, r => RenderRow(r.Item,
                    () => positions.Value.TryGetValue(r.Key!, out var i) ? i.ToString(CultureInfo.InvariantCulture) : null, [])),
            }),
        };
    }

    private Content RenderVirtualBody(string scrollId)
    {
        // Measured heights belong to positions: a new sort or search starts a dynamic body over.
        Func<IReadOnlyList<object>> epoch = DynamicRowHeight
            ? () => [(object)(_sort.Value?.ToString() ?? "", string.IsNullOrWhiteSpace(_filter.Value) ? "" : _filter.Value!)]
            : () => [(object)0];
        var itemSize = ItemSize;
        var dynamic = DynamicRowHeight;
        return Each(epoch, e => e, _ => new BzVirtualizer<TItem>
        {
            Element = "tbody",
            Attributes = [Class(BodyHover ? "bz-table-body bz-table-body-hover" : "bz-table-body")],
            Items = new Prop<IReadOnlyList<TItem>>(() => _view.Value),
            ItemSize = itemSize,
            Dynamic = dynamic,
            Overscan = Overscan,
            Viewport = Scrollable ? "#" + scrollId : null,
            ChildContent = ctx =>
            {
                var index = ctx.Index.ToString(CultureInfo.InvariantCulture);
                return RenderRow(ctx.Item, () => index, ctx.Attributes);
            },
            Spacer = height => Tr(Attr("aria-hidden", "true"), Class("bz-table-spacer"), Style(() => "height:" + Px(height())),
                Td(Attr("colspan", () => ColSpan().ToString(CultureInfo.InvariantCulture)))),
            EmptyContent = new Slot(() => EmptyRow()),
        }.Render());
    }

    private Node RenderRow(TItem item, Func<string?> index, Content[] virtualAttributes)
    {
        Content select = Spread();
        if (Selectable)
        {
            var check = new Signal<CheckedState>(CheckedState.Unchecked);
            _ = new Effect(() => check.Value = IsSelected(item) ? CheckedState.Checked : CheckedState.Unchecked);
            select = Td(Attr("data-slot", "table-cell"), Class(SelectCellClasses), SelectPinAttributes(header: false),
                new BzCheckbox
                {
                    Checked = check,
                    OnCheckedChange = _ => ToggleRow(item),
                    Attributes = [Attr("aria-label", SelectRowAriaLabel)],
                });
        }

        return Tr(
            Spread(virtualAttributes),
            Attr("data-slot", "table-row"),
            Selectable ? Attr("data-state", () => IsSelected(item) ? "selected" : null) : Spread(),
            // The row index is also the keyboard grid's row address (ts/dataTable.ts).
            _editing ? EditRowAttributes(item, index) : RowsClickable ? Attr("data-bz-row-index", index) : Spread(),
            Class(RowClass is null ? "bz-table-row" : Tw.Merge("bz-table-row", RowClass(item))),
            select,
            _editing
                ? Each(() => _visible.Value, c => c.Key, col => RenderEditableCell(item, col, index))
                : Each(() => _visible.Value, c => c.Key, col => Td(Attr("data-slot", "table-cell"), Class(CellClass(col)), PinAttributes(col.Key),
                    col.EdgeToEdge ? Div(Class("bz-table-cell-fill"), col.RenderCell(item, default)) : col.RenderCell(item, default))));
    }

    private Node EmptyRow() =>
        Contents.Of([], new Slot(() => When(() => ServerDriven && _loading.Value, LoadingRows, () => new BzTableRow
        {
            ChildContent = new Slot(() => new BzTableCell
            {
                Attributes = [Class("bz-table-empty"), Attr("colspan", () => ColSpan().ToString(CultureInfo.InvariantCulture))],
                ChildContent = EmptyContent ?? new Slot(() => "No results."),
            }),
        }.Render())));

    // A custom LoadingContent keeps the single spanning cell; the default paints skeleton rows
    // shaped like the table, so the wait reads as rows on their way.
    private Node LoadingRows()
    {
        if (LoadingContent is not null)
        {
            return new BzTableRow
            {
                ChildContent = new Slot(() => new BzTableCell
                {
                    Attributes = [Class("bz-table-empty"), Attr("colspan", () => ColSpan().ToString(CultureInfo.InvariantCulture))],
                    ChildContent = LoadingContent,
                }),
            }.Render();
        }

        var rows = Enumerable.Range(0, Paged ? Math.Min(PageSize, 8) : 5).ToArray();
        return Contents.Of([], new Slot(() => Each(() => rows, r => r, r => new BzTableRow
        {
            Attributes = [Attr("aria-hidden", "true")],
            ChildContent = new Slot(() => new Content[]
            {
                Selectable
                    ? new BzTableCell { Attributes = [Class(SelectCellClasses)], ChildContent = new Slot(() => new BzSkeleton { Attributes = [Class("size-4 rounded-[4px]")] }) }
                    : Spread(),
                Each(() => Enumerable.Range(0, _visible.Value.Count).ToArray(), c => c, c => new BzTableCell
                {
                    ChildContent = new Slot(() => new BzSkeleton { Attributes = [Class("h-4 " + SkeletonWidths[(r + c) % SkeletonWidths.Length])] }),
                }.Render()),
            }),
        }.Render())));
    }

    private Node RenderPagination()
    {
        var tokens = new Computed<IReadOnlyList<(string Key, int Page)>>(() =>
        {
            var ellipses = 0;
            return PageTokens(_pageCount.Value, _currentPage.Value)
                .Select(p => (p == 0 ? "e" + ellipses++ : "p" + p.ToString(CultureInfo.InvariantCulture), p))
                .ToList();
        });

        return new BzPagination
        {
            AriaLabel = PaginationAriaLabel,
            Attributes = [Class("mx-0 w-auto")],
            ChildContent = new Slot(() => new BzPaginationContent
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPaginationItem
                    {
                        ChildContent = new Slot(() => new BzPaginationPrevious
                        {
                            Disabled = new Prop<bool>(() => _currentPage.Value == 1),
                            OnClick = () => GoToPage(_currentPage.Value - 1),
                            Label = PaginationPreviousLabel,
                            AriaLabel = PaginationPreviousAriaLabel,
                        }),
                    },
                    Each(() => tokens.Value, t => t.Key, t => new BzPaginationItem
                    {
                        ChildContent = new Slot(() => t.Page == 0
                            ? new BzPaginationEllipsis { AriaLabel = PaginationEllipsisAriaLabel }
                            : new BzPaginationLink
                            {
                                Active = new Prop<bool>(() => _currentPage.Value == t.Page),
                                OnClick = () => GoToPage(t.Page),
                                AriaLabel = PageAriaLabel(t.Page),
                                ChildContent = new Slot(() => t.Page.ToString(CultureInfo.CurrentCulture)),
                            }),
                    }.Render()),
                    new BzPaginationItem
                    {
                        ChildContent = new Slot(() => new BzPaginationNext
                        {
                            Disabled = new Prop<bool>(() => _currentPage.Value == _pageCount.Value),
                            OnClick = () => GoToPage(_currentPage.Value + 1),
                            Label = PaginationNextLabel,
                            AriaLabel = PaginationNextAriaLabel,
                        }),
                    },
                }),
            }),
        }.Render();
    }

    private Node RenderSelectionSummary()
    {
        (int Selected, int Total) Counts()
        {
            var rows = _rendered.Value;
            return (rows.Count(IsSelected), rows.Count);
        }

        Content content = SelectionSummaryContent is { } custom
            ? Each<(int Selected, int Total), (int Selected, int Total)>(() => [Counts()], c => c, c => Contents.Of([], new Slot(() => custom.With(new DataTableSelection(c.Selected, c.Total)))))
            : Text(() =>
            {
                var (selected, total) = Counts();
                return $"{selected} of {total} row(s) selected.";
            });
        return Div(Class("bz-data-table-status"), Attr("aria-live", "polite"), content);
    }

    private static readonly object NullKey = new();

    private object? RowIdentity(TItem item) => RowKey is { } key ? key(item) : item;

    private static string Px(double value) => value.ToString("0.###", CultureInfo.InvariantCulture) + "px";

    private sealed class KeyComparer(Func<TItem, object> key) : IEqualityComparer<TItem>
    {
        public bool Equals(TItem? a, TItem? b) =>
            a is null || b is null ? ReferenceEquals(a, b) : Equals(key(a), key(b));

        public int GetHashCode(TItem obj) => obj is null ? 0 : key(obj)?.GetHashCode() ?? 0;
    }
}
