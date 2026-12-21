// Port of Blaizio.Ui/Components/Table/BzDataTable.razor's editing: the edit pipeline (BeginEdit, EndEdit,
// Toggle, Clear, Paste from ts/dataTable.ts createGrid, which is upstream's, unchanged), background
// saves with pending and rejected marks, Row mode, and the form editor of the Dialog and Drawer modes.
// .NET owns the data; the script owns the cursor and how an edit starts.
//
// Changed for NetWasm:
// - OnEdit is a Func<..., Task> (upstream's EventCallback): Row and form saves await it.
// - The script awaits BeginEdit and EndEdit; they answer through BzCallbacks.WithAsyncResult.
// - Nothing re-renders: a cell follows the open edit through _edit, its marks through _marksRevision
//   and its row's values through a per-row revision bumped by every write and rollback.
// - Upstream keeps the rows' order while the parent re-renders in answer to OnEdit (RefreshAfterEdit).
//   Here Items is a live list: while OnEdit runs, a new list keeps the current order, replaced records
//   slotting in by RowKey.
// - The form's surface stays drawn through its exit animation (AnimateExit), so its last session is
//   kept rather than dropped on OnExitComplete.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public sealed partial class BzDataTable<TItem>
{
    /// <summary>
    /// How <c>Editable</c> columns edit: one cell at a time, spreadsheet-style (the default), the
    /// whole row in place, or the row as a form in a dialog or a drawer. Any editable column turns
    /// the table into a keyboard grid: arrows, Home / End, PageUp / PageDown and Tab move between
    /// cells, and in Cell mode so does Enter (the other modes open the row with it).
    /// </summary>
    public DataTableEditMode EditMode { get; set; } = DataTableEditMode.Cell;

    /// <summary>
    /// A single click (or tap) on an editable cell edits it in place with the control ready, as a
    /// double-click does: the caret where you clicked, a list or calendar open, the time part under
    /// the pointer. In Row mode it opens the row's editors, in Dialog and Drawer modes the form. Off
    /// (the default), a click selects the cell, so Delete, paste and the arrow keys act on it. The
    /// keyboard is the same either way, and a click on a checkbox or switch flips it. Reactive: a
    /// signal-backed value reaches the grid script when it changes.
    /// </summary>
    public Prop<bool> EditOnClick { get; set; }

    /// <summary>
    /// What the built-in date and time editors say to screen readers (their segments, the calendar
    /// button and popup, the AM/PM toggle) and the time editor's AM and PM text, worded in the
    /// reader's language. Set only the ones you need:
    /// <c>EditorLabels = new DataTableEditorLabels { Day = "...", Hour = "..." }</c>; the rest, and
    /// every one while this is unset, stay English.
    /// </summary>
    public DataTableEditorLabels? EditorLabels { get; set; }

    /// <summary>
    /// Raised once per user action that changed cells: a committed cell, row or form, a toggled
    /// checkbox, a paste or a clear. Columns with a <c>Setter</c> already hold the new values; call
    /// <c>Reject</c> on the arguments to put the old ones back. Required when an editable column has
    /// no setter (a record or an <c>init</c> property): apply the change there. Row and form saves
    /// wait for the returned task (the editors stay open, busy); Cell mode saves run in the
    /// background while the cursor moves on.
    /// </summary>
    public Func<DataTableEditEventArgs<TItem>, Task>? OnEdit { get; set; }

    /// <summary>The form editor's title (Dialog and Drawer modes). Defaults to "Edit row".</summary>
    public string EditFormTitle { get; set; } = "Edit row";

    /// <summary>An optional line under the form editor's title.</summary>
    public string? EditFormDescription { get; set; }

    /// <summary>The form editor's save button. Defaults to "Save".</summary>
    public string EditFormSaveLabel { get; set; } = "Save";

    /// <summary>The form editor's cancel button. Defaults to "Cancel".</summary>
    public string EditFormCancelLabel { get; set; } = "Cancel";

    /// <summary>The question the form's footer asks when a form with changes is closed. Defaults to "Discard your changes?".</summary>
    public string EditFormDiscardQuestion { get; set; } = "Discard your changes?";

    /// <summary>The answer that closes a form with changes without saving. Defaults to "Discard".</summary>
    public string EditFormDiscardLabel { get; set; } = "Discard";

    /// <summary>The answer that keeps a form with changes open. Defaults to "Keep editing".</summary>
    public string EditFormKeepEditingLabel { get; set; } = "Keep editing";

    /// <summary>The drawer's button that saves and opens the row before (Drawer mode). Defaults to "Previous row".</summary>
    public string EditFormPreviousLabel { get; set; } = "Previous row";

    /// <summary>The drawer's button that saves and opens the row after (Drawer mode). Defaults to "Next row".</summary>
    public string EditFormNextLabel { get; set; } = "Next row";

    /// <summary>The name of the form editor's close button, in the dialog's corner or the drawer's header, for screen readers. Defaults to "Close".</summary>
    public string EditFormCloseLabel { get; set; } = "Close";

    /// <summary>
    /// The message for a save refused without one of its own: <c>Reject()</c> called with no
    /// message, or an <c>OnEdit</c> that threw. Defaults to "The change was not saved.".
    /// </summary>
    public string EditRejectedMessage { get; set; } = "The change was not saved.";

    /// <summary>
    /// What screen readers hear after a refused value's message when the focus leaves the table
    /// and the edit is dropped. Defaults to "The edit was discarded.".
    /// </summary>
    public string EditDiscardedMessage { get; set; } = "The edit was discarded.";

    /// <summary>
    /// Words the message for a value the table refuses before saving it: text that is not a number,
    /// a date, a time, true or false, or one of a pick list's options, and a required value left
    /// empty. The context names the problem (<c>Kind</c>), the column (<c>Field</c>, its title), a
    /// pick list's options (<c>Options</c>) and the English message (<c>Message</c>), used while
    /// this is unset. A column's <c>Validate</c> returns its own words.
    /// </summary>
    public Func<CellParseError, string>? EditParseErrorMessage { get; set; }

    /// <summary>
    /// Your own editor for Dialog mode, in place of the built-in dialog, laid out as you like. The
    /// context carries the row, a draft per editable column, the validation messages, and Save /
    /// Cancel. Give your surface's <c>Open</c> and <c>OnOpenChange</c> <c>context.Open</c> and
    /// <c>context.OpenChanged</c>, render any field you keep as built with <c>context.Field(key)</c>,
    /// and while <c>context.ConfirmingDiscard</c> is true ask Discard or Keep editing.
    /// </summary>
    public Slot<DataTableEditForm<TItem>>? EditDialogContent { get; set; }

    /// <summary>
    /// Your own editor for Drawer mode, in place of the built-in drawer: a sheet or drawer of your
    /// own. It receives the same context as <see cref="EditDialogContent"/>, with
    /// <c>context.PreviousAsync</c> and <c>context.NextAsync</c> to save and move between rows.
    /// </summary>
    public Slot<DataTableEditForm<TItem>>? EditDrawerContent { get; set; }

    // Whether any column edits: fixed as the table builds (columns are configuration).
    private bool _editing;
    private readonly Signal<DataTableEditSession<TItem>?> _edit = new(null);
    // The form's session outlives _edit by the dialog's or drawer's exit animation, so its fields stay drawn.
    private readonly Signal<DataTableEditSession<TItem>?> _dialogSession = new(null);
    // Open while a form edit is: also between two rows while Previous / Next moves on.
    private readonly Signal<bool> _formOpen = new(false);
    // Previous / Next: the form saves one row and opens the next without closing in between.
    private bool _moving;
    private readonly Signal<string?> _liveMessage = new(null);
    // OnEdit runs: a new Items list keeps the current order meanwhile (see KeepOrder).
    private int _editEcho;
    private IReadOnlyList<TItem>? _heldView;
    private readonly Dictionary<(object? Row, string Column), CellMark> _cellMarks = new();
    private readonly Signal<int> _marksRevision = new(0);
    private readonly Dictionary<object, Signal<int>> _rowRevisions = new();
    private IBzScriptHandle? _grid;
    private string? _gridSignature;

    private readonly record struct CellMark(int Pending, string? Error);

    private readonly record struct CellWrite(TItem Item, IGridColumn<TItem> Column, object? Value);

    private readonly record struct PendingWrite(TItem Item, IGridColumn<TItem> Column, string Key, object? Old, object? New);

    private readonly record struct CommitOutcome(bool Ok, string? FocusKey = null, string? Message = null);

    /// <summary>
    /// Opens the editor on <paramref name="item"/>: in Cell mode the cell in
    /// <paramref name="columnKey"/> (by default the first editable column), in the other modes the
    /// row, focusing that column's field. For a row action ("Edit"), or right after adding a row.
    /// </summary>
    public async Task BeginEditAsync(TItem item, string? columnKey = null)
    {
        var column = columnKey is null ? null : _columns.Find(c => c.Key == columnKey);
        if (EditMode == DataTableEditMode.Cell)
            column ??= _visible.Peek().Find(c => c.Editor is { } e && !FlipsInPlace(e));
        // Row mode: the editor of the column asked for takes the focus (else the grid script picks
        // the cursor's column or the row's first).
        Action<DataTableEditSession<TItem>>? prepare = EditMode == DataTableEditMode.Row && column?.Editor is not null
            ? session => session.FocusRequested = true
            : null;
        await OpenEditAsync(item, column, new DataTableEditActivation(DataTableEditStart.Code, null, false), prepare);
    }

    /// <summary>
    /// Commits the open edit, as Enter (or the form's Save) would. Returns <see langword="false"/>
    /// when nothing is open or a value is invalid; the editor then stays open, showing why.
    /// </summary>
    public async Task<bool> CommitEditAsync()
    {
        if (_edit.Peek() is not { } session) return false;
        Dictionary<string, string?>? values = null;
        if (!session.InForm && _grid is IBzScriptHandleResults results)
        {
            // The built-in editors hold their text in the browser until a commit sends it.
            var answer = await results.InvokeAsync("values");
            if (answer.Kind == BzJsonKind.Object) values = ReadValues(answer);
        }
        return (await CommitSessionAsync(session, values)).Ok;
    }

    /// <summary>Closes the open edit without saving it (a form too, without asking).</summary>
    public Task CancelEditAsync()
    {
        if (_edit.Peek() is { } session) CloseEdit(session);
        return Task.CompletedTask;
    }

    /// <summary>Whether <paramref name="item"/>'s row (or one of its cells) has an editor open. Tracked: a render lambda that reads it follows the edit.</summary>
    public bool IsEditing(TItem item) => _edit.Value is { } session && SameRow(item, session.Item);

    internal bool IsEditingPeek(TItem item) => _edit.Peek() is { } session && SameRow(item, session.Item);

    // The row's save is running (OnEdit has not returned): its edit actions wait.
    internal bool IsBusy(TItem item) => _edit.Value is { } session && SameRow(item, session.Item) && session.Read().Busy;

    // MARK: interop: called by ts/dataTable.ts

    /// <summary>
    /// Called by the keyboard grid to open an editor on a cell (<paramref name="col"/> is its cell
    /// index). <paramref name="start"/> says how: <c>pointer</c>, <c>key</c> or <c>typing</c>
    /// (<paramref name="seed"/> then holds the typed text); <paramref name="popup"/> asks for the
    /// editor's list or calendar open. Returns whether one opened.
    /// </summary>
    internal Task<bool> BeginEdit(int row, int col, string? seed, string? start, bool popup)
    {
        if (!TryCell(row, col, out var item, out var column)) return Task.FromResult(false);
        var how = start switch
        {
            "pointer" => DataTableEditStart.Pointer,
            "typing" => DataTableEditStart.Typing,
            _ => DataTableEditStart.Key,
        };
        return OpenEditAsync(item, column, new DataTableEditActivation(how, how == DataTableEditStart.Typing ? seed ?? "" : null, popup));
    }

    /// <summary>
    /// Called by the keyboard grid to commit (<paramref name="commit"/>) or cancel the open edit;
    /// <paramref name="values"/> carries the built-in editors' text by column key. The result is
    /// false when a value is invalid: the editor stays open, and the second item names the first
    /// invalid column. With <paramref name="discardOnError"/> (focus left the table) an invalid
    /// edit is dropped instead.
    /// </summary>
    internal async Task<(bool Ok, string? Focus)> EndEdit(bool commit, IReadOnlyDictionary<string, string?>? values, bool discardOnError)
    {
        if (_edit.Peek() is not { } session) return (true, null);
        if (!commit)
        {
            CloseEdit(session);
            return (true, null);
        }

        var outcome = await CommitSessionAsync(session, values);
        if (outcome.Ok) return (true, null);
        if (discardOnError && ReferenceEquals(_edit.Peek(), session) && !session.Busy)
        {
            Scheduler.Batch(() =>
            {
                _liveMessage.Value = $"{outcome.Message} {EditDiscardedMessage}";
                _edit.Value = null;
            });
            return (true, null);
        }
        return (false, outcome.FocusKey);
    }

    /// <summary>Called by the keyboard grid when Space flips a bool cell.</summary>
    internal Task Toggle(int row, int col) =>
        TryCell(row, col, out var item, out var column) && column?.Editor is { Kind: DataTableEditor.Checkbox or DataTableEditor.Switch }
            ? ToggleCellAsync(item, column, DataTableEditStart.Key)
            : Task.CompletedTask;

    /// <summary>Called by the keyboard grid when Delete clears a cell (Cell mode).</summary>
    internal void Clear(int row, int col)
    {
        if (EditMode != DataTableEditMode.Cell || !TryCell(row, col, out var item, out var column) ||
            column?.Editor is not { } editor || !editor.TryGetClearValue(out var cleared))
            return;
        ApplyCells(DataTableEditReason.Clear, [new CellWrite(item, column, cleared)], leadError: null);
    }

    /// <summary>
    /// Called by the keyboard grid with pasted text (Cell mode): one value, or a tab-separated block
    /// copied from a spreadsheet, filled rightwards and down from the cell at
    /// (<paramref name="row"/>, <paramref name="col"/>). Cells past the table's edges, read-only
    /// columns and values that do not parse are skipped; the rest commit as one OnEdit.
    /// </summary>
    internal void Paste(int row, int col, string text)
    {
        if (EditMode != DataTableEditMode.Cell || !_editing) return;
        var rows = NavRows;
        var columns = _visible.Peek();
        var first = col - (Selectable ? 1 : 0);
        if (row < 0 || row >= rows.Count || first < 0 || first >= columns.Count) return;

        var block = TabSeparatedText.Parse(text);
        var writes = new List<CellWrite>();
        string? firstError = null;
        for (var r = 0; r < block.Count && row + r < rows.Count; r++)
        {
            var item = rows[row + r];
            for (var c = 0; c < block[r].Count && first + c < columns.Count; c++)
            {
                var column = columns[first + c];
                if (column.Editor is not { } editor) continue;
                if (editor.TryParse(block[r][c], column.Title ?? column.Key, EditParseErrorMessage, out var value, out var error))
                    writes.Add(new CellWrite(item, column, value));
                else
                    firstError ??= error;
            }
        }
        ApplyCells(DataTableEditReason.Paste, writes, firstError);
    }

    // MARK: the edit pipeline

    private async Task<bool> OpenEditAsync(TItem item, IGridColumn<TItem>? column, DataTableEditActivation activation,
        Action<DataTableEditSession<TItem>>? prepare = null)
    {
        if (!_editing) return false;
        if (_edit.Peek() is { } open)
        {
            if (open.Busy) return false;
            // A leftover edit (its editor scrolled away uncommitted): settle it first.
            if (!(await CommitSessionAsync(open, values: null)).Ok) _edit.Value = null;
        }

        var editor = column?.Editor;
        // Typing over a pick list opens its list (the script types the keys into it, so the
        // highlight jumps to the first option they begin). A form never opens a popup by itself, and
        // typing never opens a form.
        var form = EditMode is DataTableEditMode.Dialog or DataTableEditMode.Drawer;
        var pickList = editor is { HasTemplate: false, Kind: DataTableEditor.Select };
        var hasPopup = pickList || editor is { HasTemplate: true } or { Kind: DataTableEditor.Date };
        activation = activation with
        {
            TypedText = form || editor is null ? null : activation.TypedText,
            OpenPopup = !form && hasPopup && (activation.OpenPopup || (pickList && activation.Start == DataTableEditStart.Typing)),
        };

        DataTableEditSession<TItem> session;
        if (EditMode == DataTableEditMode.Cell)
        {
            // A bool cell flips in place (Toggle) instead of opening an editor.
            if (column is null || editor is null || FlipsInPlace(editor)) return false;
            session = new(item, EditMode, column.Key, activation);
        }
        else
        {
            var focus = editor is not null ? column!.Key : EditColumns(EditMode).FirstOrDefault()?.Key;
            if (focus is null) return false;
            session = new(item, EditMode, focus, activation);
        }

        prepare?.Invoke(session);
        Scheduler.Batch(() =>
        {
            _edit.Value = session;
            if (form)
            {
                _dialogSession.Value = session;
                _formOpen.Value = true;
            }
        });
        return true;
    }

    // Parse, validate and write every changed field of the session, then raise OnEdit: in the
    // background for Cell mode (the cursor moves on), awaited for the other modes (a rejected
    // save keeps the editor open with its drafts).
    private async Task<CommitOutcome> CommitSessionAsync(DataTableEditSession<TItem> session, IReadOnlyDictionary<string, string?>? values)
    {
        if (session.Busy) return new(false);
        var item = session.Item;
        session.Errors.Clear();
        session.Message = null;

        var writes = new List<PendingWrite>();
        foreach (var column in SessionColumns(session))
        {
            var editor = column.Editor!;
            var key = column.Key;
            var title = column.Title ?? key;
            object? next;
            string? error;
            if (values is not null && values.TryGetValue(key, out var text) && text is not null)
            {
                if (editor.Kind == DataTableEditor.Number) text = TypedNumber(text);
                if (!editor.TryParse(text, title, EditParseErrorMessage, out next, out error)) { session.Errors[key] = error; continue; }
            }
            else if (session.Drafts.TryGetValue(key, out var draft))
            {
                // A date or time field left half typed holds no value: a column that needs one refuses it.
                if (draft is null && !editor.AllowsNull)
                {
                    var kind = editor.Kind switch
                    {
                        DataTableEditor.Date => CellParseErrorKind.Date,
                        DataTableEditor.Time => CellParseErrorKind.Time,
                        _ => CellParseErrorKind.Required,
                    };
                    session.Errors[key] = new CellParseError(kind, title, Array.Empty<string>()).Describe(EditParseErrorMessage);
                    continue;
                }
                next = draft;
            }
            else if (session.Texts.TryGetValue(key, out var draftText))
            {
                if (!editor.TryParse(draftText, title, EditParseErrorMessage, out next, out error)) { session.Errors[key] = error; continue; }
            }
            else
                continue; // untouched

            var old = editor.Read(item);
            if (editor.ValuesEqual(old, next)) continue;
            if (editor.Validate(item, next, title) is { } invalid)
            {
                session.Errors[key] = invalid;
                continue;
            }
            writes.Add(new PendingWrite(item, column, key, old, next));
        }

        if (session.Errors.Count > 0)
        {
            var (firstKey, firstMessage) = FirstError(session);
            Scheduler.Batch(() =>
            {
                _liveMessage.Value = firstMessage;
                session.Touch();
            });
            return new(false, firstKey, firstMessage);
        }

        if (writes.Count == 0)
        {
            CloseEdit(session);
            return new(true);
        }

        var args = new DataTableEditEventArgs<TItem>(DataTableEditReason.Edit, ToChanges(writes));

        if (session.Mode == DataTableEditMode.Cell || OnEdit is null)
        {
            Scheduler.Batch(() =>
            {
                Write(writes);
                CloseEdit(session);
            });
            if (OnEdit is not null) RaiseEditInBackground(args, writes);
            return new(true);
        }

        Scheduler.Batch(() =>
        {
            Write(writes);
            session.Busy = true;
            session.Touch();
        });
        _editEcho++;
        Exception? failure = null;
        try
        {
            await InvokeOnEdit(args);
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        finally
        {
            _editEcho--;
        }

        if (failure is not null)
        {
            Scheduler.Batch(() =>
            {
                Rollback(writes);
                session.Busy = false;
                session.Message = EditRejectedMessage;
                _liveMessage.Value = EditRejectedMessage;
                session.Touch();
            });
            Console.Error.WriteLine("BzDataTable: OnEdit failed. " + failure);
            return new(false, null, EditRejectedMessage);
        }

        if (args.Rejected)
        {
            Scheduler.Batch(() =>
            {
                session.Busy = false;
                Rollback(writes);
                foreach (var change in args.Changes)
                {
                    if (args.MessageFor(change) is { } pinned) session.Errors[change.ColumnKey] = pinned;
                }
                session.Message = args.Message ?? EditRejectedMessage;
                _liveMessage.Value = session.Message;
                session.Touch();
            });
            return new(false, session.Errors.Keys.FirstOrDefault(), session.Message);
        }

        Scheduler.Batch(() =>
        {
            session.Busy = false;
            session.Touch();
            CloseEdit(session);
        });
        return new(true);
    }

    // The first error in column order (a dictionary keeps no order on netstandard).
    private (string Key, string Message) FirstError(DataTableEditSession<TItem> session)
    {
        foreach (var column in SessionColumns(session))
        {
            if (session.Errors.TryGetValue(column.Key, out var message)) return (column.Key, message);
        }
        var any = session.Errors.First();
        return (any.Key, any.Value);
    }

    // OnEdit may finish at once or later; either way the table waits on it in one place.
    private Task InvokeOnEdit(DataTableEditEventArgs<TItem> args) => OnEdit?.Invoke(args) ?? Task.CompletedTask;

    private void CloseEdit(DataTableEditSession<TItem> session)
    {
        if (!ReferenceEquals(_edit.Peek(), session)) return;
        Scheduler.Batch(() =>
        {
            _edit.Value = null;
            // A form closing for good (not moving to the next row): the surface closes, and the
            // focus goes back to the row's cell once it has gone.
            if (session.InForm && !_moving)
            {
                _formOpen.Value = false;
                FormClosed(session);
            }
        });
    }

    // Changes that never open an editor: a toggled bool, a paste, a clear.
    private void ApplyCells(DataTableEditReason reason, IReadOnlyList<CellWrite> cells, string? leadError)
    {
        var writes = new List<PendingWrite>();
        var firstError = leadError;
        Scheduler.Batch(() =>
        {
            foreach (var (item, column, value) in cells)
            {
                var editor = column.Editor!;
                var key = column.Key;
                var old = editor.Read(item);
                if (editor.ValuesEqual(old, value)) continue;
                if (editor.Validate(item, value, column.Title ?? key) is { } invalid)
                {
                    firstError ??= invalid;
                    SetMarkError(item, key, invalid);
                    continue;
                }
                writes.Add(new PendingWrite(item, column, key, old, value));
            }

            Write(writes);
            if (firstError is not null) _liveMessage.Value = firstError;
        });
        if (writes.Count > 0 && OnEdit is not null) RaiseEditInBackground(new(reason, ToChanges(writes)), writes);
    }

    private async Task ToggleCellAsync(TItem item, IGridColumn<TItem> column, DataTableEditStart start)
    {
        if (column.Editor is not { } editor) return;
        var flipped = editor.Read(item) is not true;
        if (EditMode == DataTableEditMode.Cell)
        {
            ApplyCells(DataTableEditReason.Edit, [new CellWrite(item, column, flipped)], leadError: null);
            return;
        }
        // The other modes: the press opens the mode's editor with the box already flipped.
        await OpenEditAsync(item, column, new DataTableEditActivation(start, null, false), session => session.Drafts[column.Key] = flipped);
    }

    // Cell-mode saves run in the background: the cursor moves on while OnEdit works (a server round
    // trip, say), the cells carry data-pending meanwhile, and a Reject puts the old values back.
    private void RaiseEditInBackground(DataTableEditEventArgs<TItem> args, List<PendingWrite> writes)
    {
        Scheduler.Batch(() =>
        {
            foreach (var write in writes) AddPending(write.Item, write.Key, +1);
        });
        _ = RunAsync();

        async Task RunAsync()
        {
            Exception? failure = null;
            _editEcho++;
            try
            {
                await InvokeOnEdit(args);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                _editEcho--;
            }

            Scheduler.Batch(() =>
            {
                foreach (var write in writes) AddPending(write.Item, write.Key, -1);
                if (failure is not null || args.Rejected)
                {
                    Rollback(writes);
                    var message = failure is null ? args.Message ?? EditRejectedMessage : EditRejectedMessage;
                    for (var i = 0; i < writes.Count; i++)
                        SetMarkError(writes[i].Item, writes[i].Key, args.MessageFor(args.Changes[i]) ?? message);
                    _liveMessage.Value = message;
                }
            });
            if (failure is not null) Console.Error.WriteLine("BzDataTable: OnEdit failed. " + failure);
        }
    }

    private void Write(List<PendingWrite> writes)
    {
        foreach (var write in writes)
        {
            if (write.Column.Editor is { CanWrite: true } editor) editor.Write(write.Item, write.New);
            SetMarkError(write.Item, write.Key, null);
            TouchRow(write.Item);
        }
    }

    // Put back what Write assigned, unless a later edit has changed the cell again since.
    private void Rollback(List<PendingWrite> writes)
    {
        foreach (var write in writes)
        {
            if (write.Column.Editor is { CanWrite: true } editor && editor.ValuesEqual(editor.Read(write.Item), write.New))
            {
                editor.Write(write.Item, write.Old);
                TouchRow(write.Item);
            }
        }
    }

    private static List<DataTableCellChange<TItem>> ToChanges(List<PendingWrite> writes) =>
        writes.ConvertAll(w => new DataTableCellChange<TItem>(w.Item, w.Key, w.Old, w.New));

    // The columns an edit spans. Row mode: the visible editable ones. A form (Dialog, Drawer): every
    // editable one, since a column hidden from the table is still part of the record.
    private IEnumerable<IGridColumn<TItem>> EditColumns(DataTableEditMode mode) =>
        (mode is DataTableEditMode.Dialog or DataTableEditMode.Drawer ? _arranged.Peek() : _visible.Peek()).Where(c => c.Editor is not null);

    private IEnumerable<IGridColumn<TItem>> SessionColumns(DataTableEditSession<TItem> session) =>
        session.Mode == DataTableEditMode.Cell
            ? _columns.Where(c => c.Key == session.FocusKey && c.Editor is not null)
            : EditColumns(session.Mode);

    // Keep the open edit on its row's live instance (RowKey matches a replaced record), and drop it
    // once the row has left the view (filtered out, another page).
    private void SyncEditSession()
    {
        if (_edit.Peek() is not { } session || session.Busy) return;
        foreach (var row in NavRows)
        {
            if (!SameRow(row, session.Item)) continue;
            session.Item = row;
            return;
        }
        CloseEdit(session);
    }

    // While OnEdit runs, a new Items list (the parent's answer) keeps the rows in their current order,
    // replaced records slotting in by RowKey: an edit never moves the row under the cursor. A list
    // that grew or shrank, or one without a RowKey, runs the full pipeline.
    private IReadOnlyList<TItem>? KeepOrder(IReadOnlyList<TItem>? source)
    {
        var held = _heldView;
        if (_editEcho == 0 || held is null || RowKey is null || source is null || source.Count != held.Count) return null;
        var live = new Dictionary<object, TItem>();
        foreach (var item in source)
        {
            var key = RowKey(item);
            if (!live.ContainsKey(key)) live[key] = item;
        }
        var kept = new List<TItem>(held.Count);
        foreach (var row in held)
        {
            if (live.TryGetValue(RowKey(row), out var current)) kept.Add(current);
        }
        return kept.Count == held.Count ? kept : null;
    }

    private IReadOnlyList<TItem> NavRows => Virtualize && !Paged ? _view.Peek() : _rendered.Peek();

    private bool TryCell(int row, int col, out TItem item, out IGridColumn<TItem>? column)
    {
        var rows = NavRows;
        if (row < 0 || row >= rows.Count)
        {
            item = default!;
            column = null;
            return false;
        }
        item = rows[row];
        var index = col - (Selectable ? 1 : 0);
        var columns = _visible.Peek();
        column = index >= 0 && index < columns.Count ? columns[index] : null;
        return true;
    }

    private bool SameRow(TItem a, TItem b) => _rowComparer.Equals(a, b);

    private CellMark MarkOf(TItem item, string key)
    {
        _ = _marksRevision.Value;
        return _cellMarks.TryGetValue((RowIdentity(item), key), out var mark) ? mark : default;
    }

    private void AddPending(TItem item, string key, int delta)
    {
        var id = (RowIdentity(item), key);
        var mark = _cellMarks.TryGetValue(id, out var m) ? m : default;
        StoreMark(id, mark with { Pending = Math.Max(0, mark.Pending + delta) });
    }

    private void SetMarkError(TItem item, string key, string? error)
    {
        var id = (RowIdentity(item), key);
        var mark = _cellMarks.TryGetValue(id, out var m) ? m : default;
        if (mark.Error == error) return;
        StoreMark(id, mark with { Error = error });
    }

    private void StoreMark((object? Row, string Column) id, CellMark mark)
    {
        if (mark is { Pending: 0, Error: null }) _cellMarks.Remove(id);
        else _cellMarks[id] = mark;
        _marksRevision.Value = _marksRevision.Peek() + 1;
    }

    // A row's values changed under it (a write or a rollback): its cells read them again.
    private Signal<int> RowRevision(TItem item)
    {
        var id = RowIdentity(item) ?? NullKey;
        if (!_rowRevisions.TryGetValue(id, out var revision)) _rowRevisions[id] = revision = new Signal<int>(0);
        return revision;
    }

    private void TouchRow(TItem item)
    {
        var revision = RowRevision(item);
        revision.Value = revision.Peek() + 1;
    }

    private string AriaRowIndex(int index) =>
        ((Paged ? (_currentPage.Peek() - 1) * PageSize : 0) + index + 2).ToString(CultureInfo.InvariantCulture);

    // A bool column without an editor template: its cells hold a checkbox or a switch that flips in
    // place in Cell mode (the other modes open their editor with it flipped).
    private static bool FlipsInPlace(IGridEditor<TItem> editor) =>
        editor is { HasTemplate: false, Kind: DataTableEditor.Checkbox or DataTableEditor.Switch };

    private static object? DraftValue(DataTableEditSession<TItem> session, IGridEditor<TItem> editor, string key) =>
        session.Drafts.TryGetValue(key, out var draft) ? draft : editor.Read(session.Item);

    private static string? DraftText(DataTableEditSession<TItem> session, IGridEditor<TItem> editor, string key) =>
        session.Texts.TryGetValue(key, out var text) ? text
        : editor.Format(session.Drafts.TryGetValue(key, out var draft) ? draft : editor.Read(session.Item));

    // Typing into a text box supersedes a draft code set for the same column.
    private static void WriteDraftText(DataTableEditSession<TItem> session, string key, string? text)
    {
        session.Texts[key] = text;
        session.Drafts.Remove(key);
    }

    // What a cell or row text box starts from, captured on its first render and kept for the session,
    // so a commit's write and a Reject's rollback never reset the text under the user's caret.
    private static string SeedText(DataTableEditSession<TItem> session, IGridEditor<TItem> editor, string key)
    {
        if (!session.Seeds.TryGetValue(key, out var seed))
            session.Seeds[key] = seed = editor.Format(editor.Read(session.Item));
        return seed;
    }

    // A template's context.Commit, or a pick from a cell's list, ends a cell edit (a row or dialog
    // commits as a whole elsewhere). Through the grid script, as Enter would: the focus goes back to
    // the cell before the editor, and the list that held the focus, are rendered away.
    private async Task CommitFromTemplateAsync()
    {
        if (_edit.Peek() is not { Mode: DataTableEditMode.Cell }) return;
        if (_grid is null)
        {
            await CommitEditAsync();
            return;
        }
        _grid.Invoke("commit");
    }

    // The editor kind the grid script works with: how keys act on the column's idle cells, and how it
    // reads an open editor (a text or number field's text travels with the commit; every other
    // control keeps its draft here).
    private static string JsKind(IGridEditor<TItem>? editor) => editor switch
    {
        null => "none",
        { HasTemplate: true } => "custom",
        { Kind: DataTableEditor.Text } => "text",
        { Kind: DataTableEditor.Number } => "number",
        { Kind: DataTableEditor.Select } => "select",
        { Kind: DataTableEditor.Checkbox } => "checkbox",
        { Kind: DataTableEditor.Switch } => "switch",
        { Kind: DataTableEditor.Date } => "date",
        { Kind: DataTableEditor.Time } => "time",
        _ => "none",
    };

    // MARK: cells and editors

    // The parts of a body row an editable table adds: the row's marks, and each cell's state, tab
    // stop and content (the display, or the editor while the cell's edit is open).
    private Content EditRowAttributes(TItem item, Func<string?> index) =>
        Spread(
            Attr("data-bz-row-index", index),
            Virtualize || Paged ? Attr("aria-rowindex", () => int.TryParse(index(), out var i) ? AriaRowIndex(i) : null) : Spread(),
            Attr("data-editing", () => _edit.Value is { } s && s.Mode != DataTableEditMode.Cell && SameRow(item, s.Item) ? "" : null));

    private Node RenderEditableCell(TItem item, IGridColumn<TItem> column, Func<string?> index)
    {
        var editor = column.Editor;
        var key = column.Key;

        // The cell's edit, when one is open on it: the session (Cell mode: its column; Row mode: its row).
        var session = new Computed<DataTableEditSession<TItem>?>(() =>
            _edit.Value is { } s && !s.InForm && editor is not null && SameRow(item, s.Item) &&
            (s.Mode == DataTableEditMode.Row || s.FocusKey == key) ? s : null);
        var rowEdit = new Computed<bool>(() => _edit.Value is { } s && SameRow(item, s.Item));
        string? Error() => session.Value is { } s && s.Read().Errors.TryGetValue(key, out var e) ? e : null;
        bool Pending() => MarkOf(item, key).Pending > 0 || session.Value is { } s && s.Read().Busy;
        string? MarkError() => MarkOf(item, key).Error;
        DataTableCellState State() => new(rowEdit.Value, Error() ?? MarkError(), Pending());

        return Td(
            Attr("data-slot", "table-cell"),
            Class(EditableCellClass(column)),
            PinAttributes(key),
            // The grid's first tab stop, rendered here so Tab reaches the table before its script
            // has attached; from then on the script roves it (and drops copies a re-render adds).
            Attr("tabindex", () => index() == "0" && _visible.Value.Count > 0 && _visible.Value[0].Key == key ? "0" : null),
            Attr("data-editing", () => session.Value is not null ? "" : null),
            Attr("data-pending", () => Pending() ? "" : null),
            Attr("data-invalid", () => Error() is not null || MarkError() is not null ? "" : null),
            Attr("aria-invalid", () => Error() is not null || MarkError() is not null ? "true" : null),
            Attr("title", () => session.Value is null ? MarkError() : null),
            // Save, Cancel or a consumer's own action: the grid script keeps them inside the row's edit.
            column.EditActions ? Attr("data-bz-edit-actions", "") : Spread(),
            Each<DataTableEditSession<TItem>, DataTableEditSession<TItem>>(() => session.Value is { } s ? [s] : Array.Empty<DataTableEditSession<TItem>>(), s => s,
                s => RenderCellEditor(item, column, editor!, key, s, Error, State)),
            When(() => session.Value is null, () => RenderDisplay(item, column, editor, State)));
    }

    private string EditableCellClass(IGridColumn<TItem> column)
    {
        // A pick list's or date's cells frame the mark that opens the editor with its popup: the
        // cell's hover and cursor show it. The cells name their group, so a template (or the pick
        // mark) can follow the cell's cursor and state in CSS. On a touch screen a row is at least
        // a finger tall.
        var pick = HasPickMark(column.Editor) ? "bz-table-cell-pick" : null;
        var edge = column.EdgeToEdge ? "bz-table-cell-edge" : null;
        return Tw.Merge("bz-table-cell", "group/table-cell", pick, edge, column.FrameClass, ColumnClass(column, header: false), "pointer-coarse:h-11");
    }

    // An idle cell: a bool column's checkbox or switch, or the column's own content (with a pick
    // list's or a date's mark at its end). It reads the row again whenever a write changes it.
    private Node RenderDisplay(TItem item, IGridColumn<TItem> column, IGridEditor<TItem>? editor, Func<DataTableCellState> state)
    {
        var revision = RowRevision(item);
        Node Build(int _)
        {
            Content content = editor is { HasDisplayTemplate: false } && FlipsInPlace(editor)
                ? RenderToggle(item, column, editor)
                : HasPickMark(editor)
                    ? RenderWithPickMark(item, column, editor!, state)
                    : RenderStateful(item, column, state);
            return column.EdgeToEdge ? Div(Class("bz-table-cell-fill"), content) : Contents.Of([], new Slot(() => content));
        }
        return Contents.Of([], new Slot(() => Each<int, int>(() => [revision.Value], v => v, Build)));
    }

    // A column's content with the cell's state: built again when the state changes only if the
    // column has a template that shows it.
    private static Content RenderStateful(TItem item, IGridColumn<TItem> column, Func<DataTableCellState> state) =>
        column.UsesCellState
            ? Each<DataTableCellState, DataTableCellState>(() => [state()], s => s, s => Contents.Of([], new Slot(() => column.RenderCell(item, s))))
            : column.RenderCell(item, default);

    // Cell and Row modes: a pick list's or a date's cells carry a chevron or calendar mark at their
    // end, shown on hover and on the active cell (CSS alone). A press on it opens the editor with its
    // list or calendar open (ts/dataTable.ts).
    private bool HasPickMark(IGridEditor<TItem>? editor) =>
        EditMode is DataTableEditMode.Cell or DataTableEditMode.Row &&
        editor is { HasTemplate: false, Kind: DataTableEditor.Select or DataTableEditor.Date };

    private Content RenderWithPickMark(TItem item, IGridColumn<TItem> column, IGridEditor<TItem> editor, Func<DataTableCellState> state) =>
        Spread(
            RenderStateful(item, column, state),
            Span(Class("bz-table-cell-pick-mark"), Attr("data-bz-pick", editor.Kind == DataTableEditor.Date ? "date" : "select"), Attr("aria-hidden", "true"),
                new BzIcon { Icon = editor.Kind == DataTableEditor.Date ? BzGlyphs.Calendar : BzGlyphs.ChevronDown, Attributes = [Class("size-4")] }));

    // The editing cell: its idle display kept underneath, invisible and inert (so the cell keeps its
    // width and the row its height), the editor laid over it, and the validation message below.
    private Node RenderCellEditor(TItem item, IGridColumn<TItem> column, IGridEditor<TItem> editor, string key,
        DataTableEditSession<TItem> session, Func<string?> error, Func<DataTableCellState> state)
    {
        var title = column.Title ?? key;
        var errorId = _gridId + "-error-" + key;
        Content[] attributes =
        [
            Attr("aria-label", title),
            Attr("aria-invalid", () => error() is not null ? "true" : null),
            Attr("aria-describedby", () => error() is not null ? errorId : null),
        ];
        var activation = session.ActivationFor(key);

        Node control = editor.HasTemplate
            ? Contents.Of([], new Slot(() => Each<string?, string>(() => [error()], e => e ?? "", e => editor.RenderTemplate(item, key, title, e, inDialog: false, activation, attributes,
                () => DraftValue(session, editor, key), value => session.Drafts[key] = value,
                CommitFromTemplateAsync, CancelEditAsync))))
            : editor.RenderControl(new DataTableEditorRequest
            {
                Title = title,
                Placement = session.Mode == DataTableEditMode.Row ? DataTableEditorPlacement.Row : DataTableEditorPlacement.Cell,
                Attributes = attributes,
                Align = column.Align,
                Activation = activation,
                Labels = EditorLabels,
                ReadValue = () => DraftValue(session, editor, key),
                WriteValue = value => session.Drafts[key] = value,
                ReadText = () => key == session.FocusKey && session.Seed is not null ? session.Seed : SeedText(session, editor, key),
                WriteText = text => WriteDraftText(session, key, text),
                Commit = CommitFromTemplateAsync,
            });

        return Contents.Of([], new Slot(() => new Content[]
        {
            Span(Class("bz-table-cell-ghost"), Attr("aria-hidden", "true"), Attr("inert", ""),
                RenderDisplay(item, column, editor, state)),
            Div(Class("bz-table-cell-editor"),
                Attr("data-bz-cell-editor", JsKind(editor)),
                column.Align is "center" or "end" ? Attr("data-align", column.Align) : Spread(),
                session.FocusRequested && key == session.FocusKey ? Attr("data-bz-focus", "") : Spread(),
                control),
            When(() => error() is not null, () => Span(Attr("id", errorId), Class("bz-table-cell-error"), Text(() => error() ?? ""))),
        }));
    }

    // A bool cell that is not being edited: a checkbox or a switch. Cell mode flips it in place; the
    // other modes open their editor with it flipped.
    private Content RenderToggle(TItem item, IGridColumn<TItem> column, IGridEditor<TItem> editor)
    {
        var value = editor.Read(item);
        var label = column.Title ?? column.Key;
        if (editor.Kind == DataTableEditor.Switch)
        {
            return new BzSwitch
            {
                Checked = new Signal<bool>(value is true),
                OnCheckedChange = v => { _ = ToggleCellAsync(item, column, DataTableEditStart.Pointer); },
                Attributes = [Attr("aria-label", label), Attr("tabindex", "-1")],
            };
        }
        return new BzCheckbox
        {
            Checked = new Signal<CheckedState>(value is true ? CheckedState.Checked : value is false ? CheckedState.Unchecked : CheckedState.Indeterminate),
            OnCheckedChange = v => { _ = ToggleCellAsync(item, column, DataTableEditStart.Pointer); },
            Attributes = [Attr("aria-label", label), Attr("tabindex", "-1")],
        };
    }

    // MARK: the form editor (Dialog and Drawer modes)

    // Escape, the close button or a press outside: drop the draft, asking first when it changed.
    private void OnFormOpenChanged(bool open)
    {
        if (open || _edit.Peek() is not { InForm: true } session) return;
        // The surface wrote its own close into the signal: it stays open until the form says so.
        _formOpen.Value = true;
        _ = CloseFormAsync(session, ask: true);
    }

    private async Task SubmitFormAsync(DataTableEditSession<TItem> session)
    {
        if (ReferenceEquals(_edit.Peek(), session)) await CommitSessionAsync(session, values: null);
    }

    private DataTableEditForm<TItem> FormContext(DataTableEditSession<TItem> session) => new(
        this,
        session,
        _formOpen,
        EditColumns(session.Mode).Select(c => c.Key).ToList(),
        OnFormOpenChanged);

    private IGridColumn<TItem> FormColumn(DataTableEditSession<TItem> session, string columnKey) =>
        EditColumns(session.Mode).FirstOrDefault(c => c.Key == columnKey)
        ?? throw new ArgumentException($"No editable column has the key {columnKey}.", nameof(columnKey));

    internal TValue GetFormValue<TValue>(DataTableEditSession<TItem> session, string columnKey)
    {
        var editor = FormColumn(session, columnKey).Editor!;
        _ = session.VersionOf(columnKey).Value;
        if (session.Drafts.TryGetValue(columnKey, out var draft)) return draft is TValue typed ? typed : default!;
        if (session.Texts.TryGetValue(columnKey, out var text))
        {
            if (text is TValue same) return same;
            if (editor.TryParse(text, columnKey, null, out var parsed, out _) && parsed is TValue fromText) return fromText;
        }
        return editor.Read(session.Item) is TValue current ? current : default!;
    }

    internal void SetFormValue<TValue>(DataTableEditSession<TItem> session, string columnKey, TValue value)
    {
        var editor = FormColumn(session, columnKey).Editor!;
        var type = Nullable.GetUnderlyingType(editor.ValueType) ?? editor.ValueType;
        if (value is not null && !type.IsInstanceOfType(value))
            throw new ArgumentException(
                $"The {columnKey} column holds {editor.ValueType.Name} values, not {value.GetType().Name}.", nameof(value));
        session.Drafts[columnKey] = value;
        session.Texts.Remove(columnKey);
        var version = session.VersionOf(columnKey);
        version.Value = version.Peek() + 1;
    }

    internal Node FormField(DataTableEditSession<TItem> session, string columnKey) =>
        RenderFormField(session, FormColumn(session, columnKey));

    internal Node FormActions(DataTableEditSession<TItem> session) => RenderFormActions(session);

    internal async Task<bool> SaveFormAsync(DataTableEditSession<TItem> session) =>
        ReferenceEquals(_edit.Peek(), session) && (await CommitSessionAsync(session, values: null)).Ok;

    // Whether any field of the form holds a value other than the row's: what the close guard asks about.
    internal bool HasChanges(DataTableEditSession<TItem> session)
    {
        session.Read();
        foreach (var column in EditColumns(session.Mode))
        {
            var editor = column.Editor!;
            var key = column.Key;
            object? next;
            if (session.Drafts.TryGetValue(key, out var draft)) next = draft;
            else if (session.Texts.TryGetValue(key, out var text))
            {
                // Text that does not parse is still something the user typed.
                if (!editor.TryParse(text, key, null, out next, out _)) return true;
            }
            else continue;
            if (!editor.ValuesEqual(editor.Read(session.Item), next)) return true;
        }
        return false;
    }

    // Closes the form: at once when it holds nothing new (or ask is false); otherwise its footer
    // asks Discard or Keep editing, and a second close request answers Keep editing.
    internal Task CloseFormAsync(DataTableEditSession<TItem> session, bool ask)
    {
        if (!ReferenceEquals(_edit.Peek(), session) || session.Busy) return Task.CompletedTask;
        if (ask && session.ConfirmingDiscard)
        {
            KeepEditing(session);
            return Task.CompletedTask;
        }
        if (ask && HasChanges(session))
        {
            _grid?.Invoke("rememberFocus");
            Scheduler.Batch(() =>
            {
                session.ConfirmingDiscard = true;
                _liveMessage.Value = EditFormDiscardQuestion;
                session.Touch();
            });
            return Task.CompletedTask;
        }
        CloseEdit(session);
        return Task.CompletedTask;
    }

    internal void KeepEditing(DataTableEditSession<TItem> session)
    {
        if (!session.ConfirmingDiscard) return;
        session.ConfirmingDiscard = false;
        session.Touch();
        // Back to the field the user was in, or the footer's Cancel.
        _grid?.Invoke("restoreFocus");
    }

    // The row before or after the form's, in the table's current order among the loaded rows.
    internal bool HasNeighbour(DataTableEditSession<TItem> session, int step)
    {
        session.Read();
        _ = Virtualize && !Paged ? _view.Value : _rendered.Value;
        return TryNeighbour(session, step, out _);
    }

    private bool TryNeighbour(DataTableEditSession<TItem> session, int step, out TItem neighbour)
    {
        var rows = NavRows;
        var index = IndexOfRow(session.Item);
        var next = index + step;
        if (index < 0 || next < 0 || next >= rows.Count)
        {
            neighbour = default!;
            return false;
        }
        neighbour = rows[next];
        return true;
    }

    private int IndexOfRow(TItem item)
    {
        var rows = NavRows;
        for (var i = 0; i < rows.Count; i++)
        {
            if (SameRow(rows[i], item)) return i;
        }
        return -1;
    }

    // Previous / Next: save this row (a refused save stays on it, showing why), then open the
    // neighbour in the same form, focused on the same field's column, without closing in between.
    internal async Task<bool> MoveFormAsync(DataTableEditSession<TItem> session, int step)
    {
        if (!ReferenceEquals(_edit.Peek(), session) || session.Busy || !TryNeighbour(session, step, out _)) return false;
        var column = session.FocusKey is { } key ? _columns.Find(c => c.Key == key) : null;
        var start = session.Activation.Start;
        _moving = true;
        try
        {
            if (!(await CommitSessionAsync(session, values: null)).Ok) return false;
            // The rows may have been replaced in answer to OnEdit: find the neighbour again.
            if (!TryNeighbour(session, step, out var next))
            {
                _formOpen.Value = false;
                FormClosed(session);
                return false;
            }
            return await OpenEditAsync(next, column, new DataTableEditActivation(start, null, false), opened => opened.Moved = true);
        }
        finally
        {
            _moving = false;
        }
    }

    // The form closed for good: the grid puts its cursor on the row the form showed last and focuses
    // it once the surface has gone.
    private void FormClosed(DataTableEditSession<TItem> session)
    {
        var index = IndexOfRow(session.Item);
        if (index >= 0) _grid?.Invoke("formClosed", new BzArgs().Number(index));
    }

    // The built-in dialog, or the consumer's EditDialogContent. The built-in one keeps its header and
    // footer in place while the fields scroll between them, however many columns there are.
    private Content RenderEditDialog()
    {
        if (EditDialogContent is { } custom)
            return Each<DataTableEditSession<TItem>, DataTableEditSession<TItem>>(() => _dialogSession.Value is { } s ? [s] : Array.Empty<DataTableEditSession<TItem>>(), s => s,
                s => Contents.Of([], new Slot(() => custom.With(FormContext(s)))));

        return new BzDialog
        {
            Open = _formOpen,
            OnOpenChange = OnFormOpenChanged,
            ChildContent = new Slot(() => new BzDialogContent
            {
                CloseLabel = EditFormCloseLabel,
                Attributes = [Class("bz-data-table-edit-dialog")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDialogTitle { ChildContent = new Slot(() => EditFormTitle) },
                            string.IsNullOrEmpty(EditFormDescription)
                                ? Spread()
                                : new BzDialogDescription { ChildContent = new Slot(() => EditFormDescription!) },
                        }),
                    },
                    // The form lays out as its two parts (display: contents): the field list, which
                    // scrolls, and the footer, which stays put under it.
                    Each<DataTableEditSession<TItem>, DataTableEditSession<TItem>>(() => _dialogSession.Value is { } s ? [s] : Array.Empty<DataTableEditSession<TItem>>(), s => s, session =>
                        El("form", Class("bz-data-table-edit-form"), Attr("novalidate", ""), OnSubmit(e => { _ = SubmitFormAsync(session); }),
                            Div(Class("bz-data-table-edit-body scrollbar-thin"), RenderFormFields(session)),
                            new BzDialogFooter { ChildContent = new Slot(() => RenderFormActions(session)) })),
                }),
            }),
        }.Render();
    }

    // The built-in drawer, or the consumer's EditDrawerContent: the dialog's form in a sheet at the
    // inline-end edge, full width on narrow screens. Its header holds the title, Previous / Next and
    // the close button; the fields scroll between it and the footer.
    private Content RenderEditDrawer()
    {
        if (EditDrawerContent is { } custom)
            return Each<DataTableEditSession<TItem>, DataTableEditSession<TItem>>(() => _dialogSession.Value is { } s ? [s] : Array.Empty<DataTableEditSession<TItem>>(), s => s,
                s => Contents.Of([], new Slot(() => custom.With(FormContext(s)))));

        return new BzSheet
        {
            Open = _formOpen,
            OnOpenChange = OnFormOpenChanged,
            ChildContent = new Slot(() => new BzSheetContent
            {
                Side = PanelSide.End,
                ShowCloseButton = false,
                Attributes = [Class("bz-data-table-edit-drawer w-full gap-0 sm:max-w-md")],
                ChildContent = new Slot(() => Each<DataTableEditSession<TItem>, DataTableEditSession<TItem>>(() => _dialogSession.Value is { } s ? [s] : Array.Empty<DataTableEditSession<TItem>>(), s => s, session =>
                    Contents.Of([], new Slot(() => new Content[]
                    {
                        // The sheet's own parts lay out with utilities (they beat the components layer).
                        new BzSheetHeader
                        {
                            Attributes = [Class("bz-data-table-edit-drawer-header flex-row items-start")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                Div(Class("bz-data-table-edit-drawer-heading"),
                                    new BzSheetTitle { ChildContent = new Slot(() => EditFormTitle) },
                                    string.IsNullOrEmpty(EditFormDescription)
                                        ? Spread()
                                        : new BzSheetDescription { ChildContent = new Slot(() => EditFormDescription!) }),
                                Div(Class("bz-data-table-edit-drawer-actions"),
                                    RenderDrawerButton(EditFormPreviousLabel, BzGlyphs.ChevronUp,
                                        () => session.Read().Busy || !HasNeighbour(session, -1), () => _ = MoveFormAsync(session, -1)),
                                    RenderDrawerButton(EditFormNextLabel, BzGlyphs.ChevronDown,
                                        () => session.Read().Busy || !HasNeighbour(session, +1), () => _ = MoveFormAsync(session, +1)),
                                    new BzSheetClose
                                    {
                                        RenderAs = new Slot<BzRenderProps>(p => new BzButton
                                        {
                                            Variant = ButtonVariant.Ghost,
                                            Size = ButtonSize.IconSm,
                                            Attributes = [Class("pointer-coarse:size-11"), Splat(p.Attributes)],
                                            ChildContent = new Slot(() => new Content[]
                                            {
                                                new BzIcon { Icon = BzGlyphs.X },
                                                Span(Class("sr-only"), EditFormCloseLabel),
                                            }),
                                        }),
                                    }),
                            }),
                        },
                        El("form", Class("bz-data-table-edit-form"), Attr("novalidate", ""), OnSubmit(e => { _ = SubmitFormAsync(session); }),
                            Div(Class("bz-data-table-edit-drawer-body scrollbar-thin"), RenderFormFields(session)),
                            new BzSheetFooter
                            {
                                Attributes = [Class("bz-data-table-edit-drawer-footer flex-col-reverse sm:flex-row sm:justify-end")],
                                ChildContent = new Slot(() => RenderFormActions(session)),
                            }),
                    })))),
            }),
        }.Render();
    }

    // Previous / Next in the drawer's header: an icon button named by its tooltip.
    private static Node RenderDrawerButton(string label, Icon icon, Func<bool> disabled, Action move) => new BzTooltip
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzTooltipTrigger
            {
                RenderAs = new Slot<BzRenderProps>(trigger => new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    Disabled = new Prop<bool>(disabled),
                    OnClick = move,
                    Attributes = [Attr("aria-label", label), Class("pointer-coarse:size-11"), Splat(trigger.Attributes)],
                    ChildContent = new Slot(() => new BzIcon { Icon = icon }),
                }),
            },
            new BzTooltipContent { ChildContent = new Slot(() => new Content[] { label, new BzTooltipArrow() }) },
        }),
    }.Render();

    private Node RenderFormFields(DataTableEditSession<TItem> session) =>
        Contents.Of([], new Slot(() => new Content[]
        {
            When(() => session.Read().Message is not null,
                () => P(Class("bz-data-table-edit-message"), Attr("role", "alert"), Text(() => session.Read().Message ?? ""))),
            new BzFieldGroup
            {
                ChildContent = new Slot(() => EditColumns(session.Mode).Select(c => (Content)RenderFormField(session, c)).ToArray()),
            },
        }));

    // The footer's buttons: Cancel and Save, or, after a close was asked with changes in the form,
    // the question with Keep editing (which takes the focus) and Discard.
    private Node RenderFormActions(DataTableEditSession<TItem> session) =>
        Contents.Of([], new Slot(() => When(() => session.Read().ConfirmingDiscard,
            () => Div(Class("bz-data-table-edit-confirm"),
                P(Class("bz-data-table-edit-confirm-text"), Attr("role", "alert"), EditFormDiscardQuestion),
                Div(Class("bz-data-table-edit-confirm-actions"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        OnClick = () => KeepEditing(session),
                        Attributes = [Attr("data-bz-autofocus", ""), Class("pointer-coarse:h-11")],
                        ChildContent = new Slot(() => EditFormKeepEditingLabel),
                    },
                    new BzButton
                    {
                        Variant = ButtonVariant.Destructive,
                        OnClick = () => _ = CloseFormAsync(session, ask: false),
                        Attributes = [Class("pointer-coarse:h-11")],
                        ChildContent = new Slot(() => EditFormDiscardLabel),
                    })),
            () => Contents.Of([], new Slot(() => new Content[]
            {
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    OnClick = () => _ = CloseFormAsync(session, ask: true),
                    Attributes = [Attr("data-bz-edit-cancel", ""), Class("pointer-coarse:h-11")],
                    ChildContent = new Slot(() => EditFormCancelLabel),
                },
                new BzButton
                {
                    Type = "submit",
                    Loading = new Prop<bool>(() => session.Read().Busy),
                    Attributes = [Class("pointer-coarse:h-11")],
                    ChildContent = new Slot(() => EditFormSaveLabel),
                },
            })))));

    // One field of the form editor: label, control and message, wired by the Field family. A
    // checkbox or switch sits beside its label. The field of the column the edit started from takes
    // the focus (not after Previous / Next: the focus stays on the button).
    private Node RenderFormField(DataTableEditSession<TItem> session, IGridColumn<TItem> column)
    {
        var editor = column.Editor!;
        var key = column.Key;
        var title = column.Title ?? key;
        string? Error() => session.Read().Errors.TryGetValue(key, out var e) ? e : null;
        var focus = key == session.FocusKey && !session.Moved;
        var inline = FlipsInPlace(editor);
        var version = session.VersionOf(key);

        Node Control(Content[] control) => editor.HasTemplate
            ? Div(Class("bz-data-table-edit-field"), focus ? Attr("data-bz-autofocus", "") : Spread(),
                Each<string?, string>(() => [Error()], e => e ?? "", e => editor.RenderTemplate(session.Item, key, title, e, true, session.ActivationFor(key), control,
                    () => DraftValue(session, editor, key), value => session.Drafts[key] = value,
                    CommitFromTemplateAsync, () => CloseFormAsync(session, ask: true))))
            // Built again when code sets the draft (a custom form's SetValue): it shows the new value.
            : Contents.Of([], new Slot(() => Each<int, int>(() => [version.Value], v => v, _ => editor.RenderControl(new DataTableEditorRequest
            {
                Title = title,
                Placement = DataTableEditorPlacement.Form,
                Attributes = control,
                Align = column.Align,
                Focus = focus,
                Activation = session.ActivationFor(key),
                Labels = EditorLabels,
                ReadValue = () => DraftValue(session, editor, key),
                WriteValue = value => session.Drafts[key] = value,
                ReadText = () => DraftText(session, editor, key),
                WriteText = text => WriteDraftText(session, key, text),
            }))));

        return new BzField
        {
            Orientation = inline ? FieldOrientation.Horizontal : FieldOrientation.Vertical,
            Error = new Prop<string?>(Error),
            ChildContent = new Slot(() => new Content[]
            {
                inline ? Spread() : new BzFieldLabel { ChildContent = new Slot(() => title) },
                new BzFieldControl { ChildContent = new Slot<BzRenderProps>(p => Control(p.Attributes)) },
                inline ? new BzFieldLabel { ChildContent = new Slot(() => title) } : Spread(),
                new BzFieldError(),
            }),
        }.Render();
    }

    // MARK: the script

    private string _gridId = "bz-dt";

    // The keyboard grid (ts/dataTable.ts createGrid): created as the table mounts, then told only when
    // its inputs change - the visible columns and their editor kinds, the mode, the selection column
    // and the row count. Never per keystroke or per move.
    private void MountGrid(Element root)
    {
        if (!_editing) return;
        RequireWritableOrOnEdit();
        var scripts = BzScripts.Current;
        _ = new Effect(() =>
        {
            var options = GridOptions(out var signature);
            if (_grid is null || signature == _gridSignature) return;
            _gridSignature = signature;
            _grid.Invoke("update", new BzArgs().Object(options));
        });
        // The edit follows its row: re-pointed at a replaced record, dropped when the row leaves the view.
        _ = new Effect(() =>
        {
            _ = Virtualize && !Paged ? _view.Value : _rendered.Value;
            Scheduler.Untracked(SyncEditSession);
        });
        OnMount(() =>
        {
            var options = GridOptions(out var signature);
            _gridSignature = signature;
            _grid = scripts.Create("dataTable", "createGrid", new BzArgs()
                .Element(root)
                .Ref(BzCallbacks.WithAsyncResult(OnGridCall))
                .Object(options));
        });
        OnCleanup(() =>
        {
            _grid?.Dispose();
            _grid = null;
        });
    }

    // What the grid script calls: open, end, flip, clear and paste.
    internal async Task<string?> OnGridCall(string method, BzJsonValue args)
    {
        switch (method)
        {
            case "BeginEdit":
            {
                var ok = await BeginEdit(args[0].AsInt(), args[1].AsInt(), args[2].AsString(), args[3].AsString(), args[4].AsBool());
                return ok ? "true" : "false";
            }
            case "EndEdit":
            {
                var values = args[1].Kind == BzJsonKind.Object ? ReadValues(args[1]) : null;
                var (ok, focus) = await EndEdit(args[0].AsBool(), values, args[2].AsBool());
                return new BzJsonWriter().BeginObject().Name("ok").Bool(ok).Name("focus").String(focus).EndObject().ToString();
            }
            case "Toggle":
                await Toggle(args[0].AsInt(), args[1].AsInt());
                return null;
            case "Clear":
                Clear(args[0].AsInt(), args[1].AsInt());
                return null;
            case "Paste":
                Paste(args[0].AsInt(), args[1].AsInt(), args[2].AsString() ?? "");
                return null;
            default:
                return null;
        }
    }

    private static Dictionary<string, string?> ReadValues(BzJsonValue values)
    {
        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var name in values.Names) map[name] = values[name].AsString();
        return map;
    }

    private Action<BzJsonWriter> GridOptions(out string signature)
    {
        var columns = _visible.Value;
        var mode = EditMode switch
        {
            DataTableEditMode.Row => "row",
            DataTableEditMode.Dialog => "dialog",
            DataTableEditMode.Drawer => "drawer",
            _ => "cell",
        };
        var rowCount = (Virtualize && !Paged ? _view.Value : _rendered.Value).Count;
        // The characters that may start typing over a number cell in the current culture: digits,
        // the signs and the decimal separator.
        var format = CultureInfo.CurrentCulture.NumberFormat;
        var numberChars = "0123456789" + format.NegativeSign + format.PositiveSign + format.NumberDecimalSeparator;
        var specs = columns.Select(c => (c.Key, Kind: JsKind(c.Editor))).ToList();
        var selectable = Selectable;
        var editOnClick = EditOnClick.Value;

        void Write(BzJsonWriter w)
        {
            w.Name("mode").String(mode);
            w.Name("columns").BeginArray();
            foreach (var (key, kind) in specs) w.BeginObject().Name("key").String(key).Name("kind").String(kind).EndObject();
            w.EndArray();
            w.Name("selectable").Bool(selectable);
            w.Name("rowCount").Number(rowCount);
            w.Name("numberChars").String(numberChars);
            w.Name("editOnClick").Bool(editOnClick);
        }

        var json = new BzJsonWriter().BeginObject();
        Write(json);
        signature = json.EndObject().ToString();
        return Write;
    }

    // The text of a number cell's field, as the cell parser must read it. The field is a
    // BzInputNumber: it never holds grouping, and it takes "." as the decimal point in every
    // culture, because numeric keypads send it. The cell parser also accepts grouping (pasted
    // "1.234,50" has to work), so where "." groups thousands a typed "1.5" would commit 15.
    // Same rule as the number field itself: a "." with no culture separator beside it is the
    // decimal point.
    internal static string TypedNumber(string text)
    {
        var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        return separator != "." && text.IndexOf(separator, StringComparison.Ordinal) < 0
            ? text.Replace(".", separator)
            : text;
    }

    // An editable column with no setter (a record, an init or read-only property) can only commit
    // through OnEdit; without one every edit would silently snap back.
    private void RequireWritableOrOnEdit()
    {
        if (OnEdit is not null) return;
        var stuck = _columns.Find(c => c.Editor is { CanWrite: false });
        if (stuck is not null)
            throw new InvalidOperationException(
                $"The {stuck.Title ?? stuck.Key} column is Editable, but it has no Setter the table can call (a record, an init or a read-only property). Handle the table's OnEdit and apply the change there.");
    }
}
