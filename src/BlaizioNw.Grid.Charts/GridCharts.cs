using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid.Charts;

/// <summary>
/// The grid's graph add-on: a sparkline column, a histogram or a summary bar under a column's title,
/// and the button that opens a <see cref="BzGridChartPanel{TRow}"/>. Everything is SVG and CSS on the
/// theme's <c>--chart-n</c> tokens, so it follows light and dark, and renders under NwUi.Testing.
/// </summary>
public static class GridCharts
{
    /// <summary>How long header charts wait after the last change before they count again.</summary>
    public const int DebounceMs = 60;

    // Sparkline columns hold a row's series as text for copy and CSV; charts must not treat them as categories.
    private static readonly ConditionalWeakTable<object, object> Sparklines = new();

    /// <summary>
    /// A column that draws each row's <paramref name="values"/> as a small chart. Copy and CSV write
    /// the values separated by spaces. Not sortable, filterable or editable.
    /// </summary>
    public static GridColumn<TRow> Sparkline<TRow>(string id, string title, Func<TRow, IReadOnlyList<double>> values, SparkKind kind = SparkKind.Line)
    {
        var column = new GridColumn<TRow>(id, title, GridColumnKind.Custom)
        {
            Text = row => Join(values(row)),
            Width = 128,
            MinWidth = 64,
            Sortable = false,
            Filterable = false,
            Groupable = false,
            Searchable = false,
            Cell = ctx => SparkCell(ctx, values, kind),
        };
        // Keyed by the cell factory, which a copy of the column (GridColumn's copy constructor) keeps.
        Sparklines.Add(column.Cell!, kind);
        return column;
    }

    /// <summary>Whether <paramref name="column"/> was made by <see cref="Sparkline{TRow}"/>.</summary>
    public static bool IsSparkline<TRow>(GridColumn<TRow> column) => column.Cell is { } cell && Sparklines.TryGetValue(cell, out _);

    /// <summary>
    /// A histogram of a number or date column under its title: <paramref name="bins"/> bars over the
    /// filtered rows, drawn on the edges of the whole column, with the whole column's shape faint behind
    /// them while a filter is on. Recounted <see cref="DebounceMs"/> ms after the rows or values change.
    /// </summary>
    public static Func<GridHeaderContext<TRow>, Node> Histogram<TRow>(int bins = 24)
    {
        if (bins < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(bins), "A histogram needs at least one bin.");
        }

        return ctx => HeaderHistogram.Build(ctx, bins);
    }

    /// <summary>
    /// A thin bar under a column's title. For text, status and boolean columns: the share of the top
    /// five values among the filtered rows. For numbers and dates: where the filtered rows' range and
    /// mean sit within the whole column.
    /// </summary>
    public static Func<GridHeaderContext<TRow>, Node> SummaryBar<TRow>() => ctx => HeaderSummary.Build(ctx);

    /// <summary>The toolbar button that opens and closes <paramref name="panel"/>; put it in <c>BzDataGrid.ToolbarExtra</c>.</summary>
    public static Slot ChartButton<TRow>(BzGridChartPanel<TRow> panel) => new(() => Button(
        Attr("type", "button"),
        // The grid toolbar's own button look, so it sits with Export and the rest; a narrow grid shows the icon only.
        Class("bz-grid-tool bz-grid-chart-button"),
        Attr("data-slot", "grid-chart-button"),
        Attr("aria-label", () => panel.L.Chart),
        Attr("aria-pressed", () => panel.Open.Value ? "true" : "false"),
        Attr("aria-controls", panel.PanelId),
        Attr("title", () => panel.L.ChartButtonTitle),
        OnClick(() => panel.Toggle()),
        new BzIcon { Icon = ChartIcons.Line, Attributes = [Class("bz-grid-chart-button-icon")] }.Render(),
        Span(Text(() => panel.L.Chart))));

    private static Node SparkCell<TRow>(GridCellContext<TRow> ctx, Func<TRow, IReadOnlyList<double>> values, SparkKind kind)
    {
        var shape = new Computed<SparkShape>(ctx.Bind(row => SparkPath.Build(kind, AsArray(values(row))), SparkShape.Empty));
        var k = kind switch { SparkKind.Bar => "bar", SparkKind.WinLoss => "win-loss", _ => "line" };
        var trend = kind == SparkKind.Line
            ? Attr("data-trend", () => shape.Value is { Count: > 1 } s ? (s.Last >= s.First ? "up" : "down") : null)
            : Spread();
        return SvgEl("svg",
            Class("bz-spark"),
            Attr("data-slot", "grid-sparkline"),
            Attr("data-kind", k),
            trend,
            Attr("viewBox", "0 0 " + SparkPath.F(SparkPath.Width) + " " + SparkPath.F(SparkPath.Height)),
            Attr("preserveAspectRatio", "none"),
            Attr("role", "img"),
            Attr("focusable", "false"),
            Attr("aria-label", () => shape.Value.Describe()),
            kind == SparkKind.Line
                ? Spread(
                    SvgEl("path", Class("bz-spark-fill"), Attr("d", () => shape.Value.Fill)),
                    SvgEl("path", Class("bz-spark-line"), Attr("d", () => shape.Value.Main)),
                    SvgEl("path", Class("bz-spark-dot"), Attr("d", () => shape.Value.Marker)))
                : Spread(
                    kind == SparkKind.WinLoss ? SvgEl("path", Class("bz-spark-axis"), Attr("d", "M0 12H100")) : Spread(),
                    SvgEl("path", Class("bz-spark-pos"), Attr("d", () => shape.Value.Main)),
                    SvgEl("path", Class("bz-spark-neg"), Attr("d", () => shape.Value.Negative))));
    }

    private static double[] AsArray(IReadOnlyList<double>? values)
    {
        if (values is null)
        {
            return Array.Empty<double>();
        }

        if (values is double[] a)
        {
            return a;
        }

        var copy = new double[values.Count];
        for (var i = 0; i < copy.Length; i++)
        {
            copy[i] = values[i];
        }

        return copy;
    }

    private static string Join(IReadOnlyList<double>? values)
    {
        if (values is null || values.Count == 0)
        {
            return "";
        }

        var parts = new string[values.Count];
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = double.IsNaN(values[i]) ? "" : values[i].ToString("R", CultureInfo.InvariantCulture);
        }

        return string.Join(" ", parts);
    }
}

/// <summary>The outline chart glyphs (Tabler Icons, MIT) the add-on draws with.</summary>
public static class ChartIcons
{
    public static Icon Line { get; set; } = new("""<path d="M4 19l16 0" /><path d="M4 15l4 -6l4 2l4 -5l4 4" />""", IconKind.Outline);

    public static Icon Area { get; set; } = new("""<path d="M4 19l16 0" /><path d="M4 15l4 -6l4 2l4 -5l4 4l0 9l-16 0z" />""", IconKind.Outline);

    public static Icon Bar { get; set; } = new("""<path d="M3 13a1 1 0 0 1 1 -1h4a1 1 0 0 1 1 1v6a1 1 0 0 1 -1 1h-4a1 1 0 0 1 -1 -1l0 -6" /><path d="M15 9a1 1 0 0 1 1 -1h4a1 1 0 0 1 1 1v10a1 1 0 0 1 -1 1h-4a1 1 0 0 1 -1 -1l0 -10" /><path d="M9 5a1 1 0 0 1 1 -1h4a1 1 0 0 1 1 1v14a1 1 0 0 1 -1 1h-4a1 1 0 0 1 -1 -1l0 -14" /><path d="M4 20h14" />""", IconKind.Outline);

    public static Icon Scatter { get; set; } = new("""<path d="M3 3v18h18" /><path d="M9 9m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0" /><path d="M19 7m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0" /><path d="M14 15m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0" />""", IconKind.Outline);

    public static Icon Pie { get; set; } = new("""<path d="M10 3.2a9 9 0 1 0 10.8 10.8a1 1 0 0 0 -1 -1h-6.8a2 2 0 0 1 -2 -2v-7a.9 .9 0 0 0 -1 -.8" /><path d="M15 3.5a9 9 0 0 1 5.5 5.5h-4.5a1 1 0 0 1 -1 -1v-4.5" />""", IconKind.Outline);

    public static Icon Of(GridChartKind kind) => kind switch
    {
        GridChartKind.Area => Area,
        GridChartKind.Bar => Bar,
        GridChartKind.Scatter => Scatter,
        GridChartKind.Pie => Pie,
        _ => Line,
    };
}
