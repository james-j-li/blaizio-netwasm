// Port of Blaizio.Base/Components/ColorArea/*.
// Left out: @bind-Value plumbing (here Value / DefaultValue / OnValueChange). The thumb's position
// custom properties and style merge with a caller's own style.
using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// A position on a <see cref="BaseColorArea"/>: fractions in <c>[0, 1]</c>, <see cref="X"/> from the
/// left edge and <see cref="Y"/> from the bottom, so the pair maps onto HSV saturation and value.
/// </summary>
public readonly record struct ColorAreaPoint(double X, double Y);

/// <summary>What a <see cref="BaseColorArea"/> shares with its thumb.</summary>
public sealed class ColorAreaContext
{
    internal static readonly Context<ColorAreaContext> Context = new("BlaizioNw.ColorArea");

    private readonly Controllable<ColorAreaPoint> _state;

    internal ColorAreaContext(Controllable<ColorAreaPoint> state, bool disabled) => (_state, Disabled) = (state, disabled);

    /// <summary>Horizontal fraction, 0 at the left edge (tracked).</summary>
    public double X => _state.Value.X;

    /// <summary>Vertical fraction, 0 at the bottom edge (tracked).</summary>
    public double Y => _state.Value.Y;

    public bool Disabled { get; }

    /// <summary>The color area this part is inside. Call while building.</summary>
    public static ColorAreaContext Current => Use(Context);
}

/// <summary>
/// Headless 2D color surface: owns the (X, Y) pair. Pointer drag and the keyboard live in
/// ts/colorArea.ts, which proposes a pair; this clamps it. Renders no gradient: the styled layer
/// paints the square and places the thumb from the custom properties the thumb publishes.
/// </summary>
public sealed class BaseColorArea : Component
{
    /// <summary>Controlled position. Leave unset for uncontrolled.</summary>
    public Signal<ColorAreaPoint>? Value { get; set; }

    /// <summary>Initial position when uncontrolled. Defaults to <c>(0, 0)</c>.</summary>
    public ColorAreaPoint DefaultValue { get; set; }

    /// <summary>Called with the new pair as the thumb moves.</summary>
    public Action<ColorAreaPoint>? OnValueChange { get; set; }

    /// <summary>Called once an interaction settles (pointer release, a key press).</summary>
    public Action<ColorAreaPoint>? OnValueCommit { get; set; }

    public bool Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<ColorAreaPoint>(Value, DefaultValue, OnValueChange);
        var disabled = Disabled;
        var onCommit = OnValueCommit;
        Provide(ColorAreaContext.Context, new ColorAreaContext(state, disabled));
        var dir = BaseDirectionProvider.Current;
        var scripts = BzScripts.Current;

        var root = Div(
            Attr("data-bz-color-area", ""),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            disabled ? Attr("data-disabled", "") : Spread(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("colorArea", "createColorArea", new BzArgs()
            .Element(root)
            .Ref(new BzCallbacks((method, args) =>
            {
                if (disabled)
                {
                    return;
                }

                if (method == "OnInput")
                {
                    state.Set(Clamp(args[0].AsNumber(), args[1].AsNumber()));
                }
                else if (method == "OnCommit")
                {
                    onCommit?.Invoke(state.Signal.Peek());
                }
            }))));
        OnCleanup(() => handle?.Dispose());
        return root;
    }

    internal static ColorAreaPoint Clamp(double x, double y) =>
        new(Math.Min(1, Math.Max(0, x)), Math.Min(1, Math.Max(0, y)));
}

/// <summary>
/// The handle of a color surface: a 2D slider, <c>role="slider"</c> with <c>aria-valuetext</c> naming
/// both axes (there is no 2D slider role). Publishes <c>--bz-color-area-x</c> (0..1 from the left) and
/// <c>--bz-color-area-y</c> (0..1 from the top, flipped so a style can use it in <c>top:</c>), and
/// <c>data-x</c> / <c>data-y</c>, which the script steps from.
/// </summary>
public sealed class BaseColorAreaThumb : Component
{
    /// <summary>Accessible name for the surface.</summary>
    public string AriaLabel { get; set; } = "Color";

    /// <summary>Spoken name of the X axis in the valuetext.</summary>
    public string XAxisLabel { get; set; } = "Saturation";

    /// <summary>Spoken name of the Y axis in the valuetext.</summary>
    public string YAxisLabel { get; set; } = "Brightness";

    public Slot? ChildContent { get; set; }

    /// <summary>Render onto your own element instead of a <c>&lt;span&gt;</c>.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    internal static string Fmt(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    internal static string Percent(double value) => Math.Round(value * 100).ToString(CultureInfo.InvariantCulture);

    protected override Node Build()
    {
        var area = ColorAreaContext.Current;
        var (xLabel, yLabel) = (XAxisLabel, YAxisLabel);
        Content[] attrs =
        [
            Attr("role", "slider"),
            Attr("data-bz-color-area-thumb", ""),
            Attr("data-x", () => Fmt(area.X)),
            Attr("data-y", () => Fmt(area.Y)),
            Attr("aria-label", AriaLabel),
            Attr("aria-valuemin", "0"),
            Attr("aria-valuemax", "100"),
            Attr("aria-valuenow", () => Percent(area.Y)),
            Attr("aria-valuetext", () => $"{xLabel} {Percent(area.X)}%, {yLabel} {Percent(area.Y)}%"),
            area.Disabled ? Spread(Attr("data-disabled", ""), Attr("aria-disabled", "true")) : Attr("tabindex", "0"),
            // One splat, so the position and a caller's own style are joined rather than replaced.
            Splat([Style(() => $"--bz-color-area-x:{Fmt(area.X)};--bz-color-area-y:{Fmt(1 - area.Y)}"), Splat(Attributes)]),
        ];
        return Primitive.Render("span", attrs, ChildContent, RenderAs);
    }
}
