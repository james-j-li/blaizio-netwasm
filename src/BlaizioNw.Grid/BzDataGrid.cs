using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid;

/// <summary>
/// A data grid for large tables. The data and its state live in a <see cref="GridModel{TRow}"/>; this
/// renders the toolbar, the header, the rows in view and the status bar around it.
/// <para>
/// The rows are a fixed pool of elements: scrolling changes which row each one shows (its text, its
/// position), and creates no elements. Columns scroll the same way. Pinned columns stay at the sides.
/// The registered <see cref="IGridHost"/> (grid.mjs in the browser) does the per-frame work; without
/// one the grid shows its first 30 rows and handles keys itself.
/// </para>
/// The grid fills its parent's height: give the parent one.
/// </summary>
public sealed partial class BzDataGrid<TRow> : Component
{
    private const int MaxPoolRows = 200;
    private const int MaxPoolCols = 64;
    private const int NoHostRows = 30;
    private const int NoHostCols = 30;

    public GridModel<TRow> Model { get; set; } = null!;
    public bool Toolbar { get; set; } = true;
    public bool StatusBar { get; set; } = true;

    /// <summary>Rows slide to their new places after a sort or filter, and new rows fade in (never with reduced motion).</summary>
    public bool Animate { get; set; } = true;

    /// <summary>More toolbar content (the chart add-on's button goes here).</summary>
    public Slot? ToolbarExtra { get; set; }

    /// <summary>A panel docked at the right at 768 px and wider, below the grid otherwise.</summary>
    public Slot? SidePanel { get; set; }

    /// <summary>Content under an expanded row (planned; not shown yet).</summary>
    public Slot<TRow>? Detail { get; set; }
    public double DetailHeight { get; set; } = 160;

    /// <summary>Shown when no row passes the filters.</summary>
    public Slot? Empty { get; set; }

    public string? AriaLabel { get; set; }

    /// <summary>
    /// The words the grid shows and reads out (the toolbar, menus, filters, status bar, edit errors, what a screen reader
    /// hears); English by default. See <see cref="GridLabels"/>.
    /// </summary>
    public GridLabels Labels { get; set; } = GridLabels.English;

    private GridLabels L => Labels ?? GridLabels.English;

    // ---- per-instance view state (set in Build) ------------------------------------------------------

    private GridModel<TRow> _m = null!;
    private IGridHost? _host;
    private IGridSurface? _surface;
    private string _gid = "";
    private Computed<GridLayout<TRow>> _layout = null!;
    private readonly Signal<int> _rowStart = new(0);
    private readonly Signal<int> _rowEnd = new(0);
    private readonly Signal<int> _colStart = new(0);
    private readonly Signal<int> _colEnd = new(0);
    private readonly Signal<double> _vw = new(1200);
    private readonly Signal<double> _vh = new(600);
    private readonly Signal<string?> _contextMenu = new(null);
    private readonly Signal<(double X, double Y)> _contextAt = new((0, 0));
    private readonly Dictionary<string, Signal<bool>> _menuOpen = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Signal<bool>> _filterOpen = new(StringComparer.Ordinal);
    private Computed<int> _poolRows = null!;
    private Computed<int> _poolCols = null!;
    private Computed<int> _rowEndEff = null!;
    private Computed<int> _colEndEff = null!;
    private readonly List<RowSlot> _rowSlots = new();
    private readonly List<ColSlot> _colSlots = new();
    private Element _root = null!;

    /// <summary>Frames per second and frame time from the browser while scrolling (for the benchmark page).</summary>
    internal Signal<(double Fps, double FrameMs)> Stats { get; } = new((0, 0));

    protected override Node Build()
    {
        var m = _m = Model ?? throw new InvalidOperationException("BzDataGrid needs a Model.");
        m.Labels = L;
        _host = TryInject<IGridHost>(out var h) ? h : null;
        _gid = UseId("bzg");
        var checkboxes = m.Selection.Checkboxes;
        _layout = new Computed<GridLayout<TRow>>(() =>
        {
            _ = m.LayoutVersion.Value;
            return new GridLayout<TRow>(m, m.VisibleColumns.Value, checkboxes);
        }, RefEq<GridLayout<TRow>>.Instance);

        for (var i = 0; i < MaxPoolRows; i++)
        {
            _rowSlots.Add(new RowSlot(i, ItemAt));
        }

        for (var i = 0; i < MaxPoolCols; i++)
        {
            _colSlots.Add(new ColSlot(i));
        }

        _poolRows = new Computed<int>(() => _host is null
            ? NoHostRows
            : Math.Min(MaxPoolRows, GridWindowMath.PoolRows(_vh.Value, m.RowHeight)));
        _poolCols = new Computed<int>(() =>
        {
            var l = _layout.Value;
            if (_host is null)
            {
                return Math.Min(NoHostCols, l.Centre.Count);
            }

            return Math.Min(MaxPoolCols, Math.Min(l.Centre.Count, GridWindowMath.PoolCols(l.Prefix, Math.Max(1, _vw.Value - l.LeftW - l.RightW))));
        });

        // Without a browser the window is the first rows and columns.
        _rowEndEff = new Computed<int>(() => _host is null ? Math.Min(NoHostRows, m.RowCount) : Math.Min(_rowEnd.Value, m.RowCount));
        _colEndEff = new Computed<int>(() => _host is null ? Math.Min(NoHostCols, _layout.Value.Centre.Count) : Math.Min(_colEnd.Value, _layout.Value.Centre.Count));

        // Which row and column each pooled slot shows.
        _ = new Effect(() =>
        {
            var pool = _poolRows.Value;
            var start = _rowStart.Value;
            var end = _rowEndEff.Value;
            for (var k = 0; k < _rowSlots.Count; k++)
            {
                var r = k < pool ? GridWindowMath.RowOfSlot(k, start, pool) : -1;
                _rowSlots[k].Row.Value = r >= 0 && r < end ? r : -1;
            }
        });
        _ = new Effect(() =>
        {
            var pool = _poolCols.Value;
            var start = _colStart.Value;
            var end = _colEndEff.Value;
            for (var k = 0; k < _colSlots.Count; k++)
            {
                var j = k < pool ? GridWindowMath.RowOfSlot(k, start, pool) : -1;
                _colSlots[k].Col.Value = j >= 0 && j < end ? j : -1;
            }
        });

        var viewport = Div(Class("bz-grid-viewport"), Attr("data-slot", "grid-viewport"),
            Div(Class("bz-grid-canvas"), Attr("data-slot", "grid-canvas"),
                Header(),
                Div(Class("bz-grid-layer"), Attr("data-slot", "grid-layer"),
                    Div(Class("bz-grid-rows"), Attr("data-slot", "grid-rows"),
                        Each(() => RowSlotList(), s => s.Index, RenderRow),
                        Overlays()))));

        _root = Div(
            Class("bz-grid-root"),
            Attr("data-slot", "grid-root"),
            Attr("role", () => m.GroupBy.Value.Count > 0 ? "treegrid" : "grid"),
            Attr("tabindex", "0"),
            Attr("aria-label", AriaLabel ?? L.Grid),
            Attr("aria-rowcount", () => Px.I(m.RowCount + 1)),
            Attr("aria-colcount", () => Px.I(_layout.Value.Visible.Count + _layout.Value.ColOffset)),
            Attr("aria-multiselectable", m.Selection.Mode == GridSelectionMode.Multiple ? "true" : "false"),
            Attr("aria-activedescendant", ActiveDescendant),
            _host is null ? OnKeyDown(e => m.Key(e.Key ?? "", Mods(e.Modifiers))) : Spread(),
            viewport,
            EmptyState(),
            ContextMenu(),
            Div(Class("bz-grid-sr"), Attr("aria-live", "polite"), Attr("data-slot", "grid-live"), Text(() => LiveText())));

        if (_host is { } host)
        {
            OnMount(() =>
            {
                _surface = host.Create(_root, viewport, OnMessage);
                m.Attach(_surface);
                _surface.Configure(ConfigJson());
                PushColumns();
                _surface.SetRows(m.RowCount, m.RowHeight);
            });
            OnCleanup(() =>
            {
                m.Attach(null);
                _surface?.Dispose();
                _surface = null;
            });

            // The browser half learns about rows and columns as they change.
            _ = new Effect(() =>
            {
                var count = m.RowCount;
                var rh = m.RowHeight;
                _surface?.SetRows(count, rh);
            });
            _ = new Effect(() =>
            {
                _ = _layout.Value;
                PushColumns();
            });
            _ = new Effect(() =>
            {
                var start = _rowStart.Value;
                _surface?.SetOrigin(start, _colStart.Value);
            });

            // Rows slide after a sort or filter: the browser records where they are before this flush writes the DOM.
            var first = true;
            _ = new Effect(() =>
            {
                _ = m.ViewVersion.Value;
                if (first)
                {
                    first = false;
                    return;
                }

                if (Animate && _surface is { } s)
                {
                    s.FlipBefore();
                    s.FlipAfter(220);
                }
            });
        }

        // An edit refreshes only the slot showing that row (and group rows, whose aggregates may move).
        Action<int> changed = src => Scheduler.Batch(() =>
        {
            foreach (var slot in _rowSlots)
            {
                var item = slot.Item.Value;
                if (src < 0 || item == src || (item < 0 && item != int.MinValue))
                {
                    slot.Data.Value++;
                }
            }
        });
        m.ValuesChanged += changed;
        OnCleanup(() => m.ValuesChanged -= changed);

        // A new view (sorted or filtered again) puts edited rows where they belong: nothing is stale.
        _ = new Effect(() =>
        {
            _ = m.ViewVersion.Value;
            m.Editing.ResetStale();
        });

        // Alt+ArrowDown on a header asks for its menu.
        _ = new Effect(() =>
        {
            if (m.MenuColumn.Value is { } id)
            {
                m.MenuColumn.Value = null;
                MenuSignal(id).Value = true;
            }
        });

        return Div(
            Class("bz-grid"),
            Attr("data-slot", "grid"),
            Attr("data-density", () => m.Density.Value switch { GridDensity.Compact => "compact", GridDensity.Comfy => "comfy", _ => "normal" }),
            Attr("data-animate", Animate ? "true" : "false"),
            Style(() => "--bz-grid-row-h:" + Px.F(m.RowHeight) + "px"),
            Toolbar ? RenderToolbar() : Spread(),
            Div(Class("bz-grid-main"), Attr("data-slot", "grid-main"), Attr("data-panel", SidePanel is null ? "none" : "side"),
                _root,
                SidePanel is not null ? Div(Class("bz-grid-side"), Attr("data-slot", "grid-side"), SidePanel) : Spread()),
            StatusBar ? RenderStatusBar() : Spread(),
            Splat(Attributes));
    }

    private string ConfigJson() =>
        "{\"rowChunk\":" + Px.I(GridWindowMath.RowChunk) + ",\"colChunk\":" + Px.F(GridWindowMath.ColChunkPx)
        + ",\"cap\":" + Px.F(GridWindowMath.ScrollCap) + ",\"animate\":" + (Animate ? "true" : "false")
        + ",\"colOffset\":" + Px.I(_layout.Value.ColOffset) + "}";

    private void PushColumns()
    {
        if (_surface is not { } s)
        {
            return;
        }

        var l = _layout.Value;
        var widths = new double[l.Centre.Count];
        for (var j = 0; j < widths.Length; j++)
        {
            widths[j] = l.Prefix[j + 1] - l.Prefix[j];
        }

        s.SetColumns(widths, l.LeftW, l.RightW);
    }

    private IReadOnlyList<RowSlot> RowSlotList()
    {
        var n = _poolRows.Value;
        return _rowSlots.GetRange(0, Math.Min(n, _rowSlots.Count));
    }

    private IReadOnlyList<ColSlot> ColSlotList()
    {
        var n = _poolCols.Value;
        return _colSlots.GetRange(0, Math.Min(n, _colSlots.Count));
    }

    private int ItemAt(int row)
    {
        if (row < 0)
        {
            return int.MinValue;
        }

        var d = _m.Display;
        return row < d.Count ? d.At(row) : int.MinValue;
    }

    private static GridMods Mods(EventModifiers e) =>
        ((e & EventModifiers.Shift) != 0 ? GridMods.Shift : 0)
        | ((e & (EventModifiers.Ctrl | EventModifiers.Meta)) != 0 ? GridMods.Ctrl : 0)
        | ((e & EventModifiers.Alt) != 0 ? GridMods.Alt : 0);

    // ---- messages from grid.mjs ------------------------------------------------------------------

    private static int Int(string[] p, int i) => i < p.Length && int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static double Dbl(string[] p, int i) => i < p.Length && double.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;

    internal void OnMessage(string msg)
    {
        if (msg.Length < 2)
        {
            return;
        }

        var m = _m;
        if (msg[0] == 'k')
        {
            // k,mods,key (the key last: it may be a comma)
            var comma = msg.IndexOf(',', 2);
            if (comma > 0)
            {
                var mods = (GridMods)Int([msg.Substring(2, comma - 2)], 0);
                m.Key(msg.Substring(comma + 1), mods);
            }

            return;
        }

        var p = msg.Split(',');
        Scheduler.Batch(() =>
        {
            switch (p[0])
            {
                case "w":
                    _rowStart.Value = Int(p, 1);
                    _rowEnd.Value = Int(p, 2);
                    _colStart.Value = Int(p, 3);
                    _colEnd.Value = Int(p, 4);
                    _vw.Value = Dbl(p, 5);
                    _vh.Value = Dbl(p, 6);
                    m.ViewportRows = Math.Max(1, (int)(Dbl(p, 6) / m.RowHeight));
                    break;
                case "p":
                    Press(p[1], Int(p, 2), Int(p, 3), (GridMods)Int(p, 4), Dbl(p, 5), Dbl(p, 6));
                    break;
                case "d":
                    DragTo(new GridCell(Int(p, 1), Int(p, 2)));
                    break;
                case "r":
                case "a":
                    {
                        var cols = m.VisibleList;
                        var c = Int(p, 1);
                        if (c >= 0 && c < cols.Count)
                        {
                            m.SetWidth(cols[c].Id, Dbl(p, 2));
                        }

                        break;
                    }

                case "m":
                    {
                        var cols = m.VisibleList;
                        var from = Int(p, 1);
                        if (from >= 0 && from < cols.Count)
                        {
                            m.Move(cols[from].Id, Int(p, 2));
                        }

                        break;
                    }

                case "s":
                    Stats.Value = (Dbl(p, 1), Dbl(p, 2));
                    break;
            }
        });
    }

    /// <summary>A press from the browser: on a cell, a header, a group toggle or a checkbox.</summary>
    internal void Press(string kind, int row, int col, GridMods mods, double x = 0, double y = 0)
    {
        var m = _m;
        var sel = m.Selection;
        var cols = m.VisibleList;
        switch (kind)
        {
            case "h":
                if (col >= 0 && col < cols.Count)
                {
                    m.ToggleSort(cols[col].Id, (mods & GridMods.Shift) != 0);
                    sel.Active.Value = new GridCell(-1, col);
                }

                break;
            case "g":
                if (m.RowAt(row) is { IsGroup: true } g)
                {
                    m.ToggleGroup(g.GroupId);
                    sel.Active.Value = new GridCell(row, Math.Max(0, sel.Active.Peek()?.Col ?? 0));
                }

                break;
            case "x":
                if (row < 0)
                {
                    if (sel.AllSelected)
                    {
                        sel.ClearRows();
                    }
                    else
                    {
                        sel.SelectAllRows();
                    }
                }
                else
                {
                    sel.SelectRow(row, (mods & GridMods.Shift) != 0 ? GridSelect.Range : GridSelect.Toggle);
                }

                break;
            case "a":
                if (col >= 0 && col < cols.Count)
                {
                    m.AutoSize(cols[col].Id);
                }

                break;
            case "d":
            case "c":
            case "m":
                {
                    if (row < 0 || row >= m.RowCount || col < 0 || col >= cols.Count)
                    {
                        return;
                    }

                    var cell = new GridCell(row, col);
                    if (m.Editing.Current is { } session && session.Cell != cell)
                    {
                        if (!m.Editing.Commit(session.Text))
                        {
                            return;
                        }
                    }

                    if (kind == "m")
                    {
                        if (sel.Range.Peek() is not { } r || !r.Contains(row, col))
                        {
                            m.MoveTo(cell, false);
                        }

                        _contextAt.Value = (x, y);
                        _contextMenu.Value = cols[col].Id;
                        return;
                    }

                    if (kind == "d")
                    {
                        if ((mods & GridMods.Shift) != 0 && sel.Active.Peek() is { Row: >= 0 })
                        {
                            m.MoveTo(cell, true);
                        }
                        else
                        {
                            m.MoveTo(cell, false);
                            if ((mods & GridMods.Ctrl) != 0)
                            {
                                sel.SelectRow(row, GridSelect.Toggle);
                            }
                        }

                        return;
                    }

                    // A double click: edit, or open a group.
                    if (m.RowAt(row) is { IsGroup: true } grp)
                    {
                        m.ToggleGroup(grp.GroupId);
                    }
                    else
                    {
                        m.MoveTo(cell, false);
                        m.Editing.Begin(cell);
                    }

                    break;
                }
        }
    }

    /// <summary>A range drag reached another cell: the range follows without scrolling (the browser scrolls at the edges).</summary>
    private void DragTo(GridCell cell)
    {
        var m = _m;
        var sel = m.Selection;
        if (cell.Row < 0 || cell.Row >= m.RowCount || cell.Col < 0 || cell.Col >= m.VisibleList.Count)
        {
            return;
        }

        var anchor = sel.RangeAnchor ?? sel.Active.Peek() ?? cell;
        sel.RangeAnchor = anchor;
        m.Lead = cell;
        sel.Range.Value = anchor == cell ? null : GridRange.Between(anchor, cell);
    }

    // ---- ids and the live region -----------------------------------------------------------------

    private string CellId(int slotRow, int visibleCol, bool centreSlot, int colSlot) =>
        _gid + "-r" + Px.I(slotRow) + (centreSlot ? "-c" + Px.I(colSlot) : "-p" + Px.I(visibleCol));

    private string HeaderId(string columnId) => _gid + "-h-" + columnId;

    /// <summary>The id of the element showing the active cell, if it is rendered.</summary>
    private string? ActiveDescendant()
    {
        var a = _m.Selection.Active.Value;
        if (a is not { } cell)
        {
            return null;
        }

        var l = _layout.Value;
        if (cell.Col < 0 || cell.Col >= l.Visible.Count)
        {
            return null;
        }

        var place = l.Place(cell.Col);
        var cj = cell.Col - l.Left.Count;
        if (cell.Row < 0)
        {
            if (place.Pane == 1 && (cj < _colStart.Value || cj >= _colEndEff.Value))
            {
                return null;
            }

            return HeaderId(l.Visible[cell.Col].Id);
        }

        var pool = _poolRows.Value;
        var start = _rowStart.Value;
        if (cell.Row < start || cell.Row >= _rowEndEff.Value || cell.Row - start >= pool)
        {
            return null;
        }

        var slot = GridWindowMath.Slot(cell.Row, pool);
        if (place.Pane != 1)
        {
            return CellId(slot, cell.Col, false, 0);
        }

        var cpool = _poolCols.Value;
        if (cj < _colStart.Value || cj >= Math.Min(_colStart.Value + cpool, _colEndEff.Value))
        {
            return null;
        }

        return CellId(slot, cell.Col, true, GridWindowMath.Slot(cj, cpool));
    }

    private string LiveText()
    {
        // Read the cell out only when it is not rendered (assistive technology follows activedescendant otherwise).
        var text = _m.Announcement.Value;
        return ActiveDescendant() is null && _m.Selection.Active.Value is not null ? text : "";
    }

    // ---- the empty state and the context menu ------------------------------------------------------

    private Node EmptyState() =>
        Div(
            Class("bz-grid-empty"),
            Attr("data-slot", "grid-empty"),
            Attr("hidden", () => _m.RowCount == 0 ? null : ""),
            Empty is not null
                ? Empty
                : Div(
                    Class("bz-grid-empty-box"),
                    Div(Class("bz-grid-empty-title"), Text(() => _m.Source.Count == 0 ? L.NoRows : L.NoRowsMatch)),
                    When(() => _m.Filters.Value.Count > 0 || _m.Search.Value.Length > 0, () => Button(
                        Attr("type", "button"),
                        Class("bz-grid-btn"),
                        OnClick(() => _m.ClearFilters()),
                        L.ClearFilters))));

    private Node ContextMenu() =>
        Div(
            Class("bz-grid-ctx-layer"),
            When(() => _contextMenu.Value is not null, () =>
            {
                var m = _m;
                var id = _contextMenu.Peek()!;
                var c = m.FindColumn(id);
                var (x, y) = _contextAt.Peek();
                var menu = Div(
                    Class("bz-grid-ctx"),
                    Attr("role", "menu"),
                    Attr("data-slot", "grid-context-menu"),
                    Attr("data-grid-ui", ""),
                    Attr("tabindex", "-1"),
                    Style("left:" + Px.F(x) + "px;top:" + Px.F(y) + "px"),
                    OnKeyDown(e =>
                    {
                        if (e.Key == "Escape")
                        {
                            CloseContext();
                        }
                    }),
                    CtxItem(L.Copy, "Ctrl+C", () => m.CopySelection()),
                    CtxItem(L.CopyWithHeaders, null, () =>
                    {
                        var r = m.Selection.Range.Peek() ?? (m.Selection.Active.Peek() is { } a ? new GridRange(a.Row, a.Col, a.Row, a.Col) : default);
                        m.Surface?.Copy(m.CopyText(r, true));
                    }),
                    Div(Class("bz-grid-ctx-sep"), Attr("role", "separator")),
                    c is { Filterable: true } ? CtxItem(L.FilterByThisValue, null, () => FilterByActive(c)) : Spread(),
                    When(() => m.Filters.Value.Count > 0, () => CtxItem(L.ClearFilters, null, () => m.ClearFilters())),
                    m.Selection.Mode != GridSelectionMode.None ? CtxItem(L.SelectRow, "Space", () =>
                    {
                        if (m.Selection.Active.Peek() is { Row: >= 0 } a)
                        {
                            m.Selection.SelectRow(a.Row, GridSelect.Toggle);
                        }
                    }) : Spread(),
                    Div(Class("bz-grid-ctx-sep"), Attr("role", "separator")),
                    CtxItem(L.ExportCsv, null, () => m.ExportCsv("export.csv")));
                OnMount(() => menu.Focus());
                OnDocument("pointerdown", e =>
                {
                    if (!e.Inside)
                    {
                        CloseContext();
                    }
                }, within: menu);
                return menu;
            }));

    private Node CtxItem(string label, string? shortcut, Action run) =>
        Button(
            Attr("type", "button"),
            Attr("role", "menuitem"),
            Class("bz-grid-ctx-item"),
            OnClick(() =>
            {
                CloseContext();
                run();
            }),
            Span(label),
            shortcut is null ? Spread() : Span(Class("bz-grid-ctx-key"), shortcut));

    private void CloseContext()
    {
        _contextMenu.Value = null;
        _surface?.Focus();
    }

    private void FilterByActive(GridColumn<TRow> c)
    {
        var m = _m;
        if (m.Selection.Active.Peek() is not { Row: >= 0 } a)
        {
            return;
        }

        var src = m.RowAt(a.Row).SourceIndex;
        if (src < 0)
        {
            return;
        }

        m.SetFilter(c.Id, GridFilters.IsNumericFor(c)
            ? new GridFilter(c.Id, GridFilterOp.Equals, m.GetNumber(src, c))
            : new GridFilter(c.Id, GridFilterOp.Equals, m.KeyText(src, c)));
    }

    internal Signal<bool> MenuSignal(string columnId)
    {
        if (!_menuOpen.TryGetValue(columnId, out var s))
        {
            _menuOpen[columnId] = s = new Signal<bool>(false);
        }

        return s;
    }

    internal Signal<bool> FilterSignal(string columnId)
    {
        if (!_filterOpen.TryGetValue(columnId, out var s))
        {
            _filterOpen[columnId] = s = new Signal<bool>(false);
        }

        return s;
    }
}
