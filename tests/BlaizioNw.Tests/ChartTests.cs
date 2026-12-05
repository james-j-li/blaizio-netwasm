using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class ChartTests
{
    private sealed record Month(string Name, double Desktop, double Mobile);

    private static readonly Month[] Months =
    [
        new("Jan", 186, 80),
        new("Feb", 305, 200),
        new("Mar", 237, 120),
    ];

    private static BzChart<Month> BarChart(Prop<IReadOnlyList<Month>> data) => new()
    {
        Data = data,
        Label = m => m.Name,
        Series =
        [
            new BzChartBarSeries<Month> { Name = "Desktop", Value = m => m.Desktop },
            new BzChartBarSeries<Month> { Name = "Mobile", Value = m => m.Mobile, Color = "red" },
        ],
        Grid = new BzChartGrid(),
        XAxis = new BzChartXAxis(),
        YAxis = new BzChartYAxis(),
        Tooltip = new BzChartTooltip(),
        Legend = new BzChartLegend(),
    };

    [Fact]
    public void A_bar_chart_draws_a_bar_per_series_and_item_with_its_axes_and_legend()
    {
        using var r = TestRenderer.Render(BarChart(Months));

        var root = r.Find("[data-slot=chart]");
        Assert.Contains("bz-chart", root.GetAttribute("class"));
        Assert.Equal("true", root.GetAttribute("data-animate"));
        Assert.Equal("true", r.Find("svg").GetAttribute("aria-hidden"));

        var bars = r.FindAll("rect.bz-chart-bar");
        Assert.Equal(6, bars.Count);
        Assert.Equal(["var(--chart-1)", "red", "var(--chart-1)", "red", "var(--chart-1)", "red"], bars.Select(b => b.GetAttribute("fill")));
        Assert.All(bars, b => Assert.True(double.Parse(b.GetAttribute("height")!, System.Globalization.CultureInfo.InvariantCulture) > 0));

        // Nice ticks 0..400 by 100, a grid line and a label for each; one label per category.
        Assert.Equal(5, r.FindAll("line.bz-chart-grid-line").Count);
        Assert.Equal(["0", "100", "200", "300", "400", "Jan", "Feb", "Mar"], r.FindAll("text.bz-chart-tick").Select(t => t.Text));

        var legend = r.Find("[data-slot=chart-legend]");
        Assert.Contains("Desktop", legend.Text);
        Assert.Contains("Mobile", legend.Text);
        Assert.Equal(3, r.FindAll("rect.bz-chart-hit").Count);
    }

    [Fact]
    public void Hovering_a_category_shows_its_tooltip_and_dims_the_other_bars_until_the_pointer_leaves()
    {
        using var r = TestRenderer.Render(BarChart(Months));
        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));

        r.Dispatch(r.FindAll("rect.bz-chart-hit")[1], new DomEvent("pointerenter"));

        var tooltip = r.Find("[data-slot=chart-tooltip]");
        Assert.Equal("Feb", r.Find(".bz-chart-tooltip-label").Text);
        Assert.Contains("Desktop", tooltip.Text);
        Assert.Contains("305", tooltip.Text);
        Assert.Contains("200", tooltip.Text);
        Assert.Single(r.FindAll("rect.bz-chart-cursor"));
        Assert.Equal(["0.55", "0.55", "1", "1", "0.55", "0.55"], r.FindAll("rect.bz-chart-bar").Select(b => b.GetAttribute("opacity")));

        r.Dispatch(r.Find("svg"), new DomEvent("pointerleave"));

        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));
        Assert.Empty(r.FindAll("rect.bz-chart-cursor"));
        Assert.All(r.FindAll("rect.bz-chart-bar"), b => Assert.Equal("1", b.GetAttribute("opacity")));
    }

    [Fact]
    public void New_data_redraws_the_chart_and_a_hover_past_the_end_is_dropped()
    {
        var data = new Signal<IReadOnlyList<Month>>(Months);
        using var r = TestRenderer.Render(BarChart(data));
        r.Dispatch(r.FindAll("rect.bz-chart-hit")[2], new DomEvent("pointerenter"));
        Assert.Single(r.FindAll("[data-slot=chart-tooltip]"));

        data.Value = Months.Take(2).ToArray();
        Scheduler.Flush();

        Assert.Equal(4, r.FindAll("rect.bz-chart-bar").Count);
        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));
    }

    [Fact]
    public void Lines_and_gradient_areas_draw_paths_with_a_fade_definition()
    {
        using var r = TestRenderer.Render(new BzChart<Month>
        {
            Data = Months,
            AriaLabel = "Visitors",
            Series =
            [
                new BzChartAreaSeries<Month> { Name = "Desktop", Value = m => m.Desktop, Gradient = true, Curved = true },
                new BzChartLineSeries<Month> { Name = "Mobile", Value = m => m.Mobile },
                new BzChartScatterSeries<Month> { Name = "Points", Value = m => m.Mobile },
            ],
            Tooltip = new BzChartTooltip(),
        });

        var svg = r.Find("svg");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal("Visitors", svg.GetAttribute("aria-label"));

        var area = r.Find("path.bz-chart-area");
        Assert.Contains("bz-chart-area-gradient", area.GetAttribute("class"));
        var gradient = r.Find("linearGradient");
        Assert.Equal($"url(#{gradient.GetAttribute("id")})", area.GetAttribute("fill"));
        Assert.Contains(" C ", r.FindAll("path.bz-chart-line")[0].GetAttribute("d"));
        Assert.Equal(2, r.FindAll("path.bz-chart-line").Count);
        Assert.Equal(3, r.FindAll("circle.bz-chart-point").Count);

        r.Dispatch(r.FindAll("rect.bz-chart-hit")[0], new DomEvent("pointerenter"));
        Assert.Equal(2, r.FindAll("circle.bz-chart-dot").Count);
        Assert.Single(r.FindAll("line.bz-chart-cursor-line"));
    }

    [Fact]
    public void A_donut_draws_one_slice_per_positive_item_and_shows_the_hovered_one()
    {
        using var r = TestRenderer.Render(new BzPieChart<Month>
        {
            Data = new[] { new Month("Chrome", 275, 0), new Month("Safari", 0, 0), new Month("Firefox", 187, 0) },
            Label = m => m.Name,
            Value = m => m.Desktop,
            InnerRadius = 0.6,
            CenterContent = new Slot(() => "462"),
            Tooltip = new BzChartTooltip(),
            Legend = new BzChartLegend(),
        });

        Assert.NotNull(r.Find("[data-slot=pie-chart]"));
        var slices = r.FindAll("path.bz-chart-slice");
        Assert.Equal(["var(--chart-1)", "var(--chart-3)"], slices.Select(s => s.GetAttribute("fill")));
        Assert.Contains("462", r.Find("[data-slot=pie-chart]").Text);
        Assert.Equal(3, r.FindAll("[data-slot=chart-legend] .bz-chart-swatch").Count);

        r.Dispatch(slices[1], new DomEvent("pointerenter"));

        Assert.Contains("Firefox", r.Find("[data-slot=chart-tooltip]").Text);
        Assert.Equal(["0.55", "1"], r.FindAll("path.bz-chart-slice").Select(s => s.GetAttribute("opacity")));
    }

    private static BzRadarChart<Month> Radar(Prop<IReadOnlyList<Month>> data) => new()
    {
        Data = data,
        Label = m => m.Name,
        Series =
        [
            new BzRadarSeries<Month> { Name = "Desktop", Value = m => m.Desktop },
            new BzRadarSeries<Month> { Name = "Mobile", Value = m => m.Mobile },
        ],
        Tooltip = new BzChartTooltip(),
        Legend = new BzChartLegend(),
    };

    [Fact]
    public void A_radar_draws_rings_spokes_a_shape_per_series_and_rim_labels()
    {
        using var r = TestHost.Render(Radar(Months));
        Assert.Equal("radar-chart", r.Find("div").GetAttribute("data-slot"));
        Assert.Equal(4, r.FindAll("polygon.bz-chart-grid-line").Count);
        Assert.Equal(3, r.FindAll("line.bz-chart-grid-line").Count);
        Assert.Equal(2, r.FindAll("polygon.bz-chart-radar-shape").Count);
        Assert.Equal(["Jan", "Feb", "Mar"], r.FindAll("text.bz-chart-tick").Where(t => !t.GetAttribute("class")!.Contains("level")).Select(t => t.Text));
        // The rim snaps to a nice step over the largest value (305 / 4 rings -> 100 a ring).
        Assert.Equal(["100", "200", "300", "400"], r.FindAll("text.bz-chart-level-label").Select(t => t.Text));
        Assert.Equal(["Desktop", "Mobile"], r.Find("[data-slot=chart-legend]").Children.Select(d => d.Text));
    }

    [Fact]
    public void A_radar_needs_three_spokes_and_follows_its_data()
    {
        var data = new Signal<IReadOnlyList<Month>>(Months.Take(2).ToArray());
        using var r = TestHost.Render(Radar(data));
        Assert.Empty(r.FindAll("polygon"));
        data.Value = Months;
        Assert.Equal(2, r.FindAll("polygon.bz-chart-radar-shape").Count);
    }

    [Fact]
    public void Hovering_a_radar_sector_shows_its_values_and_dots()
    {
        using var r = TestHost.Render(Radar(Months));
        r.Dispatch(r.FindAll("path.bz-chart-hit")[1], new DomEvent("pointerenter"));
        var tip = r.Find("[data-slot=chart-tooltip]");
        Assert.Equal("Feb", tip.Find(".bz-chart-tooltip-label").Text);
        Assert.Contains("305", tip.Text);
        Assert.Contains("200", tip.Text);
        Assert.Equal(2, r.FindAll("circle.bz-chart-dot").Count);
        r.Dispatch(r.Find("svg"), new DomEvent("pointerleave"));
        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));
    }

    [Fact]
    public void A_radial_bar_chart_draws_a_ring_per_item_over_its_track()
    {
        using var r = TestHost.Render(new BzRadialBarChart<Month>
        {
            Data = Months,
            Label = m => m.Name,
            Value = m => m.Desktop,
            Tooltip = new BzChartTooltip(),
            Legend = new BzChartLegend { Position = ChartLegendPosition.Top },
        });
        Assert.Equal("radial-bar-chart", r.Find("div").GetAttribute("data-slot"));
        Assert.Equal(3, r.FindAll("path.bz-chart-radial-track").Count);
        var bars = r.FindAll("path.bz-chart-radial-bar");
        Assert.Equal(3, bars.Count);
        Assert.All(bars, b => Assert.Equal("1", b.GetAttribute("pathLength")));
        Assert.Equal(["Jan", "Feb", "Mar"], r.Find("[data-slot=chart-legend]").Children.Select(d => d.Text));

        r.Dispatch(bars[1], new DomEvent("pointerenter"));
        Assert.Contains("Feb", r.Find("[data-slot=chart-tooltip]").Text);
        Assert.Equal(["0.55", "1", "0.55"], r.FindAll("path.bz-chart-radial-bar").Select(b => b.GetAttribute("opacity")));
    }

    [Fact]
    public void A_radial_gauge_with_MaxValue_sweeps_in_proportion_and_no_value_draws_nothing()
    {
        // 50 of 100 over a 180 degree sweep ends a quarter turn from 12 o'clock: at 3 o'clock.
        using (var r = TestHost.Render(new BzRadialBarChart<Month>
        {
            Data = new[] { new Month("A", 50, 0) },
            Value = m => m.Desktop,
            MaxValue = 100,
            MaxAngle = 180,
            Size = 200,
            InnerRadius = 0,
        }))
        {
            var d = r.Find("path.bz-chart-radial-bar").GetAttribute("d")!;
            Assert.StartsWith("M 100 ", d);
            Assert.Contains(" 0 0 1 ", d);
            Assert.EndsWith(" 100", d);
        }

        using var empty = TestHost.Render(new BzRadialBarChart<Month> { Data = Months, Value = _ => 0 });
        Assert.Empty(empty.FindAll("path"));
    }
}
