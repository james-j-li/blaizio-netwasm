using System;
using System.Collections.Generic;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

/// <summary>What the selection needs to know about the view.</summary>
internal interface ISelectionHost
{
    /// <summary>The source index at a display row; -1 for a group row or outside.</summary>
    int SourceAt(int displayRow);

    int RowCount { get; }

    /// <summary>The filtered leaves, by source index.</summary>
    ReadOnlySpan<int> Leaves { get; }

    /// <summary>Whether a source row passes the current filters (O(1) after the first call per view).</summary>
    bool InView(int sourceIndex);
}

/// <summary>
/// The grid's selection: the active cell, one rectangular range of cells, and a set of selected rows
/// (by source index, so it survives sorting). Selecting all rows is O(1): it is stored as "all but these".
/// </summary>
public sealed class GridSelection
{
    private readonly ISelectionHost _host;
    private readonly HashSet<int> _rows = new();
    private readonly Signal<int> _rowsVersion = new(0);
    private bool _all;
    private int _anchor = -1;

    internal GridSelection(ISelectionHost host) => _host = host;

    public GridSelectionMode Mode { get; set; } = GridSelectionMode.Multiple;

    /// <summary>Shows a checkbox column for selecting rows.</summary>
    public bool Checkboxes { get; set; }

    /// <summary>The cell with the keyboard focus. Row -1 is the header row.</summary>
    public Signal<GridCell?> Active { get; } = new(null);

    /// <summary>The selected range of cells, normalized; null when only the active cell is selected.</summary>
    public Signal<GridRange?> Range { get; } = new(null);

    /// <summary>Changes when the selected rows change.</summary>
    public IReadOnlySignal<int> RowsVersion => _rowsVersion;

    /// <summary>Where a range drag or Shift+arrow started.</summary>
    internal GridCell? RangeAnchor { get; set; }

    /// <summary>Selected rows that pass the current filters.</summary>
    public int SelectedRowCount
    {
        get
        {
            if (!_all)
            {
                var n = 0;
                foreach (var i in _rows)
                {
                    if (_host.InView(i))
                    {
                        n++;
                    }
                }

                return n;
            }

            var except = 0;
            foreach (var i in _rows)
            {
                if (_host.InView(i))
                {
                    except++;
                }
            }

            return _host.Leaves.Length - except;
        }
    }

    /// <summary>Whether every row in view is selected.</summary>
    public bool AllSelected => _host.Leaves.Length > 0 && SelectedRowCount == _host.Leaves.Length;

    public bool IsRowSelected(int sourceIndex) => _all != _rows.Contains(sourceIndex);

    /// <summary>The selected rows that pass the current filters, in view order.</summary>
    public IEnumerable<int> SelectedSourceIndexes()
    {
        var leaves = _host.Leaves.ToArray();
        foreach (var i in leaves)
        {
            if (IsRowSelected(i))
            {
                yield return i;
            }
        }
    }

    /// <summary>Selects a display row: alone, toggled, or the range from the last selected row.</summary>
    public void SelectRow(int displayRow, GridSelect how)
    {
        if (Mode == GridSelectionMode.None)
        {
            return;
        }

        var src = _host.SourceAt(displayRow);
        if (src < 0)
        {
            return;
        }

        if (Mode == GridSelectionMode.Single)
        {
            var was = IsRowSelected(src);
            Reset();
            if (!(how == GridSelect.Toggle && was))
            {
                Set(src, true);
            }

            _anchor = displayRow;
            Bump();
            return;
        }

        switch (how)
        {
            case GridSelect.Replace:
                Reset();
                Set(src, true);
                _anchor = displayRow;
                break;
            case GridSelect.Toggle:
                Set(src, !IsRowSelected(src));
                _anchor = displayRow;
                break;
            case GridSelect.Range:
                {
                    var from = _anchor >= 0 && _anchor < _host.RowCount ? _anchor : displayRow;
                    var lo = Math.Min(from, displayRow);
                    var hi = Math.Max(from, displayRow);
                    for (var r = lo; r <= hi; r++)
                    {
                        var s = _host.SourceAt(r);
                        if (s >= 0)
                        {
                            Set(s, true);
                        }
                    }

                    break;
                }
        }

        Bump();
    }

    /// <summary>Selects every row that passes the filters, in O(1).</summary>
    public void SelectAllRows()
    {
        if (Mode != GridSelectionMode.Multiple)
        {
            return;
        }

        _rows.Clear();
        _all = true;
        Bump();
    }

    public void ClearRows()
    {
        if (!_all && _rows.Count == 0)
        {
            return;
        }

        Reset();
        _anchor = -1;
        Bump();
    }

    /// <summary>Selects or deselects one row by source index.</summary>
    public void SetRowSelected(int sourceIndex, bool selected)
    {
        if (Mode == GridSelectionMode.None || IsRowSelected(sourceIndex) == selected)
        {
            return;
        }

        if (Mode == GridSelectionMode.Single && selected)
        {
            Reset();
        }

        Set(sourceIndex, selected);
        Bump();
    }

    private void Reset()
    {
        _rows.Clear();
        _all = false;
    }

    private void Set(int src, bool selected)
    {
        // _rows holds the exceptions to _all.
        if (selected != _all)
        {
            _rows.Add(src);
        }
        else
        {
            _rows.Remove(src);
        }
    }

    private void Bump() => _rowsVersion.Value++;
}
