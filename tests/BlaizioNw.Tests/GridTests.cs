using System.Globalization;
using BlaizioNw.Grid;
using NetWasm.UI;
using NetWasm.UI.Testing;
using static BlaizioNw.Tests.GridPipelineTests;

namespace BlaizioNw.Tests;

/// <summary>Window math, selection, editing with undo, CSV and TSV, the keyboard model, and the rendered grid.</summary>
public class GridTests
{
    // ---- window math (the same vectors as tests/js/grid.test.mjs) ------------------------------------

    public static TheoryData<double, double, double, int, int, int> RowVectors => new()
    {
        { 0, 600, 36, 1_000_000, 0, 32 },
        { 100, 600, 36, 1_000_000, 0, 32 },
        { 1000, 600, 36, 1_000_000, 16, 56 },
        { 35_999_400, 600, 36, 1_000_000, 999_968, 1_000_000 },
        { 0, 600, 36, 10, 0, 10 },
        { 0, 0, 36, 0, 0, 0 },
        { 5000, 720, 28, 100_000, 168, 216 },
        { 31_999_000, 568, 32, 1_000_000, 999_960, 1_000_000 },
    };

    [Theory]
    [MemberData(nameof(RowVectors))]
    public void The_row_window_matches_the_shared_vectors(double top, double height, double rowH, int count, int start, int end) =>
        Assert.Equal((start, end), GridWindowMath.RowWindow(top, height, rowH, count));

    [Fact]
    public void The_row_window_holds_the_visible_rows_with_a_chunk_of_margin_and_fits_the_pool()
    {
        var rng = new Random(1);
        for (var i = 0; i < 2000; i++)
        {
            var rowH = new[] { 28.0, 32, 36, 44 }[rng.Next(4)];
            var count = rng.Next(3000);
            var height = 50 + rng.Next(1500);
            var top = (double)rng.Next(Math.Max(1, (int)(count * rowH)));
            var (start, end) = GridWindowMath.RowWindow(top, height, rowH, count);
            if (count == 0)
            {
                Assert.Equal((0, 0), (start, end));
                continue;
            }

            var first = Math.Min(count - 1, (int)Math.Floor(top / rowH));
            var last = first;
            while (last + 1 < count && (last + 1) * rowH < top + height)
            {
                last++;
            }

            Assert.True(start <= first && end > last);
            Assert.True(start == 0 || first - start >= GridWindowMath.RowChunk);
            Assert.True(end == count || end - 1 - last >= GridWindowMath.RowChunk);
            Assert.True(end - start <= GridWindowMath.PoolRows(height, rowH));
        }
    }

    [Fact]
    public void The_column_window_holds_the_visible_columns_and_fits_the_pool()
    {
        var rng = new Random(2);
        for (var i = 0; i < 500; i++)
        {
            var n = 1 + rng.Next(200);
            var prefix = new double[n + 1];
            for (var c = 0; c < n; c++)
            {
                prefix[c + 1] = prefix[c] + 60 + rng.Next(240);
            }

            var width = 100 + rng.Next(1800);
            var left = (double)rng.Next(Math.Max(1, (int)(prefix[n] - width)));
            var (start, end) = GridWindowMath.ColWindow(prefix, left, width);
            for (var c = 0; c < n; c++)
            {
                if (prefix[c + 1] > left && prefix[c] < left + width)
                {
                    Assert.InRange(c, start, end - 1);
                }
            }

            Assert.True(end - start <= GridWindowMath.PoolCols(prefix, width));
            Assert.Equal(BruteLowerBound(prefix, left), GridWindowMath.LowerBound(prefix, left));
        }
    }

    private static int BruteLowerBound(double[] prefix, double x)
    {
        var best = 0;
        for (var i = 0; i < prefix.Length - 1; i++)
        {
            if (prefix[i] <= x)
            {
                best = i;
            }
        }

        return best;
    }

    [Theory]
    [InlineData(1_000_000)]
    [InlineData(5_000_000)]
    public void Scaled_scrolling_reaches_the_last_row_and_round_trips(int rows)
    {
        double contentH = rows * 36.0, vh = 600;
        var (height, k) = GridWindowMath.ScaleFor(contentH, vh);
        Assert.Equal(GridWindowMath.ScrollCap, height);
        var vTop = GridWindowMath.VirtualTop(height - vh, k);
        Assert.Equal(contentH - vh, vTop, 6);
        Assert.Equal(rows, GridWindowMath.RowWindow(vTop, vh, 36, rows).End);
        foreach (var v in new[] { 0, 123_456, contentH / 2, contentH - vh })
        {
            Assert.Equal(v, GridWindowMath.VirtualTop(GridWindowMath.ScrollTopFor(v, k), k), 6);
        }

        Assert.Equal((36_000.0, 1.0), GridWindowMath.ScaleFor(36_000, vh));
    }

    [Fact]
    public void Slots_keep_their_rows_while_the_window_moves()
    {
        const int pool = 40;
        for (var start = 0; start < 200; start += 8)
        {
            for (var k = 0; k < pool; k++)
            {
                var r = GridWindowMath.RowOfSlot(k, start, pool);
                Assert.InRange(r, start, start + pool - 1);
                Assert.Equal(k, GridWindowMath.Slot(r, pool));
            }
        }
    }

    // ---- selection ------------------------------------------------------------------------------------

    private static GridModel<Row> Model(int n = 100, int seed = 1)
    {
        var cols = Columns().Select(c => c.Id switch
        {
            "price" => new GridColumn<Row>(c) { Set = (r, v) => r.Price = (double)v!, Validate = (_, v) => v is double d && d < 0 ? "Must not be negative" : null },
            "name" => new GridColumn<Row>(c) { Set = (r, v) => r.Name = (string?)v ?? "" },
            "date" => new GridColumn<Row>(c) { Set = (r, v) => r.Date = (DateTime?)v },
            "active" => new GridColumn<Row>(c) { Set = (r, v) => r.Active = (bool)v! },
            "sector" => new GridColumn<Row>(c) { Set = (r, v) => r.Sector = (string?)v ?? "", Options = ["Tech", "Health", "Energy"] },
            _ => c,
        }).ToArray();
        return GridModel<Row>.From(Data(n, seed), cols);
    }

    [Fact]
    public void Shift_selects_a_range_of_rows_from_the_last_one()
    {
        var m = Model();
        m.Selection.SelectRow(3, GridSelect.Replace);
        m.Selection.SelectRow(7, GridSelect.Range);
        Assert.Equal(Enumerable.Range(3, 5), m.Selection.SelectedSourceIndexes());
        m.Selection.SelectRow(5, GridSelect.Toggle);
        Assert.Equal(4, m.Selection.SelectedRowCount);
        m.Selection.SelectRow(1, GridSelect.Range);
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], m.Selection.SelectedSourceIndexes());
        m.Selection.SelectRow(9, GridSelect.Replace);
        Assert.Equal([9], m.Selection.SelectedSourceIndexes());
    }

    [Fact]
    public void Select_all_is_stored_inverted_and_follows_the_filters()
    {
        var m = Model(1000);
        m.Selection.SelectAllRows();
        Assert.Equal(1000, m.Selection.SelectedRowCount);
        Assert.True(m.Selection.AllSelected);
        m.Selection.SelectRow(10, GridSelect.Toggle);
        Assert.Equal(999, m.Selection.SelectedRowCount);
        Assert.False(m.Selection.IsRowSelected(10));
        Assert.True(m.Selection.IsRowSelected(11));

        m.SetFilter("active", new GridFilter("active", GridFilterOp.IsTrue));
        var inView = m.ViewSourceIndexes.ToArray();
        Assert.Equal(inView.Length - (inView.Contains(10) ? 1 : 0), m.Selection.SelectedRowCount);
        Assert.Equal(inView.Where(i => i != 10), m.Selection.SelectedSourceIndexes());

        m.Selection.ClearRows();
        Assert.Equal(0, m.Selection.SelectedRowCount);
    }

    [Fact]
    public void Single_selection_keeps_one_row_and_none_keeps_nothing()
    {
        var m = Model();
        m.Selection.Mode = GridSelectionMode.Single;
        m.Selection.SelectRow(2, GridSelect.Toggle);
        m.Selection.SelectRow(4, GridSelect.Range);
        Assert.Equal([4], m.Selection.SelectedSourceIndexes());
        m.Selection.Mode = GridSelectionMode.None;
        m.Selection.ClearRows();
        m.Selection.SelectRow(1, GridSelect.Replace);
        Assert.Equal(0, m.Selection.SelectedRowCount);
    }

    [Fact]
    public void A_range_is_normalized_whichever_corner_comes_first()
    {
        Assert.Equal(new GridRange(2, 1, 5, 4), GridRange.Between(new GridCell(5, 1), new GridCell(2, 4)));
        Assert.Equal(new GridRange(2, 1, 5, 4), GridRange.Between(new GridCell(2, 4), new GridCell(5, 1)));
        var m = Model();
        m.MoveTo(new GridCell(6, 3), false);
        m.MoveTo(new GridCell(2, 1), true);
        Assert.Equal(new GridRange(2, 1, 6, 3), m.Selection.Range.Value);
        Assert.Equal(new GridCell(6, 3), m.Selection.Active.Value);
    }

    // ---- editing --------------------------------------------------------------------------------------

    private static int Col(GridModel<Row> m, string id) => m.VisibleColumns.Value.ToList().FindIndex(c => c.Id == id);

    [Fact]
    public void Commits_parse_by_kind_and_write_through_the_column()
    {
        var m = Model();
        var rows = Enumerable.Range(0, m.Source.Count).Select(i => m.Source[i]).ToList();
        var src = m.RowAt(4).SourceIndex;

        Assert.True(m.Editing.Begin(new GridCell(4, Col(m, "price"))));
        Assert.True(m.Editing.Commit("$1,234.50"));
        Assert.Equal(1234.5, rows[src].Price);

        Assert.True(m.Editing.Begin(new GridCell(4, Col(m, "date"))));
        Assert.True(m.Editing.Commit("2024-02-29"));
        Assert.Equal(new DateTime(2024, 2, 29), rows[src].Date);
        m.Editing.Begin(new GridCell(4, Col(m, "date")));
        Assert.Equal("2024-02-29", m.Editing.Active.Value!.Text);
        Assert.True(m.Editing.Commit(""));
        Assert.Null(rows[src].Date);

        // A yes/no cell flips on Begin; typed text still parses.
        var was = rows[src].Active;
        Assert.True(m.Editing.Begin(new GridCell(4, Col(m, "active"))));
        Assert.Null(m.Editing.Active.Value);
        Assert.Equal(!was, rows[src].Active);
        Assert.True(m.Editing.Begin(new GridCell(4, Col(m, "active")), "y"));
        Assert.True(m.Editing.Commit("yes"));
        Assert.True(rows[src].Active);

        Assert.True(m.Editing.Begin(new GridCell(4, Col(m, "sector")), "health"));
        Assert.True(m.Editing.Commit("health"));
        Assert.Equal("Health", rows[src].Sector);

        // Not editable: no Set.
        Assert.False(m.Editing.Begin(new GridCell(4, Col(m, "id"))));
    }

    [Fact]
    public void A_bad_value_keeps_the_editor_open_with_the_error()
    {
        var m = Model();
        var cell = new GridCell(1, Col(m, "price"));
        var before = m.GetNumber(m.RowAt(1).SourceIndex, m.Columns.First(c => c.Id == "price"));

        Assert.True(m.Editing.Begin(cell, "abc"));
        Assert.False(m.Editing.Commit("abc"));
        Assert.Equal("Enter a number", m.Editing.Active.Value!.Error);
        Assert.False(m.Editing.Commit("-5"));
        Assert.Equal("Must not be negative", m.Editing.Active.Value!.Error);
        Assert.Equal("-5", m.Editing.Active.Value!.Text);
        Assert.False(m.Editing.Begin(cell, "x") && false);

        Assert.False(m.Editing.Begin(new GridCell(1, Col(m, "sector")), "Mining") && m.Editing.Commit("Mining"));
        Assert.StartsWith("Choose one of", m.Editing.Active.Value!.Error);
        m.Editing.Cancel();
        Assert.Null(m.Editing.Active.Value);
        Assert.Equal(before, m.GetNumber(m.RowAt(1).SourceIndex, m.Columns.First(c => c.Id == "price")));
    }

    [Fact]
    public void Undo_and_redo_round_trip_edits_and_report_them()
    {
        var m = Model();
        var price = m.Columns.First(c => c.Id == "price");
        var src = m.RowAt(0).SourceIndex;
        var original = m.GetNumber(src, price);
        var heard = new List<GridEdit>();
        m.Editing.Edited = heard.Add;

        Assert.False(m.Editing.CanUndo.Value);
        Assert.True(m.Editing.SetValue(src, "price", 10.0));
        Assert.True(m.Editing.SetValue(src, "price", 20.0));
        Assert.True(m.Editing.CanUndo.Value);
        Assert.Equal(20, m.GetNumber(src, price));

        m.Editing.Undo();
        Assert.Equal(10, m.GetNumber(src, price));
        Assert.True(m.Editing.CanRedo.Value);
        m.Editing.Undo();
        Assert.Equal(original, m.GetNumber(src, price));
        Assert.False(m.Editing.CanUndo.Value);
        m.Editing.Redo();
        m.Editing.Redo();
        Assert.Equal(20, m.GetNumber(src, price));
        Assert.False(m.Editing.CanRedo.Value);

        Assert.Equal(6, heard.Count);
        Assert.Equal(new GridEdit(src, "price", 20.0, 10.0), heard[2]);

        // A new edit drops the redo stack.
        m.Editing.Undo();
        Assert.True(m.Editing.SetValue(src, "price", 30.0));
        Assert.False(m.Editing.CanRedo.Value);
    }

    [Fact]
    public void Delete_clears_a_range_as_one_undo_step()
    {
        var m = Model();
        var name = m.Columns.First(c => c.Id == "name");
        var before = Enumerable.Range(0, 3).Select(r => m.GetText(m.RowAt(r).SourceIndex, name)).ToList();
        m.MoveTo(new GridCell(0, Col(m, "name")), false);
        m.MoveTo(new GridCell(2, Col(m, "sector")), true);
        Assert.True(m.Key("Delete", GridMods.None));
        Assert.All(Enumerable.Range(0, 3), r => Assert.Equal("", m.GetText(m.RowAt(r).SourceIndex, name)));
        m.Editing.Undo();
        Assert.Equal(before, Enumerable.Range(0, 3).Select(r => m.GetText(m.RowAt(r).SourceIndex, name)));
        Assert.False(m.Editing.CanUndo.Value);
    }

    [Fact]
    public void Aggregates_follow_an_edit()
    {
        var m = Model(200);
        m.GroupBy.Value = ["sector"];
        var price = m.Columns.First(c => c.Id == "price");
        var g = m.GroupAt(0)!;
        m.SetGroupExpanded(g.Id, true);
        var leaf = m.RowAt(1).SourceIndex;
        var sum = m.Aggregate(price, GridAggregate.Sum, g.Id);
        var count = m.Aggregate(price, GridAggregate.Count, g.Id);
        var old = m.GetNumber(leaf, price);

        Assert.True(m.Editing.SetValue(leaf, "price", 1_000_000.0));
        var expected = (double.IsNaN(old) ? sum : sum - old) + 1_000_000;
        Assert.Equal(expected, m.Aggregate(price, GridAggregate.Sum, g.Id), 6);
        Assert.Equal(1_000_000, m.Aggregate(price, GridAggregate.Max, g.Id));
        Assert.Equal(double.IsNaN(old) ? count + 1 : count, m.Aggregate(price, GridAggregate.Count, g.Id));
        Assert.Equal(1_000_000, m.Aggregate(price, GridAggregate.Max));
    }

    [Fact]
    public void Patched_aggregates_equal_recomputed_ones_after_many_edits()
    {
        var rng = new Random(11);
        var m = Model(400, 3);
        m.GroupBy.Value = ["sector"];
        var price = m.Columns.First(c => c.Id == "price");
        var kinds = new[] { GridAggregate.Sum, GridAggregate.Avg, GridAggregate.Min, GridAggregate.Max, GridAggregate.Count };
        for (var step = 0; step < 300; step++)
        {
            // Ask for some aggregates (so they are cached), then edit a random row.
            for (var d = 0; d < m.RowCount; d++)
            {
                if (m.GroupAt(d) is { } g)
                {
                    _ = m.Aggregate(price, kinds[rng.Next(kinds.Length)], g.Id);
                }
            }

            _ = m.Aggregate(price, GridAggregate.Sum);
            var src = rng.Next(400);
            var value = rng.Next(5) == 0 ? double.NaN : Math.Round(rng.NextDouble() * 1000, 2);
            if (rng.Next(3) == 0)
            {
                m.Editing.Undo();
            }
            else
            {
                Assert.True(m.Editing.SetValue(src, "price", value) || double.IsNaN(value) || value < 0);
            }
        }

        var fresh = GridModel<Row>.From(Enumerable.Range(0, m.Source.Count).Select(i => m.Source[i]).ToList(), Columns());
        fresh.GroupBy.Value = ["sector"];
        var fprice = fresh.Columns.First(c => c.Id == "price");
        for (var d = 0; d < m.RowCount; d++)
        {
            var g = m.GroupAt(d)!;
            var fg = fresh.GroupAt(d)!;
            Assert.Equal(fg.Key, g.Key);
            foreach (var k in kinds)
            {
                var a = m.Aggregate(price, k, g.Id);
                var b = fresh.Aggregate(fprice, k, fg.Id);
                Assert.True(double.IsNaN(a) ? double.IsNaN(b) : Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Abs(b)), $"{g.Key} {k}: {a} vs {b}");
            }
        }

        foreach (var k in kinds)
        {
            var a = m.Aggregate(price, k);
            var b = fresh.Aggregate(fprice, k);
            Assert.True(Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Abs(b)), $"all {k}: {a} vs {b}");
        }
    }

    // ---- CSV and TSV ------------------------------------------------------------------------------------

    private sealed record Item(string Name, double Amount, string Note);

    [Fact]
    public void Csv_quotes_what_it_must_and_writes_raw_values()
    {
        var rows = new List<Item>
        {
            new("plain", 1.5, "ok"),
            new("with, comma", -2, "say \"hi\""),
            new("line\nbreak", double.NaN, "a\r\nb"),
        };
        var m = GridModel<Item>.From(
            rows,
            GridColumns.Text<Item>("name", "Name", r => r.Name),
            GridColumns.Currency<Item>("amount", "Amount, USD", r => r.Amount),
            GridColumns.Text<Item>("note", "Note", r => r.Note));
        Assert.Equal(
            "Name,\"Amount, USD\",Note\r\nplain,1.5,ok\r\n\"with, comma\",-2,\"say \"\"hi\"\"\"\r\n\"line\nbreak\",,\"a\r\nb\"\r\n",
            m.ToCsv());
        Assert.Equal("plain;$1.50;ok\r\n", m.ToCsv(new GridCsvOptions(Headers: false, RawValues: false, Separator: ';')).Split("\r\n")[0] + "\r\n");

        m.SetHidden("note", true);
        Assert.StartsWith("Name,\"Amount, USD\"\r\n", m.ToCsv());
        Assert.StartsWith("Name,\"Amount, USD\",Note\r\n", m.ToCsv(new GridCsvOptions(AllColumns: true)));
    }

    [Fact]
    public void Numbers_written_for_csv_parse_back_exactly()
    {
        var rng = new Random(5);
        var sb = new System.Text.StringBuilder();
        double[] fixedValues = [0, -0.0, 1, -1, 0.5, 1.5, 2.25, 304.89, -9.51, 0.1, 0.07, 1e11 + 0.25, 123456789012345, 1e-7, 3.14159265358979, 1.0 / 3, double.MaxValue, -1234.000001];
        foreach (var v in fixedValues.Concat(Enumerable.Range(0, 5000).Select(_ => Math.Round((rng.NextDouble() - 0.5) * 1e6, rng.Next(8)))))
        {
            sb.Clear();
            GridFormat.AppendRaw(sb, v);
            var text = sb.ToString();
            Assert.Equal(v, double.Parse(text, CultureInfo.InvariantCulture));
            if (v != 0)
            {
                Assert.Equal(GridFormat.Raw(v), text); // (negative zero is written 0)
            }
        }

        sb.Clear();
        GridFormat.AppendRaw(sb, double.NaN);
        Assert.Equal("", sb.ToString());

        foreach (var d in new DateTime?[] { new DateTime(2024, 2, 9), new DateTime(987, 12, 31, 23, 5, 9), null })
        {
            sb.Clear();
            GridFormat.AppendRawDate(sb, d);
            Assert.Equal(GridFormat.RawDate(d), sb.ToString());
        }
    }

    [Fact]
    public void Tsv_copies_the_shown_text_of_a_range()
    {
        var rows = new List<Item> { new("a\tb", 1, "x"), new("c", 2.25, "y\nz"), new("d", 3, "w") };
        var m = GridModel<Item>.From(
            rows,
            GridColumns.Text<Item>("name", "Name", r => r.Name),
            GridColumns.Number<Item>("amount", "Amount", r => r.Amount),
            GridColumns.Text<Item>("note", "Note", r => r.Note));
        Assert.Equal("a b\t1.00\r\nc\t2.25\r\n", m.CopyText(new GridRange(0, 0, 1, 1)));
        Assert.Equal("Amount\tNote\r\n2.25\ty z\r\n3.00\tw\r\n", m.CopyText(new GridRange(1, 1, 2, 2), headers: true));

        m.MoveTo(new GridCell(2, 0), false);
        Assert.True(m.Key("c", GridMods.Ctrl));
        Assert.Equal("d", m.LastCopied);
        m.MoveTo(new GridCell(0, 1), true);
        m.CopySelection();
        Assert.Equal("a b\t1.00\r\nc\t2.25\r\nd\t3.00\r\n", m.LastCopied);
    }

    // ---- the keyboard model -------------------------------------------------------------------------------

    [Fact]
    public void Arrows_home_end_and_pages_move_the_active_cell()
    {
        var m = Model(100);
        var cols = m.VisibleColumns.Value.Count;
        m.ViewportRows = 10;
        Assert.True(m.Key("ArrowDown", GridMods.None));
        Assert.Equal(new GridCell(0, 0), m.Selection.Active.Value);
        m.Key("ArrowDown", GridMods.None);
        m.Key("ArrowRight", GridMods.None);
        Assert.Equal(new GridCell(1, 1), m.Selection.Active.Value);
        m.Key("End", GridMods.None);
        Assert.Equal(new GridCell(1, cols - 1), m.Selection.Active.Value);
        m.Key("Home", GridMods.None);
        Assert.Equal(new GridCell(1, 0), m.Selection.Active.Value);
        m.Key("PageDown", GridMods.None);
        Assert.Equal(new GridCell(10, 0), m.Selection.Active.Value);
        m.Key("PageUp", GridMods.None);
        Assert.Equal(new GridCell(1, 0), m.Selection.Active.Value);
        m.Key("End", GridMods.Ctrl);
        Assert.Equal(new GridCell(99, cols - 1), m.Selection.Active.Value);
        m.Key("ArrowDown", GridMods.None);
        Assert.Equal(new GridCell(99, cols - 1), m.Selection.Active.Value);
        m.Key("ArrowUp", GridMods.Ctrl);
        Assert.Equal(new GridCell(0, cols - 1), m.Selection.Active.Value);
        m.Key("Home", GridMods.Ctrl);
        Assert.Equal(new GridCell(0, 0), m.Selection.Active.Value);
        m.Key("ArrowUp", GridMods.None);
        Assert.Equal(new GridCell(-1, 0), m.Selection.Active.Value);
        Assert.False(m.Key("F5", GridMods.None));
    }

    [Fact]
    public void Shift_extends_the_range_and_ctrl_space_and_ctrl_a_select_more()
    {
        var m = Model(50);
        m.MoveTo(new GridCell(2, 1), false);
        m.Key("ArrowDown", GridMods.Shift);
        m.Key("ArrowDown", GridMods.Shift);
        m.Key("ArrowRight", GridMods.Shift);
        Assert.Equal(new GridRange(2, 1, 4, 2), m.Selection.Range.Value);
        Assert.Equal(new GridCell(2, 1), m.Selection.Active.Value);
        m.Key("ArrowUp", GridMods.Shift);
        Assert.Equal(new GridRange(2, 1, 3, 2), m.Selection.Range.Value);
        m.Key("Escape", GridMods.None);
        Assert.Null(m.Selection.Range.Value);

        m.Key(" ", GridMods.Ctrl);
        Assert.Equal(new GridRange(0, 1, 49, 1), m.Selection.Range.Value);
        m.Key(" ", GridMods.Shift);
        Assert.Equal(new GridRange(2, 0, 2, m.VisibleColumns.Value.Count - 1), m.Selection.Range.Value);
        Assert.Equal(1, m.Selection.SelectedRowCount);
        m.Key(" ", GridMods.None);
        Assert.Equal(0, m.Selection.SelectedRowCount);
        m.Key("a", GridMods.Ctrl);
        Assert.Equal(new GridRange(0, 0, 49, m.VisibleColumns.Value.Count - 1), m.Selection.Range.Value);
        Assert.Equal(50, m.Selection.SelectedRowCount);
    }

    [Fact]
    public void Typing_edits_enter_commits_and_moves_down_tab_moves_right_escape_cancels()
    {
        var m = Model(20);
        var name = Col(m, "name");
        m.MoveTo(new GridCell(3, name), false);
        Assert.True(m.Key("Z", GridMods.None));
        Assert.Equal("Z", m.Editing.Active.Value!.Text);
        m.Editing.Update("Zed");
        m.Key("Enter", GridMods.None);
        Assert.Null(m.Editing.Active.Value);
        Assert.Equal("Zed", m.GetText(m.RowAt(3).SourceIndex, m.Columns.First(c => c.Id == "name")));
        Assert.Equal(new GridCell(4, name), m.Selection.Active.Value);

        m.Key("F2", GridMods.None);
        Assert.Equal(new GridCell(4, name), m.Editing.Active.Value!.Cell);
        m.Key("Tab", GridMods.None);
        Assert.Equal(new GridCell(4, name + 1), m.Selection.Active.Value);
        Assert.Equal(new GridCell(4, name + 1), m.Editing.Active.Value!.Cell);
        m.Key("Escape", GridMods.None);
        Assert.Null(m.Editing.Active.Value);

        m.Key("z", GridMods.Ctrl);
        Assert.NotEqual("Zed", m.GetText(m.RowAt(3).SourceIndex, m.Columns.First(c => c.Id == "name")));
        m.Key("y", GridMods.Ctrl);
        Assert.Equal("Zed", m.GetText(m.RowAt(3).SourceIndex, m.Columns.First(c => c.Id == "name")));
        m.Key("z", GridMods.Ctrl);
        m.Key("Z", GridMods.Ctrl | GridMods.Shift);
        Assert.Equal("Zed", m.GetText(m.RowAt(3).SourceIndex, m.Columns.First(c => c.Id == "name")));
    }

    [Fact]
    public void On_a_header_enter_sorts_shift_adds_and_alt_down_asks_for_the_menu()
    {
        var m = Model(30);
        m.MoveTo(new GridCell(-1, Col(m, "price")), false);
        m.Key("Enter", GridMods.None);
        Assert.Equal([new GridSort("price", false)], m.Sorts.Value);
        m.Key("Enter", GridMods.None);
        Assert.Equal([new GridSort("price", true)], m.Sorts.Value);
        m.Key("ArrowLeft", GridMods.None);
        m.Key("Enter", GridMods.Shift);
        Assert.Equal([new GridSort("price", true), new GridSort(m.VisibleColumns.Value[Col(m, "price") - 1].Id, false)], m.Sorts.Value);
        m.Key("ArrowDown", GridMods.Alt);
        Assert.Equal(m.VisibleColumns.Value[Col(m, "price") - 1].Id, m.MenuColumn.Value);
        m.Key("ArrowDown", GridMods.None);
        Assert.Equal(0, m.Selection.Active.Value!.Value.Row);
    }

    [Fact]
    public void On_a_group_row_right_expands_left_collapses_and_space_toggles()
    {
        var m = Model(100);
        m.GroupBy.Value = ["sector"];
        var groups = m.RowCount;
        m.MoveTo(new GridCell(0, 0), false);
        m.Key("ArrowRight", GridMods.None);
        Assert.True(m.GroupAt(0)!.Expanded);
        Assert.Equal(groups + m.GroupAt(0)!.LeafCount, m.RowCount);
        Assert.Equal(new GridCell(0, 0), m.Selection.Active.Value);
        m.Key("ArrowLeft", GridMods.None);
        Assert.False(m.GroupAt(0)!.Expanded);
        m.Key(" ", GridMods.None);
        Assert.True(m.GroupAt(0)!.Expanded);
        m.Key("Enter", GridMods.None);
        Assert.False(m.GroupAt(0)!.Expanded);
    }

    // ---- the rendered grid ------------------------------------------------------------------------------

    private sealed class FakeHost : IGridHost
    {
        public Action<string>? Send;
        public FakeSurface Surface = new();

        public IGridSurface Create(Element root, Element viewport, Action<string> onMessage)
        {
            Send = onMessage;
            return Surface;
        }
    }

    private sealed class FakeSurface : IGridSurface
    {
        public List<string> Calls { get; } = new();
        public int Rows;
        public double RowHeight;
        public string? Copied;

        public void Configure(string json) => Calls.Add("configure");
        public void SetRows(int count, double rowHeight) { Rows = count; RowHeight = rowHeight; }
        public void SetColumns(ReadOnlySpan<double> centreWidths, double leftWidth, double rightWidth) => Calls.Add("columns:" + centreWidths.Length);
        public void SetOrigin(int rowStart, int colStart) => Calls.Add("origin:" + rowStart);
        public void ScrollTo(int row, int col) => Calls.Add("scroll:" + row + "," + col);
        public void FlipBefore() => Calls.Add("flip");
        public void FlipAfter(int ms) { }
        public void Copy(string text) => Copied = text;
        public void DownloadBegin(string name, string mime) => Calls.Add("download:" + name);
        public void DownloadChunk(string text) { }
        public void DownloadEnd() { }
        public void Focus() { }
        public void Measure(int visibleCol) => Calls.Add("measure:" + visibleCol);
        public void Dispose() { }
    }

    [Fact]
    public void Without_a_host_the_grid_renders_its_first_rows_with_grid_roles()
    {
        var m = Model(100);
        using var r = TestRenderer.Render(new BzDataGrid<Row> { Model = m, AriaLabel = "Orders" });
        var root = r.Find("[data-slot=grid-root]");
        Assert.Equal("grid", root.GetAttribute("role"));
        Assert.Equal("101", root.GetAttribute("aria-rowcount"));
        Assert.Equal("Orders", root.GetAttribute("aria-label"));
        Assert.Equal(m.VisibleColumns.Value.Count, r.FindAll("[role=columnheader]").Count);
        var rows = r.FindAll("[data-slot=grid-row][aria-rowindex]");
        Assert.Equal(30, rows.Count);
        Assert.Equal("2", rows[0].GetAttribute("aria-rowindex"));
        var nameCell = rows[0].Find("[role=gridcell][data-col=name]");
        Assert.Equal(m.GetText(m.RowAt(0).SourceIndex, m.Columns.First(c => c.Id == "name")), nameCell.Text);

        r.KeyDown(root, "ArrowDown");
        r.KeyDown(root, "ArrowRight");
        var active = root.GetAttribute("aria-activedescendant");
        Assert.NotNull(active);
        Assert.Equal("2", r.Find("#" + active).GetAttribute("aria-colindex"));

        // An edit shows in its cell; undo puts the old text back.
        var src0 = m.RowAt(0).SourceIndex;
        var oldName = m.GetText(src0, m.Columns.First(c => c.Id == "name"));
        Assert.True(m.Editing.SetValue(src0, "name", "Edited"));
        Assert.Equal("Edited", r.FindAll("[data-slot=grid-row][aria-rowindex]")[0].Find("[data-col=name]").Text);
        m.Editing.Undo();
        Assert.Equal(oldName, r.FindAll("[data-slot=grid-row][aria-rowindex]")[0].Find("[data-col=name]").Text);

        r.Click(r.Find("[role=columnheader][data-col=price]"));
        Assert.Equal("ascending", r.Find("[role=columnheader][data-col=price]").GetAttribute("aria-sort"));
        Assert.Equal(m.GetText(m.RowAt(0).SourceIndex, m.Columns.First(c => c.Id == "name")), r.FindAll("[data-slot=grid-row][aria-rowindex]")[0].Find("[data-col=name]").Text);
    }

    [Fact]
    public void The_grid_speaks_the_language_of_its_labels()
    {
        var m = Model(100);
        var de = new GridLabels
        {
            Grid = "Datentabelle",
            Tools = "Tabellenwerkzeuge",
            SearchRows = "Zeilen suchen",
            Undo = "Rückgängig",
            Rows = n => GridLabels.N(n) + " Zeilen",
            ColumnMenu = t => "Menü " + t,
            SelectAllRows = "Alle Zeilen wählen",
            Cell = (row, title, text) => "Zeile " + row + ", " + title + ", " + text,
        };
        using var r = TestRenderer.Render(new BzDataGrid<Row> { Model = m, Labels = de });
        var root = r.Find("[data-slot=grid-root]");
        Assert.Equal("Datentabelle", root.GetAttribute("aria-label"));
        Assert.Equal("Tabellenwerkzeuge", r.Find("[data-slot=grid-toolbar]").GetAttribute("aria-label"));
        Assert.Equal("Zeilen suchen", r.Find("[data-slot=grid-toolbar] input").GetAttribute("aria-label"));
        Assert.Contains(r.FindAll("[data-slot=grid-toolbar] button"), b => b.GetAttribute("aria-label") == "Rückgängig");
        Assert.Equal("100 Zeilen", r.Find(".bz-grid-status-rows").Text);
        var price = m.Columns.First(c => c.Id == "price").Title;
        Assert.Contains(r.FindAll("button"), b => b.GetAttribute("aria-label") == "Menü " + price);
        Assert.Same(de, m.Labels);

        // Untranslated words stay English.
        Assert.Contains(r.FindAll("[data-slot=grid-toolbar] button"), b => b.GetAttribute("aria-label") == "Redo");
    }

    [Fact]
    public void A_window_message_moves_rows_without_replacing_any_element()
    {
        var m = Model(10_000);
        var host = new FakeHost();
        using var r = TestRenderer.Render(new BzDataGrid<Row> { Model = m }, new Services().Add<IGridHost>(host));
        Assert.Equal(10_000, host.Surface.Rows);
        Assert.Equal(36, host.Surface.RowHeight);

        host.Send!("w,0,32,0,8,1200,600");
        // The attribute dictionary is the element itself (one per DOM node): its identity is the node's.
        var before = r.FindAll("[data-slot=grid-row]").Select(e => (object)e.Attributes).ToList();
        var firstName = r.FindAll("[data-slot=grid-row][aria-rowindex='2']")[0].Find("[data-col=name]").Text;
        Assert.Equal(m.GetText(m.RowAt(0).SourceIndex, m.Columns.First(c => c.Id == "name")), firstName);

        host.Send!("w,4992,5032,0,8,1200,600");
        var after = r.FindAll("[data-slot=grid-row]").Select(e => (object)e.Attributes).ToList();
        Assert.Equal(before.Count, after.Count);
        Assert.All(before.Zip(after), p => Assert.Same(p.First, p.Second));
        var shown = r.FindAll("[data-slot=grid-row][aria-rowindex]").Select(e => int.Parse(e.GetAttribute("aria-rowindex")!, CultureInfo.InvariantCulture) - 2).OrderBy(x => x).ToList();
        Assert.Equal(Enumerable.Range(4992, 40), shown);
        var row5000 = r.Find("[data-slot=grid-row][aria-rowindex='5002']");
        Assert.Equal(m.GetText(m.RowAt(5000).SourceIndex, m.Columns.First(c => c.Id == "name")), row5000.Find("[data-col=name]").Text);
        Assert.Contains("origin:4992", host.Surface.Calls);

        // The active cell far away is announced rather than pointed at.
        m.MoveTo(new GridCell(9000, 1), false);
        Assert.Contains("scroll:9000,1", host.Surface.Calls);
        Assert.Null(r.Find("[data-slot=grid-root]").GetAttribute("aria-activedescendant"));
        Assert.StartsWith("Row 9001, Name, ", r.Find("[data-slot=grid-live]").Text);
        host.Send!("w,8992,9032,0,8,1200,600");
        Assert.NotNull(r.Find("[data-slot=grid-root]").GetAttribute("aria-activedescendant"));
    }

    [Fact]
    public void Messages_from_the_browser_sort_select_resize_move_and_edit()
    {
        var m = Model(500);
        m.Selection.Checkboxes = true;
        var host = new FakeHost();
        using var r = TestRenderer.Render(new BzDataGrid<Row> { Model = m }, new Services().Add<IGridHost>(host));
        host.Send!("w,0,32,0,8,1200,600");
        var price = Col(m, "price");

        host.Send!("p,h,-1," + price + ",0");
        Assert.Equal([new GridSort("price", false)], m.Sorts.Value);
        Assert.Contains("flip", host.Surface.Calls);
        Assert.Equal("ascending", r.Find("[role=columnheader][data-col=price]").GetAttribute("aria-sort"));

        host.Send!("p,x,2,-1,0");
        host.Send!("p,x,5,-1,1");
        Assert.Equal(4, m.Selection.SelectedRowCount);
        Assert.Equal(4, r.FindAll("[data-slot=grid-row][aria-selected=true]").Count);
        host.Send!("p,x,-1,-1,0");
        Assert.Equal(500, m.Selection.SelectedRowCount);

        host.Send!("r," + price + ",222");
        Assert.Contains("width:222px", r.Find("[role=columnheader][data-col=price]").GetAttribute("style"));
        host.Send!("m," + price + ",0");
        Assert.Equal("price", m.VisibleColumns.Value[0].Id);

        host.Send!("p,d,3,1,0");
        host.Send!("d,6,2");
        Assert.Equal(new GridRange(3, 1, 6, 2), m.Selection.Range.Value);
        host.Send!("k,2,c");
        Assert.Equal(m.CopyText(new GridRange(3, 1, 6, 2)), host.Surface.Copied);

        host.Send!("p,c,1," + Col(m, "name") + ",0");
        Assert.NotNull(m.Editing.Active.Value);
        Assert.NotNull(r.Find("[data-slot=grid-editor-input]"));
        host.Send!("k,0,Escape");
        Assert.Null(m.Editing.Active.Value);
        Assert.Empty(r.FindAll("[data-slot=grid-editor]"));
    }
}
