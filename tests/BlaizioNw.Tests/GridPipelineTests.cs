using System.Globalization;
using BlaizioNw.Grid;

namespace BlaizioNw.Tests;

/// <summary>The pipeline (filter, search, sort, group, aggregates) against a naive LINQ implementation, on seeded random data.</summary>
public class GridPipelineTests
{
    internal sealed class Row
    {
        public int Id;
        public string Name = "";
        public string Sector = "";
        public double Price;
        public double Change;
        public DateTime? Date;
        public bool Active;
        public string? Note;
    }

    private static readonly string[] Sectors = ["Tech", "energy", "Health", "", "Finance", "tech", "Utilities"];
    private static readonly string[] Syllables = ["an", "bo", "ca", "De", "el", "fu", "Ga", "hi", "io", "ju", "ka", "LO"];

    internal static List<Row> Data(int n, int seed)
    {
        var rng = new Random(seed);
        var rows = new List<Row>(n);
        for (var i = 0; i < n; i++)
        {
            var name = "";
            var parts = rng.Next(1, 5);
            for (var p = 0; p < parts; p++)
            {
                name += Syllables[rng.Next(Syllables.Length)];
            }

            rows.Add(new Row
            {
                Id = i,
                Name = name,
                Sector = Sectors[rng.Next(Sectors.Length)],
                Price = rng.Next(10) == 0 ? double.NaN : Math.Round(rng.NextDouble() * 2000 - 500, rng.Next(4)) * (rng.Next(20) == 0 ? -1 : 1),
                Change = rng.Next(5) - 2,
                Date = rng.Next(8) == 0 ? null : new DateTime(2020, 1, 1).AddDays(rng.Next(1500)),
                Active = rng.Next(2) == 0,
                Note = rng.Next(4) == 0 ? null : "n" + rng.Next(50).ToString(CultureInfo.InvariantCulture),
            });
        }

        return rows;
    }

    internal static GridColumn<Row>[] Columns() =>
    [
        new GridColumn<Row>("id", "Id", GridColumnKind.Number) { Number = r => r.Id, Format = "N0" },
        new GridColumn<Row>("name", "Name") { Text = r => r.Name, Searchable = true },
        new GridColumn<Row>("sector", "Sector") { Text = r => r.Sector, Searchable = true, Groupable = true },
        new GridColumn<Row>("price", "Price", GridColumnKind.Currency) { Number = r => r.Price, Aggregate = GridAggregate.Sum },
        new GridColumn<Row>("change", "Change", GridColumnKind.Number) { Number = r => r.Change },
        new GridColumn<Row>("date", "Date", GridColumnKind.Date) { Date = r => r.Date },
        new GridColumn<Row>("active", "Active", GridColumnKind.Boolean) { Bool = r => r.Active },
        new GridColumn<Row>("note", "Note") { Text = r => r.Note },
    ];

    // ---- the naive reference ------------------------------------------------------------------

    private static double Num(Row r, string col) => col switch
    {
        "id" => r.Id,
        "price" => r.Price,
        "change" => r.Change,
        "date" => r.Date is { } d ? d.Ticks : double.NaN,
        "active" => r.Active ? 1 : 0,
        _ => throw new ArgumentException(col),
    };

    private static string? Txt(Row r, string col) => col switch
    {
        "name" => r.Name,
        "sector" => r.Sector,
        "note" => r.Note,
        _ => throw new ArgumentException(col),
    };

    private static bool IsNum(string col) => col is "id" or "price" or "change" or "date" or "active";

    private static int CompareNaive(Row a, Row b, GridSort s)
    {
        if (IsNum(s.ColumnId))
        {
            double x = Num(a, s.ColumnId), y = Num(b, s.ColumnId);
            if (double.IsNaN(x) || double.IsNaN(y))
            {
                return double.IsNaN(x) ? (double.IsNaN(y) ? 0 : 1) : -1;
            }

            var c = x.CompareTo(y);
            return s.Descending ? -c : c;
        }

        string tx = Txt(a, s.ColumnId) ?? "", ty = Txt(b, s.ColumnId) ?? "";
        if (tx.Length == 0 || ty.Length == 0)
        {
            return tx.Length == 0 ? (ty.Length == 0 ? 0 : 1) : -1;
        }

        var t = string.Compare(tx.ToLowerInvariant(), ty.ToLowerInvariant(), StringComparison.Ordinal);
        return s.Descending ? -t : t;
    }

    private static List<int> NaiveSort(List<Row> rows, IEnumerable<int> ids, IReadOnlyList<GridSort> sorts)
    {
        var list = ids.ToList();
        // List.Sort is not stable; break ties on the original position.
        var pos = new Dictionary<int, int>();
        for (var i = 0; i < list.Count; i++)
        {
            pos[list[i]] = i;
        }

        list.Sort((a, b) =>
        {
            foreach (var s in sorts)
            {
                var c = CompareNaive(rows[a], rows[b], s);
                if (c != 0)
                {
                    return c;
                }
            }

            return pos[a].CompareTo(pos[b]);
        });
        return list;
    }

    private static bool NaiveFilter(Row r, GridFilter f)
    {
        if (IsNum(f.ColumnId) && f.Op is not (GridFilterOp.Contains or GridFilterOp.StartsWith or GridFilterOp.EndsWith or GridFilterOp.In))
        {
            var x = Num(r, f.ColumnId);
            var a = Convert.ToDouble(f.Value, CultureInfo.InvariantCulture);
            return f.Op switch
            {
                GridFilterOp.Equals => x == a,
                GridFilterOp.NotEquals => x != a || double.IsNaN(x),
                GridFilterOp.Less => x < a,
                GridFilterOp.LessOrEqual => x <= a,
                GridFilterOp.Greater => x > a,
                GridFilterOp.GreaterOrEqual => x >= a,
                GridFilterOp.Between => x >= Math.Min(a, Convert.ToDouble(f.Value2, CultureInfo.InvariantCulture)) && x <= Math.Max(a, Convert.ToDouble(f.Value2, CultureInfo.InvariantCulture)),
                GridFilterOp.IsTrue => !double.IsNaN(x) && x != 0,
                GridFilterOp.IsFalse => x == 0,
                GridFilterOp.IsEmpty => double.IsNaN(x),
                _ => throw new InvalidOperationException(),
            };
        }

        var t = (IsNum(f.ColumnId) ? null : Txt(r, f.ColumnId)) ?? "";
        var lt = t.ToLowerInvariant();
        var v = (f.Value as string ?? "").ToLowerInvariant();
        return f.Op switch
        {
            GridFilterOp.Contains => t.Length > 0 && lt.Contains(v, StringComparison.Ordinal),
            GridFilterOp.StartsWith => t.Length > 0 && lt.StartsWith(v, StringComparison.Ordinal),
            GridFilterOp.EndsWith => t.Length > 0 && lt.EndsWith(v, StringComparison.Ordinal),
            GridFilterOp.Equals => t.Length > 0 && lt == v,
            GridFilterOp.NotEquals => lt != v,
            GridFilterOp.Less => t.Length > 0 && string.CompareOrdinal(lt, v) < 0,
            GridFilterOp.Greater => t.Length > 0 && string.CompareOrdinal(lt, v) > 0,
            GridFilterOp.In => ((IEnumerable<string>)f.Value!).Select(s => s.ToLowerInvariant()).Contains(lt),
            GridFilterOp.IsEmpty => t.Length == 0,
            _ => throw new InvalidOperationException(f.Op.ToString()),
        };
    }

    private static GridFilter RandomFilter(Random rng)
    {
        switch (rng.Next(6))
        {
            case 0:
                {
                    GridFilterOp[] ops = [GridFilterOp.Equals, GridFilterOp.NotEquals, GridFilterOp.Less, GridFilterOp.LessOrEqual, GridFilterOp.Greater, GridFilterOp.GreaterOrEqual, GridFilterOp.Between, GridFilterOp.IsEmpty];
                    var op = ops[rng.Next(ops.Length)];
                    return new GridFilter("price", op, (double)rng.Next(-500, 1500), (double)rng.Next(-500, 1500));
                }

            case 1:
                {
                    GridFilterOp[] ops = [GridFilterOp.Equals, GridFilterOp.Greater, GridFilterOp.Less, GridFilterOp.Between];
                    return new GridFilter("change", ops[rng.Next(ops.Length)], (double)rng.Next(-2, 3), (double)rng.Next(-2, 3));
                }

            case 2:
                return new GridFilter("active", rng.Next(2) == 0 ? GridFilterOp.IsTrue : GridFilterOp.IsFalse);
            case 3:
                {
                    GridFilterOp[] ops = [GridFilterOp.Contains, GridFilterOp.StartsWith, GridFilterOp.EndsWith, GridFilterOp.Equals, GridFilterOp.NotEquals, GridFilterOp.Less, GridFilterOp.Greater, GridFilterOp.IsEmpty];
                    var needle = rng.Next(3) == 0 ? Syllables[rng.Next(Syllables.Length)].ToUpperInvariant() : Syllables[rng.Next(Syllables.Length)];
                    return new GridFilter("name", ops[rng.Next(ops.Length)], needle);
                }

            case 4:
                return new GridFilter("sector", GridFilterOp.In, Sectors.Where(_ => rng.Next(2) == 0).ToArray());
            default:
                return new GridFilter("note", rng.Next(2) == 0 ? GridFilterOp.IsEmpty : GridFilterOp.Contains, "n" + rng.Next(10));
        }
    }

    private static readonly string[] SortableIds = ["id", "name", "sector", "price", "change", "date", "active", "note"];

    private static List<GridSort> RandomSorts(Random rng)
    {
        var list = new List<GridSort>();
        var k = rng.Next(4);
        foreach (var id in SortableIds.OrderBy(_ => rng.Next()).Take(k))
        {
            list.Add(new GridSort(id, rng.Next(2) == 0));
        }

        return list;
    }

    // ---- properties -------------------------------------------------------------------------------

    [Fact]
    public void Multi_column_sorts_are_stable_and_match_the_naive_order()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var rng = new Random(seed);
            var rows = Data(rng.Next(0, 400), seed);
            var m = GridModel<Row>.From(rows, Columns());
            var sorts = RandomSorts(rng);
            m.Sorts.Value = sorts;
            var expected = NaiveSort(rows, Enumerable.Range(0, rows.Count), sorts);
            Assert.True(expected.SequenceEqual(m.ViewSourceIndexes.ToArray()), $"seed {seed}: {string.Join(",", sorts)}");
        }
    }

    [Fact]
    public void High_cardinality_text_sorts_like_the_naive_order()
    {
        // More than 65,535 distinct values: the prefix radix plus run refinement.
        var rng = new Random(7);
        var rows = new List<Row>();
        for (var i = 0; i < 70_000; i++)
        {
            rows.Add(new Row { Id = i, Name = rng.Next(30) == 0 ? "" : "w" + rng.Next(1_000_000).ToString(CultureInfo.InvariantCulture) + (rng.Next(2) == 0 ? "X" : "y") });
        }

        foreach (var desc in new[] { false, true })
        {
            var m = GridModel<Row>.From(rows, Columns());
            m.Sorts.Value = [new GridSort("name", desc)];
            var expected = NaiveSort(rows, Enumerable.Range(0, rows.Count), [new GridSort("name", desc)]);
            Assert.True(expected.SequenceEqual(m.ViewSourceIndexes.ToArray()));
        }
    }

    [Fact]
    public void Every_filter_operator_matches_the_naive_filter()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var rng = new Random(1000 + seed);
            var rows = Data(rng.Next(0, 300), seed);
            var m = GridModel<Row>.From(rows, Columns());
            var filters = Enumerable.Range(0, rng.Next(1, 3)).Select(_ => RandomFilter(rng)).GroupBy(f => f.ColumnId).Select(g => g.First()).ToList();
            var sorts = RandomSorts(rng);
            m.Filters.Value = filters;
            m.Sorts.Value = sorts;
            var kept = Enumerable.Range(0, rows.Count).Where(i => filters.All(f => NaiveFilter(rows[i], f)));
            var expected = NaiveSort(rows, kept, sorts);
            Assert.True(expected.SequenceEqual(m.ViewSourceIndexes.ToArray()), $"seed {seed}: {string.Join(" & ", filters)}");
            Assert.Equal(expected.Count, m.LeafCount);
        }
    }

    [Fact]
    public void Date_filters_take_dates_text_or_ticks()
    {
        var rows = Data(300, 3);
        var m = GridModel<Row>.From(rows, Columns());
        var cut = new DateTime(2022, 6, 1);
        var expected = Enumerable.Range(0, rows.Count).Where(i => rows[i].Date is { } d && d >= cut).ToList();
        m.SetFilter("date", new GridFilter("date", GridFilterOp.GreaterOrEqual, cut));
        Assert.Equal(expected, m.ViewSourceIndexes.ToArray());
        m.SetFilter("date", new GridFilter("date", GridFilterOp.GreaterOrEqual, "2022-06-01"));
        Assert.Equal(expected, m.ViewSourceIndexes.ToArray());
        m.SetFilter("date", new GridFilter("date", GridFilterOp.IsEmpty));
        Assert.Equal(Enumerable.Range(0, rows.Count).Where(i => rows[i].Date is null), m.ViewSourceIndexes.ToArray());
    }

    [Fact]
    public void A_search_that_narrows_the_previous_one_equals_a_full_search()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var rng = new Random(2000 + seed);
            var rows = Data(rng.Next(0, 300), seed);
            var m = GridModel<Row>.From(rows, Columns());
            m.Sorts.Value = RandomSorts(rng);
            if (rng.Next(2) == 0)
            {
                m.Filters.Value = [RandomFilter(rng)];
            }

            var word = Syllables[rng.Next(Syllables.Length)] + Syllables[rng.Next(Syllables.Length)];
            m.Search.Value = word.Substring(0, 1);
            _ = m.LeafCount;
            m.Search.Value = word.Substring(0, 2);
            _ = m.LeafCount;
            m.Search.Value = word;
            var narrowed = m.ViewSourceIndexes.ToArray();

            var fresh = GridModel<Row>.From(rows, Columns());
            fresh.Sorts.Value = m.Sorts.Value;
            fresh.Filters.Value = m.Filters.Value;
            fresh.Search.Value = word;
            Assert.Equal(fresh.ViewSourceIndexes.ToArray(), narrowed);

            var needle = word.ToLowerInvariant();
            Assert.All(narrowed, i => Assert.True(rows[i].Name.ToLowerInvariant().Contains(needle) || rows[i].Sector.ToLowerInvariant().Contains(needle)));
        }
    }

    [Fact]
    public void Adding_a_filter_narrows_the_previous_rows_and_equals_a_full_run()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var rng = new Random(4000 + seed);
            var rows = Data(rng.Next(0, 300), seed);
            var m = GridModel<Row>.From(rows, Columns());
            m.Sorts.Value = RandomSorts(rng);
            var a = RandomFilter(rng);
            var b = RandomFilter(rng);
            if (a.ColumnId == b.ColumnId)
            {
                continue;
            }

            m.SetFilter(a.ColumnId, a);
            _ = m.LeafCount;
            m.Search.Value = "a";
            _ = m.LeafCount;
            m.SetFilter(b.ColumnId, b);
            var narrowed = m.ViewSourceIndexes.ToArray();

            var fresh = GridModel<Row>.From(rows, Columns());
            fresh.Sorts.Value = m.Sorts.Value;
            fresh.Filters.Value = [a, b];
            fresh.Search.Value = "a";
            Assert.Equal(fresh.ViewSourceIndexes.ToArray(), narrowed);

            // Removing one runs everything again.
            m.SetFilter(a.ColumnId, null);
            fresh.Filters.Value = [b];
            Assert.Equal(fresh.ViewSourceIndexes.ToArray(), m.ViewSourceIndexes.ToArray());
        }
    }

    [Fact]
    public void Groups_hold_their_members_and_the_five_aggregates_match()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var rng = new Random(3000 + seed);
            var rows = Data(rng.Next(1, 300), seed);
            var m = GridModel<Row>.From(rows, Columns());
            var two = rng.Next(2) == 0;
            m.GroupBy.Value = two ? ["sector", "active"] : ["sector"];
            m.Sorts.Value = RandomSorts(rng);
            m.ExpandAll();
            var price = m.Columns.First(c => c.Id == "price");

            var bySector = rows.Select((r, i) => (r, i)).GroupBy(t => t.r.Sector, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Select(t => t.i).ToHashSet());
            var seen = new HashSet<int>();
            for (var d = 0; d < m.RowCount; d++)
            {
                var g = m.GroupAt(d);
                if (g is null || g.Level != 0)
                {
                    continue;
                }

                var members = bySector[g.Key];
                Assert.Equal(members.Count, g.LeafCount);
                var values = members.Select(i => rows[i].Price).Where(v => !double.IsNaN(v)).ToList();
                Assert.Equal(values.Count, m.Aggregate(price, GridAggregate.Count, g.Id));
                if (values.Count > 0)
                {
                    Close(values.Sum(), m.Aggregate(price, GridAggregate.Sum, g.Id));
                    Close(values.Average(), m.Aggregate(price, GridAggregate.Avg, g.Id));
                    Assert.Equal(values.Min(), m.Aggregate(price, GridAggregate.Min, g.Id));
                    Assert.Equal(values.Max(), m.Aggregate(price, GridAggregate.Max, g.Id));
                }
                else
                {
                    Assert.True(double.IsNaN(m.Aggregate(price, GridAggregate.Sum, g.Id)));
                }

                seen.Add(g.Id);
            }

            Assert.Equal(bySector.Count, seen.Count);

            // Expanded, every leaf shows once, under its group.
            var leaves = Enumerable.Range(0, m.RowCount).Select(m.RowAt).Where(v => !v.IsGroup).Select(v => v.SourceIndex).ToList();
            Assert.Equal(rows.Count, leaves.Count);
            Assert.Equal(rows.Count, leaves.Distinct().Count());
            string? current = null;
            for (var d = 0; d < m.RowCount; d++)
            {
                var v = m.RowAt(d);
                if (v.IsGroup && v.Level == 0)
                {
                    current = m.GroupAt(d)!.Key;
                }
                else if (!v.IsGroup)
                {
                    Assert.Equal(current, rows[v.SourceIndex].Sector);
                }
            }
        }
    }

    private static void Close(double expected, double actual) =>
        Assert.True(Math.Abs(expected - actual) <= 1e-9 * Math.Max(1, Math.Abs(expected)), $"{expected} != {actual}");

    [Fact]
    public void Expanding_and_collapsing_changes_only_the_display_rows()
    {
        var rows = Data(500, 9);
        var m = GridModel<Row>.From(rows, Columns());
        m.GroupBy.Value = ["sector", "active"];
        var groups = rows.Select(r => r.Sector).Distinct().Count();
        Assert.Equal(groups, m.RowCount);
        Assert.All(Enumerable.Range(0, m.RowCount), d => Assert.True(m.RowAt(d).IsGroup));

        var first = m.GroupAt(0)!;
        m.ToggleGroup(first.Id);
        var subgroups = rows.Where(r => r.Sector == first.Key).Select(r => r.Active).Distinct().Count();
        Assert.Equal(groups + subgroups, m.RowCount);
        Assert.True(m.GroupAt(0)!.Expanded);
        Assert.Equal(1, m.RowAt(1).Level);

        m.ExpandAll();
        Assert.Equal(rows.Count + groups + rows.GroupBy(r => (r.Sector, r.Active)).Count(), m.RowCount);
        m.CollapseAll();
        Assert.Equal(groups, m.RowCount);
        Assert.Equal(rows.Count, m.LeafCount);
    }

    [Fact]
    public void Paging_shows_one_page_of_the_rows()
    {
        var rows = Data(105, 4);
        var m = GridModel<Row>.From(rows, Columns());
        m.PageSize.Value = 25;
        Assert.Equal(5, m.PageCount);
        Assert.Equal(25, m.RowCount);
        m.Page.Value = 4;
        Assert.Equal(5, m.RowCount);
        Assert.Equal(100, m.RowAt(0).SourceIndex);
        m.Page.Value = 99;
        Assert.Equal(5, m.RowCount);
        m.PageSize.Value = 0;
        Assert.Equal(105, m.RowCount);
    }

    [Fact]
    public void A_source_reset_reruns_the_pipeline_and_an_edit_keeps_the_row_in_place()
    {
        var rows = Data(50, 5);
        var source = new GridListSource<Row>(rows);
        var cols = Columns().Select(c => c.Id == "price" ? new GridColumn<Row>(c) { Set = (r, v) => r.Price = (double)v! } : c).ToArray();
        var m = new GridModel<Row>(source, cols);
        m.Sorts.Value = [new GridSort("price", false)];
        var before = m.ViewSourceIndexes.ToArray();
        var top = before[0];
        var version = m.ViewVersion.Value;

        Assert.True(m.Editing.SetValue(top, "price", 1e9));
        Assert.Equal(before, m.ViewSourceIndexes.ToArray());
        Assert.Equal(version, m.ViewVersion.Value);

        m.Refresh();
        Assert.Equal(top, m.ViewSourceIndexes[m.LeafCount - 1 - rows.Count(r => double.IsNaN(r.Price))]);

        source.Reset(Data(10, 6));
        Assert.Equal(10, m.LeafCount);
    }
}
