using System.Globalization;
using BlaizioNw.Plot;
using NetWasm.UI;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class PlotTests
{
    // ---- the level-of-detail pyramid --------------------------------------------------------------

    private static (double[] X, double[] Y) Walk(int n, int seed, double step = 1)
    {
        var rng = new Random(seed);
        var x = new double[n];
        var y = new double[n];
        double v = 0;
        for (var i = 0; i < n; i++)
        {
            x[i] = 1_000 + i * step;
            v += rng.NextDouble() - 0.5;
            y[i] = v + (rng.NextDouble() < 0.001 ? 50 : 0);
        }

        return (x, y);
    }

    [Fact]
    public void Every_bucket_of_every_level_keeps_its_lowest_and_highest_point_in_x_order()
    {
        var (x, y) = Walk(10_007, 1);
        var s = new PlotSeries("a");
        s.SetData(x, y);
        var lod = s.Lod!;
        Assert.True(lod.LevelCount >= 7);

        for (var level = 1; level < lod.LevelCount; level++)
        {
            var size = (int)LodPyramid.BucketSize(level);
            var f = lod.Floats(level);
            Assert.Equal((x.Length + size - 1) / size * 4, f.Length);
            for (var b = 0; b * size < x.Length; b++)
            {
                var from = b * size;
                var to = Math.Min(x.Length, from + size);
                double min = double.MaxValue, max = double.MinValue;
                for (var i = from; i < to; i++)
                {
                    min = Math.Min(min, y[i]);
                    max = Math.Max(max, y[i]);
                }

                var (y0, y1) = (f[b * 4 + 1], f[b * 4 + 3]);
                Assert.Equal((float)min, Math.Min(y0, y1));
                Assert.Equal((float)max, Math.Max(y0, y1));
                Assert.True(f[b * 4] <= f[b * 4 + 2], $"level {level} bucket {b}: vertices out of x order");
                Assert.InRange(f[b * 4] + s.Origin, x[from], x[to - 1]);
            }
        }
    }

    [Fact]
    public void A_big_series_builds_its_fine_levels_after_the_rest_and_ends_with_the_same_pyramid()
    {
        // Just over the size that builds levels 1 and 2 later, with a partial last bucket.
        var n = LodPyramid.LazyFrom + 4_101;
        var (x, y) = Walk(n, 21);
        var big = new PlotSeries("big");
        big.Take(x, y);
        var lod = big.Lod!;
        Assert.True(lod.Pending);
        Assert.Equal((y.Min(), y.Max()), (big.MinY, big.MaxY));
        Assert.Equal((x[0], x[^1]), (big.MinX, big.MaxX));

        // The same points built the plain way (a pyramid of all but one point, then that point appended).
        var plain = new LodPyramid();
        plain.Rebuild(x, y, n - 1, x[0]);
        plain.Append(x, y, n - 1, n, x[0]);
        Assert.Equal(plain.LevelCount, lod.LevelCount);

        // The levels it built straight away, then a slice at a time the rest: each bucket keeps the
        // same lowest and highest y as the plain pyramid's.
        static void Same(LodPyramid a, LodPyramid b, int level)
        {
            Assert.Equal(a.VertexCount(level), b.VertexCount(level));
            var fa = a.Floats(level);
            var fb = b.Floats(level);
            for (var i = 0; i < fa.Length; i += 4)
            {
                Assert.Equal(Math.Min(fa[i + 1], fa[i + 3]), Math.Min(fb[i + 1], fb[i + 3]));
                Assert.Equal(Math.Max(fa[i + 1], fa[i + 3]), Math.Max(fb[i + 1], fb[i + 3]));
                Assert.True(fa[i] <= fa[i + 2]);
            }
        }

        for (var level = 3; level < lod.LevelCount; level++)
        {
            Same(plain, lod, level);
        }

        Assert.True(lod.Pending, "reading level 3 and up builds nothing below it");
        var steps = 0;
        while (lod.Step(100_000))
        {
            steps++;
        }

        Assert.InRange(steps, 10, 40);
        Same(plain, lod, 1);
        Same(plain, lod, 2);

        // Reading a waiting level builds it then and there; so does an append.
        var again = new PlotSeries("again");
        again.Take(x, y);
        Same(plain, again.Lod!, 1);
        Assert.False(again.Lod!.Pending);
        var third = new PlotSeries("third");
        third.Take(x, y);
        third.Append([x[^1] + 1], [0.0]);
        Assert.False(third.Lod!.Pending);
        Assert.Equal(n + 1, third.Count);
    }

    [Fact]
    public void A_big_series_out_of_order_throws_and_stays_as_it_was()
    {
        var n = LodPyramid.LazyFrom + 10;
        var (x, y) = Walk(n, 22);
        var s = new PlotSeries("s");
        s.Take(x, y);
        var bad = (double[])x.Clone();
        bad[700_000] = bad[699_999]; // equal x is fine
        bad[700_001] = double.NaN;
        var ex = Assert.Throws<ArgumentException>(() => s.Take(bad, y));
        Assert.Contains("x[700001] is NaN", ex.Message);
        bad[700_001] = bad[700_000] - 1;
        ex = Assert.Throws<ArgumentException>(() => s.Take(bad, y));
        Assert.Contains("x[700001]", ex.Message);
        Assert.Equal(x[700_001], s.X[700_001]);
        Assert.Equal(x[^1], s.MaxX);
        Assert.Equal(n, s.Count);
    }

    [Fact]
    public void A_plot_builds_waiting_levels_when_the_surface_is_idle()
    {
        var (x, y) = Walk(LodPyramid.LazyFrom * 2, 23);
        var m = new PlotModel();
        var s = m.Add(new PlotSeries("Big"));
        s.Take(x, y);
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        var surface = renderer.Surface!;
        Assert.True(surface.Background);
        var sent = 0;
        while (surface.Background && sent < 1_000)
        {
            renderer.Send("w");
            sent++;
        }

        Assert.False(s.Lod!.Pending);
        Assert.InRange(sent, 2, 10); // 2M points: level 1 in a slice or two of 2M points, then level 2

        // A view that would draw a waiting level (10K points across 800 px: level 1) before the idle
        // work is done draws the points instead, and fits y from level 3, without waiting for it.
        var t = m.Add(new PlotSeries("Next"));
        t.Take(x, y);
        Assert.True(t.Lod!.Pending);
        var view = new PlotView(x[1_000], x[11_000], -5, 5);
        renderer.Send(V(view));
        Assert.True(t.Lod!.Pending);
        Assert.Equal((0, 999, 10_003), surface.Draw[1]);
        Assert.True(surface.Covered(1, 0, 999, 11_003));
        var (lo, hi) = PlotModel.VisibleRange(t, view.X0, view.X1);
        // (Whole buckets give their y as stored, in float.)
        Assert.Equal(((float)y[1_000..11_001].Min(), (float)y[1_000..11_001].Max()), ((float)lo, (float)hi));
        Assert.True(t.Lod!.Pending);
        while (t.Lod.Step(1 << 18))
        {
        }

        renderer.Send(V(new PlotView(x[1_000], x[11_001], -5, 5)));
        Assert.Equal(1, surface.Draw[1].Level);
    }

    [Fact]
    public void Appending_in_pieces_builds_the_same_levels_as_all_at_once_and_marks_only_the_touched_end_dirty()
    {
        var (x, y) = Walk(50_000, 2);
        var whole = new PlotSeries("whole");
        whole.SetData(x, y);

        var parts = new PlotSeries("parts");
        var rng = new Random(3);
        var at = 0;
        while (at < x.Length)
        {
            var n = Math.Min(x.Length - at, rng.Next(1, 3_000));
            var before = at;
            parts.Append(x.AsSpan(at, n), y.AsSpan(at, n));
            at += n;
            if (before > 0)
            {
                // Only the buckets from the one holding the first new point have changed.
                Assert.Equal(before / 4 * 2, parts.Lod!.DirtyFrom(1));
            }

            parts.Lod!.MarkClean();
        }

        Assert.Equal(whole.Lod!.LevelCount, parts.Lod!.LevelCount);
        for (var level = 1; level < whole.Lod.LevelCount; level++)
        {
            Assert.True(whole.Lod.Floats(level).SequenceEqual(parts.Lod.Floats(level)), $"level {level} differs");
        }

        Assert.Equal(whole.MinY, parts.MinY);
        Assert.Equal(whole.MaxY, parts.MaxY);
    }

    [Theory]
    [InlineData(1_000, 1_000, 0)]       // a point per pixel: the points themselves
    [InlineData(3_999, 1_000, 0)]       // under 4 per pixel: a bucket of 4 would be over a pixel
    [InlineData(4_000, 1_000, 1)]       // 4 per pixel: buckets of 4 are a pixel
    [InlineData(1_000_000, 1_000, 4)]   // 1,000 per pixel: buckets of 256 (4^4) fit, 1,024 do not
    public void The_level_drawn_is_the_coarsest_whose_bucket_is_at_most_a_pixel(int points, int width, int level)
    {
        var (x, y) = Walk(points, 4);
        var s = new PlotSeries("a");
        s.SetData(x, y);
        Assert.Equal(level, s.Lod!.ChooseLevel(points, width));
    }

    [Fact]
    public void A_view_draws_the_visible_points_and_one_either_side_from_the_level_that_fits()
    {
        var (x, y) = Walk(1_000_000, 5);
        var s = new PlotSeries("a");
        s.SetData(x, y);

        // Zoomed in to 100 points: the points themselves, from one before the view to one after.
        var (level, first, count) = PlotModel.DrawRange(s, new PlotView(x[500_000] + 0.5, x[500_100] + 0.5, 0, 1), 800);
        Assert.Equal((0, 500_000, 102), (level, first, count));

        // Everything across 1,000 pixels: a coarse level, its every vertex, a few thousand at most.
        (level, first, count) = PlotModel.DrawRange(s, new PlotView(x[0], x[^1], 0, 1), 1_000);
        Assert.True(level >= 4);
        Assert.Equal(0, first);
        Assert.Equal(s.Lod!.VertexCount(level), count);
        Assert.InRange(count, 2_000, 8_000);
    }

    [Fact]
    public void Fitting_y_to_a_view_finds_its_lowest_and_highest_points_at_any_zoom()
    {
        var (x, y) = Walk(2_000_000, 6);
        var s = new PlotSeries("a");
        s.SetData(x, y);
        var rng = new Random(7);
        for (var trial = 0; trial < 20; trial++)
        {
            var a = rng.Next(0, x.Length - 2);
            var b = Math.Min(x.Length - 1, a + 1 + rng.Next(0, trial < 10 ? 2_000 : 1_000_000));
            var (lo, hi) = PlotModel.VisibleRange(s, x[a], x[b]);
            double min = double.MaxValue, max = double.MinValue;
            for (var i = a; i <= b; i++)
            {
                min = Math.Min(min, y[i]);
                max = Math.Max(max, y[i]);
            }

            // Exact, but for the levels' float32.
            Assert.True(Math.Abs(lo - min) <= 1e-5 * Math.Max(1, Math.Abs(min)), $"trial {trial}: low {lo}, not {min}");
            Assert.True(Math.Abs(hi - max) <= 1e-5 * Math.Max(1, Math.Abs(max)), $"trial {trial}: high {hi}, not {max}");
        }
    }

    [Fact]
    public void Line_series_need_ascending_x_and_scatter_series_take_any_order()
    {
        var line = new PlotSeries("line");
        var e = Assert.Throws<ArgumentException>(() => line.SetData([1, 3, 2], [0, 0, 0]));
        Assert.Contains("ascending", e.Message);
        line.SetData([1, 2, 2, 3], [0, 0, 0, 0]);
        Assert.Throws<ArgumentException>(() => line.Append([2.5], [0]));
        Assert.Throws<ArgumentException>(() => line.SetData([1, 2], [0]));

        var scatter = new PlotSeries("dots", PlotKind.Scatter);
        scatter.SetData([3, 1, 2], [0, 1, 2]);
        Assert.Null(scatter.Lod);
        Assert.Equal((1.0, 3.0), (scatter.MinX, scatter.MaxX));
    }

    [Fact]
    public void Take_keeps_the_arrays_and_MaxPoints_drops_the_oldest_quarter()
    {
        var x = new double[] { 1, 2, 3, 4 };
        var y = new double[] { 4, 3, 2, 1 };
        var s = new PlotSeries("a") { MaxPoints = 8 };
        s.Take(x, y);
        x[0] = 0; // the series sees the caller's array: nothing was copied
        Assert.Equal(0, s.X[0]);

        s.Append([5, 6, 7, 8, 9], [0, 0, 0, 0, 9]);
        Assert.Equal(6, s.Count); // 9 points > 8: keep 3/4 of 8, the newest
        Assert.Equal([4.0, 5, 6, 7, 8, 9], s.X.ToArray());
        Assert.Equal(4, s.MinX);
        Assert.Equal(9, s.MaxY);
    }

    [Fact]
    public void The_scatter_index_finds_the_same_nearest_point_as_a_search_of_every_point()
    {
        var rng = new Random(8);
        var n = 20_000;
        var x = new double[n];
        var y = new double[n];
        for (var i = 0; i < n; i++)
        {
            x[i] = rng.NextDouble() * 100;
            y[i] = Math.Pow(rng.NextDouble(), 3) * 10; // crowded near 0
        }

        var s = new PlotSeries("dots", PlotKind.Scatter);
        s.SetData(x, y);
        var index = new ScatterIndex(s);
        const double pxPerX = 8, pxPerY = 60, radius = 16;
        for (var q = 0; q < 500; q++)
        {
            var qx = rng.NextDouble() * 110 - 5;
            var qy = rng.NextDouble() * 11 - 0.5;
            var best = -1;
            var bestD = radius * radius;
            for (var i = 0; i < n; i++)
            {
                var dx = (x[i] - qx) * pxPerX;
                var dy = (y[i] - qy) * pxPerY;
                var d = dx * dx + dy * dy;
                if (d < bestD || (d == bestD && i > best))
                {
                    best = i;
                    bestD = d;
                }
            }

            Assert.Equal(best, index.Nearest(s, qx, qy, pxPerX, pxPerY, radius));
        }
    }

    // ---- the component and its surface ------------------------------------------------------------

    private sealed class FakeRenderer : IPlotRenderer
    {
        public FakeSurface? Surface { get; private set; }

        public Action<string> Send { get; private set; } = _ => { };

        public IPlotSurface Create(Element host, Action<string> onMessage)
        {
            Send = onMessage;
            return Surface = new FakeSurface();
        }
    }

    private sealed class FakeSurface : IPlotSurface
    {
        public List<string> Calls { get; } = new();

        public Dictionary<int, (int Level, int First, int Count)> Draw { get; } = new();

        public Dictionary<(int Slot, int Level), int> Written { get; } = new();

        public (double Y0, double Y1)? Fitted { get; private set; }

        public double[] Markers { get; private set; } = [];

        public (double X0, double X1, double Y0, double Y1) View { get; private set; }

        public bool Disposed { get; private set; }

        public void Configure(string json) => Calls.Add("configure " + json);

        public void SetSeries(int slot, string json) => Calls.Add($"series {slot} {json}");

        public void RemoveSeries(int slot) => Calls.Add($"remove {slot}");

        public void Reserve(int slot, int level, int vertices, int keep) => Calls.Add($"reserve {slot} {level} {vertices} keep {keep}");

        public void Write(int slot, int level, int fromVertex, ReadOnlySpan<float> xy)
        {
            Calls.Add($"write {slot} {level} from {fromVertex} n {xy.Length / 2}");
            Written[(slot, level)] = Math.Max(Written.GetValueOrDefault((slot, level)), fromVertex + xy.Length / 2);
            Ranges.Add((slot, level, fromVertex, fromVertex + xy.Length / 2));
        }

        public List<(int Slot, int Level, int From, int To)> Ranges { get; } = new();

        /// <summary>Whether vertices [from, to) of a level have all been written.</summary>
        public bool Covered(int slot, int level, int from, int to)
        {
            for (var v = from; v < to; v++)
            {
                if (!Ranges.Exists(r => r.Slot == slot && r.Level == level && r.From <= v && v < r.To))
                {
                    return false;
                }
            }

            return true;
        }

        public void WriteGroups(int slot, int fromPoint, ReadOnlySpan<byte> groups) => Calls.Add($"groups {slot} from {fromPoint} n {groups.Length}");

        public void SetDraw(int slot, int level, int first, int count) => Draw[slot] = (level, first, count);

        public void SetExtent(double x0, double x1, double y0, double y1) => Calls.Add("extent");

        public void FitY(double y0, double y1, int animateMs) => Fitted = (y0, y1);

        public void SetView(double x0, double x1, double y0, double y1, int animateMs) => View = (x0, x1, y0, y1);

        public void SetMarkers(double[] xySlot) => Markers = xySlot;

        public bool Background { get; private set; }

        public void SetBackgroundWork(bool pending) => Background = pending;

        public void Dispose() => Disposed = true;
    }

    private static string V(PlotView v, double w = 800, double h = 400) =>
        string.Create(CultureInfo.InvariantCulture, $"v,{v.X0},{v.X1},{v.Y0},{v.Y1},{w},{h},{w + 60},{h + 40}");

    [Fact]
    public void A_plot_uploads_its_series_and_draws_what_each_view_needs()
    {
        var (x, y) = Walk(100_000, 9);
        var m = new PlotModel();
        m.Add(new PlotSeries("Sensor")).SetData(x, y);
        m.Add(new PlotSeries("Fill", PlotKind.Area) { Baseline = -100 }).SetData(x, y);
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));

        var surface = renderer.Surface!;
        Assert.Contains(surface.Calls, c => c.StartsWith("configure {\"x\":{\"kind\":\"number\""));
        Assert.Contains(surface.Calls, c => c.StartsWith("series 0 {\"kind\":\"line\"") && c.Contains("\"colors\":[\"var(--chart-1)\"]"));
        Assert.Contains(surface.Calls, c => c.StartsWith("series 1 {\"kind\":\"area\"") && c.Contains("\"baseline\":-100"));
        // Small levels go up at once; the points (100K) when a view draws them.
        Assert.False(surface.Written.ContainsKey((0, 0)));
        Assert.Equal(m.Series[0].Lod!.VertexCount(3), surface.Written[(0, 3)]);

        // The surface reports a view: each series gets a range, and y is fitted to what shows.
        var view = new PlotView(x[1_000], x[1_100], -5, 5);
        renderer.Send(V(view));
        Assert.Equal((0, 999, 103), surface.Draw[0]);
        Assert.Equal((0, 999, 103), surface.Draw[1]);
        Assert.NotNull(surface.Fitted);
        Assert.True(surface.Fitted!.Value.Y0 < -100, "an area's fit includes its baseline");
        Assert.Equal(view, m.View.Peek());

        // Everything at once, 125 points a pixel: level 3 (64 points a bucket; 256 would be over a pixel).
        renderer.Send(V(new PlotView(x[0], x[^1], -5, 5)));
        Assert.Equal(3, surface.Draw[0].Level);

        // The legend hides a series: it is restyled and draws nothing.
        Assert.Equal(["Sensor", "Fill"], r.FindAll("[data-slot=plot-legend-item]").Select(b => b.Text));
        r.Click(r.FindAll("[data-slot=plot-legend-item]")[1]);
        Assert.Equal("false", r.FindAll("[data-slot=plot-legend-item]")[1].GetAttribute("aria-pressed"));
        Assert.Contains(surface.Calls, c => c.StartsWith("series 1 ") && c.Contains("\"visible\":false"));
        Assert.Equal(0, surface.Draw[1].Count);
    }

    [Fact]
    public void A_large_series_uploads_its_small_levels_at_once_and_the_rest_as_views_draw_them()
    {
        var (x, y) = Walk(1_000_000, 12);
        var m = new PlotModel();
        var s = m.Add(new PlotSeries("Big"));
        s.Take(x, y);
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        var surface = renderer.Surface!;
        var lod = s.Lod!;

        // Every buffer is sized, but only levels of up to 2^14 vertices are filled: not the points
        // (1M) or levels 1 to 3 (500K, 125K and 31K vertices).
        Assert.Contains("reserve 0 0 1000000 keep 0", surface.Calls);
        Assert.False(surface.Written.ContainsKey((0, 0)));
        Assert.False(surface.Written.ContainsKey((0, 1)));
        Assert.False(surface.Written.ContainsKey((0, 3)));
        Assert.Equal(lod.VertexCount(4), surface.Written[(0, 4)]);

        // Each view uploads what it draws, and no more than a chunk or two of it.
        foreach (var (a, b) in new[] { (0, 999_999), (500_000, 600_000), (123_000, 125_000), (999_000, 999_999), (10, 300) })
        {
            var before = surface.Ranges.Count;
            renderer.Send(V(new PlotView(x[a], x[b], -5, 5)));
            var (level, first, count) = surface.Draw[0];
            Assert.True(surface.Covered(0, level, first, Math.Min(first + count + 1, level == 0 ? s.Count : lod.VertexCount(level))), $"view {a}..{b}: level {level} [{first}, +{count}) not uploaded");
            Assert.True(surface.Ranges.Count - before <= 3, $"view {a}..{b} wrote {surface.Ranges.Count - before} chunks");
        }

        // Drawing the same view again sends nothing.
        var n = surface.Ranges.Count;
        renderer.Send(V(new PlotView(x[123_000], x[125_000], -5, 5)));
        Assert.Equal(n, surface.Ranges.Count);
        Assert.Equal(0, surface.Draw[0].Level);

        // An append marks the end chunk stale; a view of the end sends it again, with the new points.
        s.Append([x[^1] + 1, x[^1] + 2], [0.5, 0.25]);
        renderer.Send(V(new PlotView(x[999_900], x[^1] + 2, -5, 5)));
        var d = surface.Draw[0];
        Assert.Equal(0, d.Level);
        Assert.True(surface.Covered(0, 0, d.First, s.Count));
    }

    [Fact]
    public void A_sorted_series_range_comes_from_its_ends_and_its_pyramid_as_a_scan_would_give()
    {
        foreach (var n in new[] { 1, 2, 3, 4, 5, 17, 1_000 })
        {
            var (x, y) = Walk(n, n);
            if (n > 3)
            {
                y[2] = double.NaN; // a NaN mid-series is skipped
                y[n - 1] = double.NaN;
            }

            var s = new PlotSeries("S");
            s.SetData(x, y);
            var real = y.Where(v => !double.IsNaN(v)).ToArray();
            Assert.Equal((x[0], x[^1]), (s.MinX, s.MaxX));
            Assert.Equal((real.Min(), real.Max()), (s.MinY, s.MaxY));
        }

        // A NaN first, as a scan from y[0] gives: no range.
        var t = new PlotSeries("T");
        t.SetData([1, 2, 3, 4, 5], [double.NaN, 1, 2, 3, 4]);
        Assert.True(double.IsNaN(t.MinY));
    }

    [Fact]
    public void Appending_uploads_only_the_new_points_and_follows_the_newest()
    {
        var m = new PlotModel { FollowWindow = 100 };
        var s = m.Add(new PlotSeries("Live"));
        var (x, y) = Walk(10_000, 10);
        s.SetData(x.AsSpan(0, 5_000), y.AsSpan(0, 5_000));
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        var surface = renderer.Surface!;
        renderer.Send(V(new PlotView(x[0], x[4_999], -5, 5)));
        surface.Calls.Clear();

        s.Append(x.AsSpan(5_000, 7), y.AsSpan(5_000, 7));
        Assert.Contains("reserve 0 0 5007 keep 5000", surface.Calls);
        Assert.Contains("write 0 0 from 5000 n 7", surface.Calls);
        // Level 1: the bucket holding point 5,000 (bucket 1,250, vertices 2,500 on) and the new one after it.
        Assert.Contains(surface.Calls, c => c.StartsWith("write 0 1 from 2500 n 4"));
        Assert.DoesNotContain(surface.Calls, c => c.StartsWith("series "));

        // Following: the view is the last 100 x units.
        Assert.Equal(x[5_006], surface.View.X1);
        Assert.Equal(x[5_006] - 100, surface.View.X0);

        // A pan by the person stops following; reset starts again.
        renderer.Send("i,x");
        Assert.False(m.Following.Peek());
        s.Append(x.AsSpan(5_007, 10), y.AsSpan(5_007, 10));
        Assert.Equal(x[5_006], surface.View.X1);
        renderer.Send("r");
        Assert.True(m.Following.Peek());
        Assert.Equal(x[5_016], surface.View.X1);
    }

    [Fact]
    public void Hovering_shows_each_series_value_at_the_nearest_x_and_marks_the_points()
    {
        var m = new PlotModel { Y = new PlotAxis { Format = v => v.ToString("0.00", CultureInfo.InvariantCulture) } };
        m.Add(new PlotSeries("A")).SetData([0, 10, 20, 30], [1, 2, 3, 4]);
        m.Add(new PlotSeries("B")).SetData([0, 10, 20, 30], [5, 6, 7, 8]);
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        renderer.Send(V(new PlotView(0, 30, 0, 10), 300, 100));

        renderer.Send("h,11.5,3,160,50");
        var tip = r.Find("[data-slot=plot-tooltip]");
        Assert.Equal("10", r.Find(".bz-plot-tooltip-title").Text);
        Assert.Equal(["2.00", "6.00"], r.FindAll(".bz-plot-tooltip-value").Select(v => v.Text));
        Assert.Contains("left:160px;top:50px", tip.GetAttribute("style"));
        Assert.Equal([10.0, 2, 0, 10, 6, 1], renderer.Surface!.Markers);

        // Far from every point (over 48 px in x): nothing.
        renderer.Send(V(new PlotView(14, 16, 0, 10), 300, 100));
        renderer.Send("h,15,3,150,50");
        Assert.Empty(r.FindAll("[data-slot=plot-tooltip]"));
        Assert.Empty(renderer.Surface.Markers);

        renderer.Send(V(new PlotView(0, 30, 0, 10), 300, 100));
        renderer.Send("h,19,3,190,50");
        Assert.Equal("20", r.Find(".bz-plot-tooltip-title").Text);
        renderer.Send("l");
        Assert.Empty(r.FindAll("[data-slot=plot-tooltip]"));
    }

    [Fact]
    public void A_scatter_series_hovers_by_point_and_its_legend_hides_groups()
    {
        var m = new PlotModel { ZoomBoth = true };
        var s = m.Add(new PlotSeries("Dots", PlotKind.Scatter) { Groups = ["Left", "Right"] });
        s.SetData([1, 9, 9.2], [1, 1, 1.1], [0, 1, 1]);
        var renderer = new FakeRenderer();
        using var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        Assert.Contains("groups 0 from 0 n 3", renderer.Surface!.Calls);
        renderer.Send(V(new PlotView(0, 10, 0, 2), 1000, 200));
        Assert.Equal((0, 0, 3), renderer.Surface.Draw[0]);

        renderer.Send("h,9.15,1.08,0,0");
        Assert.Equal("Right", r.Find(".bz-plot-tooltip-title").Text);
        Assert.Equal(["9.2", "1.1"], r.FindAll(".bz-plot-tooltip-value").Select(v => v.Text));

        Assert.Equal(["Left", "Right"], r.FindAll("[data-slot=plot-legend-item]").Select(b => b.Text));
        r.Click(r.FindAll("[data-slot=plot-legend-item]")[1]);
        Assert.Equal(2UL, s.HiddenGroups.Peek());
        Assert.Contains(renderer.Surface.Calls, c => c.Contains("\"hiddenGroups\":2"));
        renderer.Send("h,9.15,1.08,0,0");
        Assert.Empty(r.FindAll("[data-slot=plot-tooltip]"));
    }

    [Fact]
    public void Without_a_renderer_a_plot_renders_its_frame_and_draws_nothing()
    {
        var m = new PlotModel();
        m.Add(new PlotSeries("A")).SetData([1, 2], [3, 4]);
        using var r = TestRenderer.Render(new BzPlot { Model = m, Attributes = [NetWasm.UI.Html.Class("h-64")] });
        var root = r.Find("[data-slot=plot]");
        Assert.Equal("none", root.GetAttribute("data-renderer"));
        Assert.Contains("h-64", root.GetAttribute("class"));
        Assert.Equal("Chart of A", r.Find("[data-slot=plot-stage]").GetAttribute("aria-label"));
        Assert.False(m.Attached);
    }

    [Fact]
    public void Removing_the_plot_disposes_its_surface()
    {
        var m = new PlotModel();
        m.Add(new PlotSeries("A")).SetData([1, 2], [3, 4]);
        var renderer = new FakeRenderer();
        var r = TestRenderer.Render(new BzPlot { Model = m }, new Services().Add<IPlotRenderer>(renderer));
        Assert.True(m.Attached);
        r.Dispose();
        Assert.True(renderer.Surface!.Disposed);
        Assert.False(m.Attached);
    }
}
