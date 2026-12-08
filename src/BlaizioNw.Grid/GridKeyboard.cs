using System;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

public sealed partial class GridModel<TRow>
{
    private readonly Signal<string?> _menuColumn = new(null);
    private readonly Signal<string> _announce = new("");

    /// <summary>Rows that fit in the viewport (PageUp and PageDown move by this); set by the view.</summary>
    internal int ViewportRows { get; set; } = 20;

    /// <summary>The column whose menu Alt+ArrowDown asked for; the view opens it and clears this.</summary>
    internal Signal<string?> MenuColumn => _menuColumn;

    /// <summary>What a polite live region reads when the active cell moves out of the rendered window.</summary>
    internal IReadOnlySignal<string> Announcement => _announce;

    /// <summary>
    /// The keyboard model (the ARIA grid pattern). <paramref name="key"/> is a DOM key name
    /// (ArrowDown, Enter, a, " "). Returns whether the grid handled it, in which case the browser's
    /// default is prevented.
    /// </summary>
    public bool Key(string key, GridMods mods)
    {
        var handled = false;
        Scheduler.Batch(() => handled = KeyCore(key, mods));
        return handled;
    }

    private bool KeyCore(string key, GridMods mods)
    {
        var shift = (mods & GridMods.Shift) != 0;
        var ctrl = (mods & GridMods.Ctrl) != 0;
        var alt = (mods & GridMods.Alt) != 0;
        var cols = _visible.Peek();
        var rows = RowCount;
        var sel = Selection;

        // While editing, the editor has the keys; only these leave it.
        if (Editing.Active.Value is { } session)
        {
            switch (key)
            {
                case "Escape":
                    Editing.Cancel();
                    return true;
                case "Enter":
                    if (Editing.Commit(session.Text))
                    {
                        MoveTo(new GridCell(Math.Min(rows - 1, session.Cell.Row + (shift ? -1 : 1)), session.Cell.Col), false);
                    }

                    return true;
                case "Tab":
                    if (Editing.Commit(session.Text))
                    {
                        var next = Step(session.Cell, shift ? -1 : 1, cols.Count, rows);
                        MoveTo(next, false);
                        Editing.Begin(next);
                    }

                    return true;
                default:
                    return false;
            }
        }

        if (cols.Count == 0)
        {
            return false;
        }

        var active = sel.Active.Peek() ?? new GridCell(rows > 0 ? 0 : -1, 0);
        if (sel.Active.Peek() is null && key is "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight" or "Home" or "End" or "PageUp" or "PageDown")
        {
            MoveTo(active, false);
            return true;
        }

        active = new GridCell(Math.Max(-1, Math.Min(rows - 1, active.Row)), Math.Max(0, Math.Min(cols.Count - 1, active.Col)));
        var lead = shift && sel.Range.Peek() is { } && Lead is { } l ? l : active;

        // The header row.
        if (active.Row < 0)
        {
            var col = cols[active.Col];
            switch (key)
            {
                case "Enter":
                case " ":
                case "Space":
                    ToggleSort(col.Id, shift);
                    return true;
                case "ArrowDown" when alt:
                    _menuColumn.Value = col.Id;
                    return true;
                case "ArrowDown":
                    if (rows > 0)
                    {
                        MoveTo(new GridCell(0, active.Col), false);
                    }

                    return true;
                case "ArrowLeft":
                    MoveTo(new GridCell(-1, Math.Max(0, active.Col - 1)), false);
                    return true;
                case "ArrowRight":
                    MoveTo(new GridCell(-1, Math.Min(cols.Count - 1, active.Col + 1)), false);
                    return true;
                case "Home":
                    MoveTo(new GridCell(-1, 0), false);
                    return true;
                case "End":
                    MoveTo(new GridCell(-1, cols.Count - 1), false);
                    return true;
                case "ContextMenu":
                    _menuColumn.Value = col.Id;
                    return true;
                default:
                    return false;
            }
        }

        var view = RowAt(active.Row);
        switch (key)
        {
            case "ArrowUp":
                if (ctrl)
                {
                    MoveTo(new GridCell(0, lead.Col), shift);
                }
                else if (!shift && lead.Row == 0)
                {
                    MoveTo(new GridCell(-1, active.Col), false);
                }
                else
                {
                    MoveTo(new GridCell(Math.Max(0, lead.Row - 1), lead.Col), shift);
                }

                return true;
            case "ArrowDown":
                MoveTo(new GridCell(ctrl ? rows - 1 : Math.Min(rows - 1, lead.Row + 1), lead.Col), shift);
                return true;
            case "ArrowLeft":
                if (view.IsGroup && !shift && !ctrl && GroupAt(active.Row) is { Expanded: true } open)
                {
                    ToggleGroup(open.Id);
                    return true;
                }

                MoveTo(new GridCell(lead.Row, ctrl ? 0 : Math.Max(0, lead.Col - 1)), shift);
                return true;
            case "ArrowRight":
                if (view.IsGroup && !shift && !ctrl && GroupAt(active.Row) is { Expanded: false } closed)
                {
                    ToggleGroup(closed.Id);
                    return true;
                }

                MoveTo(new GridCell(lead.Row, ctrl ? cols.Count - 1 : Math.Min(cols.Count - 1, lead.Col + 1)), shift);
                return true;
            case "Home":
                MoveTo(ctrl ? new GridCell(0, 0) : new GridCell(lead.Row, 0), shift);
                return true;
            case "End":
                MoveTo(ctrl ? new GridCell(rows - 1, cols.Count - 1) : new GridCell(lead.Row, cols.Count - 1), shift);
                return true;
            case "PageUp":
                MoveTo(new GridCell(Math.Max(0, lead.Row - Math.Max(1, ViewportRows - 1)), lead.Col), shift);
                return true;
            case "PageDown":
                MoveTo(new GridCell(Math.Min(rows - 1, lead.Row + Math.Max(1, ViewportRows - 1)), lead.Col), shift);
                return true;
            case "a" or "A" when ctrl:
                if (rows > 0)
                {
                    sel.RangeAnchor = new GridCell(0, 0);
                    Lead = new GridCell(rows - 1, cols.Count - 1);
                    sel.Range.Value = new GridRange(0, 0, rows - 1, cols.Count - 1);
                    sel.SelectAllRows();
                }

                return true;
            case "c" or "C" when ctrl:
                CopySelection();
                return true;
            case "z" or "Z" when ctrl && shift:
            case "y" or "Y" when ctrl:
                Editing.Redo();
                return true;
            case "z" or "Z" when ctrl:
                Editing.Undo();
                return true;
            case " ":
            case "Space":
                if (ctrl)
                {
                    sel.RangeAnchor = new GridCell(0, active.Col);
                    Lead = new GridCell(rows - 1, active.Col);
                    sel.Range.Value = new GridRange(0, active.Col, rows - 1, active.Col);
                }
                else if (shift)
                {
                    sel.RangeAnchor = new GridCell(active.Row, 0);
                    Lead = new GridCell(active.Row, cols.Count - 1);
                    sel.Range.Value = new GridRange(active.Row, 0, active.Row, cols.Count - 1);
                    sel.SelectRow(active.Row, GridSelect.Replace);
                }
                else if (view.IsGroup)
                {
                    ToggleGroup(view.GroupId);
                }
                else
                {
                    sel.SelectRow(active.Row, GridSelect.Toggle);
                }

                return true;
            case "Enter":
            case "F2":
                if (view.IsGroup)
                {
                    ToggleGroup(view.GroupId);
                    return true;
                }

                Editing.Begin(active);
                return true;
            case "Delete":
            case "Backspace":
                Editing.Clear(sel.Range.Peek() ?? new GridRange(active.Row, active.Col, active.Row, active.Col));
                return true;
            case "Escape":
                if (sel.Range.Peek() is not null)
                {
                    sel.Range.Value = null;
                    return true;
                }

                return false;
            case "ContextMenu":
                _menuColumn.Value = cols[active.Col].Id;
                return true;
        }

        // A printable character starts editing with it, replacing the value.
        if (!ctrl && !alt && key.Length == 1 && key[0] >= ' ' && Editing.CanEdit(active))
        {
            Editing.Begin(active, key);
            return true;
        }

        return false;
    }

    /// <summary>The far corner of the range, which Shift+arrows move.</summary>
    internal GridCell? Lead { get; set; }

    private static GridCell Step(GridCell c, int dir, int cols, int rows)
    {
        var col = c.Col + dir;
        var row = c.Row;
        if (col >= cols)
        {
            col = 0;
            row = Math.Min(rows - 1, row + 1);
        }
        else if (col < 0)
        {
            col = cols - 1;
            row = Math.Max(0, row - 1);
        }

        return new GridCell(row, col);
    }

    /// <summary>Moves the active cell (or, with <paramref name="extend"/>, the range's far corner) and scrolls it into view.</summary>
    internal void MoveTo(GridCell to, bool extend)
    {
        var sel = Selection;
        var cols = _visible.Peek().Count;
        to = new GridCell(Math.Max(-1, Math.Min(RowCount - 1, to.Row)), Math.Max(0, Math.Min(cols - 1, to.Col)));
        if (extend && to.Row >= 0)
        {
            var anchor = sel.RangeAnchor ?? sel.Active.Peek() ?? to;
            if (anchor.Row < 0)
            {
                anchor = new GridCell(0, anchor.Col);
            }

            sel.RangeAnchor = anchor;
            Lead = to;
            sel.Range.Value = GridRange.Between(anchor, to);
            if (sel.Active.Peek() is null)
            {
                sel.Active.Value = anchor;
            }
        }
        else
        {
            sel.Active.Value = to;
            sel.RangeAnchor = to;
            Lead = null;
            sel.Range.Value = null;
        }

        Reveal(to);
    }

    /// <summary>Scrolls a cell into view and, when it is outside the rendered window, says where focus is.</summary>
    internal void Reveal(GridCell cell)
    {
        if (cell.Row >= 0)
        {
            _surface?.ScrollTo(cell.Row, CentreIndex(cell.Col));
            RevealRequest.Value = cell;
        }

        var cols = _visible.Peek();
        if (cell.Col < cols.Count)
        {
            var c = cols[cell.Col];
            string text;
            if (cell.Row < 0)
            {
                text = c.Title + ", column header";
            }
            else
            {
                var v = RowAt(cell.Row);
                text = v.IsGroup && GroupAt(cell.Row) is { } g
                    ? "Group " + (g.Key.Length == 0 ? "(blank)" : g.Key) + ", " + g.LeafCount.ToString("N0", Inv) + " rows, " + (g.Expanded ? "expanded" : "collapsed")
                    : "Row " + (cell.Row + 1).ToString(Inv) + ", " + c.Title + ", " + (v.SourceIndex >= 0 ? GetText(v.SourceIndex, c) : "");
            }

            _announce.Value = text;
        }
    }

    /// <summary>The last cell asked to be revealed; the view without a browser follows it.</summary>
    internal Signal<GridCell?> RevealRequest { get; } = new(null);

    /// <summary>A visible column's index among the centre columns, or -1 when it is pinned.</summary>
    internal int CentreIndex(int visibleCol)
    {
        var cols = _visible.Peek();
        var left = 0;
        foreach (var c in cols)
        {
            if (_state[c.Id].Pin == GridPin.Left)
            {
                left++;
            }
        }

        if (visibleCol < left || visibleCol >= cols.Count || _state[cols[visibleCol].Id].Pin == GridPin.Right)
        {
            return -1;
        }

        return visibleCol - left;
    }

    /// <summary>Scrolls a display row (and a column) into view.</summary>
    public void ScrollTo(int displayRow, string? columnId = null)
    {
        var col = -1;
        if (columnId is not null && FindColumn(columnId) is { } c)
        {
            col = IndexOfVisible(c);
        }

        _surface?.ScrollTo(displayRow, col < 0 ? -1 : CentreIndex(col));
        RevealRequest.Value = new GridCell(displayRow, Math.Max(0, col));
    }
}
