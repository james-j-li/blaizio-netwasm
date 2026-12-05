// Port of Blaizio's Progress (BaseProgress, BaseProgressIndicator).
using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseProgress"/> shares with its indicator.</summary>
public sealed class ProgressContext
{
    internal static readonly Context<ProgressContext> Context = new("BlaizioNw.Progress");

    private readonly Func<double?> _value;
    private readonly Func<double> _max;

    internal ProgressContext(Func<double?> value, Func<double> max, Orientation orientation)
    {
        _value = value;
        _max = max;
        Orientation = orientation;
    }

    /// <summary>The clamped value, or <see langword="null"/> when indeterminate (tracked).</summary>
    public double? Value => _value();

    /// <summary>The 100% point (tracked).</summary>
    public double Max => _max();

    public Orientation Orientation { get; }

    /// <summary><c>indeterminate</c>, <c>complete</c> or <c>loading</c> (tracked).</summary>
    public string State => Value is not { } v ? "indeterminate" : v >= Max ? "complete" : "loading";

    internal static string Fmt(double d) => d.ToString(CultureInfo.InvariantCulture);

    public static ProgressContext Current => Use(Context);
}

/// <summary>
/// A progress bar: <c>role="progressbar"</c> with <c>aria-valuemin/max/now/text</c>, and
/// <c>data-state</c> indeterminate (no value), complete or loading. The value is clamped to
/// [0, Max]; not-a-number counts as 0.
/// </summary>
public sealed class BaseProgress : Component
{
    /// <summary>The current value; <see langword="null"/> is an indeterminate bar.</summary>
    public Prop<double?> Value { get; set; }

    /// <summary>The 100% point. Defaults to 100.</summary>
    public Prop<double> Max { get; set; } = 100;

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    /// <summary>Inner content: an overlay label, or a <see cref="BaseProgressIndicator"/>.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>The fill, rendered before <see cref="ChildContent"/> with the bar's context.</summary>
    public Slot<ProgressContext>? Indicator { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build()
    {
        var (value, max) = (Value, Max);
        double EffectiveMax() => max.Value > 0 ? max.Value : 100;
        double? Clamped() => value.Value is not { } v ? null : double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(EffectiveMax(), v));
        var context = new ProgressContext(Clamped, EffectiveMax, Orientation);
        Provide(ProgressContext.Context, context);
        Content[] attrs =
        [
            Attr("role", "progressbar"),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            Attr("aria-valuemin", "0"),
            Attr("aria-valuemax", () => ProgressContext.Fmt(EffectiveMax())),
            Attr("data-state", () => context.State),
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("data-max", () => ProgressContext.Fmt(EffectiveMax())),
            Attr("aria-valuenow", () => Clamped() is { } v ? ProgressContext.Fmt(v) : null),
            Attr("aria-valuetext", () => Clamped() is { } v
                ? ((int)Math.Round(v / EffectiveMax() * 100)).ToString(CultureInfo.InvariantCulture) + "%"
                : null),
            Attr("data-value", () => Clamped() is { } v ? ProgressContext.Fmt(v) : null),
            Splat(Attributes),
        ];
        var (child, indicator) = (ChildContent, Indicator);
        Content content = new Slot(() => new Content[]
        {
            indicator is null ? Spread() : indicator.With(context),
            child is null ? Spread() : child,
        });
        return Primitive.Render("div", attrs, content, RenderAs);
    }
}

/// <summary>The fill inside a <see cref="BaseProgress"/>: a <c>div</c> mirroring its state; the styles size it.</summary>
public sealed class BaseProgressIndicator : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var p = ProgressContext.Current;
        return Div(
            Attr("data-state", () => p.State),
            Attr("data-orientation", p.Orientation.ToAttribute()),
            Attr("data-max", () => ProgressContext.Fmt(p.Max)),
            Attr("data-value", () => p.Value is { } v ? ProgressContext.Fmt(v) : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}
