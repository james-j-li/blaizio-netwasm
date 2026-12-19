using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

/// <summary>
/// A grid's data and state: the rows, the columns and their layout, the sort, filters, search and
/// grouping, the selection, editing with undo, and the keyboard model. <see cref="BzDataGrid{TRow}"/>
/// shows it. Everything here works without a browser, so tests drive it directly.
/// </summary>
public sealed partial class GridModel<TRow>
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>The words of the grid showing this model (<see cref="BzDataGrid{TRow}.Labels"/>), for what it announces and the chart add-on.</summary>
    public GridLabels Labels { get; internal set; } = GridLabels.English;

    private readonly List<GridColumn<TRow>> _columns;
    private readonly Dictionary<string, GridColumn<TRow>> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ColState> _state = new(StringComparer.Ordinal);
    private readonly List<GridColumn<TRow>> _order;
    private readonly Signal<IReadOnlyList<GridColumn<TRow>>> _visible;
    private readonly Signal<int> _layoutVersion = new(0);
    private readonly Signal<int> _dataVersion = new(0);
    private readonly Signal<int> _sourceEpoch = new(0);
    private readonly Signal<int> _expandEpoch = new(0);
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
    private readonly Computed<GridLeaves> _leaves;
    private readonly Computed<DisplayRows> _display;
    private readonly Computed<int> _viewVersion;
    private readonly GridPipeline<TRow> _pipeline;
    private int _viewCounter;
    private bool _defaultExpanded;
    private IGridSurface? _surface;

    public GridModel(IGridSource<TRow> source, IEnumerable<GridColumn<TRow>> columns)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        _columns = new List<GridColumn<TRow>>(columns ?? throw new ArgumentNullException(nameof(columns)));
        foreach (var c in _columns)
        {
            if (_byId.ContainsKey(c.Id))
            {
                throw new ArgumentException("Two columns have the id '" + c.Id + "'.", nameof(columns));
            }

            _byId[c.Id] = c;
            _state[c.Id] = new ColState { Width = Clamp(c, c.Width), Pin = c.Pin, Hidden = c.Hidden };
        }

        _order = new List<GridColumn<TRow>>(_columns);
        _visible = new Signal<IReadOnlyList<GridColumn<TRow>>>(ComputeVisible());
        _pipeline = new GridPipeline<TRow>(this);
        Selection = new GridSelection(new SelectionHost(this));
        Editing = new GridEditing<TRow>(this);

        _leaves = new Computed<GridLeaves>(
            () =>
            {
                _ = _sourceEpoch.Value;
                var sorts = Sorts.Value;
                var filters = Filters.Value;
                var search = Search.Value;
                var groupBy = GroupBy.Value;
                return _pipeline.Run(sorts, filters, search ?? "", groupBy);
            },
            RefEq<GridLeaves>.Instance);
        _display = new Computed<DisplayRows>(
            () =>
            {
                var leaves = _leaves.Value;
                _ = _expandEpoch.Value;
                var size = PageSize.Value;
                var page = Page.Value;
                return BuildDisplay(leaves, size, page);
            },
            RefEq<DisplayRows>.Instance);
        _viewVersion = new Computed<int>(() => _display.Value.Version);

        Source.Changed += OnSourceChanged;
    }

    public static GridModel<TRow> From(IReadOnlyList<TRow> rows, params GridColumn<TRow>[] columns) =>
        new(new GridListSource<TRow>(rows), columns);

    public IGridSource<TRow> Source { get; }

    /// <summary>Every column, in the order given.</summary>
    public IReadOnlyList<GridColumn<TRow>> Columns => _columns;

    /// <summary>The shown columns in display order: left pins, the centre, right pins.</summary>
    public IReadOnlySignal<IReadOnlyList<GridColumn<TRow>>> VisibleColumns => _visible;

    public Signal<IReadOnlyList<GridSort>> Sorts { get; } = new(Array.Empty<GridSort>());
    public Signal<IReadOnlyList<GridFilter>> Filters { get; } = new(Array.Empty<GridFilter>());
    public Signal<string> Search { get; } = new("");
    public Signal<IReadOnlyList<string>> GroupBy { get; } = new(Array.Empty<string>());
    public Signal<GridDensity> Density { get; } = new(GridDensity.Normal);

    /// <summary>Rows per page; 0 turns paging off.</summary>
    public Signal<int> PageSize { get; } = new(0);

    /// <summary>The page shown, from 0.</summary>
    public Signal<int> Page { get; } = new(0);

    /// <summary>Changes when the set or order of rows changes.</summary>
    public IReadOnlySignal<int> ViewVersion => _viewVersion;

    /// <summary>Changes when a value changes (an edit, undo, the source's Changed).</summary>
    public IReadOnlySignal<int> DataVersion => _dataVersion;

    /// <summary>Changes when a column's order, width, pin or visibility changes.</summary>
    public IReadOnlySignal<int> LayoutVersion => _layoutVersion;

    /// <summary>Display rows on the current page (group headers included).</summary>
    public int RowCount => _display.Value.Count;

    /// <summary>Rows that pass the filters and search.</summary>
    public int LeafCount => _leaves.Value.Count;

    /// <summary>Display rows across all pages.</summary>
    public int TotalRowCount => _display.Value.Total;

    /// <summary>The number of pages; 1 when paging is off.</summary>
    public int PageCount
    {
        get
        {
            var d = _display.Value;
            return d.PageSize <= 0 ? 1 : Math.Max(1, (d.Total + d.PageSize - 1) / d.PageSize);
        }
    }

    public GridSelection Selection { get; }

    public GridEditing<TRow> Editing { get; }

    /// <summary>Filtered and sorted leaves (in group order when grouped), by source index: what charts read.</summary>
    public ReadOnlySpan<int> ViewSourceIndexes
    {
        get
        {
            var l = _leaves.Value;
            return new ReadOnlySpan<int>(l.Order, 0, l.Count);
        }
    }

    /// <summary>Whether group rows start expanded (default false).</summary>
    public bool GroupsStartExpanded
    {
        get => _defaultExpanded;
        set
        {
            if (_defaultExpanded != value)
            {
                _defaultExpanded = value;
                _expanded.Clear();
                _expandEpoch.Value++;
            }
        }
    }

    public GridViewRow RowAt(int displayRow)
    {
        var d = _display.Value;
        if (displayRow < 0 || displayRow >= d.Count)
        {
            return new GridViewRow(-1, -1, 0);
        }

        var v = d.At(displayRow);
        if (v >= 0)
        {
            return new GridViewRow(v, -1, d.Leaves.Roots is null ? 0 : d.Depth);
        }

        var g = d.Leaves.Groups[~v];
        return new GridViewRow(-1, g.Id, g.Level);
    }

    public GridGroupInfo? GroupAt(int displayRow)
    {
        var r = RowAt(displayRow);
        if (r.GroupId < 0)
        {
            return null;
        }

        var g = _display.Value.Leaves.Groups[r.GroupId];
        return new GridGroupInfo(g.Id, g.Level, g.ColumnId, g.Key, g.LeafCount, IsExpanded(g));
    }

    /// <summary>The display row of a source row, or -1 when it is not shown (filtered out, collapsed, another page).</summary>
    public int DisplayRowOf(int sourceIndex)
    {
        var d = _display.Value;
        for (var r = 0; r < d.Count; r++)
        {
            if (d.At(r) == sourceIndex)
            {
                return r;
            }
        }

        return -1;
    }

    /// <summary>A text column's distinct values, sorted (at most <paramref name="limit"/>); empty when it has none cached.</summary>
    internal IReadOnlyList<string> DistinctValues(GridColumn<TRow> c, int limit)
    {
        var list = new List<string>();
        if (GridFilters.IsNumericFor(c))
        {
            return list;
        }

        var cache = _pipeline.Column(c);
        if (cache.Values is { } values)
        {
            for (var i = 0; i < cache.Distinct && list.Count < limit; i++)
            {
                list.Add(values[i]);
            }
        }

        list.Sort(GridFormat.CompareText);
        return list;
    }

    /// <summary>A numeric column's values by source index (cached), or null for other columns.</summary>
    internal double[]? NumbersOf(GridColumn<TRow> c) => GridFilters.IsNumericFor(c) ? _pipeline.Column(c).Numbers : null;

    internal GridColumn<TRow>? FindColumn(string id) => _byId.TryGetValue(id, out var c) ? c : null;

    /// <summary>The visible columns, untracked.</summary>
    internal IReadOnlyList<GridColumn<TRow>> VisibleList => _visible.Peek();

    internal double WidthOf(GridColumn<TRow> c) => _state[c.Id].Width;

    internal GridPin PinOf(GridColumn<TRow> c) => _state[c.Id].Pin;

    internal bool IsHidden(GridColumn<TRow> c) => _state[c.Id].Hidden;

    /// <summary>Every column in the person's order (hidden ones included): what a columns menu lists.</summary>
    internal IReadOnlyList<GridColumn<TRow>> OrderedColumns => _order;

    /// <summary>A row height in CSS pixels that overrides <see cref="Density"/>; 0 (the default) uses the density's.</summary>
    public Signal<double> CustomRowHeight { get; } = new(0);

    internal double RowHeight => CustomRowHeight.Value > 0
        ? CustomRowHeight.Value
        : Density.Value switch { GridDensity.Compact => 28, GridDensity.Comfy => 44, _ => 36 };

    // ---- values --------------------------------------------------------------------------------

    /// <summary>A value as a number: the number, a date's ticks, a boolean's 0 or 1; NaN when empty or not numeric.</summary>
    internal double RawNumber(int source, GridColumn<TRow> c)
    {
        var row = Source[source];
        if (c.Number is { } n)
        {
            return n(row);
        }

        if (c.Date is { } d)
        {
            return d(row) is { } v ? v.Ticks : double.NaN;
        }

        if (c.Bool is { } b)
        {
            return b(row) ? 1 : 0;
        }

        if (c.Text is { } t && double.TryParse(t(row), NumberStyles.Float, Inv, out var parsed))
        {
            return parsed;
        }

        return double.NaN;
    }

    /// <summary>The number sorts, numeric filters and aggregates use (cached).</summary>
    internal double KeyNumber(int source, GridColumn<TRow> c) => _pipeline.Number(source, c);

    /// <summary>The text sorts, text filters, search and grouping use: the raw text, or the shown text for other kinds.</summary>
    internal string KeyText(int source, GridColumn<TRow> c)
    {
        if (c.Text is { } t && !c.IsNumeric)
        {
            return t(Source[source]) ?? "";
        }

        return GetText(source, c);
    }

    internal string GroupKey(int source, GridColumn<TRow> c) => KeyText(source, c);

    /// <summary>The text a cell shows.</summary>
    public string GetText(int sourceIndex, GridColumn<TRow> c)
    {
        var row = Source[sourceIndex];
        if (c.Display is { } display)
        {
            return display(row) ?? "";
        }

        switch (c.Kind)
        {
            case GridColumnKind.Number:
            case GridColumnKind.Currency:
            case GridColumnKind.Percent:
            case GridColumnKind.Progress:
                return c.Number is { } n ? GridFormat.Number(n(row), c.Kind, c.Format) : c.Text?.Invoke(row) ?? "";
            case GridColumnKind.Date:
                return c.Date is { } d ? GridFormat.Date(d(row), c.Format) : c.Text?.Invoke(row) ?? "";
            case GridColumnKind.Boolean:
                return c.Bool is { } b ? (b(row) ? "Yes" : "No") : c.Text?.Invoke(row) ?? "";
            default:
                if (c.Text is { } t)
                {
                    return t(row) ?? "";
                }

                if (c.Number is { } num)
                {
                    return GridFormat.Number(num(row), GridColumnKind.Number, c.Format);
                }

                if (c.Date is { } date)
                {
                    return GridFormat.Date(date(row), c.Format);
                }

                if (c.Bool is { } bo)
                {
                    return bo(row) ? "Yes" : "No";
                }

                return "";
        }
    }

    /// <summary>A value written so it parses back: invariant numbers, ISO dates, true/false.</summary>
    internal string RawText(int source, GridColumn<TRow> c)
    {
        var row = Source[source];
        if (c.Number is { } n && (c.IsNumeric || c.Text is null))
        {
            return GridFormat.Raw(n(row));
        }

        if (c.Date is { } d && c.Text is null)
        {
            return GridFormat.RawDate(d(row));
        }

        if (c.Bool is { } b && c.Text is null)
        {
            return b(row) ? "true" : "false";
        }

        return c.Text?.Invoke(row) ?? GetText(source, c);
    }

    /// <summary>A cell's tone (positive, negative, warning, info) or null.</summary>
    internal string? ToneOf(int source, GridColumn<TRow> c) => c.Tone?.Invoke(Source[source]);

    public double GetNumber(int sourceIndex, GridColumn<TRow> c) => KeyNumber(sourceIndex, c);

    /// <summary>
    /// A summary of <paramref name="c"/> over a group's leaves, or all filtered rows with -1. Empty
    /// values are skipped; Count counts the values present. NaN when there is nothing to summarize.
    /// </summary>
    public double Aggregate(GridColumn<TRow> c, GridAggregate kind, int groupId = -1)
    {
        var l = _leaves.Value;
        int start = 0, count = l.Count;
        if (groupId >= 0)
        {
            if (groupId >= l.Groups.Count)
            {
                return double.NaN;
            }

            start = l.Groups[groupId].LeafStart;
            count = l.Groups[groupId].LeafCount;
        }

        _ = _dataVersion.Value;
        return _pipeline.Aggregate(l, start, count, c, kind, groupId);
    }

    /// <summary>Text for an aggregate in a column's own format (Count as a whole number).</summary>
    internal string FormatAggregate(GridColumn<TRow> c, GridAggregate kind, double v)
    {
        if (double.IsNaN(v))
        {
            return "";
        }

        if (kind == GridAggregate.Count)
        {
            return v.ToString("N0", Inv);
        }

        if (c.IsDate && kind is GridAggregate.Min or GridAggregate.Max)
        {
            return GridFormat.Date(new DateTime((long)v), c.Format);
        }

        var k = c.Kind is GridColumnKind.Currency or GridColumnKind.Percent ? c.Kind : GridColumnKind.Number;
        return GridFormat.Number(v, k, c.Kind is GridColumnKind.Currency or GridColumnKind.Percent ? c.Format : (c.Format ?? "N2"));
    }

    // ---- sort, filter, group -------------------------------------------------------------------

    /// <summary>Cycles a column's sort: ascending, descending, off. With <paramref name="additive"/>, keeps the other keys.</summary>
    public void ToggleSort(string columnId, bool additive = false)
    {
        if (FindColumn(columnId) is not { Sortable: true })
        {
            return;
        }

        var now = Sorts.Peek();
        var at = -1;
        for (var i = 0; i < now.Count; i++)
        {
            if (now[i].ColumnId == columnId)
            {
                at = i;
            }
        }

        var next = new List<GridSort>();
        if (additive)
        {
            next.AddRange(now);
            if (at < 0)
            {
                next.Add(new GridSort(columnId, false));
            }
            else if (!now[at].Descending)
            {
                next[at] = new GridSort(columnId, true);
            }
            else
            {
                next.RemoveAt(at);
            }
        }
        else if (at < 0)
        {
            next.Add(new GridSort(columnId, false));
        }
        else if (!now[at].Descending)
        {
            next.Add(new GridSort(columnId, true));
        }

        Sorts.Value = next;
    }

    /// <summary>Sets or (with null) removes a column's filter.</summary>
    public void SetFilter(string columnId, GridFilter? filter)
    {
        var next = new List<GridFilter>();
        foreach (var f in Filters.Peek())
        {
            if (f.ColumnId != columnId)
            {
                next.Add(f);
            }
        }

        if (filter is not null)
        {
            next.Add(filter.ColumnId == columnId ? filter : filter with { ColumnId = columnId });
        }

        Filters.Value = next;
    }

    /// <summary>The filter on a column, or null.</summary>
    public GridFilter? FilterOf(string columnId)
    {
        foreach (var f in Filters.Value)
        {
            if (f.ColumnId == columnId)
            {
                return f;
            }
        }

        return null;
    }

    public void ClearFilters()
    {
        Scheduler.Batch(() =>
        {
            Filters.Value = Array.Empty<GridFilter>();
            Search.Value = "";
        });
    }

    public void ToggleGroup(int groupId)
    {
        var l = _leaves.Value;
        if (groupId < 0 || groupId >= l.Groups.Count)
        {
            return;
        }

        var path = l.Groups[groupId].Path;
        if (!_expanded.Remove(path))
        {
            _expanded.Add(path);
        }

        _expandEpoch.Value++;
    }

    /// <summary>Expands or collapses one group.</summary>
    public void SetGroupExpanded(int groupId, bool expanded)
    {
        var l = _leaves.Value;
        if (groupId >= 0 && groupId < l.Groups.Count && IsExpanded(l.Groups[groupId]) != expanded)
        {
            ToggleGroup(groupId);
        }
    }

    public void ExpandAll()
    {
        _expanded.Clear();
        if (!_defaultExpanded)
        {
            foreach (var g in _leaves.Value.Groups)
            {
                _expanded.Add(g.Path);
            }
        }

        _expandEpoch.Value++;
    }

    public void CollapseAll()
    {
        _expanded.Clear();
        if (_defaultExpanded)
        {
            foreach (var g in _leaves.Value.Groups)
            {
                _expanded.Add(g.Path);
            }
        }

        _expandEpoch.Value++;
    }

    // _expanded holds the paths that differ from the default.
    private bool IsExpanded(GroupNode g) => _expanded.Contains(g.Path) != _defaultExpanded;

    /// <summary>Adds or removes a grouping column.</summary>
    public void ToggleGroupBy(string columnId)
    {
        var next = new List<string>(GroupBy.Peek());
        if (!next.Remove(columnId))
        {
            next.Add(columnId);
        }

        GroupBy.Value = next;
    }

    // ---- layout --------------------------------------------------------------------------------

    public void SetWidth(string columnId, double width)
    {
        if (FindColumn(columnId) is not { } c)
        {
            return;
        }

        var w = Clamp(c, width);
        if (Math.Abs(_state[columnId].Width - w) < 0.01)
        {
            return;
        }

        _state[columnId].Width = w;
        LayoutChanged(false);
    }

    /// <summary>Moves a column to a visible index (within its own pinned group, which it keeps).</summary>
    public void Move(string columnId, int toVisibleIndex)
    {
        if (FindColumn(columnId) is not { } c)
        {
            return;
        }

        var visible = _visible.Peek();
        toVisibleIndex = Math.Max(0, Math.Min(visible.Count - 1, toVisibleIndex));
        var target = visible.Count == 0 ? null : visible[toVisibleIndex];
        if (target is null || ReferenceEquals(target, c))
        {
            return;
        }

        var from = IndexOfVisible(c);
        _order.Remove(c);
        var at = _order.IndexOf(target);
        _order.Insert(from >= 0 && from < toVisibleIndex ? at + 1 : at, c);
        if (_state[target.Id].Pin != _state[c.Id].Pin)
        {
            _state[c.Id].Pin = _state[target.Id].Pin;
        }

        LayoutChanged(true);
    }

    public void SetPin(string columnId, GridPin pin)
    {
        if (!_state.TryGetValue(columnId, out var s) || s.Pin == pin)
        {
            return;
        }

        s.Pin = pin;
        LayoutChanged(true);
    }

    public void SetHidden(string columnId, bool hidden)
    {
        if (!_state.TryGetValue(columnId, out var s) || s.Hidden == hidden)
        {
            return;
        }

        s.Hidden = hidden;
        LayoutChanged(true);
    }

    /// <summary>Fits a column to its widest shown text (measured in the browser; estimated without one).</summary>
    public void AutoSize(string columnId)
    {
        if (FindColumn(columnId) is not { } c)
        {
            return;
        }

        var at = IndexOfVisible(c);
        if (_surface is not null && at >= 0)
        {
            _surface.Measure(at);
            return;
        }

        // Without a browser: about 7.5 px a character, over the header and the first rows.
        var chars = c.Title.Length + 3;
        var d = _display.Value;
        for (var r = 0; r < Math.Min(d.Count, 100); r++)
        {
            var src = d.At(r);
            if (src >= 0)
            {
                chars = Math.Max(chars, GetText(src, c).Length);
            }
        }

        SetWidth(columnId, chars * 7.5 + 24);
    }

    internal int IndexOfVisible(GridColumn<TRow> c)
    {
        var v = _visible.Peek();
        for (var i = 0; i < v.Count; i++)
        {
            if (ReferenceEquals(v[i], c))
            {
                return i;
            }
        }

        return -1;
    }

    private void LayoutChanged(bool columnsChanged)
    {
        Scheduler.Batch(() =>
        {
            if (columnsChanged)
            {
                _visible.Value = ComputeVisible();
            }

            _layoutVersion.Value++;
        });
    }

    private IReadOnlyList<GridColumn<TRow>> ComputeVisible()
    {
        var list = new List<GridColumn<TRow>>(_order.Count);
        foreach (var pin in new[] { GridPin.Left, GridPin.None, GridPin.Right })
        {
            foreach (var c in _order)
            {
                var s = _state[c.Id];
                if (!s.Hidden && s.Pin == pin)
                {
                    list.Add(c);
                }
            }
        }

        return list;
    }

    private static double Clamp(GridColumn<TRow> c, double w) => Math.Max(c.MinWidth, Math.Min(c.MaxWidth, w));

    // ---- view ----------------------------------------------------------------------------------

    internal IReadOnlyList<GridColumn<TRow>> SearchColumns()
    {
        var list = new List<GridColumn<TRow>>();
        foreach (var c in _columns)
        {
            if (c.Searchable)
            {
                list.Add(c);
            }
        }

        if (list.Count == 0)
        {
            foreach (var c in _columns)
            {
                if (c.Text is not null && !c.IsNumeric)
                {
                    list.Add(c);
                }
            }
        }

        return list;
    }

    private void OnSourceChanged()
    {
        _pipeline.Invalidate(null);
        Scheduler.Batch(() =>
        {
            _dataVersion.Value++;
            _sourceEpoch.Value++;
            Selection.ClearRows();
            ValuesChanged?.Invoke(-1);
        });
    }

    /// <summary>Says a value changed in place (an edit): rows stay where they are until the next sort or filter change.</summary>
    internal void ValueChanged(string? columnId, int source = -1)
    {
        if (columnId is not null && source >= 0 && FindColumn(columnId) is { } c)
        {
            _pipeline.Update(source, c);
        }
        else
        {
            _pipeline.Invalidate(columnId);
        }

        _dataVersion.Value++;
        ValuesChanged?.Invoke(source);
    }

    /// <summary>A row's values changed (its source index), or all rows' (-1): the view refreshes only what shows it.</summary>
    internal event Action<int>? ValuesChanged;

    /// <summary>Re-runs the pipeline as if the sort changed (after edits: rows move to where they now belong).</summary>
    public void Refresh()
    {
        _sourceEpoch.Value++;
    }

    private DisplayRows BuildDisplay(GridLeaves leaves, int pageSize, int page)
    {
        int[]? rows = null;
        var total = leaves.Count;
        var depth = 0;
        if (leaves.Roots is { } roots)
        {
            var list = new List<int>(Math.Min(leaves.Count + leaves.Groups.Count, 1 << 20));
            foreach (var g in roots)
            {
                Emit(leaves, g, list, ref depth);
            }

            rows = list.ToArray();
            total = rows.Length;
        }

        var start = 0;
        var count = total;
        if (pageSize > 0)
        {
            var pages = Math.Max(1, (total + pageSize - 1) / pageSize);
            var p = Math.Max(0, Math.Min(pages - 1, page));
            start = p * pageSize;
            count = Math.Max(0, Math.Min(pageSize, total - start));
        }

        return new DisplayRows(leaves, rows, start, count, total, pageSize, ++_viewCounter, depth);
    }

    private void Emit(GridLeaves leaves, GroupNode g, List<int> into, ref int depth)
    {
        into.Add(~g.Id);
        depth = Math.Max(depth, g.Level + 1);
        if (!IsExpanded(g))
        {
            return;
        }

        if (g.Children is { } children)
        {
            foreach (var c in children)
            {
                Emit(leaves, c, into, ref depth);
            }
        }
        else
        {
            for (var i = 0; i < g.LeafCount; i++)
            {
                into.Add(leaves.Order[g.LeafStart + i]);
            }
        }
    }

    internal void Attach(IGridSurface? surface) => _surface = surface;

    internal IGridSurface? Surface => _surface;

    private sealed class ColState
    {
        public double Width;
        public GridPin Pin;
        public bool Hidden;
    }

    /// <summary>The rows shown: a page of the leaves, or of the group rows and the expanded leaves.</summary>
    internal sealed class DisplayRows
    {
        private readonly int[]? _rows;

        public DisplayRows(GridLeaves leaves, int[]? rows, int start, int count, int total, int pageSize, int version, int depth)
        {
            Leaves = leaves;
            _rows = rows;
            Start = start;
            Count = count;
            Total = total;
            PageSize = pageSize;
            Version = version;
            Depth = depth;
        }

        public GridLeaves Leaves { get; }
        public int Start { get; }
        public int Count { get; }
        public int Total { get; }
        public int PageSize { get; }
        public int Version { get; }

        /// <summary>The number of grouping levels (leaves are indented one more).</summary>
        public int Depth { get; }

        /// <summary>A leaf's source index (&gt;= 0), or a group's id complemented (&lt; 0).</summary>
        public int At(int row) => _rows is null ? Leaves.Order[Start + row] : _rows[Start + row];
    }

    internal DisplayRows Display => _display.Value;
}
