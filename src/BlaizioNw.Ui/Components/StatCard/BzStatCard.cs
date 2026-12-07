// Not in upstream Blaizio: the KPI tile at the top of every dashboard (Stripe, Vercel analytics):
// a label, a big number in tabular figures, its change against a period, and a sparkline.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Which way a <see cref="BzStatCard"/>'s value moved.</summary>
public enum Trend { Flat, Up, Down }

/// <summary>
/// A key figure: <see cref="Label"/>, <see cref="Value"/>, the change (<see cref="Delta"/> and
/// <see cref="Trend"/>, coloured good or bad by <see cref="UpIsGood"/>), what it is compared with,
/// and an optional <see cref="Sparkline"/>.
/// </summary>
public sealed class BzStatCard : Component
{
    public string Label { get; set; } = "";

    public string Value { get; set; } = "";

    /// <summary>The change, as shown (<c>+12.5%</c>).</summary>
    public string? Delta { get; set; }

    public Trend Trend { get; set; } = Trend.Flat;

    /// <summary>Whether a rise is good news (revenue) or bad (errors, latency). Defaults to good.</summary>
    public bool UpIsGood { get; set; } = true;

    /// <summary>What the change is measured against (<c>vs last week</c>).</summary>
    public string? DeltaLabel { get; set; }

    public Icon? Icon { get; set; }

    /// <summary>Values to draw as a small line under the figure, oldest first.</summary>
    public double[]? Sparkline { get; set; }

    public Slot? Footer { get; set; }

    protected override Node Build()
    {
        var good = Trend == Trend.Flat ? (bool?)null : (Trend == Trend.Up) == UpIsGood;
        var deltaClass = good switch
        {
            true => "bg-success/10 text-success",
            false => "bg-destructive/10 text-destructive",
            _ => "bg-muted text-muted-foreground",
        };
        var arrow = Trend switch { Trend.Up => "↑", Trend.Down => "↓", _ => "→" };
        var lineClass = good switch { true => "text-success", false => "text-destructive", _ => "text-primary" };
        return Div(
            Attr("data-slot", "stat-card"),
            Primitive.Splat(Attributes, "bz-stat-card flex flex-col gap-3 rounded-xl border border-border/70 bg-card p-4 text-card-foreground"),
            Div(Class("flex items-center justify-between gap-2"),
                Span(Attr("data-slot", "stat-label"), Class("text-sm font-medium text-muted-foreground"), Label),
                Icon is { } icon ? new BzIcon { Icon = icon, Attributes = [Class("size-4 text-muted-foreground")] }.Render() : Spread()),
            Div(Class("flex items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1.5"),
                    Span(Attr("data-slot", "stat-value"), Class("text-2xl font-semibold tracking-tight tabular-nums"), Value),
                    Delta is null && DeltaLabel is null
                        ? Spread()
                        : Div(Class("flex flex-wrap items-center gap-1.5 text-xs"),
                            Delta is null ? Spread() : Span(Attr("data-slot", "stat-delta"), Attr("data-trend", Trend.ToString().ToLowerInvariant()),
                                Class("inline-flex items-center gap-0.5 rounded-md px-1.5 py-0.5 font-medium tabular-nums " + deltaClass),
                                Span(Attr("aria-hidden", "true"), arrow), Delta),
                            DeltaLabel is null ? Spread() : Span(Class("text-muted-foreground"), DeltaLabel))),
                Sparkline is { Length: > 1 } points ? SparklineSvg(points, "h-10 w-24 shrink-0 " + lineClass) : Spread()),
            Footer is null ? Spread() : Div(Class("border-t border-border/60 pt-3 text-xs text-muted-foreground"), Footer));
    }

    /// <summary>A tiny line chart (100×32 grid, stretched) with a faint area under it.</summary>
    internal static Node SparklineSvg(double[] values, string classes)
    {
        var min = values.Min();
        var max = values.Max();
        var span = max - min;
        var line = new StringBuilder();
        for (var i = 0; i < values.Length; i++)
        {
            var x = 100.0 * i / (values.Length - 1);
            var y = span <= 0 ? 16 : 30 - (28 * (values[i] - min) / span);
            line.Append(i == 0 ? "M" : " L").Append(F(x)).Append(' ').Append(F(y));
        }

        var area = line + " L100 32 L0 32 Z";
        return SvgEl("svg",
            Attr("data-slot", "sparkline"),
            Attr("viewBox", "0 0 100 32"),
            Attr("preserveAspectRatio", "none"),
            Attr("aria-hidden", "true"),
            Attr("focusable", "false"),
            Class(classes),
            SvgEl("path", Attr("d", area), Attr("fill", "currentColor"), Attr("fill-opacity", "0.08"), Attr("stroke", "none")),
            SvgEl("path", Attr("d", line.ToString()), Attr("fill", "none"), Attr("stroke", "currentColor"), Attr("stroke-width", "1.75"),
                Attr("stroke-linecap", "round"), Attr("stroke-linejoin", "round"), Attr("vector-effect", "non-scaling-stroke")));

        static string F(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
    }
}
