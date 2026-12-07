using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Plot;

/// <summary>
/// A chart for big data: line, area, scatter and bar series with smooth zoom and pan, drawn by the
/// registered <see cref="IPlotRenderer"/> (WebGL2 in the browser). The data and its state live in a
/// <see cref="PlotModel"/>; this renders the legend, the surface and the tooltip around it.
/// <para>
/// The wheel or a pinch zooms, a drag pans, Shift and a drag zooms to a box, a double click shows
/// everything. With the plot focused, the arrow keys pan, + and - zoom, and 0 resets.
/// </para>
/// The plot fills its parent's height: give the parent one, or set a height class on the plot.
/// </summary>
public sealed class BzPlot : Component
{
    /// <summary>What to draw.</summary>
    public PlotModel Model { get; set; } = new();

    /// <summary>A row of series above the plot; each entry shows or hides its series.</summary>
    public bool Legend { get; set; } = true;

    /// <summary>The values under the pointer.</summary>
    public bool Tooltip { get; set; } = true;

    /// <summary>Names the plot for assistive technology; defaults to its series' names.</summary>
    public string? AriaLabel { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var renderer = TryInject<IPlotRenderer>(out var r) ? r : null;
        IPlotSurface? surface = null;

        var host = Div(Class("bz-plot-surface"), Attr("data-slot", "plot-surface"));
        var stage = Div(
            Class("bz-plot-stage"),
            Attr("data-slot", "plot-stage"),
            Attr("tabindex", "0"),
            Attr("role", "img"),
            Attr("aria-roledescription", "chart"),
            Attr("aria-label", AriaLabel ?? Describe(m)),
            host,
            Tooltip ? TooltipLayer(m) : Spread());

        OnMount(() =>
        {
            if (renderer is null)
            {
                return;
            }

            surface = renderer.Create(host, m.OnMessage);
            m.Attach(surface);
        });
        OnCleanup(() =>
        {
            m.Detach();
            surface?.Dispose();
            surface = null;
        });

        return Div(
            Class("bz-plot"),
            Attr("data-slot", "plot"),
            renderer is null ? Attr("data-renderer", "none") : Spread(),
            Legend ? LegendRow(m) : Spread(),
            stage,
            Splat(Attributes));
    }

    private static string Describe(PlotModel m)
    {
        var names = new List<string>();
        foreach (var s in m.Series)
        {
            names.Add(s.Name);
        }

        return names.Count == 0 ? "Chart" : "Chart of " + string.Join(", ", names);
    }

    private static Node LegendRow(PlotModel m)
    {
        var items = new List<Content>();
        for (var slot = 0; slot < m.Series.Count; slot++)
        {
            var s = m.Series[slot];
            if (s.Groups is { Length: > 0 } groups)
            {
                for (var g = 0; g < groups.Length && g < 32; g++)
                {
                    items.Add(GroupItem(m, s, groups[g], m.ColorOf(slot, g), g));
                }
            }
            else
            {
                items.Add(SeriesItem(m, s, m.ColorOf(slot)));
            }
        }

        return Div([Class("bz-plot-legend"), Attr("data-slot", "plot-legend"), .. items]);
    }

    private static Node SeriesItem(PlotModel m, PlotSeries s, string color) =>
        Button(
            Attr("type", "button"),
            Class("bz-plot-legend-item"),
            Attr("data-slot", "plot-legend-item"),
            Attr("aria-pressed", () => s.Visible.Value ? "true" : "false"),
            Attr("data-kind", s.Kind.ToString().ToLowerInvariant()),
            OnClick(() =>
            {
                s.Visible.Value = !s.Visible.Peek();
                m.Restyle(s);
            }),
            Span(Class("bz-plot-swatch"), Style("--bz-plot-color:" + color), Attr("aria-hidden", "true")),
            Span(s.Name));

    private static Node GroupItem(PlotModel m, PlotSeries s, string name, string color, int group)
    {
        var bit = 1UL << group;
        return Button(
            Attr("type", "button"),
            Class("bz-plot-legend-item"),
            Attr("data-slot", "plot-legend-item"),
            Attr("aria-pressed", () => (s.HiddenGroups.Value & bit) == 0 ? "true" : "false"),
            Attr("data-kind", "scatter"),
            OnClick(() =>
            {
                s.HiddenGroups.Value = s.HiddenGroups.Peek() ^ bit;
                m.Restyle(s);
            }),
            Span(Class("bz-plot-swatch"), Style("--bz-plot-color:" + color), Attr("aria-hidden", "true")),
            Span(name));
    }

    private static Node TooltipLayer(PlotModel m) =>
        Div(
            Class("bz-plot-tooltip-layer"),
            Attr("aria-hidden", "true"),
            Each(() => m.Hover.Value is not null ? [0] : Array.Empty<int>(), k => k, _ => Div(
                Class("bz-plot-tooltip"),
                Attr("data-slot", "plot-tooltip"),
                Attr("data-flip", () => m.Hover.Value?.Flip == true ? "" : null),
                Style(() => m.Hover.Value is { } now
                    ? "left:" + now.Px.ToString("0.#", CultureInfo.InvariantCulture) + "px;top:" + now.Py.ToString("0.#", CultureInfo.InvariantCulture) + "px"
                    : "display:none"),
                Div(Class("bz-plot-tooltip-title"), Text(() => m.Hover.Value?.Title ?? "")),
                Div(Class("bz-plot-tooltip-rows"),
                    Each(() => m.Hover.Value?.Rows ?? Array.Empty<PlotHoverRow>(), row => row.Name, row => Div(
                        Class("bz-plot-tooltip-row"),
                        Span(Class("bz-plot-swatch"), Style("--bz-plot-color:" + row.Color)),
                        Span(Class("bz-plot-tooltip-name"), row.Name),
                        Span(Class("bz-plot-tooltip-value"), Text(() => Value(m, row.Name)))))))));

    // A row's value follows the hover without rebuilding the row: rows are keyed by series name.
    private static string Value(PlotModel m, string name)
    {
        if (m.Hover.Value is { } h)
        {
            foreach (var row in h.Rows)
            {
                if (row.Name == name)
                {
                    return row.Value;
                }
            }
        }

        return "";
    }
}
