// Port of Blaizio.Ui's BzSlider, BzSliderThumbTooltip and SliderTooltip.
// Left out: @bind-Value plumbing (a Signal<double> / Signal<IReadOnlyList<double>> plays that part)
// and the splatted-aria-label rerouting (use AriaLabel / AriaLabels; the root keeps what it is given).
using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>When a <see cref="BzSlider"/> shows the value bubble that floats on each thumb.</summary>
public enum SliderTooltip
{
    /// <summary>No bubble (the default).</summary>
    None,

    /// <summary>Only while a thumb is hovered, focused or dragged.</summary>
    OnInteraction,

    /// <summary>Always.</summary>
    Always,
}

/// <summary>
/// Styled slider. A single thumb via <see cref="Value"/> / <see cref="DefaultValue"/>, or a range of
/// two or more thumbs via <see cref="Values"/> / <see cref="DefaultValues"/>. Thumbs and range are
/// placed by inline <c>calc()</c> off the fractions the primitives publish, inset by half a thumb
/// (<c>--bz-slider-thumb-size</c>) so the handles stay inside the track.
/// </summary>
public sealed class BzSlider : Component
{
    /// <summary>Controlled single-thumb value.</summary>
    public Signal<double>? Value { get; set; }

    public double? DefaultValue { get; set; }

    public Action<double>? OnValueChange { get; set; }

    /// <summary>Controlled values of a multi-thumb (range) slider.</summary>
    public Signal<IReadOnlyList<double>>? Values { get; set; }

    public IReadOnlyList<double>? DefaultValues { get; set; }

    public Action<IReadOnlyList<double>>? OnValuesChange { get; set; }

    /// <summary>The final value(s) once an interaction commits, not every step of a drag.</summary>
    public Action<IReadOnlyList<double>>? OnValueCommit { get; set; }

    public double Min { get; set; }

    public double Max { get; set; } = 100;

    public double Step { get; set; } = 1;

    /// <summary>What PageUp and PageDown (and Shift with an arrow) move by. Defaults to ten <see cref="Step"/>s. Home and End go to <see cref="Min"/> and <see cref="Max"/>.</summary>
    public double? LargeStep { get; set; }

    public int MinStepsBetweenThumbs { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Inverted { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? Name { get; set; }

    /// <summary>Accessible name of the thumb(s).</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Per-thumb accessible names by index; a thumb without one falls back to <see cref="AriaLabel"/>.</summary>
    public IReadOnlyList<string>? AriaLabels { get; set; }

    /// <summary>
    /// The spoken value of a thumb (<c>aria-valuetext</c>), from its number: say, a zoom slider that reads
    /// "Days" rather than "612". Without it, screen readers read the number.
    /// </summary>
    public Func<double, string>? AriaValueText { get; set; }

    public SliderTooltip TooltipMode { get; set; } = SliderTooltip.None;

    /// <summary>Formats the tooltip text. Defaults to the invariant number.</summary>
    public Func<double, string>? TooltipFormat { get; set; }

    public StatusColor Color { get; set; } = StatusColor.Default;

    private const string Sz = "var(--bz-slider-thumb-size, 1rem)";

    protected override Node Build()
    {
        var multi = Values is not null || DefaultValues is not null || OnValuesChange is not null;
        Signal<IReadOnlyList<double>>? controlled = null;
        Action<IReadOnlyList<double>>? onChange = null;
        IReadOnlyList<double>? defaults;
        int thumbCount;

        if (multi)
        {
            controlled = Values;
            onChange = OnValuesChange;
            defaults = DefaultValues is { Count: > 0 } dv ? dv : null;
            thumbCount = (Values?.Peek() ?? DefaultValues)?.Count ?? 1;
        }
        else
        {
            defaults = DefaultValue is { } d ? [d] : null;
            thumbCount = 1;
            if (Value is { } single)
            {
                // The base keeps a list; mirror the caller's number into one, and back on change.
                var list = new Signal<IReadOnlyList<double>>([single.Peek()]);
                controlled = list;
                _ = new Effect(() =>
                {
                    var v = single.Value;
                    if (list.Peek() is not [var current] || current != v)
                    {
                        list.Value = [v];
                    }
                });
            }

            var onValue = OnValueChange;
            var target = Value;
            onChange = values =>
            {
                if (values.Count == 0)
                {
                    return;
                }

                if (target is not null)
                {
                    target.Value = values[0];
                }

                onValue?.Invoke(values[0]);
            };
        }

        var vertical = Orientation == Orientation.Vertical;
        var thumbStyle = vertical
            ? "position:absolute;left:50%;inset-block-end:calc(var(--bz-slider-thumb-fraction) * (100% - " + Sz + "));transform:translateX(-50%)"
            : "position:absolute;top:50%;inset-inline-start:calc(var(--bz-slider-thumb-fraction) * (100% - " + Sz + "));transform:translateY(-50%)";
        var rangeStyle = vertical
            ? "position:absolute;inset-inline-start:0;inset-block-end:calc(var(--bz-slider-range-start) * 100%);height:calc((var(--bz-slider-range-end) - var(--bz-slider-range-start)) * 100%)"
            : "position:absolute;inset-block-start:0;inset-inline-start:calc(var(--bz-slider-range-start) * 100%);width:calc((var(--bz-slider-range-end) - var(--bz-slider-range-start)) * 100%)";
        var (ariaLabel, ariaLabels, tooltip, format) = (AriaLabel, AriaLabels, TooltipMode, TooltipFormat);
        var valueText = AriaValueText;

        Content[] Body()
        {
            var slider = valueText is null ? null : SliderContext.Current;
            var parts = new List<Content>
            {
                new BaseSliderTrack
                {
                    Attributes =
                    [
                        Attr("data-slot", "slider-track"),
                        Class("bz-slider-track relative grow overflow-hidden data-horizontal:w-full data-vertical:h-full"),
                    ],
                    ChildContent = new Slot(() => new BaseSliderRange
                    {
                        Attributes =
                        [
                            Attr("data-slot", "slider-range"),
                            Class("bz-slider-range absolute data-horizontal:h-full data-vertical:w-full"),
                            Style(rangeStyle),
                        ],
                    }.Render()),
                }.Render(),
            };

            for (var i = 0; i < thumbCount; i++)
            {
                var index = i;
                var label = ariaLabels is { } labels && index < labels.Count ? labels[index] : ariaLabel;
                parts.Add(new BaseSliderThumb
                {
                    Index = index,
                    Attributes =
                    [
                        Attr("data-slot", "slider-thumb"),
                        label is null ? Spread() : Attr("aria-label", label),
                        slider is null || valueText is null ? Spread() : Attr("aria-valuetext", () => slider.Values is { } vs && index < vs.Count ? valueText(vs[index]) : null),
                        Class("bz-slider-thumb group/slider-thumb block shrink-0 focus-visible:outline-hidden data-disabled:pointer-events-none"),
                        Style(thumbStyle),
                    ],
                    ChildContent = tooltip == SliderTooltip.None
                        ? null
                        : new Slot(() => new BzSliderThumbTooltip { Index = index, Format = format, Always = tooltip == SliderTooltip.Always }.Render()),
                }.Render());
            }

            return parts.ToArray();
        }

        return new BaseSlider
        {
            Value = controlled,
            DefaultValue = defaults,
            OnValueChange = onChange,
            OnValueCommit = OnValueCommit,
            Min = Min,
            Max = Max,
            Step = Step,
            LargeStep = LargeStep,
            MinStepsBetweenThumbs = MinStepsBetweenThumbs,
            Orientation = Orientation,
            Inverted = Inverted,
            Disabled = Disabled,
            Name = Name,
            Attributes =
            [
                Attr("data-slot", "slider"),
                Color.ToAttribute() is { } color ? Attr("data-color", color) : Spread(),
                Class("bz-slider relative flex touch-none items-center select-none data-disabled:opacity-50 data-horizontal:w-full data-vertical:h-full data-vertical:min-h-40 data-vertical:w-auto data-vertical:flex-col data-vertical:items-center"),
                Splat(Attributes),
            ],
            ChildContent = new Slot(Body),
        }.Render();
    }
}

/// <summary>
/// The value bubble (with an arrow) on a slider thumb. Above the thumb when horizontal, to the
/// inline-end side when vertical. Shown on the thumb's hover/focus unless <see cref="Always"/>.
/// </summary>
public sealed class BzSliderThumbTooltip : Component
{
    public int Index { get; set; }

    public Func<double, string>? Format { get; set; }

    public bool Always { get; set; }

    protected override Node Build()
    {
        var slider = SliderContext.Current;
        var (index, format) = (Index, Format);
        var vertical = slider.Orientation == Orientation.Vertical;
        return Span(
            Attr("data-slot", "slider-tooltip"),
            Class(vertical
                ? (Always
                    ? "bz-slider-tooltip pointer-events-none absolute z-20 w-max rounded-md bg-primary px-2 py-1 text-xs font-medium text-primary-foreground tabular-nums shadow-md transition-opacity start-full top-1/2 ms-2 -translate-y-1/2 opacity-100"
                    : "bz-slider-tooltip pointer-events-none absolute z-20 w-max rounded-md bg-primary px-2 py-1 text-xs font-medium text-primary-foreground tabular-nums shadow-md transition-opacity start-full top-1/2 ms-2 -translate-y-1/2 opacity-0 group-hover/slider-thumb:opacity-100 group-focus/slider-thumb:opacity-100")
                : (Always
                    ? "bz-slider-tooltip pointer-events-none absolute z-20 w-max rounded-md bg-primary px-2 py-1 text-xs font-medium text-primary-foreground tabular-nums shadow-md transition-opacity bottom-full left-1/2 mb-2 -translate-x-1/2 opacity-100"
                    : "bz-slider-tooltip pointer-events-none absolute z-20 w-max rounded-md bg-primary px-2 py-1 text-xs font-medium text-primary-foreground tabular-nums shadow-md transition-opacity bottom-full left-1/2 mb-2 -translate-x-1/2 opacity-0 group-hover/slider-thumb:opacity-100 group-focus/slider-thumb:opacity-100")),
            Text(() =>
            {
                var value = slider.ValueAt(index);
                return format is not null ? format(value) : value.ToString(CultureInfo.InvariantCulture);
            }),
            Span(
                Attr("data-slot", "slider-tooltip-arrow"),
                Class(vertical
                    ? "bz-slider-tooltip-arrow absolute size-2 rotate-45 rounded-[2px] bg-primary -start-1 top-1/2 -translate-y-1/2"
                    : "bz-slider-tooltip-arrow absolute size-2 rotate-45 rounded-[2px] bg-primary -bottom-1 left-1/2 -translate-x-1/2")));
    }
}
