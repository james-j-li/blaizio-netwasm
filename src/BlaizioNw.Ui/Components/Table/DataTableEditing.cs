// Port of Blaizio.Ui/Components/Table's editing types: DataTableEditMode.cs (with DataTableEditStart and
// DataTableEditReason), DataTableEditor.cs, DataTableEditEventArgs.cs, DataTableEditorLabels.cs,
// DataTableCellEditor.cs, DataTableEditActions.cs, DataTableEditForm.cs and DataTableEditSession.cs.
// Public names and wording are upstream's. Changed for NetWasm:
// - DataTableCellEditor.Attributes and DataTableEditForm.Field hand out NetWasm content (Content[],
//   Node) rather than an attribute dictionary and a RenderFragment.
// - DataTableEditForm.Open / OpenChanged are the table's Signal<bool> and an Action<bool>, the port's
//   shape for a bound Open (PORTING.md): give them to a BzDialog's or BzSheet's Open / OnOpenChange.
// - The session's state is read inside render lambdas, so it carries a revision signal (Touch) that
//   the cells, editors and forms depend on.
// - netstandard2.1 has no DateOnly or TimeOnly: the Date editor takes DateTime, the Time editor
//   TimeSpan (what BzInputDate and BzInputTime take here).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>How an editable <see cref="BzDataTable{TItem}"/> edits: one cell at a time, a whole row in place, or a row as a form in a dialog or a drawer.</summary>
public enum DataTableEditMode
{
    /// <summary>
    /// Spreadsheet-style: one cell at a time. The arrows, Tab and Enter move the cursor (Enter goes
    /// down, back to the column a run of Tabs began in). A click selects a cell; a double-click or F2
    /// edits it in place, and typing replaces it (an arrow then commits and moves). Enter or Tab
    /// commits and moves on, Escape cancels. A bool cell flips with Space or a click on its box.
    /// </summary>
    Cell,

    /// <summary>
    /// The whole row at once, in place: Enter / F2 / double-click opens an editor in every editable
    /// cell of the row, Tab walks them, Enter commits the row as one change and Escape cancels it.
    /// </summary>
    Row,

    /// <summary>
    /// The whole row in a dialog: Enter / F2 / double-click opens a form with a field per editable
    /// column (hidden columns included). Save commits the row as one change; Cancel or Escape drops
    /// it, asking first when the form has changes.
    /// </summary>
    Dialog,

    /// <summary>
    /// The whole row in a drawer at the inline-end edge (full width on narrow screens): the dialog's
    /// form, with Previous and Next buttons that save and move to the neighbouring row.
    /// </summary>
    Drawer,
}

/// <summary>
/// How an edit started. Editors follow it: a pick list opens its list and a date field its calendar
/// when <see cref="DataTableCellEditor{TItem, TValue}.OpenPopup"/> says so, and typing replaces the
/// value with the typed text.
/// </summary>
public enum DataTableEditStart
{
    /// <summary>From code: <c>BeginEditAsync</c>.</summary>
    Code,

    /// <summary>A double-click, a tap on the active cell, or a press on a cell's list or calendar mark.</summary>
    Pointer,

    /// <summary>A key that edits in place: F2, Space or Alt+ArrowDown (and Enter in Row, Dialog and Drawer modes).</summary>
    Key,

    /// <summary>A character typed over the cell, or Backspace: the editor starts from the typed text alone.</summary>
    Typing,
}

/// <summary>What produced a <see cref="DataTableEditEventArgs{TItem}"/>.</summary>
public enum DataTableEditReason
{
    /// <summary>An editor committed: a cell, a row, a dialog or a toggled checkbox.</summary>
    Edit,

    /// <summary>Text pasted into the table, one cell or a tab-separated block.</summary>
    Paste,

    /// <summary>Delete cleared a cell.</summary>
    Clear,
}

/// <summary>
/// The control an editable <see cref="BzPropertyColumn{TItem,TProp}"/> edits with: in its cells, in
/// an open row and as a dialog field. <see cref="Auto"/> picks one from the property's type; set
/// another to choose, for example a <see cref="Switch"/> for a bool or a <see cref="Select"/> over a
/// fixed list of strings.
/// </summary>
public enum DataTableEditor
{
    /// <summary>
    /// Picked from the property's type: a bool gets a <see cref="Checkbox"/>, an enum a
    /// <see cref="Select"/>, a number a <see cref="Number"/> field, a <c>DateTime</c> a
    /// <see cref="Date"/> field, a <c>TimeSpan</c> a <see cref="Time"/> field, and anything else
    /// that parses from text (strings, ids, flags enums) a <see cref="Text"/> box.
    /// </summary>
    Auto,

    /// <summary>A text box (BzInputText). Fits any type that parses from text in the current culture.</summary>
    Text,

    /// <summary>A number field (BzInputNumber): <c>int</c>, <c>long</c>, <c>short</c>, <c>float</c>, <c>double</c> and <c>decimal</c>.</summary>
    Number,

    /// <summary>A pick list (BzSelect): an enum's values, or the column's <c>Options</c> for any other type.</summary>
    Select,

    /// <summary>A checkbox (BzCheckbox) for a <c>bool</c>. In Cell mode it flips in place.</summary>
    Checkbox,

    /// <summary>A switch (BzSwitch) for a <c>bool</c>. In Cell mode it flips in place.</summary>
    Switch,

    /// <summary>A date field (BzInputDate) with a calendar: <c>DateTime</c>, keeping its time of day.</summary>
    Date,

    /// <summary>A time field (BzInputTime): <c>TimeSpan</c>, a time of day.</summary>
    Time,
}

/// <summary>One changed cell: the row, the column it belongs to, and the value before and after.</summary>
/// <typeparam name="TItem">The row data type.</typeparam>
/// <param name="Item">The edited row.</param>
/// <param name="ColumnKey">The column's key (its <c>ColumnKey</c>, else its title).</param>
/// <param name="OldValue">The value before the edit.</param>
/// <param name="NewValue">The value after the edit, already parsed to the column's type.</param>
public sealed record DataTableCellChange<TItem>(TItem Item, string ColumnKey, object? OldValue, object? NewValue);

/// <summary>
/// Raised by <see cref="BzDataTable{TItem}.OnEdit"/> once per user action: a committed cell, a
/// committed row, a toggled checkbox, a paste or a clear. Every changed cell is in
/// <see cref="Changes"/>, so a paste of fifty cells is one call.
/// <para>
/// When the column has a <c>Setter</c>, the row already holds the new values; call
/// <see cref="Reject(string?)"/> (after a failed save, say) and the table puts the old values back,
/// marks the cells and announces the message. Without one (records, <c>init</c> properties), apply
/// the change yourself (replace the row) before any <c>await</c>, so the table shows it at once.
/// </para>
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
public sealed class DataTableEditEventArgs<TItem>
{
    private Dictionary<DataTableCellChange<TItem>, string>? _cellMessages;

    internal DataTableEditEventArgs(DataTableEditReason reason, IReadOnlyList<DataTableCellChange<TItem>> changes)
    {
        Reason = reason;
        Changes = changes;
    }

    /// <summary>What produced the changes.</summary>
    public DataTableEditReason Reason { get; }

    /// <summary>The changed cells, in row then column order.</summary>
    public IReadOnlyList<DataTableCellChange<TItem>> Changes { get; }

    /// <summary>Whether <see cref="Reject(string?)"/> was called.</summary>
    public bool Rejected { get; private set; }

    /// <summary>The message passed to <see cref="Reject(string?)"/>, if any.</summary>
    public string? Message { get; private set; }

    /// <summary>
    /// Refuses the whole change: the table restores the old values (where it wrote them), marks the
    /// cells invalid and announces <paramref name="message"/>. A row or form editor stays open.
    /// </summary>
    public void Reject(string? message = null)
    {
        Rejected = true;
        Message = message ?? Message;
    }

    /// <summary>
    /// Refuses the whole change and pins <paramref name="message"/> to one cell - a cross-field rule
    /// in a row or form editor ("End must be after Start") shows under that field.
    /// </summary>
    public void Reject(DataTableCellChange<TItem> change, string message)
    {
        if (change is null) throw new ArgumentNullException(nameof(change));
        Rejected = true;
        (_cellMessages ??= new Dictionary<DataTableCellChange<TItem>, string>())[change] = message;
        Message ??= message;
    }

    /// <summary>The message <see cref="Reject(DataTableCellChange{TItem}, string)"/> pinned to <paramref name="change"/>, if any.</summary>
    public string? MessageFor(DataTableCellChange<TItem> change) =>
        _cellMessages is not null && _cellMessages.TryGetValue(change, out var message) ? message : null;
}

/// <summary>
/// What a <see cref="BzDataTable{TItem}"/>'s built-in date and time editors say to screen readers,
/// and the time editor's AM and PM text: give one to the table's <c>EditorLabels</c> to word them
/// in the reader's language. Each property is the matching <see cref="BzInputDate"/> or
/// <see cref="BzInputTime"/> parameter without its suffix, and defaults to the same English.
/// Set only the ones you need: <c>new DataTableEditorLabels { Day = "...", Hour = "..." }</c>.
/// </summary>
public sealed record DataTableEditorLabels
{
    /// <summary>The labels the editors use while the table has none: English throughout.</summary>
    internal static readonly DataTableEditorLabels English = new();

    /// <summary>The date editor's day segment, for screen readers. Defaults to "Day".</summary>
    public string Day { get; init; } = "Day";

    /// <summary>The date editor's month segment, for screen readers. Defaults to "Month".</summary>
    public string Month { get; init; } = "Month";

    /// <summary>The date editor's year segment, for screen readers. Defaults to "Year".</summary>
    public string Year { get; init; } = "Year";

    /// <summary>The name of the date editor's button that opens its calendar, for screen readers. Defaults to "Open calendar".</summary>
    public string CalendarButton { get; init; } = "Open calendar";

    /// <summary>The date editor's calendar popup, for screen readers. Defaults to "Calendar".</summary>
    public string Calendar { get; init; } = "Calendar";

    /// <summary>The name of the calendar popup's previous-month button, for screen readers. Defaults to "Go to the previous month".</summary>
    public string PreviousMonth { get; init; } = "Go to the previous month";

    /// <summary>The name of the calendar popup's next-month button, for screen readers. Defaults to "Go to the next month".</summary>
    public string NextMonth { get; init; } = "Go to the next month";

    /// <summary>The time editor's hour segment, for screen readers. Defaults to "Hour".</summary>
    public string Hour { get; init; } = "Hour";

    /// <summary>The time editor's minute segment, for screen readers. Defaults to "Minute".</summary>
    public string Minute { get; init; } = "Minute";

    /// <summary>
    /// The name of the time editor's AM/PM toggle, for screen readers. The editor has one when the
    /// current culture writes times on a 12-hour clock. Keep the <see cref="Am"/> and
    /// <see cref="Pm"/> text in it, as the default does, so speech users can say what they see.
    /// Defaults to "AM or PM".
    /// </summary>
    public string Meridiem { get; init; } = "AM or PM";

    /// <summary>The AM/PM toggle's text before noon. Defaults to "AM".</summary>
    public string Am { get; init; } = "AM";

    /// <summary>The AM/PM toggle's text from noon on. Defaults to "PM".</summary>
    public string Pm { get; init; } = "PM";
}

/// <summary>
/// The context an editable column's <c>EditorContent</c> receives: the row, the draft value to bind
/// your control to, how the edit started, and Commit / Cancel. Start your control from
/// <see cref="Value"/> and write it back on change; a pick-style control can commit as soon as it
/// changes by calling <see cref="Commit"/> after the write. Spread <see cref="Attributes"/> onto the
/// control (<c>Attributes = [.. context.Attributes]</c>) so it is labelled, linked to its error and
/// marked invalid. To behave like the built-in editors, follow <see cref="StartedBy"/>: open your
/// popup when <see cref="OpenPopup"/> is true, and start from <see cref="TypedText"/> instead of the
/// value when the user typed over the cell.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
/// <typeparam name="TValue">The column's value type.</typeparam>
public sealed class DataTableCellEditor<TItem, TValue>
{
    private readonly Func<TValue> _read;
    private readonly Action<TValue> _write;
    private readonly Func<Task> _commit;
    private readonly Func<Task> _cancel;

    internal DataTableCellEditor(
        TItem item,
        string columnKey,
        string? title,
        string? error,
        bool inDialog,
        DataTableEditActivation activation,
        Content[] attributes,
        Func<TValue> read,
        Action<TValue> write,
        Func<Task> commit,
        Func<Task> cancel)
    {
        Item = item;
        ColumnKey = columnKey;
        Title = title;
        Error = error;
        InDialog = inDialog;
        StartedBy = activation.Start;
        TypedText = activation.TypedText;
        OpenPopup = activation.OpenPopup;
        Attributes = attributes;
        _read = read;
        _write = write;
        _commit = commit;
        _cancel = cancel;
    }

    /// <summary>The row being edited.</summary>
    public TItem Item { get; }

    /// <summary>The column's key.</summary>
    public string ColumnKey { get; }

    /// <summary>The column's title, for labels and placeholders.</summary>
    public string? Title { get; }

    /// <summary>The draft value. Starts as the row's current value; setting it changes only the draft until the edit commits.</summary>
    public TValue Value
    {
        get => _read();
        set => _write(value);
    }

    /// <summary>The validation message for this field, or <see langword="null"/> when it is valid.</summary>
    public string? Error { get; }

    /// <summary>True inside a form editor (the Dialog or Drawer mode's form field), false inside a table cell.</summary>
    public bool InDialog { get; }

    /// <summary>
    /// How the edit started: <see cref="DataTableEditStart.Typing"/> (a character typed over the
    /// cell: start from <see cref="TypedText"/>), <see cref="DataTableEditStart.Key"/> (F2, Space,
    /// Alt+ArrowDown), <see cref="DataTableEditStart.Pointer"/> (a double-click or a tap) or
    /// <see cref="DataTableEditStart.Code"/> (<c>BeginEditAsync</c>). In Row mode every editor of the
    /// row sees how the row's edit started.
    /// </summary>
    public DataTableEditStart StartedBy { get; }

    /// <summary>
    /// What the user typed over the cell to start the edit (an empty string after Backspace), or
    /// <see langword="null"/>. Only the editor the edit started in gets it.
    /// </summary>
    public string? TypedText { get; }

    /// <summary>
    /// The edit asks for this editor's popup open from the start (a list, a calendar): a
    /// double-click, Alt+ArrowDown, F2 or Space on a pick list, or a press on the cell's mark. Only
    /// the editor the edit started in gets it, and form fields never do.
    /// </summary>
    public bool OpenPopup { get; }

    /// <summary>Attributes for your control: its accessible name or field id, <c>aria-describedby</c> and <c>aria-invalid</c>. Spread them into its <c>Attributes</c>.</summary>
    public Content[] Attributes { get; }

    /// <summary>
    /// Commits the edit. In Cell mode this ends the cell's edit; in Row, Dialog and Drawer modes the
    /// row commits as a whole (Enter, or the form's Save), so this only keeps the draft.
    /// </summary>
    public Task Commit() => _commit();

    /// <summary>Drops the draft and ends the edit (the whole row in Row, Dialog and Drawer modes).</summary>
    public Task Cancel() => _cancel();
}

/// <summary>
/// What a <see cref="BzEditActionsColumn{TItem}"/>'s <c>ChildContent</c> receives for each row: the
/// row, whether it is being edited, and the actions that begin, save and cancel its edit. Render
/// your own buttons with it in place of the built-in Edit, Save and Cancel; they count as part of
/// the row's edit, as the built-in ones do. <see cref="IsEditing"/> and <see cref="Busy"/> are
/// live: read them inside a <c>When</c> or an attribute lambda.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
public sealed class DataTableEditActions<TItem>
{
    private readonly BzDataTable<TItem> _table;

    internal DataTableEditActions(BzDataTable<TItem> table, TItem item)
    {
        _table = table;
        Item = item;
    }

    /// <summary>The row.</summary>
    public TItem Item { get; }

    /// <summary>How the table edits: Row edits in place (Save and Cancel belong in the row), Dialog and Drawer in a form.</summary>
    public DataTableEditMode Mode => _table.EditMode;

    /// <summary>An edit is open on this row: its editors (Row mode) or its form (Dialog and Drawer modes).</summary>
    public bool IsEditing => _table.IsEditing(Item);

    /// <summary>This row's save is running: <c>OnEdit</c> has not returned yet.</summary>
    public bool Busy => _table.IsBusy(Item);

    /// <summary>
    /// Opens the row's edit, as Enter or a double-click would: its editors in Row mode, focused on
    /// <paramref name="columnKey"/>'s field (by default the first editable column), or its form.
    /// </summary>
    public Task BeginAsync(string? columnKey = null) => _table.BeginEditAsync(Item, columnKey);

    /// <summary>
    /// Saves the row's open edit, as Enter (or the form's Save) would. Returns <see langword="false"/>
    /// when the row is not being edited, a value is invalid or the save was refused; the editors then
    /// stay open, showing why.
    /// </summary>
    public Task<bool> SaveAsync() => _table.IsEditingPeek(Item) ? _table.CommitEditAsync() : Task.FromResult(false);

    /// <summary>Closes the row's open edit without saving it, as Escape would.</summary>
    public Task CancelAsync() => _table.IsEditingPeek(Item) ? _table.CancelEditAsync() : Task.CompletedTask;
}

/// <summary>
/// What a <see cref="BzDataTable{TItem}"/>'s <c>EditDialogContent</c> (Dialog mode) or
/// <c>EditDrawerContent</c> (Drawer mode) receives: the row being edited, a draft value per editable
/// column, the validation messages, and Save / Cancel. Render your own dialog, sheet or drawer around
/// it: give its <c>Open</c> <see cref="Open"/> and its <c>OnOpenChange</c>
/// <see cref="OpenChanged"/>, lay the fields out with <see cref="Field"/> (the built-in field: label,
/// editor and message) or with your own controls bound through <see cref="GetValue{TValue}"/> and
/// <see cref="SetValue{TValue}"/>, and save with <see cref="SaveAsync"/>. Nothing reaches the row
/// until a save passes. A close asked while the form has changes waits for an answer: render
/// Discard and Keep editing while <see cref="ConfirmingDiscard"/> is true. The state properties
/// (<see cref="Busy"/>, <see cref="Message"/>, <see cref="ConfirmingDiscard"/>, <see cref="ErrorFor"/>,
/// <see cref="HasPrevious"/>, <see cref="HasNext"/>) are live: read them inside a <c>When</c>, a
/// <c>Text</c> or an attribute lambda.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
public sealed class DataTableEditForm<TItem>
{
    private readonly BzDataTable<TItem> _table;
    private readonly DataTableEditSession<TItem> _session;

    internal DataTableEditForm(
        BzDataTable<TItem> table,
        DataTableEditSession<TItem> session,
        Signal<bool> open,
        IReadOnlyList<string> columnKeys,
        Action<bool> openChanged)
    {
        _table = table;
        _session = session;
        Open = open;
        ColumnKeys = columnKeys;
        OpenChanged = openChanged;
    }

    /// <summary>Whether the edit is open. Give it to your surface's <c>Open</c>; it turns false once a save passes or the edit is closed.</summary>
    public Signal<bool> Open { get; }

    /// <summary>
    /// Give it to your surface's <c>OnOpenChange</c>: a close (Escape, the close button, a press
    /// outside) drops the draft, or, when the form has changes, asks first
    /// (<see cref="ConfirmingDiscard"/>) and keeps the surface open.
    /// </summary>
    public Action<bool> OpenChanged { get; }

    /// <summary>The row being edited. After a close it stays the last row, while your surface animates out.</summary>
    public TItem Item => _session.Item;

    /// <summary>The keys of the editable columns in column order, hidden columns included: one field each.</summary>
    public IReadOnlyList<string> ColumnKeys { get; }

    /// <summary>A save is running: <c>OnEdit</c> has not returned yet.</summary>
    public bool Busy => _session.Read().Busy;

    /// <summary>Why the last save was refused (a <c>Reject</c> naming no column), or <see langword="null"/>.</summary>
    public string? Message => _session.Read().Message;

    /// <summary>Whether any field holds a value other than the row's own.</summary>
    public bool HasChanges => _table.HasChanges(_session);

    /// <summary>
    /// A close was asked while the form has changes. Show the question in place of your footer's
    /// buttons, with <see cref="DiscardAsync"/> and <see cref="KeepEditing"/> as the answers. Another
    /// close request (a second Escape) answers Keep editing.
    /// </summary>
    public bool ConfirmingDiscard => _session.Read().ConfirmingDiscard;

    /// <summary>Whether a row comes before this one in the table's current order (its sort and search, among the rows it has loaded).</summary>
    public bool HasPrevious => _table.HasNeighbour(_session, -1);

    /// <summary>Whether a row comes after this one in the table's current order (its sort and search, among the rows it has loaded).</summary>
    public bool HasNext => _table.HasNeighbour(_session, +1);

    /// <summary>The validation message for a column's field, or <see langword="null"/> while it is valid.</summary>
    public string? ErrorFor(string columnKey) =>
        _session.Read().Errors.TryGetValue(columnKey, out var error) ? error : null;

    /// <summary>A column's draft: the value entered so far, else the row's own value.</summary>
    /// <exception cref="ArgumentException">No editable column has that key.</exception>
    public TValue GetValue<TValue>(string columnKey) => _table.GetFormValue<TValue>(_session, columnKey);

    /// <summary>Changes a column's draft. The row is not touched until <see cref="SaveAsync"/> passes.</summary>
    /// <exception cref="ArgumentException">No editable column has that key, or the value is not of the column's type.</exception>
    public void SetValue<TValue>(string columnKey, TValue value) => _table.SetFormValue(_session, columnKey, value);

    /// <summary>
    /// The built-in footer's buttons: Cancel and Save, or, while <see cref="ConfirmingDiscard"/>, the
    /// question with Keep editing and Discard. Place it inside a form that saves on submit
    /// (<see cref="SaveAsync"/>): Save is that form's submit button.
    /// </summary>
    public Node Actions => _table.FormActions(_session);

    /// <summary>The column's built-in field, as the built-in form lays it out: its label, its editor and its validation message.</summary>
    /// <exception cref="ArgumentException">No editable column has that key.</exception>
    public Node Field(string columnKey) => _table.FormField(_session, columnKey);

    /// <summary>
    /// Validates and saves the drafts, as the built-in form's Save does: writes the row, raises
    /// <c>OnEdit</c> and closes. Returns <see langword="false"/> when a value is invalid or the save
    /// was refused; the edit then stays open, with the reasons in <see cref="ErrorFor"/> and
    /// <see cref="Message"/>.
    /// </summary>
    public Task<bool> SaveAsync() => _table.SaveFormAsync(_session);

    /// <summary>
    /// Saves, then opens the previous row in the same form, as the built-in drawer's Previous
    /// button does. Returns <see langword="false"/> when a value is invalid, the save was refused or
    /// no row comes before this one.
    /// </summary>
    public Task<bool> PreviousAsync() => _table.MoveFormAsync(_session, -1);

    /// <summary>Saves, then opens the next row in the same form, as the built-in drawer's Next button does. See <see cref="PreviousAsync"/>.</summary>
    public Task<bool> NextAsync() => _table.MoveFormAsync(_session, +1);

    /// <summary>
    /// Closes the edit without saving it. When the form has changes it asks first instead
    /// (<see cref="ConfirmingDiscard"/> turns true) and stays open.
    /// </summary>
    public Task CancelAsync() => _table.CloseFormAsync(_session, ask: true);

    /// <summary>Closes the edit without saving it, and without asking.</summary>
    public Task DiscardAsync() => _table.CloseFormAsync(_session, ask: false);

    /// <summary>Answers Keep editing: the question goes away and the form stays as it was.</summary>
    public void KeepEditing() => _table.KeepEditing(_session);
}

/// <summary>How an edit started, as one editor sees it: the typed text and the popup apply only to the editor the edit started in.</summary>
internal readonly record struct DataTableEditActivation(DataTableEditStart Start, string? TypedText, bool OpenPopup)
{
    /// <summary>An editor the edit did not start in (a row's other cells, the form's other fields).</summary>
    public DataTableEditActivation Elsewhere => new(Start, null, false);
}

/// <summary>
/// The one open edit of a <see cref="BzDataTable{TItem}"/>: which row, which column (Cell mode) or
/// which field to focus (Row, Dialog and Drawer modes), how it started, and the drafts .NET holds.
/// Built-in cell and row editors keep their text in the browser and send it with the commit;
/// template and checkbox editors, and every form field, keep theirs here. What the cells and forms
/// show of it (errors, the message, busy, the discard question) is read through <see cref="Read"/>,
/// which tracks its revision; whoever changes that state calls <see cref="Touch"/>.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
internal sealed class DataTableEditSession<TItem>(TItem item, DataTableEditMode mode, string? focusKey, DataTableEditActivation activation)
{
    private readonly Signal<int> _revision = new(0);

    /// <summary>The row being edited. Re-pointed at the live instance when the rows change.</summary>
    public TItem Item { get; set; } = item;

    public DataTableEditMode Mode { get; } = mode;

    /// <summary>A form mode: Dialog or Drawer.</summary>
    public bool InForm => Mode is DataTableEditMode.Dialog or DataTableEditMode.Drawer;

    /// <summary>Cell mode: the edited column. The other modes: the field that takes focus first.</summary>
    public string? FocusKey { get; } = focusKey;

    /// <summary>How the edit started, for the <see cref="FocusKey"/> editor.</summary>
    public DataTableEditActivation Activation { get; } = activation;

    /// <summary>Quick entry: the typed text that replaces the <see cref="FocusKey"/> cell's value.</summary>
    public string? Seed => Activation.TypedText;

    /// <summary>Typed drafts of template and checkbox editors, by column key.</summary>
    public Dictionary<string, object?> Drafts { get; } = new(StringComparer.Ordinal);

    /// <summary>Text drafts of the built-in text boxes, by column key.</summary>
    public Dictionary<string, string?> Texts { get; } = new(StringComparer.Ordinal);

    /// <summary>How many times code set each column's draft (a custom form's SetValue): a built-in field shows the new value when it moves.</summary>
    public Dictionary<string, Signal<int>> Versions { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The text each built-in cell or row editor started from, fixed for the session: the row's value
    /// can change under an open editor (written by a commit, rolled back by a Reject), and the editor
    /// must keep what was typed rather than re-render to the row's value.
    /// </summary>
    public Dictionary<string, string> Seeds { get; } = new(StringComparer.Ordinal);

    /// <summary>Validation messages, by column key.</summary>
    public Dictionary<string, string> Errors { get; } = new(StringComparer.Ordinal);

    /// <summary>A message for the whole row (a rejected save).</summary>
    public string? Message { get; set; }

    /// <summary>Row and form modes: the table is waiting on <c>OnEdit</c>.</summary>
    public bool Busy { get; set; }

    /// <summary>A form with changes was asked to close: its footer asks Discard or Keep editing.</summary>
    public bool ConfirmingDiscard { get; set; }

    /// <summary>Opened by the form's Previous / Next: no field takes the focus, which stays on the button.</summary>
    public bool Moved { get; set; }

    /// <summary>Row mode, opened from code with a column key: the <see cref="FocusKey"/> editor takes the focus (the grid script looks for <c>data-bz-focus</c>).</summary>
    public bool FocusRequested { get; set; }

    /// <summary>The activation one editor sees: the full one in the column the edit started in.</summary>
    public DataTableEditActivation ActivationFor(string key) =>
        key == FocusKey ? Activation : Activation.Elsewhere;

    /// <summary>The session, with the caller now following its state (tracked).</summary>
    public DataTableEditSession<TItem> Read()
    {
        _ = _revision.Value;
        return this;
    }

    /// <summary>The state changed: whoever read it renders again.</summary>
    public void Touch() => _revision.Value = _revision.Peek() + 1;

    /// <summary>A column's draft-set count, as a signal a built-in form field follows.</summary>
    public Signal<int> VersionOf(string key)
    {
        if (!Versions.TryGetValue(key, out var version)) Versions[key] = version = new Signal<int>(0);
        return version;
    }
}
