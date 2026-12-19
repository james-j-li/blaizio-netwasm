using System.Globalization;
using BlaizioNw.Grid;
using BlaizioNw.Grid.Charts;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class GridChartsTests
{
    private sealed record Stock(int Id, string Sector, double Price, double Volume, DateTime Date, double[] History);

    private static readonly string[] Sectors = ["Tech", "Energy", "Health", "Retail", "Banks", "Media", "Mining", "Autos", "Food", "Travel", "Telco", "Chem", "Steel", "Paper"];

    private static List<Stock> Stocks(int n, int seed = 7)
    {
        var rng = new Random(seed);
        var list = new List<Stock>(n);
        for (var i = 0; i < n; i++)
        {
            var history = new double[12];
            var v = 50.0;
            for (var k = 0; k < history.Length; k++)
            {
                v += rng.NextDouble() * 4 - 2;
                history[k] = v;
            }

            list.Add(new Stock(i, Sectors[rng.Next(Sectors.Length)], Math.Round(rng.NextDouble() * 1000, 2), rng.Next(1, 10_000),
                new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(rng.Next(0, 365)), history));
        }

        return list;
    }

    private static GridColumn<Stock>[] Columns() =>
    [
        GridColumns.Number<Stock>("id", "Id", s => s.Id, "N0"),
        GridColumns.Text<Stock>("sector", "Sector", s => s.Sector),
        GridColumns.Number<Stock>("price", "Price", s => s.Price),
        GridColumns.Number<Stock>("volume", "Volume", s => s.Volume, "N0"),
        GridColumns.Date<Stock>("date", "Date", s => s.Date),
        GridCharts.Sparkline<Stock>("trend", "Trend", s => s.History),
    ];

    private static GridModel<Stock> Model(int n, int seed = 7) => GridModel<Stock>.From(Stocks(n, seed), Columns());

    private static int Moves(string path) => path.Count(ch => ch == 'M');

    private static double[] Numbers(string path, char command)
    {
        // The y of every move in "M{x} {y}..." commands.
        var ys = new List<double>();
        foreach (var part in path.Split(command, StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Trim().Split([' ', 'L', 'h', 'v', 'Z', 'l'], StringSplitOptions.RemoveEmptyEntries);
            if (bits.Length >= 2)
            {
                ys.Add(double.Parse(bits[1], CultureInfo.InvariantCulture));
            }
        }

        return ys.ToArray();
    }

    // ---- spark paths --------------------------------------------------------------------------------

    [Fact]
    public void Spark_shapes_of_nothing_are_empty_for_every_kind()
    {
        foreach (var kind in Enum.GetValues<SparkKind>())
        {
            foreach (var values in new[] { Array.Empty<double>(), [double.NaN, double.NaN] })
            {
                var s = SparkPath.Build(kind, values);
                Assert.Equal(0, s.Count);
                Assert.Equal("", s.Main);
                Assert.Equal("", s.Negative);
                Assert.Equal("", s.Fill);
                Assert.Equal("", s.Marker);
                Assert.Equal("no data", s.Describe());
            }
        }
    }

    [Fact]
    public void A_spark_line_spans_the_box_with_min_at_the_bottom_and_max_at_the_top()
    {
        var s = SparkPath.Line([3, 1, 4, 1, 5]);
        Assert.Equal(5, s.Count);
        Assert.Equal((1, 5, 3, 5), (s.Min, s.Max, s.First, s.Last));
        Assert.StartsWith("M0 ", s.Main);
        Assert.Contains(" L100 3", s.Main);       // the last value is the max: the top, inside the padding
        Assert.Contains(" L25 21", s.Main);       // a min: the bottom
        Assert.Equal(1, Moves(s.Main));
        Assert.EndsWith("Z", s.Fill);
        Assert.Equal("M100 3 l0 0", s.Marker);
        Assert.Equal("min 1, max 5, last 5", s.Describe());
    }

    [Fact]
    public void A_spark_line_breaks_at_NaN_and_a_lone_point_has_no_area()
    {
        var s = SparkPath.Line([1, 2, double.NaN, 3, double.NaN, 4, 5]);
        Assert.Equal(5, s.Count);
        Assert.Equal(3, Moves(s.Main));               // three runs
        Assert.Equal(2, s.Fill.Count(ch => ch == 'Z')); // the middle run is one point: no area

        var one = SparkPath.Line([double.NaN, 7, double.NaN]);
        Assert.Equal(1, one.Count);
        Assert.Equal("", one.Fill);
        Assert.Equal("M46 12 L54 12", one.Main);       // a short level stroke at mid-height
        Assert.Equal("M50 12 l0 0", one.Marker);
        Assert.Equal("min 7, max 7, last 7", one.Describe());

        // Equal values sit at mid-height rather than dividing by zero.
        Assert.All(Numbers(SparkPath.Line([2, 2, 2]).Main, 'M'), y => Assert.Equal(12, y));
    }

    [Fact]
    public void Spark_bars_split_by_sign_grow_from_zero_and_skip_NaN()
    {
        var s = SparkPath.Bars([2, -1, double.NaN, 0, 4]);
        Assert.Equal(4, s.Count);
        Assert.Equal(3, Moves(s.Main));     // 2, 0 (a hairline), 4
        Assert.Equal(1, Moves(s.Negative)); // -1

        // Every positive bar ends on the zero line; the negative one starts there.
        var zero = 24 - 24 * (0 - -1) / (4 - -1.0);
        foreach (var rect in s.Main.Split('M', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = rect.Split([' ', 'h', 'v', 'Z'], StringSplitOptions.RemoveEmptyEntries).Select(t => double.Parse(t, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(zero, p[1] + p[3], 1);
        }

        Assert.StartsWith("M" + SparkPath.F(1 * 20 + (20 - 18) / 2.0) + " " + SparkPath.F(zero), s.Negative);

        // All positive: bars grow from the bottom edge.
        var up = SparkPath.Bars([1, 2]);
        Assert.Equal("", up.Negative);
        Assert.Contains("v24", up.Main);
    }

    [Fact]
    public void Win_loss_bars_are_equal_halves_and_zero_draws_nothing()
    {
        var s = SparkPath.WinLoss([3, -2, 0, 5, -0.1, double.NaN]);
        Assert.Equal(5, s.Count);
        Assert.Equal(2, Moves(s.Main));
        Assert.Equal(2, Moves(s.Negative));
        var heights = (s.Main + " " + s.Negative).Split('M', StringSplitOptions.RemoveEmptyEntries)
            .Select(r => r.Split('v')[1].Split('h')[0]).Distinct().ToList();
        Assert.Single(heights);
        Assert.All(Numbers(s.Main, 'M'), y => Assert.True(y < 12));
        Assert.All(Numbers(s.Negative, 'M'), y => Assert.True(y > 12));
    }

    // ---- histogram ----------------------------------------------------------------------------------

    private static int[] NaiveBins(double[] values, int bins, double min, double max)
    {
        var counts = new int[bins];
        foreach (var v in values)
        {
            if (double.IsNaN(v) || v < min || v > max)
            {
                continue;
            }

            int b;
            if (max == min)
            {
                b = bins / 2;
            }
            else
            {
                // The bin whose half-open interval holds v; the top edge belongs to the last bin.
                b = bins - 1;
                for (var k = 0; k < bins; k++)
                {
                    var hi = min + (max - min) * (k + 1) / bins;
                    if (v < hi && (v - min) / (max - min) * bins < k + 1)
                    {
                        b = k;
                        break;
                    }
                }
            }

            counts[b]++;
        }

        return counts;
    }

    [Fact]
    public void Histogram_bins_match_a_naive_count_over_200_random_cases()
    {
        var rng = new Random(42);
        for (var round = 0; round < 200; round++)
        {
            var n = rng.Next(0, 400);
            var bins = rng.Next(1, 40);
            var values = new double[n];
            var shape = rng.Next(4);
            for (var i = 0; i < n; i++)
            {
                values[i] = shape switch
                {
                    0 => rng.NextDouble() * 100 - 50,
                    1 => rng.Next(-3, 4),                       // few distinct values, edges hit often
                    2 => 7.25,                                  // all equal
                    _ => Math.Round(rng.NextDouble() * 10, 1) * 1e6,
                };
                if (rng.NextDouble() < 0.05)
                {
                    values[i] = double.NaN;
                }
            }

            var h = GridHistogram.Bin(values, bins);
            var finite = values.Where(v => !double.IsNaN(v)).ToArray();
            Assert.Equal(finite.Length, h.Total);
            Assert.Equal(finite.Length, h.Counts.Sum());
            if (finite.Length == 0)
            {
                Assert.True(double.IsNaN(h.Min));
                continue;
            }

            Assert.Equal(finite.Min(), h.Min);
            Assert.Equal(finite.Max(), h.Max);
            Assert.Equal(NaiveBins(values, bins, h.Min, h.Max), h.Counts);
            Assert.Equal(h.Counts.Max(), h.Peak);
        }
    }

    [Fact]
    public void Histogram_over_a_fixed_range_leaves_out_what_is_outside_and_draws_a_bar_per_non_empty_bin()
    {
        var h = GridHistogram.Bin([0, 1, 2, 3, 9, 10, 11, -1], 5, 0, 10);
        Assert.Equal([2, 2, 0, 0, 2], h.Counts);
        Assert.Equal(6, h.Total);
        Assert.Equal(0, h.BinOf(0));
        Assert.Equal(4, h.BinOf(10));
        Assert.Equal(-1, h.BinOf(10.5));
        Assert.Equal(4, h.EdgeOf(2));

        var path = GridHistogram.Path(h.Counts, h.Peak);
        Assert.Equal(3, Moves(path));
        Assert.Equal("", GridHistogram.Path(new int[4], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => GridHistogram.Bin([1.0], 0));
    }

    // ---- chart data ---------------------------------------------------------------------------------

    [Fact]
    public void Columns_along_a_date_are_sorted_by_it_and_keep_each_rows_values()
    {
        var rows = Stocks(150);
        var m = GridModel<Stock>.From(rows, Columns());
        var d = GridChartData.FromColumns(m, GridChartKind.Line, "date", ["price", "volume", "sector", "trend"]);

        Assert.Equal(GridChartRenderer.Chart, d.Renderer);
        Assert.Equal(GridChartXKind.Date, d.XKind);
        Assert.Equal("Price and Volume by Date", d.Title);
        Assert.Equal("150 rows", d.Subtitle);
        Assert.Equal(["price", "volume"], d.Series.Select(s => s.ColumnId));   // text and sparkline skipped

        var expected = rows.Select((r, i) => (r, i)).OrderBy(t => t.r.Date).ThenBy(t => t.i).Select(t => t.r).ToList();
        Assert.Equal(expected.Select(r => (r.Date - DateTime.UnixEpoch).TotalMilliseconds), d.X);
        Assert.Equal(expected.Select(r => r.Price), d.Series[0].Y);
        Assert.Equal(expected.Select(r => r.Volume), d.Series[1].Y);
        Assert.Equal(expected[0].Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), d.Labels[0]);
    }

    [Fact]
    public void Without_x_the_rows_go_in_view_order_and_follow_a_filter_and_a_sort()
    {
        var rows = Stocks(120);
        var m = GridModel<Stock>.From(rows, Columns());
        m.SetFilter("price", new GridFilter("price", GridFilterOp.Greater, 500.0));
        m.ToggleSort("volume");
        var d = GridChartData.FromColumns(m, GridChartKind.Bar, null, ["price"]);

        var expected = rows.Where(r => r.Price > 500).OrderBy(r => r.Volume).ThenBy(r => r.Id).ToList();
        Assert.Equal(expected.Count, d.Count);
        Assert.Equal(Enumerable.Range(1, expected.Count).Select(i => (double)i), d.X);
        Assert.Equal(expected.Select(r => r.Price), d.Series[0].Y);
        Assert.Equal("Price", d.Title);
        Assert.Equal(GridChartXKind.Ordinal, d.XKind);
    }

    [Fact]
    public void Text_along_x_sums_per_category_and_bar_and_pie_rank_them_with_an_Other()
    {
        var rows = Stocks(2_000);
        var m = GridModel<Stock>.From(rows, Columns());
        var sums = rows.GroupBy(r => r.Sector).Select(g => (Key: g.Key, Sum: g.Sum(r => r.Volume), Count: g.Count())).ToList();

        var pie = GridChartData.FromColumns(m, GridChartKind.Pie, "sector", ["volume", "price"]);
        Assert.Equal(GridChartRenderer.Chart, pie.Renderer);
        Assert.Equal(GridChartData.PieSlices + 1, pie.Count);
        Assert.Equal("Other", pie.Labels[^1]);
        Assert.Single(pie.Series);                                     // a pie shows its first value column
        var ranked = sums.OrderByDescending(s => s.Sum).ToList();
        Assert.Equal(ranked.Take(12).Select(s => s.Key), pie.Labels.Take(12));
        Assert.Equal(ranked.Take(12).Select(s => s.Sum), pie.Series[0].Y.Take(12));
        Assert.Equal(ranked.Skip(12).Sum(s => s.Sum), pie.Series[0].Y[^1]);
        Assert.Equal("Volume share by Sector", pie.Title);
        Assert.Equal("2,000 rows · sum per Sector", pie.Subtitle);

        var bars = GridChartData.FromColumns(m, GridChartKind.Bar, "sector", []);
        Assert.Equal("Rows by Sector", bars.Title);
        Assert.Equal(sums.Count, bars.Count);                          // 14 sectors: under the bar limit, no Other
        Assert.Equal(sums.OrderByDescending(s => s.Count).Select(s => (double)s.Count), bars.Series[0].Y);

        var line = GridChartData.FromColumns(m, GridChartKind.Line, "sector", ["price"]);
        var firstSeen = rows.Select(r => r.Sector).Distinct().ToList();
        Assert.Equal(firstSeen, line.Labels);                          // lines keep the view order
        Assert.Equal(GridChartXKind.Category, line.XKind);
    }

    [Fact]
    public void A_pie_without_categories_is_each_columns_total()
    {
        var rows = Stocks(50);
        var m = GridModel<Stock>.From(rows, Columns());
        var d = GridChartData.FromColumns(m, GridChartKind.Pie, null, ["price", "volume"]);
        Assert.Equal(["Price", "Volume"], d.Labels);
        Assert.Equal(rows.Sum(r => r.Price), d.Series[0].Y[0], 6);
        Assert.Equal(rows.Sum(r => r.Volume), d.Series[0].Y[1], 6);
    }

    [Fact]
    public void A_cell_range_charts_its_number_columns_over_its_rows_in_view_order()
    {
        var rows = Stocks(40);
        var m = GridModel<Stock>.From(rows, Columns());
        m.ToggleSort("price", false);
        var visible = m.VisibleColumns.Value.Select(c => c.Id).ToList();
        var c0 = visible.IndexOf("sector");
        var c1 = visible.IndexOf("volume");
        var d = GridChartData.FromRange(m, new GridRange(3, c1, 9, c0), GridChartKind.Line);

        var view = rows.OrderBy(r => r.Price).ThenBy(r => r.Id).Skip(3).Take(7).ToList();
        Assert.Equal(["price", "volume"], d.Series.Select(s => s.ColumnId));
        Assert.Equal(view.Select(r => r.Price), d.Series[0].Y);
        Assert.Equal(view.Select(r => r.Volume), d.Series[1].Y);
        Assert.Equal("7 rows · rows 4–10", d.Subtitle);

        // A bar over the same range takes its text column as categories.
        var bars = GridChartData.FromRange(m, new GridRange(3, c0, 9, c1), GridChartKind.Bar);
        Assert.Equal(GridChartXKind.Category, bars.XKind);
        Assert.Equal(view.Select(r => r.Sector).Distinct().Count(), bars.Count);

        var none = GridChartData.FromRange(m, new GridRange(0, c0, 5, c0), GridChartKind.Line);
        Assert.Equal(GridChartRenderer.None, none.Renderer);
        Assert.Contains("number column", none.Message);
    }

    [Fact]
    public void Large_series_go_to_the_plot_and_without_one_are_averaged_for_the_svg_chart()
    {
        Assert.Equal(GridChartRenderer.Chart, GridChartData.Choose(GridChartKind.Line, GridChartXKind.Number, 200, true));
        Assert.Equal(GridChartRenderer.Plot, GridChartData.Choose(GridChartKind.Line, GridChartXKind.Number, 201, true));
        Assert.Equal(GridChartRenderer.Plot, GridChartData.Choose(GridChartKind.Scatter, GridChartXKind.Ordinal, 5_000, true));
        Assert.Equal(GridChartRenderer.Chart, GridChartData.Choose(GridChartKind.Line, GridChartXKind.Number, 5_000, false));
        Assert.Equal(GridChartRenderer.Chart, GridChartData.Choose(GridChartKind.Pie, GridChartXKind.Number, 5_000, true));
        Assert.Equal(GridChartRenderer.Chart, GridChartData.Choose(GridChartKind.Bar, GridChartXKind.Category, 5_000, true));
        Assert.Equal(GridChartRenderer.None, GridChartData.Choose(GridChartKind.Bar, GridChartXKind.Number, 0, true));

        var m = Model(3_000);
        var plot = GridChartData.FromColumns(m, GridChartKind.Area, "price", ["volume"], plotAvailable: true);
        Assert.Equal(GridChartRenderer.Plot, plot.Renderer);
        Assert.Equal(3_000, plot.Count);
        Assert.True(plot.X.Zip(plot.X.Skip(1)).All(p => p.First <= p.Second));

        var svg = GridChartData.FromColumns(m, GridChartKind.Area, "price", ["volume"], plotAvailable: false);
        Assert.Equal(GridChartRenderer.Chart, svg.Renderer);
        Assert.True(svg.Downsampled);
        Assert.Equal(2 * GridChartData.ChartPointLimit, svg.Count);
        // Each bucket is the mean of its run of points in x order: 3,000 into 400 is runs of 7 or 8.
        Assert.Equal(plot.Series[0].Y.Take(7).Average(), svg.Series[0].Y[0], 9);
        Assert.Equal(plot.Series[0].Y.Skip(2_992).Average(), svg.Series[0].Y[^1], 9);
        Assert.Equal(plot.X[0], svg.X[0]);
        Assert.EndsWith("averaged", svg.Subtitle);

        var capped = GridChartData.FromColumns(m, GridChartKind.Line, null, ["price", "volume"], maxPoints: 1_000);
        Assert.True(capped.Capped);
        Assert.Equal(500, capped.Count);
    }

    [Fact]
    public void A_spec_with_nothing_chartable_says_why()
    {
        var m = Model(10);
        Assert.Equal(GridChartRenderer.None, GridChartData.FromColumns(m, GridChartKind.Line, null, ["sector"]).Renderer);
        var spec = new GridChartSpec();
        spec.FromRange.Value = true;
        var d = GridChartData.From(m, spec);
        Assert.Equal(GridChartRenderer.None, d.Renderer);
        Assert.Contains("Select a range", d.Message);
    }

    // ---- the panel ----------------------------------------------------------------------------------

    private static (BzGridChartPanel<Stock> Panel, GridModel<Stock> Model) Panel(int rows = 100)
    {
        var m = Model(rows);
        return (new BzGridChartPanel<Stock> { Model = m }, m);
    }

    [Fact]
    public void The_panel_renders_nothing_until_opened_then_builds_after_the_debounce()
    {
        using var timers = new ManualTimers();
        var (panel, m) = Panel();
        using var r = TestHost.Render(panel);

        var root = r.Find("[data-slot=grid-chart]");
        Assert.Equal("", root.GetAttribute("hidden"));
        Assert.Empty(r.FindAll("[data-slot=grid-chart-title]"));
        Assert.Empty(timers.Pending);

        panel.Toggle();
        Assert.Null(root.GetAttribute("hidden"));
        Assert.Equal(["price"], panel.Spec.YColumns.Peek());           // the first number column that is not an id
        Assert.Equal("date", panel.Spec.XColumn.Peek());
        Assert.Null(panel.Data.Value);
        Assert.Equal([GridCharts.DebounceMs], timers.Pending);
        Assert.Equal("pending", r.Find(".bz-grid-chart-body").GetAttribute("data-renderer"));

        timers.Elapse();
        Assert.Equal("Price by Date", r.Find("[data-slot=grid-chart-title]").Text);
        Assert.Equal("chart", r.Find(".bz-grid-chart-body").GetAttribute("data-renderer"));
        Assert.NotEmpty(r.FindAll("[data-slot=grid-chart-svg] svg"));
    }

    // Open from the start (the app opened it), the chart is drawn with the first render, not after the debounce:
    // a prerendered page is written after the debounce, and hydration would swap its chart for the pending box.
    [Fact]
    public void A_panel_open_from_the_start_draws_its_chart_in_the_first_render()
    {
        using var timers = new ManualTimers();
        var m = Model(100);
        var panel = new BzGridChartPanel<Stock> { Model = m, Open = new Signal<bool>(true) };
        using var r = TestHost.Render(panel);
        Assert.Equal("Price by Date", r.Find("[data-slot=grid-chart-title]").Text);
        Assert.Equal("chart", r.Find(".bz-grid-chart-body").GetAttribute("data-renderer"));
        Assert.NotEmpty(r.FindAll("[data-slot=grid-chart-svg] svg"));
    }

    [Fact]
    public void The_panel_rebuilds_once_after_a_burst_of_view_changes()
    {
        using var timers = new ManualTimers();
        var (panel, m) = Panel(300);
        using var r = TestHost.Render(panel);
        panel.Toggle();
        timers.Elapse();
        Assert.Equal("300 rows", panel.Data.Value!.Subtitle);

        // Three changes in a row: each restarts the wait, and nothing is rebuilt before it ends.
        var before = panel.Data.Value;
        m.SetFilter("price", new GridFilter("price", GridFilterOp.Greater, 250.0));
        m.ToggleSort("volume");
        m.SetFilter("price", new GridFilter("price", GridFilterOp.Greater, 500.0));
        Assert.Same(before, panel.Data.Value);
        Assert.Equal(3, timers.Pending.Count);

        timers.Elapse();
        var after = panel.Data.Value!;
        Assert.NotSame(before, after);
        Assert.Equal(m.LeafCount.ToString("N0", CultureInfo.InvariantCulture) + " rows", after.Subtitle);
        Assert.Contains(after.Subtitle, r.Find(".bz-grid-chart-subtitle").Text);

        // Closed, it stops listening.
        panel.Toggle();
        m.ClearFilters();
        Assert.Empty(timers.Pending);
    }

    [Fact]
    public void The_panel_controls_drive_the_spec_and_pie_and_empty_states_render()
    {
        using var timers = new ManualTimers();
        var (panel, m) = Panel(60);
        using var r = TestHost.Render(panel);
        panel.Toggle();
        timers.Elapse();

        r.Click(r.Find("[data-kind=pie]"));
        r.Change(r.Find("[data-slot=grid-chart-x]"), "sector");
        timers.Elapse();
        Assert.Equal(GridChartKind.Pie, panel.Spec.Kind.Peek());
        Assert.Equal("sector", panel.Spec.XColumn.Peek());
        Assert.Equal("Price share by Sector", r.Find("[data-slot=grid-chart-title]").Text);
        Assert.NotEmpty(r.FindAll("[data-slot=grid-chart-pie] path.bz-chart-slice"));

        // Turning the only value column off leaves a pie of row counts per sector.
        r.Click(r.Find("[data-column=price]"));
        timers.Elapse();
        Assert.Equal("Rows share by Sector", r.Find("[data-slot=grid-chart-title]").Text);

        r.Click(r.Find("[data-slot=grid-chart-source-range]"));
        timers.Elapse();
        Assert.True(panel.Spec.FromRange.Peek());
        Assert.Contains("Select a range", r.Find("[data-slot=grid-chart-empty]").Text);

        r.Click(r.Find("[data-slot=grid-chart-close]"));
        Assert.False(panel.Open.Peek());
    }

    [Fact]
    public void Opening_with_a_range_selected_charts_the_range_and_follows_it()
    {
        using var timers = new ManualTimers();
        var (panel, m) = Panel(50);
        var visible = m.VisibleColumns.Value.Select(c => c.Id).ToList();
        m.Selection.Range.Value = new GridRange(0, visible.IndexOf("price"), 4, visible.IndexOf("volume"));
        using var r = TestHost.Render(panel);
        panel.Toggle();
        timers.Elapse();
        Assert.True(panel.Spec.FromRange.Peek());
        Assert.Equal(5, panel.Data.Value!.Count);

        m.Selection.Range.Value = new GridRange(0, visible.IndexOf("price"), 9, visible.IndexOf("volume"));
        Assert.Equal([GridCharts.DebounceMs], timers.Pending);
        timers.Elapse();
        Assert.Equal(10, panel.Data.Value!.Count);
    }

    [Fact]
    public void The_chart_button_toggles_the_panel_and_says_so()
    {
        using var timers = new ManualTimers();
        var (panel, _) = Panel();
        using var r = TestHost.Render(new Host(panel));
        var button = r.Find("[data-slot=grid-chart-button]");
        Assert.Equal("false", button.GetAttribute("aria-pressed"));
        Assert.Equal(panel.PanelId, button.GetAttribute("aria-controls"));
        r.Click(button);
        Assert.Equal("true", button.GetAttribute("aria-pressed"));
        Assert.True(panel.Open.Peek());
    }

    // ---- cells and headers --------------------------------------------------------------------------

    private sealed class View(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }

    [Fact]
    public void A_sparkline_cell_follows_its_slots_row_and_labels_it()
    {
        var rows = Stocks(5);
        var m = GridModel<Stock>.From(rows, Columns());
        var column = m.Columns.Single(c => c.Id == "trend");
        Assert.True(GridCharts.IsSparkline(column));
        Assert.True(GridCharts.IsSparkline(new GridColumn<Stock>(column, "copy")));
        Assert.False(GridChartData.IsCategory(column));
        Assert.Equal(GridColumnKind.Custom, column.Kind);
        Assert.False(column.Sortable);

        var slot = new Signal<int>(0);
        var ctx = new GridCellContext<Stock>(m, column, slot);
        using var r = TestHost.Render(new View(() => column.Cell!(ctx)));
        var svg = r.Find("[data-slot=grid-sparkline]");
        var line = r.Find("path.bz-spark-line");
        Assert.Equal(SparkPath.Line(rows[0].History).Main, line.GetAttribute("d"));
        Assert.Equal(SparkPath.Line(rows[0].History).Describe(), svg.GetAttribute("aria-label"));
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal(rows[0].History[^1] >= rows[0].History[0] ? "up" : "down", svg.GetAttribute("data-trend"));

        slot.Value = 3;
        Assert.Equal(SparkPath.Line(rows[3].History).Main, line.GetAttribute("d"));

        slot.Value = -1;
        Assert.Equal("", line.GetAttribute("d"));
        Assert.Equal("no data", svg.GetAttribute("aria-label"));

        // Copy and CSV get the values as text.
        Assert.Equal(string.Join(" ", rows[1].History.Select(v => v.ToString("R", CultureInfo.InvariantCulture))), m.GetText(1, column));
    }

    [Fact]
    public void Win_loss_and_bar_cells_draw_both_signs()
    {
        var rows = new List<Stock> { new(0, "A", 1, 1, DateTime.UnixEpoch, [1, -1, 2, 0, -3]) };
        var bars = GridCharts.Sparkline<Stock>("wl", "W/L", s => s.History, SparkKind.WinLoss);
        var m = GridModel<Stock>.From(rows, bars);
        using var r = TestHost.Render(new View(() => bars.Cell!(new GridCellContext<Stock>(m, bars, new Signal<int>(0)))));
        Assert.Equal("win-loss", r.Find("svg").GetAttribute("data-kind"));
        Assert.Equal(2, r.Find("path.bz-spark-pos").GetAttribute("d")!.Count(ch => ch == 'M'));
        Assert.Equal(2, r.Find("path.bz-spark-neg").GetAttribute("d")!.Count(ch => ch == 'M'));
    }

    [Fact]
    public void A_header_histogram_counts_after_the_debounce_and_shows_the_whole_column_behind_a_filter()
    {
        using var timers = new ManualTimers();
        var rows = Stocks(500);
        var m = GridModel<Stock>.From(rows, Columns());
        var price = m.Columns.Single(c => c.Id == "price");
        using var r = TestHost.Render(new View(() => GridCharts.Histogram<Stock>(10)(new GridHeaderContext<Stock>(m, price))));
        var svg = r.Find("[data-slot=grid-histogram]");
        Assert.Equal("", r.Find("path.bz-grid-hist-bars").GetAttribute("d"));
        Assert.Equal([GridCharts.DebounceMs], timers.Pending);

        timers.Elapse();
        var all = GridHistogram.Bin(rows.Select(x => x.Price).ToArray(), 10);
        Assert.Equal(GridHistogram.Path(all.Counts, all.Peak), r.Find("path.bz-grid-hist-bars").GetAttribute("d"));
        Assert.Equal("", r.Find("path.bz-grid-hist-all").GetAttribute("d"));
        Assert.Null(svg.GetAttribute("data-filtered"));
        Assert.Equal(10, r.FindAll("rect.bz-grid-hist-hit").Count);
        Assert.Contains("500 values", svg.GetAttribute("aria-label"));

        m.SetFilter("price", new GridFilter("price", GridFilterOp.Less, 300.0));
        timers.Elapse();
        var shown = GridHistogram.Bin(rows.Where(x => x.Price < 300).Select(x => x.Price).ToArray(), 10, all.Min, all.Max);
        Assert.Equal(GridHistogram.Path(shown.Counts, all.Peak), r.Find("path.bz-grid-hist-bars").GetAttribute("d"));
        Assert.Equal(GridHistogram.Path(all.Counts, all.Peak), r.Find("path.bz-grid-hist-all").GetAttribute("d"));
        Assert.Equal("", svg.GetAttribute("data-filtered"));
        Assert.Equal(shown.Counts[0] + " of " + all.Counts[0], r.FindAll("rect.bz-grid-hist-hit")[0].Find("title").Text.Split(": ")[1]);
    }

    [Fact]
    public void A_summary_bar_shows_the_top_shares_of_a_text_column_and_the_range_of_a_number_column()
    {
        using var timers = new ManualTimers();
        var rows = Stocks(1_000);
        var m = GridModel<Stock>.From(rows, Columns());
        var sector = m.Columns.Single(c => c.Id == "sector");

        var view = HeaderSummary.Shares(m, sector);
        var ranked = rows.GroupBy(x => x.Sector).Select(g => (g.Key, Count: g.Count(), At: rows.FindIndex(x => x.Sector == g.Key)))
            .OrderByDescending(t => t.Count).ThenBy(t => t.At).ToList();
        Assert.Equal(6, view.Parts.Count);
        Assert.Equal(ranked.Take(5).Select(t => t.Key), view.Parts.Take(5).Select(p => p.Label));
        Assert.Equal(ranked.Take(5).Select(t => t.Count), view.Parts.Take(5).Select(p => p.Count));
        Assert.Equal("Other (9)", view.Parts[5].Label);
        Assert.Equal(1.0, view.Parts.Sum(p => p.Share), 9);

        // A histogram asked of a text column draws its share bar instead.
        using var r = TestHost.Render(new View(() => GridCharts.Histogram<Stock>()(new GridHeaderContext<Stock>(m, sector))));
        timers.Elapse();
        Assert.Equal("share", r.Find("[data-slot=grid-summary]").GetAttribute("data-kind"));
        var parts = r.FindAll(".bz-grid-summary-part");
        Assert.Equal(6, parts.Count);
        Assert.StartsWith("flex-grow:", parts[0].GetAttribute("style"));
        Assert.StartsWith(ranked[0].Key + ":", parts[0].GetAttribute("title"));

        var price = m.Columns.Single(c => c.Id == "price");
        m.SetFilter("price", new GridFilter("price", GridFilterOp.Greater, 500.0));
        var range = HeaderSummary.Scale(m, price, new WholeColumn<Stock>(m, price));
        var lo = rows.Where(x => x.Price > 500).Min(x => x.Price);
        var min = rows.Min(x => x.Price);
        var max = rows.Max(x => x.Price);
        Assert.Equal((lo - min) / (max - min), range.Lo, 9);
        Assert.Equal(1.0, range.Hi, 9);
        Assert.Contains("mean", range.Label);
    }

    private sealed class NullPlot : BlaizioNw.Plot.IPlotRenderer, BlaizioNw.Plot.IPlotSurface
    {
        public int Writes { get; private set; }

        public BlaizioNw.Plot.IPlotSurface Create(Element host, Action<string> onMessage) => this;

        public void Configure(string json) { }

        public void SetSeries(int slot, string json) { }

        public void RemoveSeries(int slot) { }

        public void Reserve(int slot, int level, int vertices, int keep) { }

        public void Write(int slot, int level, int fromVertex, ReadOnlySpan<float> xy) => Writes++;

        public void WriteGroups(int slot, int fromPoint, ReadOnlySpan<byte> groups) { }

        public void SetDraw(int slot, int level, int first, int count) { }

        public void SetExtent(double x0, double x1, double y0, double y1) { }

        public void FitY(double y0, double y1, int animateMs) { }

        public void SetView(double x0, double x1, double y0, double y1, int animateMs) { }

        public void SetMarkers(double[] xySlot) { }

        public void SetBackgroundWork(bool pending) { }

        public void Dispose() { }
    }

    [Fact]
    public void Large_series_draw_with_the_plot_and_take_new_points_in_place()
    {
        using var timers = new ManualTimers();
        var m = Model(5_000);
        var plot = new NullPlot();
        var panel = new BzGridChartPanel<Stock> { Model = m };
        panel.Spec.XColumn.Value = "date";
        panel.Spec.YColumns.Value = ["price"];
        using var r = TestRenderer.Render(panel, new Services().Add<IBzScripts>(new FakeScripts()).Add<BlaizioNw.Plot.IPlotRenderer>(plot));
        panel.Toggle();
        timers.Elapse();
        Assert.Equal("plot", r.Find(".bz-grid-chart-body").GetAttribute("data-renderer"));
        Assert.Single(r.FindAll("[data-slot=grid-chart-plot] [data-slot=plot]"));
        var plotNode = r.Find("[data-slot=grid-chart-plot] [data-slot=plot]");
        Assert.True(plot.Writes > 0);
        var writes = plot.Writes;

        m.SetFilter("price", new GridFilter("price", GridFilterOp.Greater, 500.0));
        timers.Elapse();
        Assert.Equal(m.LeafCount, panel.Data.Value!.Count);
        Assert.Equal(plotNode, r.Find("[data-slot=grid-chart-plot] [data-slot=plot]"));   // same plot, new points
        Assert.True(plot.Writes > writes);
    }

    private sealed class Host(BzGridChartPanel<Stock> panel) : Component
    {
        protected override Node Build() => Html.Div(GridCharts.ChartButton(panel), panel.Render());
    }
}
