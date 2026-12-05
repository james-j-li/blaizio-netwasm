// Port of Blaizio.Ui/Components/Chart: BzChart (cartesian: bar, line, area and scatter series, grid,
// axes, tooltip, legend), BzPieChart, BzRadarChart with BzRadarSeries, BzRadialBarChart, ChartLayout
// and ChartTypes.
//
// Left out / changed for NetWasm:
// - Blazor child registration (CascadingValue + OnParametersSet/Dispose of BzChartBarSeries & co.)
//   is replaced by plain configuration objects: the series go in BzChart.Series and the options in
//   the XAxis / YAxis / Grid / Tooltip / Legend properties. They render nothing themselves, exactly
//   as upstream, so the drawn DOM is the same.
// - RenderFragment / RenderFragment<T> are Slot / Slot<T>; SvgText's MarkupString is an SVG <text>
//   element (the reason for the MarkupString was a Razor keyword clash). A custom tooltip Slot sits in a
//   display:contents div, since it changes with the hovered point and must be rebuilt as one node.
// - PointerEventArgs.PointerType is not in NetWasm's DomEvent. Upstream keeps a tapped tooltip up when
//   a touch pointer leaves; here a leave that follows a press on the plot keeps it up instead (touch
//   always presses), and the next hover, tap or focus leaving the chart moves or clears it.
// - BzRadarChart and BzRadialBarChart group what they draw per data list (radar) or per ring (radial)
//   in an SVG <g>, so a new list rebuilds it as one node; upstream draws the same shapes ungrouped.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a chart series is drawn.</summary>
internal enum ChartSeriesKind
{
    Bar,
    Line,
    Area,
    Scatter,
}

/// <summary>One resolved series of a <see cref="BzChart{TItem}"/> - name, accessor, paint, and shape.</summary>
internal sealed class ChartSeries<TItem>
{
    public string Name { get; init; } = "";
    public Func<TItem, double> Value { get; init; } = _ => 0;
    public string? Color { get; init; }
    public ChartSeriesKind Kind { get; init; }
    public bool Curved { get; init; }
    public bool Gradient { get; init; }
    public Slot? LegendIcon { get; init; }
}

/// <summary>Where a <see cref="BzChartLegend"/> renders relative to the plot.</summary>
public enum ChartLegendPosition
{
    /// <summary>Below the plot.</summary>
    Bottom,

    /// <summary>Above the plot.</summary>
    Top,
}

/// <summary>Everything a chart tooltip shows for the hovered category - the label plus one row per series.</summary>
public sealed record ChartTooltipData(string Label, IReadOnlyList<ChartTooltipRow> Rows);

/// <summary>One series row inside a chart tooltip.</summary>
public sealed record ChartTooltipRow(string Name, string Color, double Value, string Formatted);

/// <summary>A series of a <see cref="BzChart{TItem}"/>: one of BzChartBarSeries, -LineSeries, -AreaSeries, -ScatterSeries.</summary>
public abstract class BzChartSeries<TItem>
{
    /// <summary>The series name, shown in the legend and tooltip.</summary>
    public string Name { get; set; } = "";

    /// <summary>Selects the plotted value of each item.</summary>
    public Func<TItem, double>? Value { get; set; }

    /// <summary>Paint override - any CSS color. Defaults to the next <c>--chart-n</c> token.</summary>
    public string? Color { get; set; }

    /// <summary>A custom legend marker; it inherits the series color through <c>currentColor</c>.</summary>
    public Slot? LegendIcon { get; set; }

    internal abstract ChartSeries<TItem> Resolve();
}

/// <summary>Bars, grouped side by side or stacked with <see cref="BzChart{TItem}.Stacked"/>.</summary>
public sealed class BzChartBarSeries<TItem> : BzChartSeries<TItem>
{
    internal override ChartSeries<TItem> Resolve() => new()
    {
        Name = Name, Value = Value ?? (_ => 0), Color = Color, Kind = ChartSeriesKind.Bar, LegendIcon = LegendIcon,
    };
}

/// <summary>A line, straight or (with <see cref="Curved"/>) a monotone curve.</summary>
public sealed class BzChartLineSeries<TItem> : BzChartSeries<TItem>
{
    public bool Curved { get; set; }

    internal override ChartSeries<TItem> Resolve() => new()
    {
        Name = Name, Value = Value ?? (_ => 0), Color = Color, Kind = ChartSeriesKind.Line, LegendIcon = LegendIcon, Curved = Curved,
    };
}

/// <summary>A filled area under a line; <see cref="Gradient"/> fades the fill toward the baseline.</summary>
public sealed class BzChartAreaSeries<TItem> : BzChartSeries<TItem>
{
    public bool Curved { get; set; }

    public bool Gradient { get; set; }

    internal override ChartSeries<TItem> Resolve() => new()
    {
        Name = Name, Value = Value ?? (_ => 0), Color = Color, Kind = ChartSeriesKind.Area, LegendIcon = LegendIcon,
        Curved = Curved, Gradient = Gradient,
    };
}

/// <summary>Always-visible point markers.</summary>
public sealed class BzChartScatterSeries<TItem> : BzChartSeries<TItem>
{
    internal override ChartSeries<TItem> Resolve() => new()
    {
        Name = Name, Value = Value ?? (_ => 0), Color = Color, Kind = ChartSeriesKind.Scatter, LegendIcon = LegendIcon,
    };
}

/// <summary>Horizontal grid lines at the value ticks; <see cref="Vertical"/> adds category / x-tick lines.</summary>
public sealed class BzChartGrid
{
    public bool Vertical { get; set; }
}

/// <summary>The category (or numeric x) axis labels.</summary>
public sealed class BzChartXAxis
{
    public int TickCount { get; set; } = 6;
}

/// <summary>The value axis labels.</summary>
public sealed class BzChartYAxis
{
    public int TickCount { get; set; } = 4;

    public Func<double, string>? Formatter { get; set; }
}

/// <summary>The hover tooltip. <see cref="ChildContent"/> replaces the default panel.</summary>
public sealed class BzChartTooltip
{
    public Slot<ChartTooltipData>? ChildContent { get; set; }
}

/// <summary>The series legend.</summary>
public sealed class BzChartLegend
{
    public ChartLegendPosition Position { get; set; } = ChartLegendPosition.Bottom;
}

/// <summary>
/// Styled Chart - a pure-SVG, dependency-free chart. Series default to the --chart-1..5 theme tokens in
/// declaration order. The SVG scales with its container via the viewBox (Width x Height user units), and the
/// tooltip is plain HTML positioned in percentages. Direction-aware: under an RTL BaseDirectionProvider (or
/// <see cref="Dir"/>) categories flow right-to-left and the value axis moves to the right edge. Entry/update
/// animation is CSS-only (data-animate + pathLength) and honors prefers-reduced-motion.
/// </summary>
public sealed class BzChart<TItem> : Component
{
    internal static readonly string[] DefaultPalette =
        ["var(--chart-1)", "var(--chart-2)", "var(--chart-3)", "var(--chart-4)", "var(--chart-5)"];

    /// <summary>The items to plot - one category (x position) per item.</summary>
    public Prop<IReadOnlyList<TItem>> Data { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Selects each item's category label, shown on the x axis and in tooltips.</summary>
    public Func<TItem, string>? Label { get; set; }

    /// <summary>
    /// Selects a numeric x value per item, switching the x axis from category bands to a linear scale (lines,
    /// areas, and scatter position by value; supply items sorted by x for lines and areas). Bar series keep their
    /// category bands.
    /// </summary>
    public Func<TItem, double>? XValue { get; set; }

    /// <summary>Formats numeric x-axis ticks and tooltip labels.</summary>
    public Func<double, string>? XFormatter { get; set; }

    /// <summary>ViewBox width in user units. Defaults to <c>640</c>.</summary>
    public double Width { get; set; } = 640;

    /// <summary>ViewBox height in user units. Defaults to <c>360</c>.</summary>
    public double Height { get; set; } = 360;

    /// <summary>Stack bar series on bar series and area series on area series instead of grouping them.</summary>
    public bool Stacked { get; set; }

    /// <summary>CSS entry/update animation. On by default; prefers-reduced-motion always wins.</summary>
    public bool Animate { get; set; } = true;

    /// <summary>Explicit reading direction, overriding the provided one.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Formats values in tooltips.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>A name for the chart; with it the drawing is one labelled image, without it it is hidden from assistive tech.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>The series, drawn in declaration order (areas, then bars, lines and points on top).</summary>
    public IReadOnlyList<BzChartSeries<TItem>> Series { get; set; } = [];

    public BzChartGrid? Grid { get; set; }

    public BzChartXAxis? XAxis { get; set; }

    public BzChartYAxis? YAxis { get; set; }

    public BzChartTooltip? Tooltip { get; set; }

    public BzChartLegend? Legend { get; set; }

    // Gradient defs need document-unique ids - several charts can share a page.
    private readonly string _uid = Guid.NewGuid().ToString("N")[..8];

    private List<ChartSeries<TItem>> _series = [];
    private string[] _colors = [];
    private bool _rtl;
    private readonly Signal<int?> _active = new(null);

    private string GradientId(int seriesIndex) => $"bz-chart-fade-{_uid}-{seriesIndex}";

    protected override Node Build()
    {
        _series = Series.Select(s => s.Resolve()).ToList();
        _colors = _series.Select((s, i) => s.Color ?? DefaultPalette[i % DefaultPalette.Length]).ToArray();
        _rtl = (Dir ?? BaseDirectionProvider.Current) == Direction.Rtl;
        var tooltip = Tooltip is not null;
        var layout = new Computed<ChartLayout<TItem>?>(() => BuildLayout(Data.Value));

        // The hovered index belongs to the data it was taken from: past the end of a shorter list it is none.
        int? Active()
        {
            var l = layout.Value;
            return tooltip && _active.Value is int i && l is not null && i < l.Count ? i : null;
        }

        var pressed = false;
        var svg = SvgEl("svg",
            Class("bz-chart-svg block w-full outline-none"),
            Attr("tabindex", "-1"),
            Attr("viewBox", $"0 0 {F(Width)} {F(Height)}"),
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("fill", "none"),
            AriaLabel is null ? Attr("aria-hidden", "true") : Spread(Attr("role", "img"), Attr("aria-label", AriaLabel)),
            On("pointerleave", () =>
            {
                if (!pressed) _active.Value = null;
                pressed = false;
            }),
            On("focusout", () => _active.Value = null),

            // Grid behind everything.
            Each(() => GridLines(layout.Value).Select((g, i) => (i, g)).ToList(), x => x, x => SvgEl("line",
                Class("bz-chart-grid-line"), Attr("x1", F(x.g.X1)), Attr("x2", F(x.g.X2)), Attr("y1", F(x.g.Y1)), Attr("y2", F(x.g.Y2)))),

            // Hover cursor: a muted band behind bars, a hairline for line/area-only charts.
            Each(() => Active() is int i && layout.Value is { } l ? [(i, l)] : Array.Empty<(int, ChartLayout<TItem>)>(), x => x, x =>
            {
                var (i, l) = x;
                return l.BarSeries.Count > 0
                    ? SvgEl("rect", Class("bz-chart-cursor"), Attr("x", F(l.BandStart(i))), Attr("y", F(l.PlotTop)), Attr("width", F(l.BandWidth)), Attr("height", F(l.PlotHeight)))
                    : SvgEl("line", Class("bz-chart-cursor-line"), Attr("x1", F(l.XPos(i))), Attr("x2", F(l.XPos(i))), Attr("y1", F(l.PlotTop)), Attr("y2", F(l.PlotBottom)));
            }),

            // Vertical fade fills for Gradient area series.
            Each(() => layout.Value is { } l && l.AreaPaths.Any(a => a.Gradient) ? [l] : Array.Empty<ChartLayout<TItem>>(), l => l, l =>
                SvgEl("defs", Spread(l.AreaPaths.Where(a => a.Gradient).Select(a => (Content)SvgEl("linearGradient",
                    Id(GradientId(a.Index)), Attr("x1", "0"), Attr("y1", "0"), Attr("x2", "0"), Attr("y2", "1"),
                    SvgEl("stop", Attr("offset", "5%"), Attr("stop-color", a.Color), Attr("stop-opacity", "0.8")),
                    SvgEl("stop", Attr("offset", "95%"), Attr("stop-color", a.Color), Attr("stop-opacity", "0.05")))).ToArray()))),

            // Paint order: area fills, bars, lines, points, hover dots - later = on top.
            Each(() => (layout.Value?.AreaPaths ?? []).SelectMany((a, i) => new[] { (i, a, fill: true), (i, a, fill: false) }).ToList(), x => x, x => x.fill
                ? SvgEl("path", Class(x.a.Gradient ? "bz-chart-area bz-chart-area-gradient" : "bz-chart-area"),
                    Attr("d", x.a.Fill), Attr("fill", x.a.Gradient ? $"url(#{GradientId(x.a.Index)})" : x.a.Color))
                : SvgEl("path", Class("bz-chart-line stroke-2"), Attr("d", x.a.Stroke), Attr("stroke", x.a.Color), Attr("pathLength", "1"))),

            Each(() => (layout.Value?.Bars ?? []).Select((b, i) => (i, b)).ToList(), x => x, x => SvgEl("rect",
                Class("bz-chart-bar"), Attr("x", F(x.b.X)), Attr("y", F(x.b.Y)), Attr("width", F(x.b.W)), Attr("height", F(x.b.H)),
                Attr("fill", x.b.Color), Attr("opacity", () => Dimmed(Active(), x.b.Index)))),

            Each(() => (layout.Value?.LinePaths ?? []).Select((p, i) => (i, p)).ToList(), x => x, x => SvgEl("path",
                Class("bz-chart-line stroke-2"), Attr("d", x.p.Stroke), Attr("stroke", x.p.Color), Attr("pathLength", "1"))),

            Each(() => (layout.Value?.ScatterPoints ?? []).Select((p, i) => (i, p)).ToList(), x => x, x => SvgEl("circle",
                Class("bz-chart-point"), Attr("cx", F(x.p.X)), Attr("cy", F(x.p.Y)), Attr("r", "4"), Attr("fill", x.p.Color),
                Attr("opacity", () => Dimmed(Active(), x.p.Index)))),

            Each(() => Active() is int i && layout.Value is { } l ? l.DotsAt(i).Select((d, n) => (n, d)).ToList() : [], x => x, x => SvgEl("circle",
                Class("bz-chart-dot"), Attr("cx", F(x.d.X)), Attr("cy", F(x.d.Y)), Attr("r", "3.5"), Attr("fill", x.d.Color))),

            // Axis labels.
            Each(() => TickLabels(layout.Value).Select((t, i) => (i, t)).ToList(), x => x, x => SvgEl("text",
                Attr("x", F(x.t.X)), Attr("y", F(x.t.Y)), Attr("text-anchor", x.t.Anchor), Class("bz-chart-tick"), x.t.Text)),

            // Transparent hit strips on top - per category band, or per nearest point on a numeric axis.
            Each(() => tooltip && layout.Value is { } l ? l.HitStrips.Select(s => (s, l)).ToList() : [], x => x, x => SvgEl("rect",
                Class("bz-chart-hit"), Attr("x", F(x.s.X)), Attr("y", F(x.l.PlotTop)), Attr("width", F(x.s.W)), Attr("height", F(x.l.PlotHeight)),
                Attr("fill", "transparent"),
                On("pointerenter", () => _active.Value = x.s.Index),
                On("pointerdown", () =>
                {
                    pressed = true;
                    _active.Value = x.s.Index;
                }))));

        var plot = Div(Class("relative w-full"),
            svg,
            // The anchor survives index changes, so its left/top transition glides between categories.
            Each(() => Active() is not null && layout.Value is { } l ? [l] : Array.Empty<ChartLayout<TItem>>(), l => l, l => TooltipAnchor(
                () => Active() is int i ? l.TooltipAnchor(i) : null, "pt-2", "pb-2",
                Each(() => Active() is int i ? [i] : Array.Empty<int>(), i => i, i =>
                {
                    var data = TooltipData(l, i);
                    return Tooltip!.ChildContent is { } custom
                        ? Div(Style("display:contents"), custom.With(data))
                        : Div(Class("bz-chart-tooltip grid min-w-32 gap-1.5"), Attr("data-slot", "chart-tooltip"),
                            Div(Class("bz-chart-tooltip-label font-medium"), data.Label),
                            Div(Class("grid gap-1"), Spread(data.Rows.Select(r => (Content)TooltipRow(r.Color, r.Name, r.Formatted)).ToArray())));
                }))));

        var legend = Legend is null
            ? null
            : LegendNode(_series.Select((s, i) => (s.Name, _colors[i], s.LegendIcon)));

        return Div(
            Attr("data-slot", "chart"),
            Attr("data-animate", Animate ? "true" : "false"),
            Dir is { } dir ? Attr("dir", dir.ToAttribute()) : Spread(),
            Primitive.Splat(Attributes, "bz-chart flex w-full flex-col"),
            legend is not null && Legend!.Position == ChartLegendPosition.Top ? legend : Spread(),
            plot,
            legend is not null && Legend!.Position == ChartLegendPosition.Bottom ? legend : Spread());
    }

    private string Dimmed(int? active, int index) => active is int a && a != index ? "0.55" : "1";

    // MARK: Layout

    // A value that is not a number (a ratio over zero) or is infinite is drawn as 0. Left in, one such value made
    // the domain NaN, and with it every coordinate of every series.
    private static double Finite(double value) => double.IsFinite(value) ? value : 0;

    private ChartLayout<TItem>? BuildLayout(IReadOnlyList<TItem>? data)
    {
        if (data is not { Count: > 0 }) return null;

        var count = data.Count;
        var values = new double[_series.Count][];
        for (var s = 0; s < _series.Count; s++)
        {
            values[s] = new double[count];
            for (var i = 0; i < count; i++) values[s][i] = Finite(_series[s].Value(data[i]));
        }

        double[]? xValues = null;
        if (XValue is { } xValue)
        {
            xValues = new double[count];
            for (var i = 0; i < count; i++) xValues[i] = Finite(xValue(data[i]));
        }

        var labels = new string[count];
        for (var i = 0; i < count; i++)
            labels[i] = Label?.Invoke(data[i])
                ?? (xValues is not null ? FormatX(xValues[i]) : (i + 1).ToString(CultureInfo.CurrentCulture));

        return new ChartLayout<TItem>(_series, values, labels, _colors, count, xValues,
            Width, Height, Stacked, _rtl, YAxis is not null, XAxis is not null,
            Math.Max(1, YAxis?.TickCount ?? 4), Math.Max(1, XAxis?.TickCount ?? 6));
    }

    private readonly record struct GridLine(double X1, double X2, double Y1, double Y2);

    private IEnumerable<GridLine> GridLines(ChartLayout<TItem>? layout)
    {
        if (Grid is null || layout is null) yield break;
        foreach (var tick in layout.Ticks)
            yield return new GridLine(layout.PlotLeft, layout.PlotRight, layout.Y(tick), layout.Y(tick));
        if (!Grid.Vertical) yield break;
        if (layout.NumericX)
        {
            foreach (var tick in layout.XTicks)
                yield return new GridLine(layout.MapX(tick), layout.MapX(tick), layout.PlotTop, layout.PlotBottom);
        }
        else
        {
            for (var i = 1; i < layout.Count; i++)
                yield return new GridLine(layout.BandStart(i), layout.BandStart(i), layout.PlotTop, layout.PlotBottom);
        }
    }

    private readonly record struct TickLabel(double X, double Y, string Anchor, string Text);

    private IEnumerable<TickLabel> TickLabels(ChartLayout<TItem>? layout)
    {
        if (layout is null) yield break;
        if (YAxis is not null)
        {
            foreach (var tick in layout.Ticks)
                yield return new TickLabel(_rtl ? layout.PlotRight + 8 : layout.PlotLeft - 8, layout.Y(tick) + 3, _rtl ? "start" : "end",
                    YAxis.Formatter?.Invoke(tick) ?? tick.ToString("0.###", CultureInfo.CurrentCulture));
        }
        if (XAxis is not null)
        {
            if (layout.NumericX)
            {
                foreach (var tick in layout.XTicks)
                    yield return new TickLabel(layout.MapX(tick), Height - 8, "middle", FormatX(tick));
            }
            else
            {
                for (var i = 0; i < layout.Count; i += layout.LabelStep)
                    yield return new TickLabel(layout.BandCenter(i), Height - 8, "middle", layout.Labels[i]);
            }
        }
    }

    private ChartTooltipData TooltipData(ChartLayout<TItem> layout, int index)
    {
        var rows = new List<ChartTooltipRow>(layout.Series.Count);
        for (var s = 0; s < layout.Series.Count; s++)
        {
            var value = layout.Values[s][index];
            rows.Add(new ChartTooltipRow(layout.Series[s].Name, layout.Colors[s], value, FormatValue(value)));
        }
        return new ChartTooltipData(layout.Labels[index], rows);
    }

    private string FormatValue(double value) =>
        ValueFormatter?.Invoke(value) ?? value.ToString("0.###", CultureInfo.CurrentCulture);

    private string FormatX(double value) =>
        XFormatter?.Invoke(value) ?? value.ToString("0.###", CultureInfo.CurrentCulture);

    // MARK: Shared markup (also used by BzPieChart)

    internal static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// Edge-aware placement: hug the near edge instead of centring (cards clip overflow), and flip below the
    /// anchor when there is no room above it.
    /// </summary>
    internal static Node TooltipAnchor(Func<(double LeftPct, double TopPct)?> at, string below, string above, Content panel)
    {
        // Keeps the last position while the hover is going away, so the anchor never jumps before it leaves.
        (double LeftPct, double TopPct) last = (50, 50);
        (double LeftPct, double TopPct) Where() => last = at() ?? last;
        return Div(
            Class(() =>
            {
                var (leftPct, topPct) = Where();
                var alignX = leftPct <= 25 ? "" : leftPct >= 75 ? "-translate-x-full" : "-translate-x-1/2";
                var alignY = topPct <= 30 ? below : "-translate-y-full " + above;
                return $"bz-chart-tooltip-anchor pointer-events-none absolute z-10 {alignX} {alignY}";
            }),
            Style(() => $"left:{F(Where().LeftPct)}%;top:{F(Where().TopPct)}%"),
            panel);
    }

    internal static Node TooltipRow(string color, string name, string formatted) =>
        Div(Class("flex w-full items-center gap-1.5"),
            Span(Class("bz-chart-swatch shrink-0"), Style($"background:{color}")),
            Span(Class("text-muted-foreground"), name),
            Span(Class("text-foreground ms-auto ps-3 font-medium tabular-nums"), formatted));

    internal static Node LegendNode(IEnumerable<(string Name, string Color, Slot? Icon)> entries) =>
        Div(Class("bz-chart-legend flex flex-wrap items-center justify-center"), Attr("data-slot", "chart-legend"),
            Spread(entries.Select(e => (Content)Div(Class("flex items-center gap-1.5"),
                // A custom marker inherits the series color via currentColor.
                e.Icon is { } icon
                    ? Span(Class("bz-chart-legend-icon shrink-0"), Style($"color:{e.Color}"), icon)
                    : Span(Class("bz-chart-swatch shrink-0"), Style($"background:{e.Color}")),
                e.Name)).ToArray()));
}

/// <summary>
/// Styled Pie / Donut chart - the radial sibling of <see cref="BzChart{TItem}"/>, one slice per item, colored
/// from the --chart-1..5 tokens. Takes the same <see cref="Tooltip"/> and <see cref="Legend"/> options.
/// <see cref="InnerRadius"/> above 0 turns the pie into a donut; <see cref="CenterContent"/> renders HTML in the hole.
/// </summary>
public sealed class BzPieChart<TItem> : Component
{
    /// <summary>The items to plot - one slice per item.</summary>
    public Prop<IReadOnlyList<TItem>> Data { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Selects each slice's label, shown in the legend and tooltip.</summary>
    public Func<TItem, string>? Label { get; set; }

    /// <summary>Selects each slice's value. Negative values are treated as zero.</summary>
    public Func<TItem, double>? Value { get; set; }

    /// <summary>Hole radius as a fraction of the pie radius (0 = pie, 0.6 = classic donut).</summary>
    public double InnerRadius { get; set; }

    /// <summary>Slice paint override - any CSS color per item. Defaults to cycling <c>--chart-1..5</c>.</summary>
    public Func<TItem, string?>? ColorSelector { get; set; }

    /// <summary>ViewBox size (the chart is square) and the rendered max-width in pixels. Defaults to <c>250</c>.</summary>
    public double Size { get; set; } = 250;

    /// <summary>Formats values in the tooltip.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>CSS entry animation. On by default; prefers-reduced-motion always wins.</summary>
    public bool Animate { get; set; } = true;

    /// <summary>HTML rendered in the donut hole - requires InnerRadius &gt; 0.</summary>
    public Slot? CenterContent { get; set; }

    public string? AriaLabel { get; set; }

    public BzChartTooltip? Tooltip { get; set; }

    public BzChartLegend? Legend { get; set; }

    private readonly Signal<int?> _active = new(null);

    private readonly record struct Slice(int Index, string Label, double Value, string Color, string Path, double AnchorX, double AnchorY);

    protected override Node Build()
    {
        var tooltip = Tooltip is not null;
        var slices = new Computed<List<Slice>>(() => BuildSlices(Data.Value));
        var pressed = false;

        // _active is the DATA index; zero/negative items draw no slice, so list position differs.
        Slice? ActiveSlice() => tooltip && _active.Value is int a && slices.Value.FindIndex(s => s.Index == a) is >= 0 and var at
            ? slices.Value[at]
            : null;

        var svg = SvgEl("svg",
            Class("bz-chart-svg block w-full outline-none"),
            Attr("tabindex", "-1"),
            Attr("viewBox", $"0 0 {F(Size)} {F(Size)}"),
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("fill", "none"),
            AriaLabel is null ? Attr("aria-hidden", "true") : Spread(Attr("role", "img"), Attr("aria-label", AriaLabel)),
            On("pointerleave", () =>
            {
                if (!pressed) _active.Value = null;
                pressed = false;
            }),
            On("focusout", () => _active.Value = null),
            Each(() => slices.Value, s => s, s => SvgEl("path",
                Class("bz-chart-slice"), Attr("d", s.Path), Attr("fill", s.Color),
                Attr("opacity", () => tooltip && _active.Value is int a && a != s.Index ? "0.55" : "1"),
                On("pointerenter", () => _active.Value = s.Index),
                On("pointerdown", () =>
                {
                    pressed = true;
                    _active.Value = s.Index;
                }))));

        var plot = Div(Class("relative mx-auto w-full max-w-full"), Style($"max-width:{F(Size)}px"),
            svg,
            InnerRadius > 0 && CenterContent is not null
                ? Div(Class("pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center"), CenterContent)
                : Spread(),
            Each(() => ActiveSlice() is not null ? [slices.Value] : Array.Empty<List<Slice>>(), l => l, l => BzChart<TItem>.TooltipAnchor(
                () => ActiveSlice() is { } s ? (s.AnchorX / Size * 100, s.AnchorY / Size * 100) : null, "pt-1", "pb-1",
                Each(() => ActiveSlice() is { } s ? [s] : Array.Empty<Slice>(), s => s, s =>
                {
                    var data = new ChartTooltipData(s.Label, [new ChartTooltipRow(s.Label, s.Color, s.Value, FormatValue(s.Value))]);
                    // No min-width: the single-row panel stays as narrow as its content, so it can fit beside small pies.
                    return Tooltip!.ChildContent is { } custom
                        ? Div(Style("display:contents"), custom.With(data))
                        : Div(Class("bz-chart-tooltip grid gap-1"), Attr("data-slot", "chart-tooltip"),
                            BzChart<TItem>.TooltipRow(s.Color, s.Label, FormatValue(s.Value)));
                }))));

        // The legend lists every item, a zero one included, and follows Data.
        Content Legend_() => Each(() => new[] { Data.Value }, d => d, d => BzChart<TItem>.LegendNode(d.Select((item, i) =>
            (Label?.Invoke(item) ?? (i + 1).ToString(CultureInfo.CurrentCulture), ColorOf(item, i), (Slot?)null))));

        return Div(
            Attr("data-slot", "pie-chart"),
            Attr("data-animate", Animate ? "true" : "false"),
            Primitive.Splat(Attributes, "bz-chart flex w-full flex-col"),
            Legend?.Position == ChartLegendPosition.Top ? Legend_() : Spread(),
            plot,
            Legend?.Position == ChartLegendPosition.Bottom ? Legend_() : Spread());
    }

    private string ColorOf(TItem item, int index) =>
        ColorSelector?.Invoke(item) ?? BzChart<TItem>.DefaultPalette[index % BzChart<TItem>.DefaultPalette.Length];

    private string FormatValue(double value) =>
        ValueFormatter?.Invoke(value) ?? value.ToString("0.###", CultureInfo.CurrentCulture);

    private List<Slice> BuildSlices(IReadOnlyList<TItem>? data)
    {
        var slices = new List<Slice>();
        if (data is not { Count: > 0 } || Value is null) return slices;

        // Not a number or infinite counts as 0: one such value made the total, and with it every slice's angle, NaN.
        var values = data.Select(item => Value(item) is var v && double.IsFinite(v) ? Math.Max(0, v) : 0).ToArray();
        var total = values.Sum();
        if (total <= 0) return slices;

        var center = Size / 2;
        var radius = center - 4;
        var inner = radius * Math.Clamp(InnerRadius, 0, 0.95);

        var angle = -Math.PI / 2; // start at 12 o'clock, sweep clockwise
        for (var i = 0; i < data.Count; i++)
        {
            if (values[i] <= 0) continue;

            var sweep = values[i] / total * Math.PI * 2;
            var end = angle + sweep;
            var mid = angle + sweep / 2;
            var anchorRadius = inner > 0 ? (radius + inner) / 2 : radius * 0.65;

            slices.Add(new Slice(
                i,
                Label?.Invoke(data[i]) ?? (i + 1).ToString(CultureInfo.CurrentCulture),
                values[i],
                ColorOf(data[i], i),
                ArcPath(center, radius, inner, angle, end, sweep),
                center + anchorRadius * Math.Cos(mid),
                center + anchorRadius * Math.Sin(mid)));

            angle = end;
        }

        return slices;
    }

    private static string ArcPath(double center, double radius, double inner, double start, double end, double sweep)
    {
        // A slice that is the whole pie starts and ends on one point, and an arc from a point to itself draws
        // nothing. Two half turns always do.
        if (sweep >= Math.PI * 2 - 1e-6) return FullTurn(center, radius, inner, start);

        var largeArc = sweep > Math.PI ? 1 : 0;
        var (x0, y0) = Point(center, radius, start);
        var (x1, y1) = Point(center, radius, end);

        if (inner <= 0)
            return $"M {F(center)} {F(center)} L {F(x0)} {F(y0)} A {F(radius)} {F(radius)} 0 {largeArc} 1 {F(x1)} {F(y1)} Z";

        var (x2, y2) = Point(center, inner, end);
        var (x3, y3) = Point(center, inner, start);
        return $"M {F(x0)} {F(y0)} A {F(radius)} {F(radius)} 0 {largeArc} 1 {F(x1)} {F(y1)} " +
               $"L {F(x2)} {F(y2)} A {F(inner)} {F(inner)} 0 {largeArc} 0 {F(x3)} {F(y3)} Z";
    }

    private static string FullTurn(double center, double radius, double inner, double start)
    {
        var (x0, y0) = Point(center, radius, start);
        var (x1, y1) = Point(center, radius, start + Math.PI);
        var ring = $"M {F(x0)} {F(y0)} A {F(radius)} {F(radius)} 0 1 1 {F(x1)} {F(y1)} " +
                   $"A {F(radius)} {F(radius)} 0 1 1 {F(x0)} {F(y0)} Z";
        if (inner <= 0) return ring;

        // The hole runs the other way round, so the fill leaves it empty.
        var (x2, y2) = Point(center, inner, start);
        var (x3, y3) = Point(center, inner, start + Math.PI);
        return ring + $" M {F(x2)} {F(y2)} A {F(inner)} {F(inner)} 0 1 0 {F(x3)} {F(y3)} " +
                      $"A {F(inner)} {F(inner)} 0 1 0 {F(x2)} {F(y2)} Z";
    }

    private static (double X, double Y) Point(double center, double radius, double angle) =>
        (center + radius * Math.Cos(angle), center + radius * Math.Sin(angle));

    private static string F(double value) => BzChart<TItem>.F(value);
}

/// <summary>A polygon series of a <see cref="BzRadarChart{TItem}"/>.</summary>
public sealed class BzRadarSeries<TItem>
{
    /// <summary>The series name, shown in the legend and tooltip.</summary>
    public string Name { get; set; } = "";

    /// <summary>Selects the value this series plots for an item.</summary>
    public Func<TItem, double>? Value { get; set; }

    /// <summary>Paint override - any CSS color. Defaults to the next <c>--chart-n</c> token.</summary>
    public string? Color { get; set; }

    /// <summary>A custom legend marker; it inherits the series color through <c>currentColor</c>.</summary>
    public Slot? LegendIcon { get; set; }

    internal ChartSeries<TItem> Resolve() => new()
    {
        Name = Name, Value = Value ?? (_ => 0), Color = Color, Kind = ChartSeriesKind.Area, LegendIcon = LegendIcon,
    };
}

/// <summary>
/// Styled Radar chart - one spoke per item, one translucent polygon per <see cref="BzRadarSeries{TItem}"/>.
/// Takes the same <see cref="Tooltip"/> and <see cref="Legend"/> options as <see cref="BzChart{TItem}"/> (it
/// has no axes or grid options: the polygon rings always draw). Under RTL the categories sweep counterclockwise.
/// </summary>
public sealed class BzRadarChart<TItem> : Component
{
    /// <summary>The items to plot - one spoke (category) per item. Fewer than three draw nothing.</summary>
    public Prop<IReadOnlyList<TItem>> Data { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Selects each item's category label, shown on the rim and in tooltips.</summary>
    public Func<TItem, string>? Label { get; set; }

    /// <summary>ViewBox size (the chart is square) and the rendered max-width in pixels. Defaults to <c>300</c>.</summary>
    public double Size { get; set; } = 300;

    /// <summary>Number of concentric grid rings. Defaults to <c>4</c>.</summary>
    public int Levels { get; set; } = 4;

    /// <summary>Show the ring values along the 12 o'clock spoke. On by default.</summary>
    public bool LevelLabels { get; set; } = true;

    /// <summary>Formats values in tooltips and ring labels.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>CSS entry animation. On by default; prefers-reduced-motion always wins.</summary>
    public bool Animate { get; set; } = true;

    /// <summary>Explicit reading direction, overriding the provided one.</summary>
    public Direction? Dir { get; set; }

    /// <summary>A name for the chart; with it the drawing is one labelled image, without it it is hidden from assistive tech.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>The series, in declaration order.</summary>
    public IReadOnlyList<BzRadarSeries<TItem>> Series { get; set; } = [];

    public BzChartTooltip? Tooltip { get; set; }

    public BzChartLegend? Legend { get; set; }

    private readonly Signal<int?> _active = new(null);

    protected override Node Build()
    {
        var series = Series.Select(s => s.Resolve()).ToList();
        var colors = series.Select((s, i) => s.Color ?? BzChart<TItem>.DefaultPalette[i % BzChart<TItem>.DefaultPalette.Length]).ToArray();
        var rtl = (Dir ?? BaseDirectionProvider.Current) == Direction.Rtl;
        var tooltip = Tooltip is not null;
        var layout = new Computed<RadarLayout?>(() => BuildLayout(Data.Value, series, colors, rtl));

        // The hovered index belongs to the data it was taken from: past the end of a shorter list it is none.
        int? Active() => tooltip && _active.Value is int i && layout.Value is { } l && i < l.Count ? i : null;

        var pressed = false;
        var svg = SvgEl("svg",
            Class("bz-chart-svg block w-full outline-none"),
            Attr("tabindex", "-1"),
            Attr("viewBox", $"0 0 {F(Size)} {F(Size)}"),
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("fill", "none"),
            AriaLabel is null ? Attr("aria-hidden", "true") : Spread(Attr("role", "img"), Attr("aria-label", AriaLabel)),
            On("pointerleave", () =>
            {
                if (!pressed) _active.Value = null;
                pressed = false;
            }),
            On("focusout", () => _active.Value = null),
            // Each part is rebuilt with the layout: a new data list redraws the chart.
            Each(() => layout.Value is { } l ? [l] : Array.Empty<RadarLayout>(), l => l, l => SvgEl("g",
                // Polar grid: concentric rings and one spoke per category.
                Spread(l.Rings.Select(ring => (Content)SvgEl("polygon", Class("bz-chart-grid-line"), Attr("points", ring))).ToArray()),
                Spread(Enumerable.Range(0, l.Count).Select(i =>
                {
                    var (sx, sy) = l.Vertex(i, 1);
                    return (Content)SvgEl("line", Class("bz-chart-grid-line"),
                        Attr("x1", F(l.Center)), Attr("y1", F(l.Center)), Attr("x2", F(sx)), Attr("y2", F(sy)));
                }).ToArray()),
                Spread(l.Shapes.Select(shape => (Content)SvgEl("polygon", Class("bz-chart-radar-shape stroke-2"),
                    Attr("points", shape.Points), Attr("fill", shape.Color), Attr("stroke", shape.Color))).ToArray()),
                // Category labels around the rim, ring values along the 12 o'clock spoke.
                Spread(Enumerable.Range(0, l.Count).Select(i => (Content)l.RimLabel(i)).ToArray()),
                LevelLabels
                    ? Spread(Enumerable.Range(1, l.Levels).Select(level => (Content)l.LevelLabel(level, FormatValue)).ToArray())
                    : Spread(),
                Each(() => Active() is int i ? l.DotsAt(i).Select((d, n) => (n, d)).ToList() : [], x => x, x => SvgEl("circle",
                    Class("bz-chart-dot"), Attr("cx", F(x.d.X)), Attr("cy", F(x.d.Y)), Attr("r", "3.5"), Attr("fill", x.d.Color))),
                // Transparent hit wedges, so hovering anywhere in a sector works.
                tooltip
                    ? Spread(Enumerable.Range(0, l.Count).Select(i => (Content)SvgEl("path",
                        Class("bz-chart-hit"), Attr("d", l.WedgePath(i)), Attr("fill", "transparent"),
                        On("pointerenter", () => _active.Value = i),
                        On("pointerdown", () =>
                        {
                            pressed = true;
                            _active.Value = i;
                        }))).ToArray())
                    : Spread())));

        var plot = Div(Class("relative mx-auto w-full max-w-full"), Style($"max-width:{F(Size)}px"),
            svg,
            Each(() => Active() is not null && layout.Value is { } l ? [l] : Array.Empty<RadarLayout>(), l => l, l => BzChart<TItem>.TooltipAnchor(
                () =>
                {
                    if (Active() is not int i) return null;
                    var (ax, ay) = l.Vertex(i, 1);
                    return (Clamp(ax / Size * 100, 10, 90), Clamp(ay / Size * 100, 6, 94));
                }, "pt-1", "pb-1",
                Each(() => Active() is int i ? [i] : Array.Empty<int>(), i => i, i =>
                {
                    var data = TooltipData(l, i);
                    return Tooltip!.ChildContent is { } custom
                        ? Div(Style("display:contents"), custom.With(data))
                        : Div(Class("bz-chart-tooltip grid min-w-32 gap-1.5"), Attr("data-slot", "chart-tooltip"),
                            Div(Class("bz-chart-tooltip-label font-medium"), data.Label),
                            Div(Class("grid gap-1"), Spread(data.Rows.Select(r => (Content)BzChart<TItem>.TooltipRow(r.Color, r.Name, r.Formatted)).ToArray())));
                }))));

        var legend = Legend is null ? null : BzChart<TItem>.LegendNode(series.Select((s, i) => (s.Name, colors[i], s.LegendIcon)));

        return Div(
            Attr("data-slot", "radar-chart"),
            Attr("data-animate", Animate ? "true" : "false"),
            Dir is { } dir ? Attr("dir", dir.ToAttribute()) : Spread(),
            Primitive.Splat(Attributes, "bz-chart flex w-full flex-col"),
            legend is not null && Legend!.Position == ChartLegendPosition.Top ? legend : Spread(),
            plot,
            legend is not null && Legend!.Position == ChartLegendPosition.Bottom ? legend : Spread());
    }

    private string FormatValue(double value) =>
        ValueFormatter?.Invoke(value) ?? value.ToString("0.###", CultureInfo.CurrentCulture);

    private ChartTooltipData TooltipData(RadarLayout layout, int index)
    {
        var rows = new List<ChartTooltipRow>(layout.Series.Count);
        for (var s = 0; s < layout.Series.Count; s++)
        {
            var value = layout.Values[s][index];
            rows.Add(new ChartTooltipRow(layout.Series[s].Name, layout.Colors[s], value, FormatValue(value)));
        }
        return new ChartTooltipData(layout.Labels[index], rows);
    }

    private RadarLayout? BuildLayout(IReadOnlyList<TItem>? data, List<ChartSeries<TItem>> series, string[] colors, bool rtl)
    {
        if (data is not { Count: > 2 } || series.Count == 0) return null;

        var count = data.Count;
        var values = new double[series.Count][];
        for (var s = 0; s < series.Count; s++)
        {
            values[s] = new double[count];
            for (var i = 0; i < count; i++)
            {
                // Not a number or infinite counts as 0 (one such value made every ring and point NaN).
                var value = series[s].Value(data[i]);
                values[s][i] = double.IsFinite(value) ? Math.Max(0, value) : 0;
            }
        }

        var labels = new string[count];
        for (var i = 0; i < count; i++) labels[i] = Label?.Invoke(data[i]) ?? (i + 1).ToString(CultureInfo.CurrentCulture);

        return new RadarLayout(series, values, labels, colors, count, Size, Levels, rtl);
    }

    private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));

    private static string F(double value) => BzChart<TItem>.F(value);

    /// <summary>The radar's geometry: rings, spokes, shapes and hit wedges. Pure computation.</summary>
    internal sealed class RadarLayout
    {
        public IReadOnlyList<ChartSeries<TItem>> Series { get; }
        public double[][] Values { get; }
        public string[] Labels { get; }
        public string[] Colors { get; }
        public int Count { get; }
        public double Center { get; }
        public int Levels { get; }

        private readonly double _radius;
        private readonly double _hi;
        private readonly bool _rtl;

        public RadarLayout(List<ChartSeries<TItem>> series, double[][] values, string[] labels, string[] colors, int count, double size, int levels, bool rtl)
        {
            (Series, Values, Labels, Colors, Count) = (series, values, labels, colors, count);
            Center = size / 2;
            _radius = Center - 36;
            Levels = Math.Max(1, levels);
            _rtl = rtl;

            var max = values.SelectMany(v => v).DefaultIfEmpty(1).Max();
            if (max <= 0) max = 1;
            // Snap the rim to a nice step so ring values read cleanly. 2.5 is allowed here (unlike
            // the cartesian axis) - the rim hugging the data matters more than perfectly round steps.
            var raw = max / Levels;
            var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            var normalized = raw / magnitude;
            var step = magnitude * (normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 2.5 ? 2.5 : normalized <= 5 ? 5 : 10);
            _hi = step * Levels;
        }

        /// <summary>The value at the rim.</summary>
        public double Max => _hi;

        /// <summary>Spoke angle - starts at 12 o'clock, sweeps with the reading direction.</summary>
        private double Angle(int index) => -Math.PI / 2 + (_rtl ? -1 : 1) * Math.PI * 2 * index / Count;

        /// <summary>Point on spoke <paramref name="index"/> at <paramref name="fraction"/> of the rim radius.</summary>
        public (double X, double Y) Vertex(int index, double fraction) =>
            (Center + _radius * fraction * Math.Cos(Angle(index)), Center + _radius * fraction * Math.Sin(Angle(index)));

        public IEnumerable<string> Rings
        {
            get
            {
                for (var level = 1; level <= Levels; level++)
                {
                    yield return Polygon(i => (double)level / Levels);
                }
            }
        }

        public readonly record struct Shape(string Points, string Color);

        public readonly record struct Dot(double X, double Y, string Color);

        public IEnumerable<Shape> Shapes
        {
            get
            {
                for (var s = 0; s < Series.Count; s++)
                {
                    var values = Values[s];
                    yield return new Shape(Polygon(i => values[i] / _hi), Colors[s]);
                }
            }
        }

        private string Polygon(Func<int, double> fraction)
        {
            var points = new StringBuilder();
            for (var i = 0; i < Count; i++)
            {
                var (x, y) = Vertex(i, fraction(i));
                points.Append(F(x)).Append(',').Append(F(y)).Append(' ');
            }
            return points.ToString().TrimEnd();
        }

        public IEnumerable<Dot> DotsAt(int index)
        {
            for (var s = 0; s < Series.Count; s++)
            {
                var (x, y) = Vertex(index, Values[s][index] / _hi);
                yield return new Dot(x, y, Colors[s]);
            }
        }

        /// <summary>A pie-slice hit area centred on spoke <paramref name="index"/>.</summary>
        public string WedgePath(int index)
        {
            var half = Math.PI / Count;
            var from = Angle(index) - half;
            var to = Angle(index) + half;
            var r = _radius + 18;
            var (x0, y0) = (Center + r * Math.Cos(from), Center + r * Math.Sin(from));
            var (x1, y1) = (Center + r * Math.Cos(to), Center + r * Math.Sin(to));
            // from < to numerically regardless of reading direction, so the positive sweep is always short.
            return $"M {F(Center)} {F(Center)} L {F(x0)} {F(y0)} A {F(r)} {F(r)} 0 0 1 {F(x1)} {F(y1)} Z";
        }

        /// <summary>Ring value at <paramref name="level"/>, set just beside the 12 o'clock spoke.</summary>
        public Node LevelLabel(int level, Func<double, string> format)
        {
            var value = _hi * level / Levels;
            var y = Center - _radius * level / Levels;
            return SvgEl("text", Attr("x", F(Center + 5)), Attr("y", F(y + 3)), Attr("text-anchor", "start"),
                Class("bz-chart-tick bz-chart-level-label"), format(value));
        }

        /// <summary>Category label just outside the rim, anchored away from the chart.</summary>
        public Node RimLabel(int index)
        {
            var angle = Angle(index);
            var (x, y) = (Center + (_radius + 12) * Math.Cos(angle), Center + (_radius + 12) * Math.Sin(angle));
            var cos = Math.Cos(angle);
            var anchor = Math.Abs(cos) < 0.25 ? "middle" : cos > 0 ? "start" : "end";
            var dy = Math.Sin(angle) > 0.5 ? 8 : Math.Sin(angle) < -0.5 ? 0 : 4;
            return SvgEl("text", Attr("x", F(x)), Attr("y", F(y + dy)), Attr("text-anchor", anchor), Class("bz-chart-tick"), Labels[index]);
        }
    }
}

/// <summary>
/// Styled Radial Bar chart - one concentric arc per item over a muted track, sweeping from 12 o'clock
/// in proportion to the largest value (or <see cref="MaxValue"/>). Takes the same <see cref="Tooltip"/>
/// and <see cref="Legend"/> options as the other charts; <see cref="CenterContent"/> renders HTML in the
/// middle. Bars draw in with a CSS stroke animation (pathLength); under RTL they sweep counterclockwise.
/// </summary>
public sealed class BzRadialBarChart<TItem> : Component
{
    /// <summary>The items to plot - one ring per item, outermost first.</summary>
    public Prop<IReadOnlyList<TItem>> Data { get; set; } = new(Array.Empty<TItem>());

    /// <summary>Selects each ring's label, shown in the legend and tooltip.</summary>
    public Func<TItem, string>? Label { get; set; }

    /// <summary>Selects each ring's value. Negative values are treated as zero.</summary>
    public Func<TItem, double>? Value { get; set; }

    /// <summary>Ring paint override - any CSS color per item. Defaults to cycling <c>--chart-1..5</c>.</summary>
    public Func<TItem, string?>? Color { get; set; }

    /// <summary>ViewBox size (the chart is square) and the rendered max-width in pixels. Defaults to <c>250</c>.</summary>
    public double Size { get; set; } = 250;

    /// <summary>Hole radius as a fraction of the chart radius. Defaults to <c>0.35</c>.</summary>
    public double InnerRadius { get; set; } = 0.35;

    /// <summary>Sweep (degrees) of a full-value ring. Defaults to <c>270</c>.</summary>
    public double MaxAngle { get; set; } = 270;

    /// <summary>The value a full sweep represents. Defaults to the largest value; set it for gauges (100 for percentages).</summary>
    public double? MaxValue { get; set; }

    /// <summary>Draw a muted full-sweep track behind each ring. On by default.</summary>
    public bool Track { get; set; } = true;

    /// <summary>Formats values in the tooltip.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>CSS draw-in animation. On by default; prefers-reduced-motion always wins.</summary>
    public bool Animate { get; set; } = true;

    /// <summary>Explicit reading direction, overriding the provided one.</summary>
    public Direction? Dir { get; set; }

    /// <summary>HTML rendered in the middle of the rings.</summary>
    public Slot? CenterContent { get; set; }

    /// <summary>A name for the chart; with it the drawing is one labelled image, without it it is hidden from assistive tech.</summary>
    public string? AriaLabel { get; set; }

    public BzChartTooltip? Tooltip { get; set; }

    public BzChartLegend? Legend { get; set; }

    private readonly Signal<int?> _active = new(null);

    internal readonly record struct Ring(int Index, string Label, double Value, string Color, string BarPath, string TrackPath, double Thickness, double AnchorX, double AnchorY);

    protected override Node Build()
    {
        var tooltip = Tooltip is not null;
        var rtl = (Dir ?? BaseDirectionProvider.Current) == Direction.Rtl;
        var rings = new Computed<List<Ring>>(() => BuildRings(Data.Value, rtl));
        var pressed = false;

        Ring? ActiveRing() => tooltip && _active.Value is int a && a < rings.Value.Count ? rings.Value[a] : null;

        var svg = SvgEl("svg",
            Class("bz-chart-svg block w-full outline-none"),
            Attr("tabindex", "-1"),
            Attr("viewBox", $"0 0 {F(Size)} {F(Size)}"),
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("fill", "none"),
            AriaLabel is null ? Attr("aria-hidden", "true") : Spread(Attr("role", "img"), Attr("aria-label", AriaLabel)),
            On("pointerleave", () =>
            {
                if (!pressed) _active.Value = null;
                pressed = false;
            }),
            On("focusout", () => _active.Value = null),
            Each(() => rings.Value, r => r, r => SvgEl("g",
                Track ? SvgEl("path", Class("bz-chart-radial-track"), Attr("d", r.TrackPath), Attr("stroke-width", F(r.Thickness))) : Spread(),
                SvgEl("path", Class("bz-chart-radial-bar"), Attr("d", r.BarPath), Attr("stroke", r.Color), Attr("stroke-width", F(r.Thickness)),
                    Attr("pathLength", "1"),
                    Attr("opacity", () => tooltip && _active.Value is int a && a != r.Index ? "0.55" : "1"),
                    On("pointerenter", () => _active.Value = r.Index),
                    On("pointerdown", () =>
                    {
                        pressed = true;
                        _active.Value = r.Index;
                    })))));

        var plot = Div(Class("relative mx-auto w-full max-w-full"), Style($"max-width:{F(Size)}px"),
            svg,
            CenterContent is not null
                ? Div(Class("pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center"), CenterContent)
                : Spread(),
            Each(() => ActiveRing() is not null ? [rings.Value] : Array.Empty<List<Ring>>(), l => l, l => BzChart<TItem>.TooltipAnchor(
                () => ActiveRing() is { } r ? (Clamp(r.AnchorX / Size * 100, 10, 90), Clamp(r.AnchorY / Size * 100, 6, 94)) : null, "pt-1", "pb-1",
                Each(() => ActiveRing() is { } r ? [r] : Array.Empty<Ring>(), r => r, r =>
                {
                    var data = new ChartTooltipData(r.Label, [new ChartTooltipRow(r.Label, r.Color, r.Value, FormatValue(r.Value))]);
                    // No min-width: the single-row panel stays as narrow as its content, so it can fit beside small charts.
                    return Tooltip!.ChildContent is { } custom
                        ? Div(Style("display:contents"), custom.With(data))
                        : Div(Class("bz-chart-tooltip grid gap-1"), Attr("data-slot", "chart-tooltip"),
                            BzChart<TItem>.TooltipRow(r.Color, r.Label, FormatValue(r.Value)));
                }))));

        // The legend lists every item and follows Data.
        Content Legend_() => Each(() => new[] { Data.Value }, d => d, d => d is { Count: > 0 }
            ? BzChart<TItem>.LegendNode(d.Select((item, i) => (Label?.Invoke(item) ?? (i + 1).ToString(CultureInfo.CurrentCulture), ColorOf(item, i), (Slot?)null)))
            : Contents.Of([], null));

        return Div(
            Attr("data-slot", "radial-bar-chart"),
            Attr("data-animate", Animate ? "true" : "false"),
            Dir is { } dir ? Attr("dir", dir.ToAttribute()) : Spread(),
            Primitive.Splat(Attributes, "bz-chart flex w-full flex-col"),
            Legend?.Position == ChartLegendPosition.Top ? Legend_() : Spread(),
            plot,
            Legend?.Position == ChartLegendPosition.Bottom ? Legend_() : Spread());
    }

    private string ColorOf(TItem item, int index) =>
        Color?.Invoke(item) ?? BzChart<TItem>.DefaultPalette[index % BzChart<TItem>.DefaultPalette.Length];

    private string FormatValue(double value) =>
        ValueFormatter?.Invoke(value) ?? value.ToString("0.###", CultureInfo.CurrentCulture);

    internal List<Ring> BuildRings(IReadOnlyList<TItem>? data, bool rtl)
    {
        var rings = new List<Ring>();
        if (data is not { Count: > 0 } || Value is null) return rings;

        // Not a number or infinite counts as 0 (one such value made every ring's sweep NaN).
        var values = data.Select(item => Value(item) is var v && double.IsFinite(v) ? Math.Max(0, v) : 0).ToArray();
        var max = MaxValue ?? values.Max();
        if (max <= 0) return rings;

        var center = Size / 2;
        var outer = center - 4;
        var inner = outer * Clamp(InnerRadius, 0, 0.9);
        var band = (outer - inner) / data.Count;
        var thickness = band * 0.72;
        var maxSweep = Clamp(MaxAngle, 10, 359.99) * Math.PI / 180;
        var direction = rtl ? -1 : 1;

        for (var i = 0; i < data.Count; i++)
        {
            var radius = outer - band * i - band / 2;
            var sweep = Math.Min(values[i] / max, 1) * maxSweep;
            var start = -Math.PI / 2;
            var mid = start + direction * sweep;

            rings.Add(new Ring(
                i,
                Label?.Invoke(data[i]) ?? (i + 1).ToString(CultureInfo.CurrentCulture),
                values[i],
                ColorOf(data[i], i),
                ArcPath(center, radius, start, sweep, direction),
                ArcPath(center, radius, start, maxSweep, direction),
                thickness,
                center + radius * Math.Cos(mid),
                center + radius * Math.Sin(mid)));
        }

        return rings;
    }

    /// <summary>A stroked arc from <paramref name="start"/> sweeping <paramref name="sweep"/> radians with the reading direction.</summary>
    private static string ArcPath(double center, double radius, double start, double sweep, int direction)
    {
        var end = start + direction * sweep;
        var sweepFlag = direction > 0 ? 1 : 0;
        var (x0, y0) = (center + radius * Math.Cos(start), center + radius * Math.Sin(start));
        var (x1, y1) = (center + radius * Math.Cos(end), center + radius * Math.Sin(end));
        if (sweep <= Math.PI)
            return $"M {F(x0)} {F(y0)} A {F(radius)} {F(radius)} 0 0 {sweepFlag} {F(x1)} {F(y1)}";

        // Past half a turn the arc is drawn in two pieces through its middle. As one arc, a track
        // close to a full turn ends so near its start that both are the same point once written
        // with two decimals, and an arc from a point to itself draws nothing.
        var middle = start + direction * sweep / 2;
        var (xm, ym) = (center + radius * Math.Cos(middle), center + radius * Math.Sin(middle));
        return $"M {F(x0)} {F(y0)} A {F(radius)} {F(radius)} 0 0 {sweepFlag} {F(xm)} {F(ym)} " +
               $"A {F(radius)} {F(radius)} 0 0 {sweepFlag} {F(x1)} {F(y1)}";
    }

    private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));

    private static string F(double value) => BzChart<TItem>.F(value);
}

// MARK: Geometry - ChartLayout.cs upstream: pure scales, ticks and draw primitives.
/// <summary>
/// The chart's resolved geometry: plot rectangle, nice-number ticks, value/category scales, and
/// the per-kind draw primitives (bars, line/area paths, scatter points, hover strips, tooltip
/// anchor). Pure computation over the values BzChart extracted from its data
/// and children - no component state, so it is constructible and testable on its own.
/// </summary>
internal sealed class ChartLayout<TItem>
{
    public IReadOnlyList<ChartSeries<TItem>> Series { get; }
    public double[][] Values { get; }
    public string[] Labels { get; }
    public string[] Colors { get; }
    public int Count { get; }

    public List<int> BarSeries { get; } = [];
    private readonly List<int> _lineSeries = [];
    private readonly List<int> _areaSeries = [];
    private readonly List<int> _scatterSeries = [];

    private readonly double _width;
    private readonly double _height;
    private readonly bool _stacked;
    private readonly bool _rtl;
    private readonly double _lo;
    private readonly double _hi;
    private readonly double[]? _x;
    private readonly double _xLo;
    private readonly double _xHi;

    public double PlotLeft { get; }
    public double PlotTop { get; }
    public double PlotRight { get; }
    public double PlotBottom { get; }
    public double PlotWidth => PlotRight - PlotLeft;
    public double PlotHeight => PlotBottom - PlotTop;
    public double BandWidth => PlotWidth / Count;

    public IReadOnlyList<double> Ticks { get; }
    public IReadOnlyList<double> XTicks { get; } = [];

    /// <summary>True when the chart plots against a numeric x axis (XValue) instead of category bands.</summary>
    public bool NumericX => _x is not null;

    public ChartLayout(
        List<ChartSeries<TItem>> series, double[][] values, string[] labels, string[] colors, int count, double[]? xValues,
        double width, double height, bool stacked, bool rtl,
        bool yAxis, bool xAxis, int yTickCount, int xTickCount)
    {
        (Series, Values, Labels, Colors, Count) = (series, values, labels, colors, count);
        (_width, _height, _stacked, _rtl) = (width, height, stacked, rtl);
        _x = xValues;

        for (var s = 0; s < series.Count; s++)
        {
            switch (series[s].Kind)
            {
                case ChartSeriesKind.Bar: BarSeries.Add(s); break;
                case ChartSeriesKind.Line: _lineSeries.Add(s); break;
                case ChartSeriesKind.Area: _areaSeries.Add(s); break;
                case ChartSeriesKind.Scatter: _scatterSeries.Add(s); break;
            }
        }

        // The value-axis gutter follows the reading direction: left in LTR, right in RTL.
        var axisGutter = yAxis ? 42.0 : 8.0;
        PlotLeft = _rtl ? 8 : axisGutter;
        PlotTop = 12;
        PlotRight = _width - (_rtl ? axisGutter : 8);
        PlotBottom = _height - (xAxis ? 26 : 8);

        var (min, max) = Domain();
        (_lo, _hi, var step) = Nice(min, max, yTickCount);
        var ticks = new List<double>();
        for (var t = _lo; t <= _hi + step / 2; t += step) ticks.Add(Math.Round(t, 10));
        Ticks = ticks;

        if (_x is not null)
        {
            // One point, or every point at the same x, is a zero-width domain: the tick step would be
            // 0 and every coordinate NaN. Give it room on both sides so the point sits in the middle.
            var (xMin, xMax) = (_x.Min(), _x.Max());
            if (xMax <= xMin) (xMin, xMax) = (xMin - 0.5, xMax + 0.5);
            (_xLo, _xHi, var xStep) = Nice(xMin, xMax, xTickCount);
            var xTicks = new List<double>();
            for (var t = _xLo; t <= _xHi + xStep / 2; t += xStep) xTicks.Add(Math.Round(t, 10));
            XTicks = xTicks;
        }
    }

    private (double Min, double Max) Domain()
    {
        // Both ends start at 0: bars and areas grow from the zero line, so it has to be inside the
        // domain when every value is negative, exactly as it is when every value is positive.
        double min = 0, max = 0;

        for (var i = 0; i < Count; i++)
        {
            double barPos = 0, barNeg = 0, areaPos = 0, areaNeg = 0;
            foreach (var s in BarSeries) Accumulate(Values[s][i], ref barPos, ref barNeg, ref min, ref max);
            foreach (var s in _areaSeries) Accumulate(Values[s][i], ref areaPos, ref areaNeg, ref min, ref max);
            foreach (var s in _lineSeries)
            {
                min = Math.Min(min, Values[s][i]);
                max = Math.Max(max, Values[s][i]);
            }
            foreach (var s in _scatterSeries)
            {
                min = Math.Min(min, Values[s][i]);
                max = Math.Max(max, Values[s][i]);
            }

            if (_stacked)
            {
                max = Math.Max(max, Math.Max(barPos, areaPos));
                min = Math.Min(min, Math.Min(barNeg, areaNeg));
            }
        }

        if (max <= min) max = min + 1;
        return (min, max);
    }

    private void Accumulate(double value, ref double pos, ref double neg, ref double min, ref double max)
    {
        if (value >= 0) pos += value; else neg += value;
        if (!_stacked)
        {
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }
    }

    private static (double Lo, double Hi, double Step) Nice(double min, double max, int tickCount)
    {
        var raw = (max - min) / Math.Max(1, tickCount);
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var normalized = raw / magnitude;
        var step = magnitude * (normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10);
        return (Math.Floor(min / step) * step, Math.Ceiling(max / step) * step, step);
    }

    public double Y(double value) => PlotBottom - PlotHeight * (value - _lo) / (_hi - _lo);

    /// <summary>Category bands flow with the reading direction - from the right edge under RTL.</summary>
    public double BandStart(int index) => _rtl
        ? PlotRight - BandWidth * (index + 1)
        : PlotLeft + BandWidth * index;
    public double BandCenter(int index) => BandStart(index) + BandWidth / 2;

    /// <summary>Maps a numeric x value into the plot, mirrored under RTL.</summary>
    public double MapX(double value)
    {
        var fraction = _xHi == _xLo ? 0.5 : (value - _xLo) / (_xHi - _xLo);
        return _rtl ? PlotRight - PlotWidth * fraction : PlotLeft + PlotWidth * fraction;
    }

    /// <summary>Item i's x position - its numeric value on a numeric axis, its band center otherwise.</summary>
    public double XPos(int index) => _x is not null ? MapX(_x[index]) : BandCenter(index);

    public readonly record struct HitStrip(double X, double W, int Index);

    /// <summary>
    /// Hover targets: category bands, or - on a numeric axis - one strip per item reaching
    /// halfway to its sorted neighbours, so the nearest point always wins.
    /// </summary>
    public IEnumerable<HitStrip> HitStrips
    {
        get
        {
            if (_x is null)
            {
                for (var i = 0; i < Count; i++) yield return new HitStrip(BandStart(i), BandWidth, i);
                yield break;
            }

            var order = Enumerable.Range(0, Count).OrderBy(i => XPos(i)).ToArray();
            for (var k = 0; k < order.Length; k++)
            {
                var x = XPos(order[k]);
                var left = k == 0 ? PlotLeft : (XPos(order[k - 1]) + x) / 2;
                var right = k == order.Length - 1 ? PlotRight : (x + XPos(order[k + 1])) / 2;
                if (right > left) yield return new HitStrip(left, right - left, order[k]);
            }
        }
    }

    /// <summary>Show every n-th x label so long series don't collide.</summary>
    public int LabelStep => Math.Max(1, (int)Math.Ceiling(Count / 10.0));

    public readonly record struct BarRect(double X, double Y, double W, double H, string Color, int Index);
    public readonly record struct SeriesPath(string Stroke, string Fill, string Color, int Index, bool Gradient);
    public readonly record struct Dot(double X, double Y, string Color);

    public IEnumerable<BarRect> Bars
    {
        get
        {
            if (BarSeries.Count == 0) yield break;

            if (_stacked)
            {
                var barWidth = Math.Min(BandWidth * 0.6, 40);
                for (var i = 0; i < Count; i++)
                {
                    double pos = 0, neg = 0;
                    var x = BandCenter(i) - barWidth / 2;
                    foreach (var s in BarSeries)
                    {
                        var value = Values[s][i];
                        var from = value >= 0 ? pos : neg;
                        var to = from + value;
                        if (value >= 0) pos = to; else neg = to;
                        yield return Rect(x, barWidth, from, to, Colors[s], i);
                    }
                }
                yield break;
            }

            var slot = Math.Min(BandWidth * 0.7 / BarSeries.Count, 36);
            for (var i = 0; i < Count; i++)
            {
                var groupStart = BandCenter(i) - slot * BarSeries.Count / 2;
                for (var g = 0; g < BarSeries.Count; g++)
                {
                    var s = BarSeries[g];
                    yield return Rect(groupStart + slot * g + slot * 0.06, slot * 0.88, 0, Values[s][i], Colors[s], i);
                }
            }
        }
    }

    private BarRect Rect(double x, double width, double from, double to, string color, int index)
    {
        var y1 = Y(Math.Max(from, to));
        var y2 = Y(Math.Min(from, to));
        return new BarRect(x, y1, width, Math.Max(y2 - y1, 0), color, index);
    }

    public IEnumerable<SeriesPath> LinePaths
    {
        get
        {
            foreach (var s in _lineSeries)
            {
                var points = PointsFor(s, stackedBase: null);
                yield return new SeriesPath(Series[s].Curved ? MonotonePath(points) : LinearPath(points), "", Colors[s], s, false);
            }
        }
    }

    public IEnumerable<SeriesPath> AreaPaths
    {
        get
        {
            var cumulative = new double[Count];
            foreach (var s in _areaSeries)
            {
                double[]? baseline = null;
                if (_stacked)
                {
                    baseline = (double[])cumulative.Clone();
                    for (var i = 0; i < Count; i++) cumulative[i] += Values[s][i];
                }

                var points = PointsFor(s, baseline);
                var curved = Series[s].Curved;
                var top = curved ? MonotonePath(points) : LinearPath(points);

                var fill = new StringBuilder(top);
                if (baseline is null)
                {
                    fill.Append($" L {F(points[^1].X)} {F(Y(0))} L {F(points[0].X)} {F(Y(0))} Z");
                }
                else
                {
                    // Close along the layer below, traversed backwards. Curved layers curve the
                    // base too - Fritsch-Carlson is symmetric under reversal, so this base is
                    // exactly the previous layer's top and the stack shows no seams.
                    var basePoints = new List<(double X, double Y)>(Count);
                    for (var i = Count - 1; i >= 0; i--) basePoints.Add((XPos(i), Y(baseline[i])));

                    var basePath = curved ? MonotonePath(basePoints) : LinearPath(basePoints);
                    // Swap the base path's leading "M x y" for an "L x y" so it joins the outline.
                    fill.Append(" L").Append(basePath.AsSpan(1)).Append(" Z");
                }

                yield return new SeriesPath(top, fill.ToString(), Colors[s], s, Series[s].Gradient);
            }
        }
    }

    public readonly record struct Point(double X, double Y, string Color, int Index);

    /// <summary>Every scatter-series marker, always visible (unlike the hover dots).</summary>
    public IEnumerable<Point> ScatterPoints
    {
        get
        {
            foreach (var s in _scatterSeries)
            {
                for (var i = 0; i < Count; i++)
                    yield return new Point(XPos(i), Y(Values[s][i]), Colors[s], i);
            }
        }
    }

    public IEnumerable<Dot> DotsAt(int index)
    {
        var cumulative = 0d;
        for (var s = 0; s < Series.Count; s++)
        {
            if (Series[s].Kind is ChartSeriesKind.Bar or ChartSeriesKind.Scatter) continue;
            var value = Values[s][index];
            if (Series[s].Kind == ChartSeriesKind.Area && _stacked)
            {
                cumulative += value;
                value = cumulative;
            }
            yield return new Dot(XPos(index), Y(value), Colors[s]);
        }
    }

    public (double LeftPct, double TopPct) TooltipAnchor(int index)
    {
        var top = double.MaxValue;
        double barPos = 0, areaPos = 0;
        for (var s = 0; s < Series.Count; s++)
        {
            var value = Values[s][index];
            if (_stacked)
            {
                if (Series[s].Kind == ChartSeriesKind.Bar && value >= 0) { barPos += value; value = barPos; }
                else if (Series[s].Kind == ChartSeriesKind.Area) { areaPos += value; value = areaPos; }
            }
            top = Math.Min(top, Y(Math.Max(value, 0)));
        }

        if (top == double.MaxValue) top = PlotTop;
        return (Math.Clamp(XPos(index) / _width * 100, 8, 92), Math.Clamp(top / _height * 100, 4, 96));
    }

    private List<(double X, double Y)> PointsFor(int seriesIndex, double[]? stackedBase)
    {
        var points = new List<(double, double)>(Count);
        for (var i = 0; i < Count; i++)
        {
            var value = Values[seriesIndex][i] + (stackedBase?[i] ?? 0);
            points.Add((XPos(i), Y(value)));
        }
        return points;
    }

    private static string LinearPath(List<(double X, double Y)> points)
    {
        var path = new StringBuilder($"M {F(points[0].X)} {F(points[0].Y)}");
        for (var i = 1; i < points.Count; i++) path.Append($" L {F(points[i].X)} {F(points[i].Y)}");
        return path.ToString();
    }

    /// <summary>Fritsch-Carlson monotone cubic - smooth but never overshoots the data.</summary>
    private static string MonotonePath(List<(double X, double Y)> points)
    {
        var n = points.Count;
        if (n < 2) return n == 1 ? $"M {F(points[0].X)} {F(points[0].Y)}" : "";
        if (n == 2) return LinearPath(points);

        var slopes = new double[n - 1];
        for (var i = 0; i < n - 1; i++)
        {
            var dx = points[i + 1].X - points[i].X;
            slopes[i] = dx == 0 ? 0 : (points[i + 1].Y - points[i].Y) / dx;
        }

        var tangents = new double[n];
        tangents[0] = slopes[0];
        tangents[n - 1] = slopes[^1];
        for (var i = 1; i < n - 1; i++)
            tangents[i] = slopes[i - 1] * slopes[i] <= 0 ? 0 : (slopes[i - 1] + slopes[i]) / 2;

        for (var i = 0; i < n - 1; i++)
        {
            if (slopes[i] == 0)
            {
                tangents[i] = 0;
                tangents[i + 1] = 0;
                continue;
            }
            var a = tangents[i] / slopes[i];
            var b = tangents[i + 1] / slopes[i];
            var h = a * a + b * b;
            if (h > 9)
            {
                var t = 3 / Math.Sqrt(h);
                tangents[i] = t * a * slopes[i];
                tangents[i + 1] = t * b * slopes[i];
            }
        }

        var path = new StringBuilder($"M {F(points[0].X)} {F(points[0].Y)}");
        for (var i = 0; i < n - 1; i++)
        {
            var dx = (points[i + 1].X - points[i].X) / 3;
            path.Append($" C {F(points[i].X + dx)} {F(points[i].Y + tangents[i] * dx)}, {F(points[i + 1].X - dx)} {F(points[i + 1].Y - tangents[i + 1] * dx)}, {F(points[i + 1].X)} {F(points[i + 1].Y)}");
        }
        return path.ToString();
    }

    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
