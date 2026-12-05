using System;
using System.Globalization;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled progress bar. The fill is translated along the axis by the remaining percentage, published
/// as <c>--bz-progress-remaining</c>, so the direction stays a CSS concern (RTL and vertical flip it).
/// <see cref="ChildContent"/> overlays the track: the place for an inline label.
/// </summary>
public sealed class BzProgress : Component
{
    /// <summary>The current value; <see langword="null"/> is an empty track.</summary>
    public Prop<double?> Value { get; set; }

    public Prop<double> Max { get; set; } = 100;

    /// <summary>Work of unknown length: an endless sweeping band; <see cref="Value"/> is ignored.</summary>
    public Prop<bool> Indeterminate { get; set; }

    /// <summary>Vertical bars fill bottom-up.</summary>
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public StatusColor Color { get; set; } = StatusColor.Default;

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (value, max, indeterminate) = (Value, Max, Indeterminate);
        var vertical = Orientation == Orientation.Vertical;
        double Percent()
        {
            var m = max.Value > 0 ? max.Value : 100;
            return value.Value is not { } v || double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(m, v)) / m * 100;
        }

        return new BaseProgress
        {
            Value = new Prop<double?>(() => indeterminate.Value ? null : value.Value ?? 0),
            Max = max,
            Orientation = Orientation,
            AriaLabel = AriaLabel,
            AriaLabelledBy = AriaLabelledBy,
            ChildContent = ChildContent,
            Attributes =
            [
                Attr("data-slot", "progress"),
                Attr("data-indeterminate", () => indeterminate.Value ? "" : null),
                Color.ToAttribute() is { } color ? Attr("data-color", color) : Spread(),
                Class(vertical
                    ? "bz-progress relative flex h-full min-h-40 flex-col justify-center overflow-hidden"
                    : "bz-progress relative flex w-full items-center overflow-hidden"),
                Splat(Attributes),
            ],
            Indicator = new Slot<ProgressContext>(ctx => Div(
                Attr("data-slot", "progress-indicator"),
                Attr("data-state", () => ctx.State),
                Attr("data-max", () => ctx.Max.ToString(CultureInfo.InvariantCulture)),
                Attr("data-value", () => ctx.Value?.ToString(CultureInfo.InvariantCulture)),
                Class(() => (indeterminate.Value, vertical) switch
                {
                    (true, false) => "bz-progress-indicator h-full w-2/5 animate-progress-indeterminate rtl:[animation-direction:reverse]",
                    (true, true) => "bz-progress-indicator w-full h-2/5 animate-progress-indeterminate-vertical",
                    (false, true) => "bz-progress-indicator size-full flex-1 transition-all translate-y-(--bz-progress-remaining)",
                    (false, false) => "bz-progress-indicator size-full flex-1 transition-all ltr:-translate-x-(--bz-progress-remaining) rtl:translate-x-(--bz-progress-remaining)",
                }),
                Style(() => indeterminate.Value
                    ? null
                    : "--bz-progress-remaining:" + (100 - Percent()).ToString(CultureInfo.InvariantCulture) + "%"))),
        }.Render();
    }
}

/// <summary>
/// Circular progress: the same progressbar semantics drawn as an SVG ring. <see cref="Sweep"/> under
/// 360 makes a gauge with the gap centred at the bottom; indeterminate spins a quarter arc.
/// <see cref="ChildContent"/> is centred inside the ring. Size it with a class (<c>size-10</c> by default).
/// </summary>
public sealed class BzCircularProgress : Component
{
    public Prop<double?> Value { get; set; }

    public Prop<double> Max { get; set; } = 100;

    public Prop<bool> Indeterminate { get; set; }

    /// <summary>The visible arc in degrees: 360 is a full ring.</summary>
    public double Sweep { get; set; } = 360;

    /// <summary>Stroke thickness in viewBox units (of 48). Defaults to 4.</summary>
    public double Thickness { get; set; } = 4;

    public StatusColor Color { get; set; } = StatusColor.Default;

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    private const string RootClasses =
        "bz-circular-progress relative inline-flex size-10 shrink-0 items-center justify-center align-middle";

    private static string Fmt(double d) => d.ToString(CultureInfo.InvariantCulture);

    protected override Node Build()
    {
        var (value, max, indeterminate) = (Value, Max, Indeterminate);
        var thickness = Math.Max(1, Math.Min(24, Thickness));
        var radius = 24 - thickness / 2;
        var circumference = 2 * Math.PI * radius;
        var sweep = Sweep;
        double EffectiveSweep() => indeterminate.Value ? 360 : Math.Max(10, Math.Min(360, sweep));
        double ArcLength() => circumference * EffectiveSweep() / 360;
        double Percent()
        {
            var m = max.Value > 0 ? max.Value : 100;
            return value.Value is not { } v || double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(m, v)) / m * 100;
        }

        var child = ChildContent;
        return new BaseProgress
        {
            Value = new Prop<double?>(() => indeterminate.Value ? null : value.Value ?? 0),
            Max = max,
            AriaLabel = AriaLabel,
            AriaLabelledBy = AriaLabelledBy,
            Attributes =
            [
                Attr("data-slot", "circular-progress"),
                Attr("data-indeterminate", () => indeterminate.Value ? "" : null),
                Color.ToAttribute() is { } color ? Attr("data-color", color) : Spread(),
                Class(RootClasses),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                SvgEl(
                    "svg",
                    Attr("viewBox", "0 0 48 48"),
                    Attr("fill", "none"),
                    Attr("aria-hidden", "true"),
                    Attr("data-slot", "circular-progress-svg"),
                    Class(() => indeterminate.Value
                        ? "size-full animate-spin rtl:[animation-direction:reverse]"
                        : "size-full rtl:-scale-x-100"),
                    // Full ring starts at the top; a partial arc is turned so its gap is centred on the
                    // bottom. Indeterminate skips the turn: animate-spin's keyframes would snap over it.
                    Style(() => indeterminate.Value
                        ? null
                        : "transform:rotate(" + Fmt(EffectiveSweep() >= 360 ? -90 : 90 + (360 - EffectiveSweep()) / 2) + "deg)"),
                    SvgEl(
                        "circle",
                        Attr("data-slot", "circular-progress-track"),
                        Class("bz-circular-progress-track"),
                        Attr("cx", "24"),
                        Attr("cy", "24"),
                        Attr("r", Fmt(radius)),
                        Attr("stroke-width", Fmt(thickness)),
                        Attr("stroke-linecap", "round"),
                        Attr("stroke-dasharray", () => Fmt(ArcLength()) + " " + Fmt(circumference))),
                    SvgEl(
                        "circle",
                        Attr("data-slot", "circular-progress-indicator"),
                        // A zero-length dash still paints its round caps as a dot: fade it out at 0.
                        Class(() => !indeterminate.Value && Percent() <= 0
                            ? "bz-circular-progress-indicator transition-all opacity-0"
                            : "bz-circular-progress-indicator transition-all"),
                        Attr("cx", "24"),
                        Attr("cy", "24"),
                        Attr("r", Fmt(radius)),
                        Attr("stroke-width", Fmt(thickness)),
                        Attr("stroke-linecap", "round"),
                        Attr("stroke-dasharray", () => indeterminate.Value
                            ? Fmt(circumference * 0.25) + " " + Fmt(circumference)
                            : Fmt(ArcLength() * Percent() / 100) + " " + Fmt(circumference)))),
                child is null
                    ? Spread()
                    : Div(Attr("data-slot", "circular-progress-content"), Class("absolute inset-0 flex items-center justify-center"), child),
            }),
        }.Render();
    }
}
