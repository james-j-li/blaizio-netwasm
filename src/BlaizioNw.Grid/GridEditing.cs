using System;
using System.Collections.Generic;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

/// <summary>
/// Inline editing with undo: one cell at a time is edited; a commit parses the text by the column's
/// kind (invariant culture), validates it, writes it through the column's Set, and records it.
/// </summary>
public sealed class GridEditing<TRow>
{
    private const int UndoCap = 200;

    private readonly GridModel<TRow> _m;
    private readonly Signal<GridEditSession?> _active = new(null);
    private readonly Signal<bool> _canUndo = new(false);
    private readonly Signal<bool> _canRedo = new(false);
    private readonly List<GridEdit[]> _undo = new();
    private readonly List<GridEdit[]> _redo = new();

    internal GridEditing(GridModel<TRow> model) => _m = model;

    /// <summary>The cell being edited, or null.</summary>
    public IReadOnlySignal<GridEditSession?> Active => _active;

    /// <summary>The session, untracked.</summary>
    internal GridEditSession? Current => _active.Peek();

    public IReadOnlySignal<bool> CanUndo => _canUndo;

    public IReadOnlySignal<bool> CanRedo => _canRedo;

    /// <summary>Hears every value written (edits, undo and redo).</summary>
    public Action<GridEdit>? Edited { get; set; }

    private readonly Signal<int> _stale = new(0);

    /// <summary>Edits since the rows were last sorted and filtered (edited rows may be out of place).</summary>
    internal IReadOnlySignal<int> Stale => _stale;

    /// <summary>Whether a cell can be edited: an editable column on a leaf row.</summary>
    public bool CanEdit(GridCell cell)
    {
        var cols = _m.VisibleColumns.Value;
        if (cell.Row < 0 || cell.Col < 0 || cell.Col >= cols.Count || !cols[cell.Col].Editable)
        {
            return false;
        }

        return _m.RowAt(cell.Row).SourceIndex >= 0;
    }

    /// <summary>Starts editing a cell, with its value or with <paramref name="typed"/> replacing it.</summary>
    public bool Begin(GridCell cell, string? typed = null)
    {
        if (!CanEdit(cell))
        {
            return false;
        }

        var c = _m.VisibleColumns.Value[cell.Col];
        var src = _m.RowAt(cell.Row).SourceIndex;
        if (typed is null && c.Bool is { } b && c.Text is null && c.Options is null)
        {
            // A yes/no cell has nothing to type: Enter, F2 or a double click flips it.
            return SetValue(src, c.Id, !b(_m.Source[src]));
        }

        _active.Value = new GridEditSession(cell, typed ?? EditText(src, c), null);
        return true;
    }

    /// <summary>The editor's text changed (keeps the session's error until the next commit).</summary>
    public void Update(string text)
    {
        if (_active.Peek() is { } s)
        {
            _active.Value = s with { Text = text };
        }
    }

    /// <summary>Parses, validates and writes; on an error the session stays open with the message.</summary>
    public bool Commit(string text)
    {
        if (_active.Peek() is not { } s)
        {
            return false;
        }

        var cols = _m.VisibleList;
        if (s.Cell.Col >= cols.Count)
        {
            Cancel();
            return false;
        }

        var c = cols[s.Cell.Col];
        var src = _m.RowAt(s.Cell.Row).SourceIndex;
        if (src < 0)
        {
            Cancel();
            return false;
        }

        if (!TryParse(c, text, _m.Labels, out var value, out var error) || (error = Check(src, c, value)) is not null)
        {
            _active.Value = new GridEditSession(s.Cell, text, error);
            return false;
        }

        Scheduler.Batch(() =>
        {
            _active.Value = null;
            Write(src, c, value, true);
        });
        return true;
    }

    public void Cancel() => _active.Value = null;

    /// <summary>Validates and writes a value (already typed for the column), and records it for undo.</summary>
    public bool SetValue(int sourceIndex, string columnId, object? value)
    {
        if (_m.FindColumn(columnId) is not { Editable: true } c || sourceIndex < 0 || sourceIndex >= _m.Source.Count)
        {
            return false;
        }

        if (value is string text && c.Kind != GridColumnKind.Text && c.Kind != GridColumnKind.Status)
        {
            if (!TryParse(c, text, _m.Labels, out value, out _))
            {
                return false;
            }
        }

        if (Check(sourceIndex, c, value) is not null)
        {
            return false;
        }

        Write(sourceIndex, c, value, true);
        return true;
    }

    /// <summary>Clears the editable cells of a range as one undo step (Delete).</summary>
    internal int Clear(GridRange range)
    {
        var cols = _m.VisibleList;
        var edits = new List<GridEdit>();
        for (var r = range.Row0; r <= range.Row1; r++)
        {
            var src = _m.RowAt(r).SourceIndex;
            if (src < 0)
            {
                continue;
            }

            for (var k = range.Col0; k <= range.Col1 && k < cols.Count; k++)
            {
                var c = cols[k];
                if (!c.Editable)
                {
                    continue;
                }

                var empty = EmptyOf(c);
                if (Check(src, c, empty) is not null)
                {
                    continue;
                }

                var old = ValueOf(src, c);
                if (Equals(old, empty))
                {
                    continue;
                }

                c.Set?.Invoke(_m.Source[src], empty);
                edits.Add(new GridEdit(src, c.Id, old, empty));
                _m.ValueChanged(c.Id, src);
            }
        }

        if (edits.Count > 0)
        {
            Record(edits.ToArray());
            foreach (var e in edits)
            {
                Edited?.Invoke(e);
            }

            _stale.Value++;
        }

        return edits.Count;
    }

    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        var step = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(step);
        Scheduler.Batch(() =>
        {
            for (var i = step.Length - 1; i >= 0; i--)
            {
                Apply(step[i], undo: true);
            }

            Flags();
        });
    }

    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        var step = _redo[_redo.Count - 1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(step);
        Scheduler.Batch(() =>
        {
            foreach (var e in step)
            {
                Apply(e, undo: false);
            }

            Flags();
        });
    }

    private void Apply(GridEdit e, bool undo)
    {
        if (_m.FindColumn(e.ColumnId) is { Set: { } set } c && e.SourceIndex < _m.Source.Count)
        {
            var value = undo ? e.Old : e.New;
            set(_m.Source[e.SourceIndex], value);
            Edited?.Invoke(new GridEdit(e.SourceIndex, e.ColumnId, undo ? e.New : e.Old, value));
            _m.ValueChanged(c.Id, e.SourceIndex);
        }
    }

    private void Write(int src, GridColumn<TRow> c, object? value, bool record)
    {
        var old = ValueOf(src, c);
        if (Equals(old, value))
        {
            return; // nothing changed: nothing to write or undo
        }

        c.Set?.Invoke(_m.Source[src], value);
        var edit = new GridEdit(src, c.Id, old, value);
        if (record)
        {
            Record([edit]);
        }

        _stale.Value++;
        Edited?.Invoke(edit);
        _m.ValueChanged(c.Id, src);
    }

    private void Record(GridEdit[] step)
    {
        _undo.Add(step);
        if (_undo.Count > UndoCap)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        Flags();
    }

    private void Flags()
    {
        _canUndo.Value = _undo.Count > 0;
        _canRedo.Value = _redo.Count > 0;
    }

    internal void ResetStale() => _stale.Value = 0;

    private string? Check(int src, GridColumn<TRow> c, object? value) => c.Validate?.Invoke(_m.Source[src], value);

    /// <summary>The value as the column's Set takes it: double, DateTime?, bool or string.</summary>
    internal object? ValueOf(int src, GridColumn<TRow> c)
    {
        var row = _m.Source[src];
        if (c.Number is { } n && (c.IsNumeric || c.Text is null))
        {
            return n(row);
        }

        if (c.Date is { } d && c.Text is null)
        {
            return d(row);
        }

        if (c.Bool is { } b && c.Text is null)
        {
            return b(row);
        }

        return c.Text?.Invoke(row);
    }

    private static object? EmptyOf(GridColumn<TRow> c)
    {
        if (c.Number is not null && (c.IsNumeric || c.Text is null))
        {
            return double.NaN;
        }

        if (c.Date is not null && c.Text is null)
        {
            return null;
        }

        if (c.Bool is not null && c.Text is null)
        {
            return false;
        }

        return "";
    }

    /// <summary>The text an editor starts with: a value that parses back exactly (a percent as 12.5 for 0.125).</summary>
    internal string EditText(int src, GridColumn<TRow> c)
    {
        var v = ValueOf(src, c);
        return v switch
        {
            double d when c.Kind == GridColumnKind.Percent => GridFormat.Raw(Math.Round(d * 100, 10)),
            double d => GridFormat.Raw(d),
            DateTime dt => GridFormat.RawDate(dt),
            bool b => b ? "true" : "false",
            null => "",
            _ => v.ToString() ?? "",
        };
    }

    /// <summary>Parses editor text for a column: numbers, dates and booleans by kind; options must match one.</summary>
    internal static bool TryParse(GridColumn<TRow> c, string text, GridLabels labels, out object? value, out string? error)
    {
        error = null;
        value = null;
        if (c.Number is not null && (c.IsNumeric || c.Text is null))
        {
            if (!GridFormat.TryParseNumber(text, c.Kind, out var d))
            {
                error = labels.EnterNumber;
                return false;
            }

            value = d;
            return true;
        }

        if (c.Date is not null && c.Text is null)
        {
            if (!GridFormat.TryParseDate(text, out var date))
            {
                error = labels.EnterDate;
                return false;
            }

            value = date;
            return true;
        }

        if (c.Bool is not null && c.Text is null)
        {
            if (!GridFormat.TryParseBool(text, out var b))
            {
                error = labels.EnterYesOrNo;
                return false;
            }

            value = b;
            return true;
        }

        if (c.Options is { Count: > 0 } options && text.Length > 0)
        {
            var folded = GridFormat.Fold(text.Trim());
            foreach (var o in options)
            {
                if (GridFormat.Fold(o) == folded)
                {
                    value = o;
                    return true;
                }
            }

            error = labels.ChooseOneOf(options);
            return false;
        }

        value = text;
        return true;
    }
}
