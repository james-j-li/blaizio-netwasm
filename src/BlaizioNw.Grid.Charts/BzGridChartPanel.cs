using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BlaizioNw.Plot;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid.Charts;

/// <summary>
/// "Chart this": a panel that charts a grid's selected cell range, or chosen columns over every
/// filtered row, as a line, area, bar, scatter or pie chart, and follows the grid live: a sort, a
/// filter, an edit or a new range redraws it <see cref="GridCharts.DebounceMs"/> ms later.
/// <para>
/// Small data is drawn by <c>BzChart</c> (SVG, axes, tooltip); series over
/// <see cref="GridChartData.ChartPointLimit"/> points by <c>BzPlot</c> (WebGL, zoom and pan) when the
/// app registered it with <c>AddBlaizioPlot()</c>, otherwise averaged down for <c>BzChart</c>.
/// </para>
/// Put it in <c>BzDataGrid.SidePanel</c> and its <see cref="GridCharts.ChartButton{TRow}"/> in
/// <c>ToolbarExtra</c>. It renders nothing while closed.
/// </summary>
public sealed class BzGridChartPanel<TRow> : Component
{
    private static int _ids;

    /// <summary>The grid to chart.</summary>
    public GridModel<TRow> Model { get; set; } = null!;

    /// <summary>What to chart.</summary>
    public GridChartSpec Spec { get; set; } = new();

    /// <summary>Whether the panel is shown.</summary>
    public Signal<bool> Open { get; set; } = new(false);

    /// <summary>The height of the drawing, as CSS. Defaults to 18rem.</summary>
    public string ChartHeight { get; set; } = "18rem";

    /// <summary>The panel's words (and its Chart button's); null for the grid's (<see cref="GridModel{TRow}.Labels"/>).</summary>
    public GridLabels? Labels { get; set; }

    internal GridLabels L => Labels ?? Model?.Labels ?? GridLabels.English;

    /// <summary>The panel's element id, for the button's <c>aria-controls</c>.</summary>
    public string PanelId { get; } = "bz-grid-chart-" + (++_ids).ToString(CultureInfo.InvariantCulture);

    /// <summary>The data drawn now (null until the first build after opening).</summary>
    public IReadOnlySignal<GridChartData?> Data => _data;

    private readonly Signal<GridChartData?> _data = new(null);

    /// <summary>
    /// Opens or closes the panel. Opening with more than one cell selected charts the selection;
    /// opening with nothing chosen picks a first chart (the first number column, along the first date
    /// column when there is one).
    /// </summary>
    public void Toggle()
    {
        if (Open.Peek())
        {
            Open.Value = false;
            return;
        }

        if (Model.Selection.Range.Peek() is { } r && (r.Row1 > r.Row0 || r.Col1 > r.Col0))
        {
            Spec.FromRange.Value = true;
        }

        ApplyDefaults();
        Open.Value = true;
    }

    /// <summary>Fills in x and the value columns when none are chosen.</summary>
    public void ApplyDefaults()
    {
        if (Spec.YColumns.Peek().Count > 0)
        {
            return;
        }

        var visible = Model.VisibleList;
        // An id or row number is a number but not a measure: prefer the first column that is not one.
        var y = visible.FirstOrDefault(c => GridChartData.IsNumeric(c) && !IsIdLike(c)) ?? visible.FirstOrDefault(GridChartData.IsNumeric);
        if (y is null)
        {
            return;
        }

        Spec.YColumns.Value = new[] { y.Id };
        if (Spec.XColumn.Peek() is null && visible.FirstOrDefault(c => c.Kind == GridColumnKind.Date) is { } date)
        {
            Spec.XColumn.Value = date.Id;
        }
    }

    private static bool IsIdLike(GridColumn<TRow> c)
    {
        var id = c.Id.ToLowerInvariant();
        return id is "id" or "#" or "no" or "index" or "row" || id.EndsWith("id", StringComparison.Ordinal) && id.Length <= 6 || c.Title == "#";
    }

    /// <summary>Builds the data now, without waiting for the debounce.</summary>
    public void Rebuild()
    {
        var d = GridChartData.From(Model, Spec, _plot);
        _data.Value = d;
        // The same plot still showing (its shape unchanged, so it was not built from d): give it the new points.
        if (_plotUpdate is { } u && u.Key == Key(d) && !ReferenceEquals(u.Built, d))
        {
            u.Apply(d);
        }
    }

    private (string Key, GridChartData Built, Action<GridChartData> Apply)? _plotUpdate;

    private bool _plot;

    protected override Node Build()
    {
        var m = Model ?? throw new InvalidOperationException("BzGridChartPanel needs a Model.");
        var spec = Spec;
        _plot = TryInject<IPlotRenderer>(out _);
        var debounce = new Debouncer(GridCharts.DebounceMs);
        if (Open.Peek())
        {
            // Opened by the app rather than the button: pick a first chart the same way, and draw it now rather
            // than after the debounce, so the first render has it (a prerendered or server-rendered page, written
            // after the debounce, has it too: hydration would swap it for the pending box and back).
            ApplyDefaults();
            Rebuild();
        }

        _ = new Effect(() =>
        {
            if (!Open.Value)
            {
                debounce.Cancel();
                return;
            }

            _ = spec.Kind.Value;
            _ = spec.XColumn.Value;
            _ = spec.YColumns.Value;
            _ = m.ViewVersion.Value;
            _ = m.DataVersion.Value;
            if (spec.FromRange.Value)
            {
                _ = m.Selection.Range.Value;
                _ = m.LayoutVersion.Value;
            }

            debounce.Schedule(Rebuild);
        });
        OnCleanup(debounce.Dispose);

        return Div(
            Class("bz-grid-chart"),
            Attr("id", PanelId),
            Attr("data-slot", "grid-chart"),
            Attr("role", "region"),
            Attr("aria-label", () => _data.Value?.Title is { } t ? L.ChartOf(t) : L.Chart),
            Attr("data-state", () => Open.Value ? "open" : "closed"),
            Attr("hidden", () => Open.Value ? null : ""),
            Splat(Attributes),
            Each(() => Open.Value ? [0] : Array.Empty<int>(), k => k, _ => Div(
                Class("bz-grid-chart-inner"),
                Head(),
                Controls(m, spec),
                Body())));
    }

    private Node Head() =>
        Div(
            Class("bz-grid-chart-head"),
            Div(
                Class("bz-grid-chart-titles"),
                Div(Class("bz-grid-chart-title"), Attr("data-slot", "grid-chart-title"), Text(() => _data.Value?.Title ?? L.Chart)),
                Div(Class("bz-grid-chart-subtitle"), Attr("aria-live", "polite"), Text(() => _data.Value?.Subtitle ?? ""))),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                OnClick = () => Open.Value = false,
                Attributes = [Attr("aria-label", L.CloseChart), Attr("data-slot", "grid-chart-close")],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-4")] }.Render()),
            }.Render());

    private Node Controls(GridModel<TRow> m, GridChartSpec spec)
    {
        var kinds = new List<Content>();
        foreach (GridChartKind kind in Enum.GetValues(typeof(GridChartKind)))
        {
            var k = kind;
            kinds.Add(Button(
                Attr("type", "button"),
                Class("bz-grid-chart-kind"),
                Attr("data-kind", k.ToString().ToLowerInvariant()),
                Attr("aria-pressed", () => spec.Kind.Value == k ? "true" : "false"),
                Attr("title", k.ToString()),
                Attr("aria-label", L.KindChart(k.ToString())),
                OnClick(() => spec.Kind.Value = k),
                new BzIcon { Icon = ChartIcons.Of(k), Attributes = [Class("size-4")] }.Render()));
        }

        var source = Div(
            Class("bz-grid-chart-seg"),
            Attr("role", "group"),
            Attr("aria-label", L.Data),
            Button(Attr("type", "button"), Class("bz-grid-chart-seg-item"), Attr("data-slot", "grid-chart-source-columns"),
                Attr("aria-pressed", () => spec.FromRange.Value ? "false" : "true"),
                OnClick(() => spec.FromRange.Value = false), L.Columns),
            Button(Attr("type", "button"), Class("bz-grid-chart-seg-item"), Attr("data-slot", "grid-chart-source-range"),
                Attr("aria-pressed", () => spec.FromRange.Value ? "true" : "false"),
                OnClick(() => spec.FromRange.Value = true), L.Selection));

        var xOptions = new List<Content> { Option(Attr("value", ""), L.RowOrder) };
        foreach (var c in m.Columns)
        {
            if (!GridCharts.IsSparkline(c))
            {
                xOptions.Add(Option(Attr("value", c.Id), c.Title));
            }
        }

        var x = Label(
            Class("bz-grid-chart-field"),
            Span(Class("bz-grid-chart-field-label"), "X"),
            Select([
                Class("bz-grid-chart-select"),
                Attr("data-slot", "grid-chart-x"),
                Attr("aria-label", L.XAxis),
                .. xOptions,
                // After the options: a value set before its option exists does not stick.
                Value(() => spec.XColumn.Value ?? ""),
                OnChange(e => spec.XColumn.Value = string.IsNullOrEmpty(e.Value) ? null : e.Value),
            ]));

        var chips = new List<Content>();
        foreach (var c in m.Columns)
        {
            if (!GridChartData.IsNumeric(c))
            {
                continue;
            }

            var id = c.Id;
            chips.Add(Button(
                Attr("type", "button"),
                Class("bz-grid-chart-chip"),
                Attr("data-column", id),
                Attr("aria-pressed", () => spec.YColumns.Value.Contains(id) ? "true" : "false"),
                Style(() => SeriesColor(spec, id)),
                OnClick(() =>
                {
                    var now = spec.YColumns.Peek();
                    spec.YColumns.Value = now.Contains(id) ? now.Where(v => v != id).ToArray() : now.Append(id).ToArray();
                }),
                Span(Class("bz-grid-chart-chip-dot"), Attr("aria-hidden", "true")),
                Span(c.Title)));
        }

        return Div(
            Class("bz-grid-chart-controls"),
            Div(Class("bz-grid-chart-row"),
                Div([Class("bz-grid-chart-kinds"), Attr("role", "group"), Attr("aria-label", L.ChartType), .. kinds]),
                source),
            Div(Class("bz-grid-chart-row"),
                x,
                Div([Class("bz-grid-chart-chips"), Attr("role", "group"), Attr("aria-label", L.Values),
                    Attr("hidden", () => spec.FromRange.Value ? "" : null), .. chips])));
    }

    private static string SeriesColor(GridChartSpec spec, string id)
    {
        var at = Array.IndexOf(spec.YColumns.Value.ToArray(), id);
        return at < 0 ? "" : "--bz-grid-chart-color:" + Palette.Series(at);
    }

    private Node Body() =>
        Div(
            Class("bz-grid-chart-body"),
            Attr("data-renderer", () => _data.Value?.Renderer.ToString().ToLowerInvariant() ?? "pending"),
            Style("--bz-grid-chart-height:" + ChartHeight),
            Each(() => new[] { string.Intern(Key(_data.Value)) }, k => k, key => key switch
            {
                "pending" => Div(Class("bz-grid-chart-pending"), Attr("aria-hidden", "true")),
                "none" => Div(Class("bz-grid-chart-empty"), Attr("data-slot", "grid-chart-empty"),
                    new BzIcon { Icon = ChartIcons.Of(Spec.Kind.Peek()), Attributes = [Class("size-6")] }.Render(),
                    P(Text(() => _data.Value?.Message ?? ""))),
                _ when key.StartsWith("plot", StringComparison.Ordinal) => PlotView(),
                _ when key.StartsWith("pie", StringComparison.Ordinal) => PieView(),
                _ => ChartView(),
            }));

    // The drawing is rebuilt when its shape changes (renderer, kind, x kind, series); otherwise the
    // same chart takes the new points, so a filter animates rather than flashes.
    internal static string Key(GridChartData? d)
    {
        if (d is null)
        {
            return "pending";
        }

        if (d.Renderer == GridChartRenderer.None)
        {
            return "none";
        }

        var names = string.Join("|", d.Series.Select(s => s.Name));
        return d.Renderer == GridChartRenderer.Plot
            ? "plot:" + d.Kind + ":" + d.XKind + ":" + names
            : d.Kind == GridChartKind.Pie
                ? "pie:" + d.XKind
                : "chart:" + d.Kind + ":" + d.XKind + ":" + names;
    }

    // ---- BzChart --------------------------------------------------------------------------------

    /// <summary>One point (one category or row) of the SVG chart.</summary>
    internal sealed record Point(string Label, double X, double[] Y);

    private IReadOnlyList<Point> Points()
    {
        var d = _data.Value;
        if (d is null || d.Renderer != GridChartRenderer.Chart)
        {
            return Array.Empty<Point>();
        }

        var points = new List<Point>(d.Count);
        for (var i = 0; i < d.Count; i++)
        {
            var y = new double[d.Series.Count];
            var ok = true;
            for (var s = 0; s < y.Length; s++)
            {
                y[s] = d.Series[s].Y[i];
                ok &= !double.IsNaN(y[s]);
            }

            // An SVG path has no gap: a row missing a value is left out.
            if (ok || d.Kind == GridChartKind.Bar)
            {
                for (var s = 0; s < y.Length; s++)
                {
                    if (double.IsNaN(y[s]))
                    {
                        y[s] = 0;
                    }
                }

                points.Add(new Point(d.Labels[i] ?? "", d.X[i], y));
            }
        }

        return points;
    }

    private Node ChartView()
    {
        var d = _data.Peek()!;
        var points = new Computed<IReadOnlyList<Point>>(Points);
        var numericX = d.XKind is GridChartXKind.Number or GridChartXKind.Date && d.Kind != GridChartKind.Bar;
        var series = new List<BzChartSeries<Point>>();
        for (var i = 0; i < d.Series.Count; i++)
        {
            var s = i;
            var name = d.Series[i].Name;
            var color = Palette.Series(i);
            series.Add(d.Kind switch
            {
                GridChartKind.Area => new BzChartAreaSeries<Point> { Name = name, Value = p => p.Y[s], Color = color, Curved = true, Gradient = true },
                GridChartKind.Bar => new BzChartBarSeries<Point> { Name = name, Value = p => p.Y[s], Color = color },
                GridChartKind.Scatter => new BzChartScatterSeries<Point> { Name = name, Value = p => p.Y[s], Color = color },
                _ => new BzChartLineSeries<Point> { Name = name, Value = p => p.Y[s], Color = color, Curved = true },
            });
        }

        var xKind = d.XKind;
        return Div(
            Class("bz-grid-chart-svg"),
            Attr("data-slot", "grid-chart-svg"),
            new BzChart<Point>
            {
                Data = new Prop<IReadOnlyList<Point>>(() => points),
                Label = p => Short(p.Label, LabelRoom(points.Value.Count)),
                XValue = numericX ? p => p.X : null,
                XFormatter = numericX ? v => xKind == GridChartXKind.Date ? DateLabel(v) : SparkPath.Format(v) : null,
                // About the panel's own size in CSS pixels, so axis text is drawn near its real size.
                Width = 400,
                Height = 240,
                Series = series,
                Grid = new BzChartGrid(),
                XAxis = new BzChartXAxis { TickCount = 5 },
                YAxis = new BzChartYAxis { TickCount = 4, Formatter = SparkPath.Format },
                Tooltip = new BzChartTooltip(),
                Legend = series.Count > 1 ? new BzChartLegend() : null,
                ValueFormatter = SparkPath.Format,
                AriaLabel = d.Title,
            }.Render());
    }

    private Node PieView()
    {
        var points = new Computed<IReadOnlyList<Point>>(Points);
        var total = new Computed<double>(() =>
        {
            double t = 0;
            foreach (var p in points.Value)
            {
                t += Math.Max(0, p.Y.Length > 0 ? p.Y[0] : 0);
            }

            return t;
        });
        return Div(
            Class("bz-grid-chart-pie"),
            Attr("data-slot", "grid-chart-pie"),
            new BzPieChart<Point>
            {
                Data = new Prop<IReadOnlyList<Point>>(() => points),
                Label = p => p.Label,
                Value = p => p.Y.Length > 0 ? p.Y[0] : 0,
                InnerRadius = 0.62,
                Size = 220,
                ColorSelector = p => p.Label == GridChartData.OtherLabel ? "var(--muted-foreground)" : Palette.Series((int)p.X),
                ValueFormatter = SparkPath.Format,
                Tooltip = new BzChartTooltip(),
                Legend = new BzChartLegend(),
                AriaLabel = _data.Peek()?.Title,
                CenterContent = new Slot(() => Div(
                    Class("bz-grid-chart-pie-center"),
                    Div(Class("bz-grid-chart-pie-total"), Text(() => SparkPath.Format(total.Value))),
                    Div(Class("bz-grid-chart-pie-caption"), Text(() => _data.Value?.Series.FirstOrDefault()?.Name ?? "")))),
            }.Render());
    }

    // ---- BzPlot ---------------------------------------------------------------------------------

    private Node PlotView()
    {
        var d = _data.Peek()!;
        var model = new PlotModel
        {
            X = new PlotAxis
            {
                Kind = d.XKind == GridChartXKind.Date ? PlotAxisKind.Time : PlotAxisKind.Number,
                Label = d.XTitle,
            },
            Y = new PlotAxis { Format = SparkPath.Format },
            ZoomBoth = d.Kind == GridChartKind.Scatter,
        };
        var kind = d.Kind switch
        {
            GridChartKind.Area => PlotKind.Area,
            GridChartKind.Bar => PlotKind.Bar,
            GridChartKind.Scatter => PlotKind.Scatter,
            _ => PlotKind.Line,
        };
        var series = new PlotSeries[d.Series.Count];
        for (var i = 0; i < series.Length; i++)
        {
            series[i] = model.Add(new PlotSeries(d.Series[i].Name, kind)
            {
                Color = Palette.Series(i),
                LineWidth = 1.5,
                PointSize = d.Count > 20_000 ? 1.5 : d.Count > 2_000 ? 2 : 3,
            });
        }

        void Take(GridChartData now)
        {
            for (var i = 0; i < series.Length; i++)
            {
                var (x, y) = WithoutGaps(now.X, now.Series[i].Y);
                series[i].Take(x, y);
            }
        }

        // Later data of the same shape is handed over by Rebuild, outside any effect: the plot reads and
        // writes its own signals while it takes points, which an effect here would turn into a cycle.
        Take(d);
        var key = Key(d);
        _plotUpdate = (key, d, now =>
        {
            Take(now);
            model.ResetView(200);
        });
        OnCleanup(() =>
        {
            if (_plotUpdate?.Key == key)
            {
                _plotUpdate = null;
            }
        });

        return Div(
            Class("bz-grid-chart-plot"),
            Attr("data-slot", "grid-chart-plot"),
            new BzPlot { Model = model, AriaLabel = d.Title, Legend = series.Length > 1 }.Render());
    }

    internal static (double[] X, double[] Y) WithoutGaps(double[] x, double[] y)
    {
        var gaps = 0;
        foreach (var v in y)
        {
            if (double.IsNaN(v))
            {
                gaps++;
            }
        }

        if (gaps == 0)
        {
            return (x, y);
        }

        var ox = new double[x.Length - gaps];
        var oy = new double[ox.Length];
        for (int i = 0, j = 0; i < x.Length; i++)
        {
            if (!double.IsNaN(y[i]))
            {
                ox[j] = x[i];
                oy[j] = y[i];
                j++;
            }
        }

        return (ox, oy);
    }

    // Axis labels share a band each: long category names are cut so neighbours do not run together.
    private static string Short(string label, int room) => label.Length <= room ? label : label.Substring(0, Math.Max(1, room - 1)).TrimEnd() + "\u2026";

    // BzChart labels every step-th category (a step keeps at most ten); each label gets the width of
    // that many bands of the 400-unit drawing, at about 7.5 units a character (with a gap).
    internal static int LabelRoom(int count)
    {
        if (count <= 0)
        {
            return 12;
        }

        var step = Math.Max(1, (int)Math.Ceiling(count / 10.0));
        var shown = (int)Math.Ceiling(count / (double)step);
        return Math.Max(4, Math.Min(14, (int)(340.0 / shown / 7.5)));
    }

    private static string DateLabel(double ms) =>
        new DateTime(621355968000000000L + (long)(ms * 10000), DateTimeKind.Utc).ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
}

/// <summary>The series colours: the theme's five chart tokens, then lighter and darker turns of them.</summary>
internal static class Palette
{
    public static string Series(int i)
    {
        var token = "var(--chart-" + (i % 5 + 1).ToString(CultureInfo.InvariantCulture) + ")";
        return (i / 5 % 3) switch
        {
            0 => token,
            1 => "color-mix(in oklab, " + token + " 60%, var(--background))",
            _ => "color-mix(in oklab, " + token + " 70%, var(--foreground))",
        };
    }
}
