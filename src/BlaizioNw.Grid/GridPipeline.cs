using System;
using System.Collections.Generic;
using System.Text;

namespace BlaizioNw.Grid;

/// <summary>A group in the view: a run of leaves in <see cref="GridLeaves.Order"/>.</summary>
internal sealed class GroupNode
{
    public int Id;
    public int Level;
    public string ColumnId = "";
    public string Key = "";
    public string Path = "";
    public int LeafStart;
    public int LeafCount;
    public List<GroupNode>? Children;
}

/// <summary>The filtered and sorted leaves, in group order when grouped, and the group tree over them.</summary>
internal sealed class GridLeaves
{
    public GridLeaves(int[] order, int count, List<GroupNode>? roots)
    {
        Order = order;
        Count = count;
        Roots = roots;
    }

    /// <summary>Source indexes; the first <see cref="Count"/> are the view.</summary>
    public int[] Order { get; }
    public int Count { get; }
    public List<GroupNode>? Roots { get; set; }
    public List<GroupNode> Groups { get; } = new();

    /// <summary>Aggregates already computed over this view, by (group, column, kind); edits patch them.</summary>
    internal Dictionary<(int, string, GridAggregate), double> Aggregates { get; } = new();

    private int[]? _positions;

    /// <summary>Each source row's position in <see cref="Order"/> (-1 when not in view), built on first use.</summary>
    internal int PositionOf(int source, int sourceCount)
    {
        if (_positions is null || _positions.Length != sourceCount)
        {
            var p = new int[sourceCount];
            for (var i = 0; i < p.Length; i++)
            {
                p[i] = -1;
            }

            for (var k = 0; k < Count; k++)
            {
                p[Order[k]] = k;
            }

            _positions = p;
        }

        return source >= 0 && source < _positions.Length ? _positions[source] : -1;
    }
}

/// <summary>
/// A column's values laid out for scanning: numbers (dates as ticks, booleans as 0 or 1), or text as
/// dictionary codes when it has at most 65,535 distinct values, or the strings themselves.
/// </summary>
internal sealed class ColumnCache
{
    public double[]? Numbers;
    public ushort[]? Codes;
    public string[]? Values;
    public int Distinct;
    public string?[]? Texts;
    public int[]?[] Ranks = new int[]?[2];
}

/// <summary>
/// The pipeline: filter and search (one pass producing source indexes), sort (cached full-table
/// order per sort spec, so a filter change under the same sort is an O(n) walk) and group.
/// </summary>
internal sealed class GridPipeline<TRow>
{
    private const int CacheColumns = 8;

    private readonly GridModel<TRow> _m;
    private readonly Dictionary<string, ColumnCache> _cache = new(StringComparer.Ordinal);
    private readonly List<string> _lru = new();
    private readonly List<(string Key, int[] Order)> _orders = new();
    private int[]? _identity;

    // The last result before grouping, for a search that narrows the previous one.
    private IReadOnlyList<GridSort>? _lastSorts;
    private IReadOnlyList<GridFilter>? _lastFilters;
    private string _lastSearch = "";
    private int[]? _lastOrder;
    private int _lastCount;
    private int _stamp;
    private int _lastStamp = -1;

    public GridPipeline(GridModel<TRow> model) => _m = model;

    /// <summary>Changes whenever cached values are forgotten.</summary>
    public int Stamp => _stamp;

    /// <summary>Forgets cached values: of one column, or of all with null.</summary>
    public void Invalidate(string? columnId)
    {
        _stamp++;
        _orders.Clear();
        if (columnId is null)
        {
            _cache.Clear();
            _lru.Clear();
            _identity = null;
        }
        else if (_cache.Remove(columnId))
        {
            _lru.Remove(columnId);
        }

        _lastLeaves?.Aggregates.Clear();
    }

    /// <summary>One value changed in place (an edit): patches the cached column rather than rebuilding it.</summary>
    public void Update(int source, GridColumn<TRow> c)
    {
        _stamp++;
        _orders.Clear();
        if (!_cache.TryGetValue(c.Id, out var cache) || source < 0 || source >= _m.Source.Count)
        {
            DropAggregates(c);
            return;
        }

        if (cache.Numbers is { } nums && source < nums.Length)
        {
            var before = nums[source];
            nums[source] = _m.RawNumber(source, c);
            PatchAggregates(source, c, before, nums[source]);
            return;
        }

        DropAggregates(c);

        if (cache.Texts is { } texts && source < texts.Length)
        {
            texts[source] = _m.KeyText(source, c);
            return;
        }

        if (cache.Codes is { } codes && source < codes.Length)
        {
            var s = _m.KeyText(source, c);
            for (var d = 0; d < cache.Distinct; d++)
            {
                if (cache.Values![d] == s)
                {
                    codes[source] = (ushort)d;
                    return;
                }
            }

            if (cache.Distinct < 65535)
            {
                var values = new string[cache.Distinct + 1];
                Array.Copy(cache.Values!, values, cache.Distinct);
                values[cache.Distinct] = s;
                codes[source] = (ushort)cache.Distinct;
                cache.Values = values;
                cache.Distinct++;
                cache.Ranks = new int[]?[2];
                return;
            }
        }

        _cache.Remove(c.Id);
        _lru.Remove(c.Id);
    }

    private GridLeaves? _lastLeaves;

    /// <summary>
    /// An edit moved one value from <paramref name="before"/> to <paramref name="after"/>: the sums and counts
    /// of the groups holding that row change by the difference (O(groups)); a min or max that was the old
    /// value is forgotten and recomputed when next asked.
    /// </summary>
    private void PatchAggregates(int source, GridColumn<TRow> c, double before, double after)
    {
        if (_lastLeaves is not { } l || l.Aggregates.Count == 0)
        {
            return;
        }

        var pos = l.PositionOf(source, _m.Source.Count);
        var keys = new List<(int, string, GridAggregate)>();
        foreach (var key in l.Aggregates.Keys)
        {
            if (key.Item2 == c.Id && key.Item3 == GridAggregate.Count)
            {
                keys.Add(key);
            }
        }

        foreach (var (g, id, _) in keys)
        {
            bool inside;
            if (g < 0)
            {
                inside = pos >= 0;
            }
            else
            {
                var node = l.Groups[g];
                inside = pos >= node.LeafStart && pos < node.LeafStart + node.LeafCount;
            }

            if (!inside)
            {
                continue;
            }

            var agg = l.Aggregates;
            var bOk = !double.IsNaN(before);
            var aOk = !double.IsNaN(after);
            var count = agg[(g, id, GridAggregate.Count)] + (aOk ? 1 : 0) - (bOk ? 1 : 0);
            var hasSum = agg.TryGetValue((g, id, GridAggregate.Sum), out var sum);
            if (!hasSum)
            {
                agg[(g, id, GridAggregate.Count)] = count;
                continue;
            }

            if (double.IsNaN(sum))
            {
                sum = 0;
            }

            sum += (aOk ? after : 0) - (bOk ? before : 0);
            agg[(g, id, GridAggregate.Count)] = count;
            agg[(g, id, GridAggregate.Sum)] = count == 0 ? double.NaN : sum;
            agg[(g, id, GridAggregate.Avg)] = count == 0 ? double.NaN : sum / count;
            var min = agg.TryGetValue((g, id, GridAggregate.Min), out var m0) ? m0 : double.NaN;
            var max = agg.TryGetValue((g, id, GridAggregate.Max), out var m1) ? m1 : double.NaN;
            if ((bOk && (before == min || before == max)) || count == 0)
            {
                // The old value may have been the extreme: these two are recomputed when next asked.
                agg.Remove((g, id, GridAggregate.Min));
                agg.Remove((g, id, GridAggregate.Max));
                agg.Remove((g, id, GridAggregate.Count));
                agg.Remove((g, id, GridAggregate.Sum));
                agg.Remove((g, id, GridAggregate.Avg));
                continue;
            }

            if (aOk)
            {
                agg[(g, id, GridAggregate.Min)] = double.IsNaN(min) ? after : Math.Min(min, after);
                agg[(g, id, GridAggregate.Max)] = double.IsNaN(max) ? after : Math.Max(max, after);
            }
        }
    }

    private void DropAggregates(GridColumn<TRow> c)
    {
        if (_lastLeaves is not { } l)
        {
            return;
        }

        var keys = new List<(int, string, GridAggregate)>();
        foreach (var key in l.Aggregates.Keys)
        {
            if (key.Item2 == c.Id)
            {
                keys.Add(key);
            }
        }

        foreach (var k in keys)
        {
            l.Aggregates.Remove(k);
        }
    }

    // ---- columnar values ---------------------------------------------------------------------------

    internal ColumnCache Column(GridColumn<TRow> c)
    {
        if (_cache.TryGetValue(c.Id, out var hit))
        {
            if (_lru.Count > 0 && _lru[_lru.Count - 1] != c.Id)
            {
                _lru.Remove(c.Id);
                _lru.Add(c.Id);
            }

            return hit;
        }

        var built = Build(c);
        _cache[c.Id] = built;
        _lru.Add(c.Id);
        while (_lru.Count > CacheColumns)
        {
            _cache.Remove(_lru[0]);
            _lru.RemoveAt(0);
        }

        return built;
    }

    private ColumnCache Build(GridColumn<TRow> c)
    {
        var n = _m.Source.Count;
        var cache = new ColumnCache();
        if (GridFilters.IsNumericFor(c))
        {
            var nums = new double[n];
            for (var i = 0; i < n; i++)
            {
                nums[i] = _m.RawNumber(i, c);
            }

            cache.Numbers = nums;
            return cache;
        }

        var codes = new ushort[n];
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var values = new List<string>();
        for (var i = 0; i < n; i++)
        {
            var s = _m.KeyText(i, c);
            if (!map.TryGetValue(s, out var code))
            {
                // Too many distinct values for a dictionary (or clearly heading there: more than three quarters of
                // the first 8,192 rows are new): keep the strings instead, reusing what was read so far.
                if (values.Count == 65535 || (i == 8192 && values.Count > i / 4 * 3))
                {
                    var texts = new string?[n];
                    for (var j = 0; j < i; j++)
                    {
                        texts[j] = values[codes[j]];
                    }

                    for (var j = i; j < n; j++)
                    {
                        texts[j] = _m.KeyText(j, c);
                    }

                    cache.Texts = texts;
                    return cache;
                }

                code = values.Count;
                map[s] = code;
                values.Add(s);
            }

            codes[i] = (ushort)code;
        }

        cache.Codes = codes;
        cache.Values = values.ToArray();
        cache.Distinct = values.Count;
        return cache;
    }

    public double Number(int source, GridColumn<TRow> c)
    {
        if (_cache.TryGetValue(c.Id, out var hit) && hit.Numbers is { } nums && source < nums.Length)
        {
            return nums[source];
        }

        return _m.RawNumber(source, c);
    }

    private int[] Identity(int n)
    {
        if (_identity is null || _identity.Length != n)
        {
            _identity = new int[n];
            for (var i = 0; i < n; i++)
            {
                _identity[i] = i;
            }
        }

        return _identity;
    }

    // ---- run ------------------------------------------------------------------------------------

    public GridLeaves Run(IReadOnlyList<GridSort> sorts, IReadOnlyList<GridFilter> filters, string search, IReadOnlyList<string> groupBy)
    {
        var n = _m.Source.Count;
        var needle = GridFormat.Fold(search.Trim());

        int[] from;
        int fromCount;

        // A result can narrow the previous one: the same sort and data, every previous filter still there
        // (the same objects), and a search that contains the previous search. Then only what is new runs,
        // over the previous rows.
        var sameBase = _lastOrder is not null && _lastStamp == _stamp && ReferenceEquals(sorts, _lastSorts);
        var added = sameBase ? AddedFilters(_lastFilters!, filters) : null;
        var searchNarrows = _lastSearch.Length == 0 ? true : needle.Length >= _lastSearch.Length && GridFormat.ContainsFolded(needle, _lastSearch);
        var narrowing = added is not null && searchNarrows && (added.Count > 0 || needle != _lastSearch);
        if (narrowing)
        {
            from = _lastOrder!;
            fromCount = _lastCount;
        }
        else
        {
            from = Sorted(sorts, n);
            fromCount = n;
            added = null;
        }

        var tests = new List<Func<int[], int, int>>();
        foreach (var f in added ?? filters)
        {
            if (_m.FindColumn(f.ColumnId) is { } c)
            {
                tests.Add(FilterPass(c, f));
            }
        }

        if (needle.Length > 0 && (!narrowing || needle != _lastSearch))
        {
            tests.Add(SearchPass(needle));
        }

        int[] order;
        int count;
        if (tests.Count == 0)
        {
            order = from;
            count = fromCount;
        }
        else
        {
            order = new int[fromCount];
            Array.Copy(from, order, fromCount);
            count = fromCount;
            foreach (var t in tests)
            {
                count = t(order, count);
            }
        }

        _lastSorts = sorts;
        _lastFilters = filters;
        _lastSearch = needle;
        _lastOrder = order;
        _lastCount = count;
        _lastStamp = _stamp;

        var cols = new List<GridColumn<TRow>>();
        foreach (var id in groupBy)
        {
            if (_m.FindColumn(id) is { } gc)
            {
                cols.Add(gc);
            }
        }

        if (cols.Count == 0)
        {
            return new GridLeaves(order, count, null);
        }

        var grouped = new int[count];
        Array.Copy(order, grouped, count);
        var result = new GridLeaves(grouped, count, null);
        result.Roots = Group(result, grouped, 0, count, cols, 0, "", sorts);
        return result;
    }

    /// <summary>The filters in <paramref name="now"/> that were not in <paramref name="before"/>, when every one before is still there (by reference); else null.</summary>
    private static List<GridFilter>? AddedFilters(IReadOnlyList<GridFilter> before, IReadOnlyList<GridFilter> now)
    {
        foreach (var b in before)
        {
            var kept = false;
            foreach (var f in now)
            {
                if (ReferenceEquals(f, b))
                {
                    kept = true;
                    break;
                }
            }

            if (!kept)
            {
                return null;
            }
        }

        var added = new List<GridFilter>();
        foreach (var f in now)
        {
            var old = false;
            foreach (var b in before)
            {
                if (ReferenceEquals(f, b))
                {
                    old = true;
                    break;
                }
            }

            if (!old)
            {
                added.Add(f);
            }
        }

        return added;
    }

    /// <summary>All rows in sort order (cached per spec); the identity when unsorted. Never modified by callers.</summary>
    private int[] Sorted(IReadOnlyList<GridSort> sorts, int n)
    {
        var keys = new List<GridSort>();
        foreach (var s in sorts)
        {
            if (_m.FindColumn(s.ColumnId) is not null)
            {
                keys.Add(s);
            }
        }

        if (keys.Count == 0)
        {
            return Identity(n);
        }

        var spec = new StringBuilder();
        foreach (var s in keys)
        {
            spec.Append(s.ColumnId).Append(s.Descending ? "\u0001d" : "\u0001a").Append('\u0002');
        }

        var key = spec.ToString();
        foreach (var (k, o) in _orders)
        {
            if (k == key && o.Length == n)
            {
                return o;
            }
        }

        var order = new int[n];
        Array.Copy(Identity(n), order, n);
        for (var i = keys.Count - 1; i >= 0; i--)
        {
            var c = _m.FindColumn(keys[i].ColumnId)!;
            SortBy(order, n, c, keys[i].Descending);
        }

        _orders.Add((key, order));
        if (_orders.Count > 3)
        {
            _orders.RemoveAt(0);
        }

        return order;
    }

    internal void SortBy(int[] order, int n, GridColumn<TRow> c, bool descending)
    {
        var cache = Column(c);
        if (cache.Numbers is { } nums)
        {
            GridSorter.ByNumber(order, n, nums, descending);
        }
        else if (cache.Codes is { } codes)
        {
            var slot = descending ? 1 : 0;
            var rank = cache.Ranks[slot] ??= GridSorter.Ranks(cache.Values!, cache.Distinct, descending);
            GridSorter.ByRank(order, n, codes, rank, cache.Distinct);
        }
        else
        {
            GridSorter.ByText(order, n, cache.Texts!, descending);
        }
    }

    // ---- filters -----------------------------------------------------------------------------------

    /// <summary>A pass that keeps the rows passing one filter, compacting the array in place; returns the new count.</summary>
    private Func<int[], int, int> FilterPass(GridColumn<TRow> c, GridFilter f)
    {
        var cache = Column(c);
        if (cache.Numbers is { } nums && !GridFilters.TextualOp(f.Op))
        {
            var a = GridFilters.ToNumber(c, f.Value);
            var b = GridFilters.ToNumber(c, f.Value2);
            double lo, hi;
            switch (f.Op)
            {
                // The common comparisons as plain loops over the column (no call per row).
                case GridFilterOp.Greater:
                    lo = a;
                    hi = double.PositiveInfinity;
                    return (o, k) => KeepRange(o, k, nums, lo, hi, false, true);
                case GridFilterOp.GreaterOrEqual:
                    lo = a;
                    hi = double.PositiveInfinity;
                    return (o, k) => KeepRange(o, k, nums, lo, hi, true, true);
                case GridFilterOp.Less:
                    lo = double.NegativeInfinity;
                    hi = a;
                    return (o, k) => KeepRange(o, k, nums, lo, hi, true, false);
                case GridFilterOp.LessOrEqual:
                    lo = double.NegativeInfinity;
                    hi = a;
                    return (o, k) => KeepRange(o, k, nums, lo, hi, true, true);
                case GridFilterOp.Equals:
                    lo = a;
                    hi = a;
                    return (o, k) => KeepRange(o, k, nums, lo, hi, true, true);
                case GridFilterOp.Between when !double.IsNaN(a) && !double.IsNaN(b):
                    lo = Math.Min(a, b);
                    hi = Math.Max(a, b);
                    return (o, k) => KeepRange(o, k, nums, lo, hi, true, true);
                default:
                    {
                        var test = GridFilters.NumberTest(c, f);
                        return (o, k) => Keep(o, k, i => test(nums[i]));
                    }
            }
        }

        if (cache.Codes is { } codes)
        {
            var match = Matches(cache, GridFilters.TextTest(f));
            return (o, k) => KeepCodes(o, k, codes, match);
        }

        if (cache.Texts is { } texts)
        {
            var test = GridFilters.TextTest(f);
            return (o, k) => Keep(o, k, i => test(texts[i]));
        }

        // A textual operator on a numeric column: compare the shown text.
        var tt = GridFilters.TextTest(f);
        return (o, k) => Keep(o, k, i => tt(_m.KeyText(i, c)));
    }

    /// <summary>Keeps the rows whose number is in [lo, hi] (bounds included or not); NaN never passes.</summary>
    private static int KeepRange(int[] order, int count, double[] nums, double lo, double hi, bool loIn, bool hiIn)
    {
        var w = 0;
        for (var r = 0; r < count; r++)
        {
            var i = order[r];
            var v = nums[i];
            if ((loIn ? v >= lo : v > lo) && (hiIn ? v <= hi : v < hi))
            {
                order[w++] = i;
            }
        }

        return w;
    }

    private static int KeepCodes(int[] order, int count, ushort[] codes, bool[] match)
    {
        var w = 0;
        for (var r = 0; r < count; r++)
        {
            var i = order[r];
            if (match[codes[i]])
            {
                order[w++] = i;
            }
        }

        return w;
    }

    private static bool[] Matches(ColumnCache cache, Func<string?, bool> test)
    {
        var match = new bool[cache.Distinct];
        for (var d = 0; d < cache.Distinct; d++)
        {
            match[d] = test(cache.Values![d]);
        }

        return match;
    }

    private static int Keep(int[] order, int count, Func<int, bool> keep)
    {
        var w = 0;
        for (var r = 0; r < count; r++)
        {
            var i = order[r];
            if (keep(i))
            {
                order[w++] = i;
            }
        }

        return w;
    }

    /// <summary>
    /// The quick search: a row passes when any searchable column contains the text. Column by column:
    /// dictionary columns test each distinct value once; the string columns, last, only test rows no
    /// earlier column matched.
    /// </summary>
    private Func<int[], int, int> SearchPass(string needle)
    {
        var dict = new List<(ushort[] Codes, bool[] Match)>();
        var texts = new List<string?[]>();
        var other = new List<GridColumn<TRow>>();
        foreach (var c in _m.SearchColumns())
        {
            var cache = GridFilters.IsNumericFor(c) ? null : Column(c);
            if (cache?.Codes is { } codes)
            {
                var match = new bool[cache.Distinct];
                var any = false;
                for (var d = 0; d < cache.Distinct; d++)
                {
                    match[d] = GridFormat.ContainsFolded(cache.Values![d], needle);
                    any |= match[d];
                }

                if (any)
                {
                    dict.Add((codes, match));
                }
            }
            else if (cache?.Texts is { } t)
            {
                texts.Add(t);
            }
            else
            {
                other.Add(c);
            }
        }

        return (o, k) =>
        {
            var hit = new bool[k];
            foreach (var (codes, match) in dict)
            {
                for (var r = 0; r < k; r++)
                {
                    if (!hit[r] && match[codes[o[r]]])
                    {
                        hit[r] = true;
                    }
                }
            }

            foreach (var t in texts)
            {
                for (var r = 0; r < k; r++)
                {
                    if (!hit[r] && GridFormat.ContainsFolded(t[o[r]], needle))
                    {
                        hit[r] = true;
                    }
                }
            }

            foreach (var c in other)
            {
                for (var r = 0; r < k; r++)
                {
                    if (!hit[r] && GridFormat.ContainsFolded(_m.KeyText(o[r], c), needle))
                    {
                        hit[r] = true;
                    }
                }
            }

            var w = 0;
            for (var r = 0; r < k; r++)
            {
                if (hit[r])
                {
                    o[w++] = o[r];
                }
            }

            return w;
        };
    }

    // ---- groups ------------------------------------------------------------------------------------

    private List<GroupNode> Group(GridLeaves result, int[] order, int start, int count, List<GridColumn<TRow>> cols, int level, string path, IReadOnlyList<GridSort> sorts)
    {
        var c = cols[level];
        var descending = false;
        foreach (var s in sorts)
        {
            if (s.ColumnId == c.Id)
            {
                descending = s.Descending;
            }
        }

        // Codes for this range: the dictionary's when there is one, else built here.
        var cache = GridFilters.IsNumericFor(c) ? null : Column(c);
        ushort[] codes;
        string[] values;
        int distinct;
        int[] local;
        if (cache?.Codes is { } cc)
        {
            codes = cc;
            values = cache.Values!;
            distinct = cache.Distinct;
            local = new int[0];
        }
        else
        {
            var map = new Dictionary<string, int>(StringComparer.Ordinal);
            var vals = new List<string>();
            local = new int[count];
            for (var r = 0; r < count; r++)
            {
                var key = _m.GroupKey(order[start + r], c);
                if (!map.TryGetValue(key, out var code))
                {
                    code = vals.Count;
                    map[key] = code;
                    vals.Add(key);
                }

                local[r] = code;
            }

            codes = Array.Empty<ushort>();
            values = vals.ToArray();
            distinct = vals.Count;
        }

        int CodeAt(int r) => local.Length > 0 ? local[r] : codes[order[start + r]];

        // Distinct values present here, ranked (ascending, or descending when that column is sorted so), empty last.
        var present = new int[distinct];
        for (var r = 0; r < count; r++)
        {
            present[CodeAt(r)]++;
        }

        var used = new List<int>();
        for (var d = 0; d < distinct; d++)
        {
            if (present[d] > 0)
            {
                used.Add(d);
            }
        }

        used.Sort((a, b) =>
        {
            var ea = values[a].Length == 0;
            var eb = values[b].Length == 0;
            if (ea || eb)
            {
                return ea == eb ? 0 : ea ? 1 : -1;
            }

            var cmp = GridFormat.CompareText(values[a], values[b]);
            return descending ? -cmp : cmp;
        });

        // Counting sort of the range by group, stable.
        var startOf = new int[distinct];
        var at = 0;
        foreach (var d in used)
        {
            startOf[d] = at;
            at += present[d];
        }

        var tmp = new int[count];
        var fill = (int[])startOf.Clone();
        for (var r = 0; r < count; r++)
        {
            tmp[fill[CodeAt(r)]++] = order[start + r];
        }

        Array.Copy(tmp, 0, order, start, count);

        var nodes = new List<GroupNode>(used.Count);
        foreach (var d in used)
        {
            var node = new GroupNode
            {
                Id = result.Groups.Count,
                Level = level,
                ColumnId = c.Id,
                Key = values[d],
                Path = path + "\u001f" + values[d],
                LeafStart = start + startOf[d],
                LeafCount = present[d],
            };
            result.Groups.Add(node);
            nodes.Add(node);
        }

        if (level + 1 < cols.Count)
        {
            foreach (var node in nodes)
            {
                node.Children = Group(result, order, node.LeafStart, node.LeafCount, cols, level + 1, node.Path, sorts);
            }
        }

        return nodes;
    }

    // ---- aggregates --------------------------------------------------------------------------------

    public double Aggregate(GridLeaves l, int start, int count, GridColumn<TRow> c, GridAggregate kind, int groupId)
    {
        _lastLeaves = l;
        if (l.Aggregates.TryGetValue((groupId, c.Id, kind), out var known))
        {
            return known;
        }

        double sum = 0, min = double.PositiveInfinity, max = double.NegativeInfinity;
        var n = 0;
        var numeric = GridFilters.IsNumericFor(c);
        if (numeric)
        {
            var nums = Column(c).Numbers!;
            for (var k = start; k < start + count; k++)
            {
                var v = nums[l.Order[k]];
                if (double.IsNaN(v))
                {
                    continue;
                }

                n++;
                sum += v;
                if (v < min)
                {
                    min = v;
                }

                if (v > max)
                {
                    max = v;
                }
            }

            // One pass gives all five; keep them.
            l.Aggregates[(groupId, c.Id, GridAggregate.Count)] = n;
            l.Aggregates[(groupId, c.Id, GridAggregate.Sum)] = n == 0 ? double.NaN : sum;
            l.Aggregates[(groupId, c.Id, GridAggregate.Avg)] = n == 0 ? double.NaN : sum / n;
            l.Aggregates[(groupId, c.Id, GridAggregate.Min)] = n == 0 ? double.NaN : min;
            l.Aggregates[(groupId, c.Id, GridAggregate.Max)] = n == 0 ? double.NaN : max;
        }
        else
        {
            var cache = Column(c);
            for (var k = start; k < start + count; k++)
            {
                var i = l.Order[k];
                var empty = cache.Codes is { } codes ? cache.Values![codes[i]].Length == 0 : string.IsNullOrEmpty(cache.Texts![i]);
                if (!empty)
                {
                    n++;
                }
            }

            l.Aggregates[(groupId, c.Id, GridAggregate.Count)] = n;
        }

        return l.Aggregates.TryGetValue((groupId, c.Id, kind), out var v2) ? v2 : double.NaN;
    }
}
