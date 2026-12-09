// Port of Blaizio's Slider (BaseSlider, BaseSliderTrack, BaseSliderRange, BaseSliderThumb). Pointer
// drag and keys are ts/slider.ts, which proposes a value; C# snaps, clamps and keeps the thumbs apart.
// Left out: the Blazor-only RequiresInteractivity diagnostics.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseSlider"/> shares with its track, range and thumbs: the thumb values, the
/// domain and step, the axis and the disabled/inverted flags. Fractions are computed here, so every
/// part agrees on the mapping.
/// </summary>
public sealed class SliderContext
{
    internal static readonly Context<SliderContext> Context = new("BlaizioNw.Slider");

    private readonly Func<bool> _disabled;

    internal SliderContext(Controllable<IReadOnlyList<double>> state, double min, double max, double step, Orientation orientation, Func<bool> disabled, bool inverted)
    {
        State = state;
        Min = min;
        Max = max;
        Step = step;
        Orientation = orientation;
        _disabled = disabled;
        Inverted = inverted;
    }

    public Controllable<IReadOnlyList<double>> State { get; }

    /// <summary>The value of each thumb, in thumb order (tracked).</summary>
    public IReadOnlyList<double> Values => State.Value;

    public double Min { get; }

    public double Max { get; }

    public double Step { get; }

    public Orientation Orientation { get; }

    /// <summary>Whether the slider is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    public bool Inverted { get; }

    private double Span => Max > Min ? Max - Min : 1;

    /// <summary>The value of thumb <paramref name="index"/> (tracked); <see cref="Min"/> when there is none.</summary>
    public double ValueAt(int index)
    {
        var values = Values;
        return index >= 0 && index < values.Count ? values[index] : Min;
    }

    /// <summary>The position (0..1 from the start side) of a value, adjusted for <see cref="Inverted"/>.</summary>
    public double FractionForValue(double value)
    {
        var fraction = Math.Max(0, Math.Min(1, (value - Min) / Span));
        return Inverted ? 1 - fraction : fraction;
    }

    /// <summary>
    /// The filled span as (start, end) fractions from the start side: from the origin to a single
    /// thumb (flipped when inverted), or between the extreme thumbs.
    /// </summary>
    public (double Start, double End) RangeFractions()
    {
        var values = Values;
        if (values.Count == 0)
        {
            return (0, 0);
        }

        if (values.Count == 1)
        {
            var f = FractionForValue(values[0]);
            return Inverted ? (f, 1) : (0, f);
        }

        var fractions = values.Select(FractionForValue).ToArray();
        return (fractions.Min(), fractions.Max());
    }

    internal static string Fmt(double value) => value.ToString(CultureInfo.InvariantCulture);

    public static SliderContext Current => Use(Context);
}

/// <summary>
/// The slider root: owns the thumb values and the domain, and wires pointer drag and keys
/// (ts/slider.ts reads min, max, step, orientation and inversion live from this element's data
/// attributes).
/// </summary>
public sealed class BaseSlider : Component
{
    /// <summary>Controlled thumb values, one per thumb.</summary>
    public Signal<IReadOnlyList<double>>? Value { get; set; }

    /// <summary>Initial values when uncontrolled. Defaults to one thumb at <see cref="Min"/>.</summary>
    public IReadOnlyList<double>? DefaultValue { get; set; }

    /// <summary>Called with the new values as thumbs move.</summary>
    public Action<IReadOnlyList<double>>? OnValueChange { get; set; }

    /// <summary>Called once an interaction settles (pointer release, key press).</summary>
    public Action<IReadOnlyList<double>>? OnValueCommit { get; set; }

    public double Min { get; set; }

    public double Max { get; set; } = 100;

    public double Step { get; set; } = 1;

    /// <summary>What PageUp and PageDown (and Shift with an arrow) move by. Defaults to ten <see cref="Step"/>s.</summary>
    public double? LargeStep { get; set; }

    /// <summary>Steps to keep between adjacent thumbs.</summary>
    public int MinStepsBetweenThumbs { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>Values increase toward the start side instead of the end.</summary>
    public bool Inverted { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The form field name: hidden inputs post one value per thumb (invariant culture).</summary>
    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var step = Step > 0 ? Step : 1;
        var (min, max, gapSteps) = (Min, Max, MinStepsBetweenThumbs);
        var disabled = Disabled;
        var state = new Controllable<IReadOnlyList<double>>(
            Value,
            DefaultValue is { Count: > 0 } d ? d : [min],
            OnValueChange);
        var context = new SliderContext(state, min, max, step, Orientation, () => disabled.Value, Inverted);
        Provide(SliderContext.Context, context);
        var onCommit = OnValueCommit;
        var decimals = Math.Max(DecimalsOf(step), DecimalsOf(min));

        double Snap(double value)
        {
            var steps = Math.Round((value - min) / step, MidpointRounding.AwayFromZero);
            var snapped = Math.Max(min, Math.Min(max, min + steps * step));
            // Kill binary-float drift; the grid starts at Min, so its points carry Min's decimals too.
            return Math.Round(snapped, decimals);
        }

        void OnInput(int index, double proposed)
        {
            if (disabled.Value)
            {
                return;
            }

            var current = state.Signal.Peek();
            if (index < 0 || index >= current.Count)
            {
                return;
            }

            var snapped = Snap(proposed);
            var gap = gapSteps * step;
            var lower = index > 0 ? current[index - 1] + gap : min;
            var upper = index < current.Count - 1 ? current[index + 1] - gap : max;
            var resolved = lower <= upper ? Math.Max(lower, Math.Min(upper, snapped)) : snapped;
            if (resolved == current[index])
            {
                return;
            }

            var next = current.ToArray();
            next[index] = resolved;
            state.Set(next);
        }

        var scripts = BzScripts.Current;
        BzScripts.Preload(["slider"]);
        var root = Span(
            Attr("data-bz-slider", ""),
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("data-min", SliderContext.Fmt(min)),
            Attr("data-max", SliderContext.Fmt(max)),
            Attr("data-step", SliderContext.Fmt(step)),
            Attr("data-large-step", SliderContext.Fmt(LargeStep is > 0 and var large ? large : step * 10)),
            BaseDirectionProvider.Current is { } dir ? Attr("dir", dir.ToAttribute()) : Spread(),
            Inverted ? Attr("data-inverted", "") : Spread(),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("slider", "createSlider", new BzArgs()
            .Element(root)
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method == "OnInput")
                {
                    OnInput(args[0].AsInt(), args[1].AsNumber());
                }
                else if (method == "OnCommit" && !disabled.Value)
                {
                    onCommit?.Invoke(state.Signal.Peek());
                }
            }))));
        OnCleanup(() => handle?.Dispose());

        if (Name is null)
        {
            return root;
        }

        var name = Name;
        return Contents.Of([], new Slot(() => new Content[]
        {
            root,
            HiddenInputs.Render(name, () => state.Value.Select(SliderContext.Fmt).ToArray(), () => disabled.Value),
        }));
    }

    private static int DecimalsOf(double value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        var dot = text.IndexOf('.');
        return dot < 0 || text.Contains("E") ? 0 : Math.Min(text.Length - dot - 1, 15);
    }
}

/// <summary>The rail the range fills; the script measures it to map a pointer to a value.</summary>
public sealed class BaseSliderTrack : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var slider = SliderContext.Current;
        return Span(
            Attr("data-bz-slider-track", ""),
            Attr("data-orientation", slider.Orientation.ToAttribute()),
            Attr("data-disabled", () => slider.Disabled ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The filled part of the track. Publishes <c>--bz-slider-range-start</c> / <c>--bz-slider-range-end</c>
/// (fractions from the start side) for the styles to turn into an offset and a length.
/// </summary>
public sealed class BaseSliderRange : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var slider = SliderContext.Current;
        return Span(
            Attr("data-bz-slider-range", ""),
            Attr("data-orientation", slider.Orientation.ToAttribute()),
            Attr("data-disabled", () => slider.Disabled ? "" : null),
            // In the splat, so a caller's style is joined with it rather than replacing it.
            Splat([
                Style(() =>
                {
                    var (start, end) = slider.RangeFractions();
                    return "--bz-slider-range-start:" + SliderContext.Fmt(start) + ";--bz-slider-range-end:" + SliderContext.Fmt(end);
                }),
                Splat(Attributes),
            ]),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// A draggable handle: <c>role="slider"</c> with <c>aria-valuemin/max/now</c> and
/// <c>aria-orientation</c>, tabbable unless disabled. Publishes <c>--bz-slider-thumb-fraction</c>.
/// </summary>
public sealed class BaseSliderThumb : Component
{
    /// <summary>This thumb's position in the value list.</summary>
    public int Index { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var slider = SliderContext.Current;
        var index = Index;
        var orientation = slider.Orientation.ToAttribute();
        return Span(
            Attr("role", "slider"),
            Attr("data-bz-slider-thumb", ""),
            Attr("data-bz-slider-index", index.ToString(CultureInfo.InvariantCulture)),
            Attr("data-orientation", orientation),
            Attr("aria-valuemin", SliderContext.Fmt(slider.Min)),
            Attr("aria-valuemax", SliderContext.Fmt(slider.Max)),
            Attr("aria-valuenow", () => SliderContext.Fmt(slider.ValueAt(index))),
            Attr("aria-orientation", orientation),
            Attr("data-disabled", () => slider.Disabled ? "" : null),
            Attr("aria-disabled", () => slider.Disabled ? "true" : null),
            // A disabled thumb is left out of the tab sequence.
            Attr("tabindex", () => slider.Disabled ? null : "0"),
            Splat([
                Style(() => "--bz-slider-thumb-fraction:" + SliderContext.Fmt(slider.FractionForValue(slider.ValueAt(index)))),
                Splat(Attributes),
            ]),
            ChildContent is null ? Spread() : ChildContent);
    }
}
