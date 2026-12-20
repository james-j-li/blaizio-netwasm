// Port of Blaizio.Ui/Components/ColorPicker (BzColorPicker and its parts; the color model is in
// ColorModel.cs).
// The Image surface (BzColorImage, ImageFillValue, ShowImage / Image / ImageExport) is in
// BzColorImage.cs and ImageFillValue.cs. The
// @bind-* plumbing becomes Value / DefaultValue / OnValueChange (and the same for Format, Mode,
// Gradient and SavedColors). Upstream reports a surface change the picker made by itself after the
// render; here OnModeChange hears of it when it happens.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>A color as the picker holds it: hue in degrees (0-360), saturation, value and alpha in 0-1.</summary>
public readonly record struct Hsva(double H, double S, double V, double A);

/// <summary>
/// What a <see cref="BzColorPicker"/> shares with its parts (area, sliders, input, swatches,
/// palette, preview, eye dropper, gradient bar): the HSVA model, the format, the gradient being
/// edited, and the methods the parts write changes through. Every read is tracked.
/// </summary>
public sealed class ColorPickerContext
{
    internal static readonly Context<ColorPickerContext> Key = new("BlaizioNw.Ui.ColorPicker");

    private readonly Signal<Hsva> _hsva;
    private readonly Controllable<string> _value;
    private readonly Controllable<ColorFormat> _format;
    private readonly Controllable<ColorPickerMode> _mode;
    private readonly Controllable<GradientValue?> _gradient;
    private readonly Controllable<ImageFillValue> _image;
    private readonly Controllable<IReadOnlyList<string>> _saved;
    private readonly Signal<int> _stop = new(0);
    private readonly Action<string>? _onCommit;

    // The last oklch()/oklab() text this picker was handed (or that was typed into it), with the HSVA
    // it parsed to. Those formats reach outside sRGB and carry more precision than the model, so
    // while the model still sits where that text put it the picker hands the text back untouched.
    private readonly Signal<Exact?> _exact = new(null);

    // The Value the picker last wrote or read: a Value that differs came from outside.
    private string? _applied;

    // The gradient the picker last wrote or read: another one was handed in from outside.
    private GradientValue? _appliedGradient;

    // The image fill the picker last wrote or read, the same way.
    private ImageFillValue? _appliedImage;

    private sealed record Exact(string Text, ColorFormat Format, Hsva Hsva);

    internal ColorPickerContext(
        Controllable<string> value,
        Controllable<ColorFormat> format,
        Controllable<ColorPickerMode> mode,
        Controllable<GradientValue?> gradient,
        Controllable<ImageFillValue> image,
        Controllable<IReadOnlyList<string>> saved,
        IReadOnlyList<ColorPickerMode> enabledModes,
        bool disabled,
        bool showAlpha,
        bool valueIsControlled,
        Action<string>? onCommit)
    {
        (_value, _format, _mode, _gradient, _image, _saved) = (value, format, mode, gradient, image, saved);
        (EnabledModes, Disabled, ShowAlpha, _onCommit) = (enabledModes, disabled, showAlpha, onCommit);
        _hsva = new Signal<Hsva>(default);

        // The surface follows the shape of the content: a gradient handed in as a model, then the
        // Value string, which has the final say unless it is only the picker's own default.
        var handedIn = false;
        if (gradient.Signal.Peek() is { } g)
        {
            _appliedGradient = g;
            _mode.Set(ColorPickerMode.Gradient);
            LoadStopColor();
            handedIn = true;
        }

        // Same for an image fill handed in as a model.
        if (image.Signal.Peek() is { } picture && !ReferenceEquals(picture, ImageFillValue.Empty))
        {
            _appliedImage = picture;
            if (picture.HasImage)
            {
                _mode.Set(ColorPickerMode.Image);
                handedIn = true;
            }
        }

        ReadValue(value.Signal.Peek(), skipColor: handedIn && !valueIsControlled);
    }

    /// <summary>The part this context is provided to. Call while building.</summary>
    public static ColorPickerContext Current => Use(Key);

    public double H => _hsva.Value.H;

    public double S => _hsva.Value.S;

    public double V => _hsva.Value.V;

    public double A => _hsva.Value.A;

    public Hsva Hsva => _hsva.Value;

    public ColorFormat Format => _format.Value;

    public bool Disabled { get; }

    public bool ShowAlpha { get; }

    /// <summary>The surfaces on offer, in tab order. Never empty.</summary>
    public IReadOnlyList<ColorPickerMode> EnabledModes { get; }

    /// <summary>The surface being edited; one that is turned off cannot stay selected.</summary>
    public ColorPickerMode Mode => EnabledModes.Contains(_mode.Value) ? _mode.Value : EnabledModes[0];

    /// <summary>The gradient being edited, or null until the picker enters gradient mode.</summary>
    public GradientValue? Gradient => _gradient.Value;

    /// <summary>The image fill being edited: empty until a picture is chosen.</summary>
    public ImageFillValue Image => _image.Value;

    /// <summary>Which gradient stop the color parts are editing.</summary>
    public int StopIndex => _stop.Value;

    public IReadOnlyList<string> Saved => _saved.Value;

    /// <summary>The effective alpha: opaque when the picker has no alpha surface.</summary>
    public double EffectiveA => ShowAlpha ? A : 1;

    /// <summary>The pure hue at full chroma (<c>#rrggbb</c>).</summary>
    public string HueHex => ColorMath.Format(H, 1, 1, 1, ColorFormat.Hex);

    /// <summary>The current color ignoring alpha (<c>#rrggbb</c>).</summary>
    public string SolidHex => ColorMath.Format(H, S, V, 1, ColorFormat.Hex);

    /// <summary>The current color including alpha, as a CSS paint.</summary>
    public string Css => ColorMath.Format(H, S, V, EffectiveA, ColorFormat.Rgb);

    /// <summary>The current color in the picker's format (in gradient mode, the selected stop).</summary>
    public string Serialized => Serialize(Format);

    /// <summary>The current color in one format, an untouched oklch()/oklab() value kept as authored.</summary>
    public string Serialize(ColorFormat format) => Serialize(H, S, V, EffectiveA, format);

    /// <summary>The color in <paramref name="format"/>: the remembered source text while the model still holds it.</summary>
    public string Serialize(double h, double s, double v, double a, ColorFormat format) =>
        SerializeWith(_exact.Value, new Hsva(h, s, v, a), format);

    private static string SerializeWith(Exact? exact, Hsva hsva, ColorFormat format) =>
        exact is not null && exact.Format == format && Near(exact.Hsva, hsva)
            ? exact.Text
            : ColorMath.Format(hsva.H, hsva.S, hsva.V, hsva.A, format);

    // The same readings without subscribing whoever calls: the write methods use these, so a
    // write made from inside an effect does not make that effect depend on the picker.
    private ColorPickerMode PeekMode() =>
        EnabledModes.Contains(_mode.Signal.Peek()) ? _mode.Signal.Peek() : EnabledModes[0];

    private string PeekSerialized(ColorFormat? format = null)
    {
        var x = _hsva.Peek();
        return SerializeWith(_exact.Peek(), new Hsva(x.H, x.S, x.V, ShowAlpha ? x.A : 1), format ?? _format.Signal.Peek());
    }

    private string PeekPaint() =>
        PeekMode() == ColorPickerMode.Gradient && _gradient.Signal.Peek() is { } g ? g.ToCss()
        : PeekMode() == ColorPickerMode.Image && _image.Signal.Peek() is { HasImage: true } picture ? picture.ToCss()
        : PeekSerialized();

    /// <summary>What Value carries: the CSS paint on the gradient and image surfaces, the color string on Solid.</summary>
    public string Paint =>
        Mode == ColorPickerMode.Gradient && Gradient is { } g ? g.ToCss()
        : Mode == ColorPickerMode.Image && Image is { HasImage: true } picture ? picture.ToCss()
        : Serialized;

    // ---- reading what came from outside -------------------------------------------------------

    /// <summary>A Value the picker did not write: re-read it, as a gradient or a color.</summary>
    internal void ReadValue(string? text, bool skipColor = false)
    {
        if (text == _applied)
        {
            return;
        }

        if (ImageFillValue.TryParse(text, out var picture))
        {
            // Adjustments do not survive a paint string: keep the ones already in hand.
            var next = _image.Signal.Peek() with { Src = picture.Src, Fit = picture.Fit };
            _appliedImage = next;
            _image.Set(next);
            _mode.Set(ColorPickerMode.Image);
            _applied = text;
        }
        else if (GradientValue.TryParse(text, out var parsed))
        {
            _appliedGradient = parsed;
            _gradient.Set(parsed);
            _mode.Set(ColorPickerMode.Gradient);
            ClampStop();
            LoadStopColor();
            _applied = text;
        }
        else if (skipColor)
        {
            // The color the picker starts from by itself is not content to weigh against a
            // gradient handed in at the same time.
            _applied = text;
        }
        else if (ColorMath.TryParse(text, out var h, out var s, out var v, out var a))
        {
            _hsva.Value = new Hsva(h, s, v, a);
            RememberExact(text);
            if (_mode.Signal.Peek() == ColorPickerMode.Gradient)
            {
                _mode.Set(ColorPickerMode.Solid);
            }

            _applied = text;
        }
    }

    /// <summary>An image fill handed in as a model (not one the picker wrote).</summary>
    internal void ReadImage(ImageFillValue? image)
    {
        if (image is null || ReferenceEquals(image, _appliedImage))
        {
            return;
        }

        _appliedImage = image;
        if (image.HasImage)
        {
            _mode.Set(ColorPickerMode.Image);
            var paint = image.ToCss();
            _applied = paint;
            _value.Set(paint);
        }
    }

    /// <summary>A gradient handed in as a model (not one the picker wrote).</summary>
    internal void ReadGradient(GradientValue? gradient)
    {
        if (gradient is null || ReferenceEquals(gradient, _appliedGradient))
        {
            return;
        }

        _appliedGradient = gradient;
        _mode.Set(ColorPickerMode.Gradient);
        ClampStop();
        LoadStopColor();
    }

    // ---- what the parts call --------------------------------------------------------------------

    /// <summary>
    /// Writes a new HSVA model; Value re-serializes. <paramref name="exact"/> is the text the model
    /// came from when a part has one (a typed oklch() value); any other write forgets it.
    /// </summary>
    public void Set(double h, double s, double v, double a, string? exact = null)
    {
        if (Disabled)
        {
            return;
        }

        // 360 is the end of the hue slider, not 0: wrapping it would throw the thumb back to the start.
        h = h >= 360 ? 360 : ((h % 360) + 360) % 360;
        _hsva.Value = new Hsva(h, Clamp01(s), Clamp01(v), Clamp01(a));
        RememberExact(exact);

        // In gradient mode the color parts edit one stop.
        if (Mode == ColorPickerMode.Gradient && _gradient.Signal.Peek() is { } gradient)
        {
            WriteGradient(gradient.WithStopColor(_stop.Peek(), PeekSerialized()));
        }

        Emit();
    }

    /// <summary>Switch surfaces. One that is turned off is ignored.</summary>
    public void SetMode(ColorPickerMode mode)
    {
        if (Disabled || mode == PeekMode() || !EnabledModes.Contains(mode))
        {
            return;
        }

        _mode.Set(mode);
        if (mode == ColorPickerMode.Gradient)
        {
            // Entering gradient mode seeds a ramp from the color that was on screen.
            if (_gradient.Signal.Peek() is null)
            {
                WriteGradient(GradientValue.FromColor(PeekSerialized()));
            }

            _stop.Value = 0;
            LoadStopColor();
        }

        Emit();
        Commit();
    }

    /// <summary>Writes a new image fill (the image surface calls this); Value re-emits its paint.</summary>
    public void SetImage(ImageFillValue image)
    {
        if (Disabled)
        {
            return;
        }

        _appliedImage = image;
        _image.Set(image);
        Emit();
        Commit();
    }

    /// <summary>Selects the stop the color parts edit.</summary>
    public void SetStop(int index)
    {
        if (Disabled || _gradient.Signal.Peek() is not { Stops.Count: > 0 } gradient)
        {
            return;
        }

        _stop.Value = Math.Max(0, Math.Min(gradient.Stops.Count - 1, index));
        LoadStopColor();
    }

    /// <summary>Moves one stop along the ramp.</summary>
    public void MoveStop(int index, double position) => ChangeGradient(g => g.WithStopPosition(index, position));

    /// <summary>Inserts a stop at <paramref name="position"/>, colored by sampling the ramp, and selects it.</summary>
    public void AddStop(double position)
    {
        if (Disabled || _gradient.Signal.Peek() is not { } gradient)
        {
            return;
        }

        var next = gradient.WithStopAdded(position, out var index);
        _stop.Value = index;
        ChangeGradient(_ => next);
    }

    /// <summary>Removes one stop (two is the floor) and selects its neighbour.</summary>
    public void RemoveStop(int index)
    {
        if (Disabled || _gradient.Signal.Peek() is not { Stops.Count: > 2 } gradient)
        {
            return;
        }

        var next = gradient.WithStopRemoved(index);
        _stop.Value = Math.Max(0, Math.Min(next.Stops.Count - 1, index >= next.Stops.Count ? next.Stops.Count - 1 : index));
        ChangeGradient(_ => next);
    }

    public void SetGradientType(GradientType type) => ChangeGradient(g => g with { Type = type });

    public void SetGradientAngle(double angle) => ChangeGradient(g => g with { Angle = ((angle % 360) + 360) % 360 });

    /// <summary>Switches the serialization format; Value re-emits converted.</summary>
    public void SetFormat(ColorFormat format)
    {
        if (Disabled || format == _format.Signal.Peek())
        {
            return;
        }

        _format.Set(format);
        var serialized = PeekSerialized(format);
        if (PeekMode() == ColorPickerMode.Gradient && _gradient.Signal.Peek() is { } gradient)
        {
            var next = gradient.WithStopColor(_stop.Peek(), serialized);
            WriteGradient(next);
            serialized = next.ToCss();
        }

        _applied = serialized;
        _value.Set(serialized);
        Commit();
    }

    /// <summary>Raises the commit event: parts call this when their interaction settles.</summary>
    public void Commit()
    {
        if (!Disabled)
        {
            _onCommit?.Invoke(PeekPaint());
        }
    }

    /// <summary>Saves the current color into the saved panel (deduplicated).</summary>
    public void SaveCurrent()
    {
        if (Disabled)
        {
            return;
        }

        var current = PeekSerialized();
        var saved = _saved.Signal.Peek();
        if (!saved.Any(s => ColorMath.AreEqual(s, current)))
        {
            _saved.Set([.. saved, current]);
        }
    }

    /// <summary>Removes one saved color.</summary>
    public void RemoveSaved(string color)
    {
        if (!Disabled)
        {
            _saved.Set([.. _saved.Signal.Peek().Where(s => s != color)]);
        }
    }

    // ---- internals ------------------------------------------------------------------------------

    private void ChangeGradient(Func<GradientValue, GradientValue> change)
    {
        if (Disabled || _gradient.Signal.Peek() is not { } gradient)
        {
            return;
        }

        WriteGradient(change(gradient));
        ClampStop();
        LoadStopColor();
        Emit();
    }

    private void WriteGradient(GradientValue gradient)
    {
        _appliedGradient = gradient;
        _gradient.Set(gradient);
    }

    private void Emit()
    {
        var paint = PeekPaint();
        _applied = paint;
        _value.Set(paint);
    }

    // Gradient mode edits one stop at a time; the color parts always show that stop's color.
    private void LoadStopColor()
    {
        if (_gradient.Signal.Peek() is not { Stops.Count: > 0 } gradient)
        {
            return;
        }

        var index = Math.Max(0, Math.Min(gradient.Stops.Count - 1, _stop.Peek()));
        if (ColorMath.TryParse(gradient.Stops[index].Color, out var h, out var s, out var v, out var a))
        {
            _hsva.Value = new Hsva(h, s, v, a);
        }
    }

    private void ClampStop() =>
        _stop.Value = _gradient.Signal.Peek() is { Stops.Count: > 0 } g ? Math.Max(0, Math.Min(g.Stops.Count - 1, _stop.Peek())) : 0;

    // The model is stored from the text's own parse, so the two can never disagree.
    private void RememberExact(string? text)
    {
        if (ColorMath.PerceptualFormat(text) is not { } format
            || !ColorMath.TryParse(text, out var h, out var s, out var v, out var a))
        {
            _exact.Value = null;
            return;
        }

        _exact.Value = new Exact(text!, format, new Hsva(h, s, v, a));
    }

    private static bool Near(Hsva left, Hsva right) =>
        Math.Abs(left.H - right.H) < 1e-6 && Math.Abs(left.S - right.S) < 1e-6
        && Math.Abs(left.V - right.V) < 1e-6 && Math.Abs(left.A - right.A) < 1e-6;

    private static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));
}

/// <summary>
/// Styled color picker: a saturation/value area, hue (and optional alpha) sliders, a format-aware
/// input with an opacity field, a format dropdown, preset swatches, a saved panel and an optional
/// eye dropper. The picker owns the color as HSVA (so hue survives greys) and reads and writes
/// <see cref="Value"/> as a string in the active <see cref="Format"/>. Put parts in
/// <see cref="ChildContent"/> to compose your own layout; with none, the default stack renders.
/// <see cref="ShowGradient"/> adds a Gradient surface and <see cref="ShowImage"/> an Image surface,
/// whose Value is a CSS paint.
/// </summary>
public sealed class BzColorPicker : Component
{
    /// <summary>Controlled color string in the active format (on the Gradient surface, the CSS paint).</summary>
    public Signal<string>? Value { get; set; }

    /// <summary>Initial color when uncontrolled. Defaults to <c>#2563eb</c>.</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Called with the re-serialized color on every change.</summary>
    public Action<string>? OnValueChange { get; set; }

    /// <summary>Called once an interaction settles (pointer release, key press, input commit).</summary>
    public Action<string>? OnValueCommit { get; set; }

    /// <summary>Controlled format. The format dropdown changes it.</summary>
    public Signal<ColorFormat>? Format { get; set; }

    public ColorFormat DefaultFormat { get; set; } = ColorFormat.Hex;

    public Action<ColorFormat>? OnFormatChange { get; set; }

    /// <summary>Add the alpha slider (and the opacity field) and serialize transparency.</summary>
    public bool ShowAlpha { get; set; }

    /// <summary>Offer the Solid surface. Defaults to <c>true</c>.</summary>
    public bool ShowSolid { get; set; } = true;

    /// <summary>Offer the Gradient surface: the stop bar and shape controls.</summary>
    public bool ShowGradient { get; set; }

    /// <summary>Controlled surface. Follows the shape of <see cref="Value"/>.</summary>
    public Signal<ColorPickerMode>? Mode { get; set; }

    public ColorPickerMode DefaultMode { get; set; } = ColorPickerMode.Solid;

    public Action<ColorPickerMode>? OnModeChange { get; set; }

    /// <summary>The gradient being edited, as a model: shape, angle and stops.</summary>
    public Signal<GradientValue?>? Gradient { get; set; }

    public Action<GradientValue?>? OnGradientChange { get; set; }

    /// <summary>Offer the Image surface: place a picture, rotate it and grade it. Defaults to <c>false</c>.</summary>
    public bool ShowImage { get; set; }

    /// <summary>
    /// The image fill being edited: source, fit and the seven tone adjustments. Keep it to keep the
    /// grade: <see cref="Value"/> is only the paint, and the grade is a filter, a separate CSS property
    /// (<see cref="ImageFillValue.ToFilterCss"/>).
    /// </summary>
    public Signal<ImageFillValue>? Image { get; set; }

    public Action<ImageFillValue>? OnImageChange { get; set; }

    /// <summary>
    /// The Image surface's edited picture as a <c>data:</c> URL, rotation and grade baked into the
    /// pixels. Produced only when this is set (baking re-encodes the bitmap), once the edits settle.
    /// See <see cref="BzColorImage.OnExportChange"/>.
    /// </summary>
    public Action<string?>? OnImageExportChange { get; set; }

    /// <summary>Show the opacity percentage field beside the alpha slider. Defaults to <c>true</c>.</summary>
    public bool ShowOpacityInput { get; set; } = true;

    /// <summary>Frame the picker in a bordered card; turn it off inside a popover. Defaults to <c>true</c>.</summary>
    public bool Bordered { get; set; } = true;

    /// <summary>Show the text input in the default layout. Defaults to <c>true</c>.</summary>
    public bool ShowInput { get; set; } = true;

    /// <summary>Show the format dropdown next to the input.</summary>
    public bool ShowFormatPicker { get; set; }

    /// <summary>Show the current-color dot at the start of the input. Defaults to <c>true</c>.</summary>
    public bool ShowPreview { get; set; } = true;

    /// <summary>Show the native eye dropper button (desktop Chromium; hidden elsewhere).</summary>
    public bool ShowEyeDropper { get; set; }

    /// <summary>Preset colors rendered as swatches under the default layout.</summary>
    public IReadOnlyList<string>? Swatches { get; set; }

    /// <summary>Show the saved panel: save the current color, click a saved one to apply it.</summary>
    public bool ShowSaved { get; set; }

    public Signal<IReadOnlyList<string>>? SavedColors { get; set; }

    public IReadOnlyList<string>? DefaultSavedColors { get; set; }

    public Action<IReadOnlyList<string>>? OnSavedColorsChange { get; set; }

    public ColorPickerSize Size { get; set; } = ColorPickerSize.Default;

    public bool Disabled { get; set; }

    /// <summary>The resting cursor over every draggable surface (any CSS cursor). Defaults to the OS grab hand.</summary>
    public string? Cursor { get; set; }

    /// <summary>The cursor while dragging. Defaults to the OS grabbing hand.</summary>
    public string? GrabbingCursor { get; set; }

    /// <summary>A custom layout of picker parts. Omit for the default stack.</summary>
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-color-picker flex flex-col data-disabled:opacity-50";

    internal const string BorderedClasses = "bz-color-picker-bordered";

    internal static string SizeClasses(ColorPickerSize size) => size switch
    {
        ColorPickerSize.Sm => "bz-color-picker-size-sm",
        ColorPickerSize.Lg => "bz-color-picker-size-lg",
        _ => "bz-color-picker-size-md",
    };

    protected override Node Build()
    {
        var modes = new List<ColorPickerMode>();
        if (ShowSolid)
        {
            modes.Add(ColorPickerMode.Solid);
        }

        if (ShowGradient)
        {
            modes.Add(ColorPickerMode.Gradient);
        }

        if (ShowImage)
        {
            modes.Add(ColorPickerMode.Image);
        }

        if (modes.Count == 0)
        {
            modes.Add(ColorPickerMode.Solid);
        }

        var value = new Controllable<string>(Value, DefaultValue ?? "#2563eb", OnValueChange);
        var ctx = new ColorPickerContext(
            value,
            new Controllable<ColorFormat>(Format, DefaultFormat, OnFormatChange),
            new Controllable<ColorPickerMode>(Mode, DefaultMode, OnModeChange),
            new Controllable<GradientValue?>(Gradient, null, OnGradientChange),
            new Controllable<ImageFillValue>(Image, ImageFillValue.Empty, OnImageChange),
            new Controllable<IReadOnlyList<string>>(SavedColors, DefaultSavedColors ?? Array.Empty<string>(), OnSavedColorsChange),
            modes,
            Disabled,
            ShowAlpha,
            Value is not null,
            OnValueCommit);
        Provide(ColorPickerContext.Key, ctx);

        // Values set from outside: a Value string the picker did not write, a gradient model handed in.
        _ = new Effect(() =>
        {
            var text = value.Value;
            ctx.ReadValue(text);
        });
        if (Gradient is { } gradientSignal)
        {
            _ = new Effect(() =>
            {
                var g = gradientSignal.Value;
                ctx.ReadGradient(g);
            });
        }
        if (Image is { } imageSignal)
        {
            _ = new Effect(() =>
            {
                var picture = imageSignal.Value;
                ctx.ReadImage(picture);
            });
        }

        var cursors =
            (Cursor is not null ? "--bz-color-cursor-stop:" + Cursor + ";" : "") +
            (GrabbingCursor is not null ? "--bz-color-cursor-grab:" + GrabbingCursor + ";" : "");

        return Div(
            Attr("data-slot", "color-picker"),
            Attr("data-size", Size.Attribute()),
            cursors.Length > 0 ? Style(cursors) : Spread(),
            Disabled ? Attr("data-disabled", "") : Spread(),
            Primitive.Splat(Attributes, Tw.Merge(BaseClasses, SizeClasses(Size), Bordered ? BorderedClasses : null)),
            ChildContent is not null ? ChildContent : DefaultLayout(ctx));
    }

    private Content DefaultLayout(ColorPickerContext ctx)
    {
        var (showAlpha, showOpacity, showEye) = (ShowAlpha, ShowOpacityInput, ShowEyeDropper);
        var (showInput, showFormat, showPreview, swatches, showSaved) = (ShowInput, ShowFormatPicker, ShowPreview, Swatches, ShowSaved);
        var colorParts = new Func<Content[]>(() => ColorParts(ctx, showAlpha, showOpacity, showEye, showInput, showFormat, showPreview, swatches, showSaved));
        if (!ctx.EnabledModes.Contains(ColorPickerMode.Image))
        {
            return Spread(ctx.EnabledModes.Count > 1 ? new BzColorModeTabs() : Spread(), Spread(colorParts()));
        }

        // The image surface edits a picture, not a color, so the color parts stand down for it.
        var exportChange = OnImageExportChange;
        return Spread(
            ctx.EnabledModes.Count > 1 ? new BzColorModeTabs() : Spread(),
            When(() => ctx.Mode == ColorPickerMode.Image,
                () => new BzColorImage { OnExportChange = exportChange }.Render(),
                () => Div(Style("display:contents"), Attr("data-slot", "color-parts"), Spread(colorParts()))));
    }

    private static Content[] ColorParts(ColorPickerContext ctx, bool showAlpha, bool showOpacity, bool showEye, bool showInput,
        bool showFormat, bool showPreview, IReadOnlyList<string>? swatches, bool showSaved) =>
        [
            new BzColorArea(),
            When(() => ctx.Mode == ColorPickerMode.Gradient, () => Div(Style("display:contents"),
                new BzColorGradientBar(),
                new BzColorGradientType())),
            Div(Class("flex items-center gap-2.5"),
                showEye ? new BzColorEyeDropper() : Spread(),
                Div(Class("grid min-w-0 grow gap-2.5"),
                    new BzColorHueSlider(),
                    showAlpha
                        ? Div(Class("flex items-center gap-2"),
                            new BzColorAlphaSlider { Attributes = [Class("min-w-0 grow")] },
                            showOpacity ? new BzColorOpacityInput() : Spread())
                        : Spread())),
            showInput || showFormat
                ? Div(Class("flex items-center gap-1.5"),
                    showFormat ? new BzColorFormatSelect() : Spread(),
                    showInput ? new BzColorInput { ShowSwatch = showPreview, Attributes = [Class("grow")] } : Spread())
                : Spread(),
            swatches is { Count: > 0 } ? new BzColorSwatches { Colors = swatches } : Spread(),
            showSaved ? new BzColorSaved() : Spread(),
        ];
}

/// <summary>Painting helpers shared by the parts.</summary>
internal static class ColorPaint
{
    /// <summary>The transparency checkerboard, shared by the alpha track, swatches and preview.</summary>
    public const string Checkerboard = "repeating-conic-gradient(rgba(0, 0, 0, 0.15) 0% 25%, transparent 0% 50%)";

    /// <summary>A color over the checkerboard, so transparency reads at a glance.</summary>
    public static string OverChecker(string paint, int cell) =>
        "background-image:linear-gradient(" + paint + ", " + paint + "), " + Checkerboard + ";" +
        "background-size:auto, " + cell.ToString(CultureInfo.InvariantCulture) + "px " + cell.ToString(CultureInfo.InvariantCulture) + "px;background-color:#fff";

    /// <summary>A color string as an rgb() paint a browser can draw (hsb() and device-cmyk() cannot be).</summary>
    public static string Paintable(string color) =>
        ColorMath.TryParse(color, out var h, out var s, out var v, out var a) ? ColorMath.Format(h, s, v, a, ColorFormat.Rgb) : color;

    /// <summary>
    /// A signal a child component can own, kept equal to <paramref name="read"/>: the parts hand
    /// their primitives a controlled value that follows the picker.
    /// </summary>
    public static Signal<T> Mirror<T>(Func<T> read, IEqualityComparer<T>? comparer = null)
    {
        // Called while building, which is untracked: the first read subscribes nobody.
        var mirror = comparer is null ? new Signal<T>(read()) : new Signal<T>(read(), comparer);
        _ = new Effect(() =>
        {
            var next = read();
            mirror.Value = next;
        });
        return mirror;
    }

    public static readonly IEqualityComparer<IReadOnlyList<double>> Sequence = new SequenceComparer();

    private sealed class SequenceComparer : IEqualityComparer<IReadOnlyList<double>>
    {
        public bool Equals(IReadOnlyList<double>? x, IReadOnlyList<double>? y) =>
            ReferenceEquals(x, y) || (x is not null && y is not null && x.SequenceEqual(y));

        public int GetHashCode(IReadOnlyList<double> obj) => obj.Count;
    }

    // Cursors come off the picker root (Cursor / GrabbingCursor); the OS grab hands are the default.
    public const string ThumbClasses =
        "bz-color-slider-thumb block shrink-0 cursor-[var(--bz-color-cursor-stop,grab)] " +
        "active:cursor-[var(--bz-color-cursor-grab,grabbing)] focus-visible:outline-hidden " +
        "focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:ring-offset-2 " +
        "focus-visible:ring-offset-background";

    public const string SliderRootClasses =
        "bz-color-slider relative flex w-full touch-none items-center select-none data-disabled:pointer-events-none";

    public const string SliderTrackClasses = "bz-color-slider-track relative w-full grow overflow-hidden";

    public const string SliderThumbSize = "var(--bz-color-slider-thumb-size, 1rem)";
}

/// <summary>
/// The saturation/value square: the HSV gradient pair (white to the pure hue, overlaid black from
/// the bottom) over <see cref="BaseColorArea"/>, whose thumb the fraction custom properties place.
/// </summary>
public sealed class BzColorArea : Component
{
    public string AriaLabel { get; set; } = "Color";

    public string XAxisLabel { get; set; } = "Saturation";

    public string YAxisLabel { get; set; } = "Brightness";

    internal const string AreaClasses = "bz-color-area relative w-full touch-none select-none data-disabled:pointer-events-none";

    internal const string ThumbClasses =
        "bz-color-area-thumb block cursor-[var(--bz-color-cursor-stop,grab)] " +
        "active:cursor-[var(--bz-color-cursor-grab,grabbing)] focus-visible:outline-hidden " +
        "focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:ring-offset-2 " +
        "focus-visible:ring-offset-background";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var point = ColorPaint.Mirror(() => new ColorAreaPoint(ctx.S, ctx.V));
        var (label, x, y) = (AriaLabel, XAxisLabel, YAxisLabel);
        return new BaseColorArea
        {
            Value = point,
            OnValueChange = p => ctx.Set(ctx.Hsva.H, p.X, p.Y, ctx.Hsva.A),
            OnValueCommit = _ => ctx.Commit(),
            Disabled = ctx.Disabled,
            Attributes =
            [
                Attr("data-slot", "color-area"),
                Class(AreaClasses),
                Style(() => "background:linear-gradient(to top, #000, transparent), linear-gradient(to right, #fff, " + ctx.HueHex + ")"),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => new BaseColorAreaThumb
            {
                AriaLabel = label,
                XAxisLabel = x,
                YAxisLabel = y,
                Attributes =
                [
                    Attr("data-slot", "color-area-thumb"),
                    Class(ThumbClasses),
                    Style(() => "position:absolute;left:calc(var(--bz-color-area-x) * 100%);top:calc(var(--bz-color-area-y) * 100%);" +
                        "transform:translate(-50%, -50%);background:" + ctx.SolidHex),
                ],
            }),
        }.Render();
    }
}

/// <summary>
/// The hue slider: a <see cref="BaseSlider"/> over 0-360 with the rainbow on the track. Pinned LTR:
/// the spectrum is a fixed physical gradient, so the pointer mapping must not mirror.
/// </summary>
public sealed class BzColorHueSlider : Component
{
    public string AriaLabel { get; set; } = "Hue";

    internal const string HueGradient =
        "background:linear-gradient(to right, #f00, #ff0 17%, #0f0 33%, #0ff 50%, #00f 67%, #f0f 83%, #f00)";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var values = ColorPaint.Mirror<IReadOnlyList<double>>(() => [ctx.H], ColorPaint.Sequence);
        return ColorSlider.Render(ctx, values, 0, 360, 1, "hue", AriaLabel, Attributes,
            v => ctx.Set(v, ctx.Hsva.S, ctx.Hsva.V, ctx.Hsva.A),
            () => HueGradient,
            () => ColorMath.Format(ctx.H, 1, 1, 1, ColorFormat.Hex));
    }
}

/// <summary>The alpha slider: transparent to solid over a checkerboard. Pinned LTR like the hue slider.</summary>
public sealed class BzColorAlphaSlider : Component
{
    public string AriaLabel { get; set; } = "Opacity";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var values = ColorPaint.Mirror<IReadOnlyList<double>>(() => [ctx.A], ColorPaint.Sequence);
        return ColorSlider.Render(ctx, values, 0, 1, 0.01, "alpha", AriaLabel, Attributes,
            v => ctx.Set(ctx.Hsva.H, ctx.Hsva.S, ctx.Hsva.V, v),
            () => "background-image:linear-gradient(to right, transparent, " + ctx.SolidHex + "), " + ColorPaint.Checkerboard + ";" +
                "background-size:auto, 8px 8px;background-color:#fff",
            () => ctx.SolidHex);
    }
}

internal static class ColorSlider
{
    public static Node Render(
        ColorPickerContext ctx,
        Signal<IReadOnlyList<double>> values,
        double min,
        double max,
        double step,
        string kind,
        string label,
        Content[] attributes,
        Action<double> onChange,
        Func<string> trackStyle,
        Func<string> thumbFill) => new BaseSlider
        {
            Value = values,
            OnValueChange = v => onChange(v[0]),
            OnValueCommit = _ => ctx.Commit(),
            Min = min,
            Max = max,
            Step = step,
            Disabled = ctx.Disabled,
            Attributes =
            [
                Attr("data-slot", "color-slider"),
                Attr("data-color-slider", kind),
                Attr("dir", "ltr"),
                Class(ColorPaint.SliderRootClasses),
                Splat(attributes),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                new BaseSliderTrack { Attributes = [Attr("data-slot", "color-slider-track"), Class(ColorPaint.SliderTrackClasses), Style(trackStyle)] },
                new BaseSliderThumb
                {
                    Index = 0,
                    Attributes =
                    [
                        Attr("data-slot", "color-slider-thumb"),
                        Attr("aria-label", label),
                        Class(ColorPaint.ThumbClasses),
                        Style(() => "position:absolute;top:50%;left:calc(var(--bz-slider-thumb-fraction) * (100% - " + ColorPaint.SliderThumbSize + "));" +
                            "transform:translateY(-50%);background:" + thumbFill()),
                    ],
                },
            }),
        }.Render();
}

/// <summary>The opacity percentage field beside the alpha slider: a compact <see cref="BzInputNumber{TValue}"/>, 0-100.</summary>
public sealed class BzColorOpacityInput : Component
{
    public string AriaLabel { get; set; } = "Opacity percentage";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var percent = ColorPaint.Mirror<double?>(() => Math.Round(ctx.EffectiveA * 100));
        return new BzInputNumber<double?>
        {
            Value = percent,
            OnValueChange = value =>
            {
                if (value is { } p)
                {
                    ctx.Set(ctx.Hsva.H, ctx.Hsva.S, ctx.Hsva.V, Math.Max(0, Math.Min(100, p)) / 100.0);
                    ctx.Commit();
                }
            },
            Min = 0,
            Max = 100,
            Step = 1,
            LargeStep = 10,
            Format = "0'%'",
            Culture = CultureInfo.InvariantCulture,
            Buttons = false,
            Disabled = ctx.Disabled,
            Label = AriaLabel,
            FieldClass = "px-1! text-center! font-mono text-xs!",
            Attributes = [Class("w-13! h-7! shrink-0"), Attr("data-slot", "color-opacity"), Splat(Attributes)],
        }.Render();
    }
}

/// <summary>
/// The color input group: an optional swatch dot and either one free-text field (hex, or with
/// <see cref="Channels"/> off) or a field per channel (329° | 86% | 70%). The text field accepts any
/// parseable color on change (blur / Enter) and converts it; an invalid entry is dropped.
/// </summary>
public sealed class BzColorInput : Component
{
    /// <summary>Show the value in this format instead of the picker's.</summary>
    public ColorFormat? Format { get; set; }

    /// <summary>Show the current-color dot at the start of the group.</summary>
    public bool ShowSwatch { get; set; }

    /// <summary>Per-channel fields for non-hex formats. Defaults to <c>true</c>.</summary>
    public bool Channels { get; set; } = true;

    public string AriaLabel { get; set; } = "Color value";

    internal const string GroupClasses =
        "bz-color-input-group flex min-w-0 items-stretch overflow-hidden " +
        "transition-[color,box-shadow] focus-within:border-ring focus-within:ring-2 focus-within:ring-ring/50 " +
        "has-disabled:pointer-events-none has-disabled:opacity-50";

    internal const string TextClasses =
        "bz-color-input h-full w-full min-w-0 grow bg-transparent font-mono outline-none placeholder:text-muted-foreground";

    internal const string HexTextClasses =
        "bz-color-input h-full w-full min-w-0 grow bg-transparent font-mono outline-none placeholder:text-muted-foreground uppercase";

    internal const string ChannelClasses =
        "h-full! min-w-0 flex-1 rounded-none! border-0! bg-transparent! shadow-none! focus-within:ring-0!";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var (fixedFormat, channels, label) = (Format, Channels, AriaLabel);
        ColorFormat Effective() => fixedFormat ?? ctx.Format;

        Node Body(ColorFormat format)
        {
            if (!channels || format == ColorFormat.Hex)
            {
                return Input(
                    Html.Value(() => ctx.Serialize(format)),
                    OnChange(e =>
                    {
                        var typed = e.Value;
                        if (ColorMath.TryParse(typed, out var h, out var s, out var v, out var a))
                        {
                            ctx.Set(h, s, v, ctx.ShowAlpha ? a : ctx.Hsva.A, typed);
                            ctx.Commit();
                        }
                    }),
                    Type("text"),
                    Attr("spellcheck", "false"),
                    Attr("autocomplete", "off"),
                    Attr("autocorrect", "off"),
                    Attr("autocapitalize", "off"),
                    ctx.Disabled ? Attr("disabled", "") : Spread(),
                    Attr("aria-label", label),
                    Attr("data-slot", "color-input"),
                    Class(format == ColorFormat.Hex ? HexTextClasses : TextClasses));
            }

            var labels = ColorChannels.Labels(format);
            var fields = new Content[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                var index = i;
                var spec = ColorChannels.Spec(format, index);
                var number = ColorPaint.Mirror<double?>(() => ColorChannels.Number(ColorChannels.Raw(ctx, format)[index]));
                fields[i] = new BzInputNumber<double?>
                {
                    Value = number,
                    OnValueChange = value =>
                    {
                        if (value is { } next && ColorChannels.Rebuild(ctx, format, index, next) is { } rebuilt
                            && ColorMath.TryParse(rebuilt, out var h, out var s, out var v, out _))
                        {
                            // The rebuilt text travels with the write: on oklch / oklab it holds
                            // precision (and out-of-gamut reach) the HSV model cannot.
                            ctx.Set(h, s, v, ctx.Hsva.A, rebuilt);
                            ctx.Commit();
                        }
                    },
                    Min = spec.Min,
                    Max = spec.Max,
                    Step = spec.Step,
                    LargeStep = spec.Step * 10,
                    Format = spec.Format,
                    Culture = CultureInfo.InvariantCulture,
                    Buttons = false,
                    Disabled = ctx.Disabled,
                    Label = labels[index],
                    FieldClass = "px-1! text-center! font-mono",
                    Attributes = [Class(ChannelClasses), Attr("data-slot", "color-channel")],
                };
            }

            return Div(Class("divide-input flex min-w-0 grow items-stretch divide-x"), Spread(fields));
        }

        return Div(
            Attr("data-slot", "color-input-group"),
            Primitive.Splat(Attributes, GroupClasses),
            ShowSwatch
                ? Span(Class("flex items-center ps-2"), Attr("aria-hidden", "true"),
                    Span(Class("size-4 shrink-0 rounded-full border border-black/10"), Style(() => ColorPaint.OverChecker(ctx.Css, 6))))
                : Spread(),
            // A different format is a different set of fields: rebuilt, keyed by the format.
            Each(() => new[] { Effective() }, f => f, Body));
    }
}

/// <summary>The per-channel plumbing of <see cref="BzColorInput"/>. Pure, so it is tested directly.</summary>
internal static class ColorChannels
{
    internal readonly record struct ChannelSpec(double Min, double Max, double Step, string Format);

    public static string[] Labels(ColorFormat format) => format switch
    {
        ColorFormat.Rgb or ColorFormat.Rgba => ["Red", "Green", "Blue"],
        ColorFormat.Hsl or ColorFormat.Hsla => ["Hue", "Saturation", "Lightness"],
        ColorFormat.Hsb => ["Hue", "Saturation", "Brightness"],
        ColorFormat.Hwb => ["Hue", "Whiteness", "Blackness"],
        ColorFormat.Cmyk => ["Cyan", "Magenta", "Yellow", "Black"],
        ColorFormat.Oklch => ["Lightness", "Chroma", "Hue"],
        _ => ["Lightness", "A axis", "B axis"],
    };

    // Degrees and percents step by 1 and read as integers with their suffix (quoted, so '%' does
    // not multiply by 100); the perceptual magnitudes step finely and keep decimals.
    public static ChannelSpec Spec(ColorFormat format, int index) => format switch
    {
        ColorFormat.Rgb or ColorFormat.Rgba => new(0, 255, 1, "0"),
        ColorFormat.Hsl or ColorFormat.Hsla or ColorFormat.Hsb or ColorFormat.Hwb =>
            index == 0 ? new(0, 360, 1, "0'°'") : new(0, 100, 1, "0'%'"),
        ColorFormat.Cmyk => new(0, 100, 1, "0'%'"),
        ColorFormat.Oklch => index switch
        {
            0 => new(0, 1, 0.01, "0.###"),
            1 => new(0, 0.4, 0.01, "0.###"),
            _ => new(0, 360, 1, "0'°'"),
        },
        _ => index == 0 ? new(0, 1, 0.01, "0.###") : new(-0.4, 0.4, 0.01, "0.###"),
    };

    /// <summary>The channel texts of the color in <paramref name="format"/>, alpha stripped.</summary>
    public static string[] Raw(ColorPickerContext ctx, ColorFormat format) =>
        Components(ctx.Serialize(ctx.H, ctx.S, ctx.V, 1, format), format);

    /// <summary>The components between the brackets of a serialized color (rgba / hsla's alpha left off).</summary>
    public static string[] Components(string text, ColorFormat format)
    {
        var open = text.IndexOf('(');
        var body = open >= 0 && text.EndsWith(")", StringComparison.Ordinal) ? text.Substring(open + 1, text.Length - open - 2) : text;
        var parts = body.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()).Where(p => p.Length > 0).ToArray();
        var count = format == ColorFormat.Cmyk ? 4 : 3;
        return parts.Take(count).ToArray();
    }

    public static double Number(string component) =>
        double.TryParse(component.TrimEnd('%', '°'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;

    /// <summary>The color with one channel replaced; the others keep their full-precision text.</summary>
    public static string? Rebuild(ColorPickerContext ctx, ColorFormat format, int index, double next) =>
        Rebuild(Raw(ctx, format), format, index, next);

    public static string? Rebuild(string[] raw, ColorFormat format, int index, double next)
    {
        if (index < 0 || index >= raw.Length)
        {
            return null;
        }

        raw = (string[])raw.Clone();
        raw[index] = raw[index].EndsWith("%", StringComparison.Ordinal)
            ? next.ToString("0.##", CultureInfo.InvariantCulture) + "%"
            : next.ToString("0.###", CultureInfo.InvariantCulture);
        return FunctionName(format) + "(" + string.Join(" ", raw) + ")";
    }

    private static string FunctionName(ColorFormat format) => format switch
    {
        ColorFormat.Rgb or ColorFormat.Rgba => "rgb",
        ColorFormat.Hsl or ColorFormat.Hsla => "hsl",
        ColorFormat.Hsb => "hsb",
        ColorFormat.Hwb => "hwb",
        ColorFormat.Cmyk => "device-cmyk",
        ColorFormat.Oklch => "oklch",
        _ => "oklab",
    };
}

/// <summary>
/// The format dropdown: a <see cref="BzSelect"/> over every supported format. Switching it
/// re-serializes Value in the chosen format. The trigger carries its own accessible name.
/// </summary>
public sealed class BzColorFormatSelect : Component
{
    public string AriaLabel { get; set; } = "Color format";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var selected = ColorPaint.Mirror<string?>(() => ctx.Format.ToString());
        var label = AriaLabel;
        return Span(
            Attr("data-slot", "color-format"),
            Primitive.Splat(Attributes, "inline-flex shrink-0"),
            new BzSelect
            {
                Value = selected,
                OnValueChange = v =>
                {
                    if (ColorPickerLabels.Formats.FirstOrDefault(f => f.ToString() == v) is var format && format.ToString() == v)
                    {
                        ctx.SetFormat(format);
                    }
                },
                Disabled = ctx.Disabled,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        AriaLabel = label,
                        Attributes = [Class("h-9")],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Position = SelectPosition.ItemAligned,
                        ChildContent = new Slot(() => ColorPickerLabels.Formats
                            .Select(f => (Content)new BzSelectItem { Value = f.ToString(), ChildContent = new Slot(() => f.Label()) })
                            .ToArray()),
                    },
                }),
            });
    }
}

/// <summary>One preset swatch: a button filled with its color that applies it. Pressed while it matches the picker's color.</summary>
public sealed class BzColorSwatch : Component
{
    /// <summary>The swatch color: any parseable CSS color string.</summary>
    public string Color { get; set; } = "";

    /// <summary>Accessible name. Defaults to the color string.</summary>
    public string? AriaLabel { get; set; }

    internal const string SwatchClasses =
        "bz-color-swatch shrink-0 cursor-pointer outline-none transition-shadow " +
        "focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:pointer-events-none";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var color = Color;
        bool Selected() => ColorMath.AreEqual(color, ctx.Serialized);
        return Button(
            Type("button"),
            Html.OnClick(() =>
            {
                if (ColorMath.TryParse(color, out var h, out var s, out var v, out var a))
                {
                    ctx.Set(h, s, v, ctx.ShowAlpha ? a : ctx.Hsva.A);
                    ctx.Commit();
                }
            }),
            ctx.Disabled ? Attr("disabled", "") : Spread(),
            Attr("aria-label", AriaLabel ?? color),
            Attr("aria-pressed", () => Selected() ? "true" : "false"),
            Attr("data-slot", "color-swatch"),
            Attr("data-selected", () => Selected() ? "" : null),
            // Painted as rgb(): a swatch saved as HSB or CMYK holds a color the browser cannot paint.
            Style(ColorPaint.OverChecker(ColorPaint.Paintable(color), 8)),
            Primitive.Splat(Attributes, SwatchClasses));
    }
}

/// <summary>A row of preset swatches: <see cref="Colors"/>, or your own <see cref="BzColorSwatch"/> children.</summary>
public sealed class BzColorSwatches : Component
{
    public IReadOnlyList<string>? Colors { get; set; }

    /// <summary>Custom swatches; takes precedence over <see cref="Colors"/>.</summary>
    public Slot? ChildContent { get; set; }

    public string AriaLabel { get; set; } = "Color swatches";

    protected override Node Build() => Div(
        Attr("role", "group"),
        Attr("aria-label", AriaLabel),
        Attr("data-slot", "color-swatches"),
        Primitive.Splat(Attributes, "bz-color-swatches flex flex-wrap items-center"),
        ChildContent is not null
            ? ChildContent
            : Spread((Colors ?? Array.Empty<string>()).Select(c => (Content)new BzColorSwatch { Color = c }).ToArray()));
}

/// <summary>A labelled swatch grid: named rows of shades, the way a design system lists its ramps.</summary>
public sealed class BzColorPalette : Component
{
    public IReadOnlyList<ColorPaletteGroup>? Groups { get; set; }

    /// <summary>Custom rows (<see cref="BzColorPaletteGroup"/>); takes precedence over <see cref="Groups"/>.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>Render each row's heading; off, the labels stay as the rows' accessible names.</summary>
    public bool ShowLabels { get; set; } = true;

    public string AriaLabel { get; set; } = "Color palette";

    protected override Node Build()
    {
        _ = ColorPickerContext.Current;
        var showLabels = ShowLabels;
        return Div(
            Attr("role", "group"),
            Attr("aria-label", AriaLabel),
            Attr("data-slot", "color-palette"),
            Primitive.Splat(Attributes, "bz-color-palette flex flex-col"),
            ChildContent is not null
                ? ChildContent
                : Spread((Groups ?? Array.Empty<ColorPaletteGroup>())
                    .Select(g => (Content)new BzColorPaletteGroup { Label = g.Label, Colors = g.Colors, ShowLabel = showLabels })
                    .ToArray()));
    }
}

/// <summary>One named row of a palette: a heading over its shades.</summary>
public sealed class BzColorPaletteGroup : Component
{
    public string Label { get; set; } = "";

    public IReadOnlyList<string>? Colors { get; set; }

    public bool ShowLabel { get; set; } = true;

    protected override Node Build()
    {
        _ = ColorPickerContext.Current;
        var labelId = UseId("bz-palette-label");
        return Div(
            Attr("role", "group"),
            ShowLabel ? Attr("aria-labelledby", labelId) : Attr("aria-label", Label),
            Attr("data-slot", "color-palette-group"),
            Primitive.Splat(Attributes, "bz-color-palette-group flex flex-col"),
            ShowLabel ? Span(Id(labelId), Attr("data-slot", "color-palette-label"), Class("bz-color-palette-label"), Label) : Spread(),
            Div(
                Attr("data-slot", "color-palette-row"),
                Class("bz-color-palette-row"),
                Spread((Colors ?? Array.Empty<string>())
                    .Select(c => (Content)new BzColorSwatch { Color = c, Attributes = [Class("bz-color-palette-swatch")] })
                    .ToArray())));
    }
}

/// <summary>
/// The saved panel: "Saved" over the saved swatches, "+ Add" banks the current color, a saved swatch
/// applies it, its corner x removes it. Bind the picker's SavedColors to persist the list.
/// </summary>
public sealed class BzColorSaved : Component
{
    public string Label { get; set; } = "Saved";

    public string AddLabel { get; set; } = "Add";

    public string AriaLabel { get; set; } = "Saved colors";

    /// <summary>Accessible name for the add button. Defaults to <see cref="AddLabel"/> + " current color".</summary>
    public string? SaveAriaLabel { get; set; }

    internal const string AddClasses =
        "hover:text-muted-foreground flex cursor-pointer items-center gap-1 rounded-sm text-sm font-medium outline-none transition-colors focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:pointer-events-none";

    internal const string RemoveClasses =
        "bg-foreground text-background absolute -end-1 -top-1 hidden size-3.5 cursor-pointer items-center justify-center rounded-full text-[9px] leading-none group-hover/saved:flex group-focus-within/saved:flex";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var disabled = ctx.Disabled;
        return Div(
            Attr("role", "group"),
            Attr("aria-label", AriaLabel),
            Attr("data-slot", "color-saved"),
            Primitive.Splat(Attributes, "flex flex-col gap-2"),
            Div(Class("flex items-center justify-between"),
                Span(Class("text-sm font-medium"), Label),
                Button(
                    Type("button"),
                    Html.OnClick(ctx.SaveCurrent),
                    disabled ? Attr("disabled", "") : Spread(),
                    Attr("aria-label", SaveAriaLabel ?? AddLabel + " current color"),
                    Attr("data-slot", "color-saved-add"),
                    Class(AddClasses),
                    new BzIcon { Icon = BzGlyphs.Plus, Attributes = [Class("size-4")] },
                    " " + AddLabel)),
            When(() => ctx.Saved.Count > 0, () => Div(Class("flex flex-wrap items-center gap-1.5"),
                Each(() => ctx.Saved, c => c, color => Span(Class("group/saved relative inline-flex"),
                    new BzColorSwatch { Color = color },
                    Button(
                        Type("button"),
                        Html.OnClick(() => ctx.RemoveSaved(color)),
                        disabled ? Attr("disabled", "") : Spread(),
                        Attr("aria-label", "Remove " + color),
                        Attr("data-slot", "color-saved-remove"),
                        Class(RemoveClasses),
                        "×"))))));
    }
}

/// <summary>The current-color well, over a checkerboard. Presentational.</summary>
public sealed class BzColorPreview : Component
{
    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        return Div(
            Attr("aria-hidden", "true"),
            Attr("data-slot", "color-preview"),
            Style(() => ColorPaint.OverChecker(ctx.Css, 8)),
            Primitive.Splat(Attributes, "bz-color-preview shrink-0"));
    }
}

/// <summary>
/// The native eye dropper button: picks any pixel on screen through the EyeDropper API. Renders
/// nothing where the API is missing (everywhere but desktop Chromium).
/// </summary>
public sealed class BzColorEyeDropper : Component
{
    public string AriaLabel { get; set; } = "Pick color from screen";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var (label, attrs) = (AriaLabel, Attributes);

        // Whether this browser has the API is read on mount, not while building: a prerendered or
        // server-rendered page cannot know it, and the first render must match that page.
        var supported = new Signal<bool>(false);
        OnMount(() => supported.Value = BzEyeDropper.Supported);

        async Task PickAsync()
        {
            var hex = await BzEyeDropper.OpenAsync();
            if (hex is not null && ColorMath.TryParse(hex, out var h, out var s, out var v, out _))
            {
                Scheduler.Batch(() =>
                {
                    ctx.Set(h, s, v, ctx.Hsva.A);
                    ctx.Commit();
                });
            }
        }

        return Contents.Of([], new Slot(() => When(() => supported.Value, () => new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Icon,
            Disabled = ctx.Disabled,
            OnClick = () => _ = PickAsync(),
            Attributes = [Class("bz-color-eyedropper shrink-0"), Attr("data-slot", "color-eyedropper"), Attr("aria-label", label), Splat(attrs)],
            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ColorPicker }),
        }.Render())));
    }
}

/// <summary>The Solid / Gradient switch: a segmented control over the surfaces the picker offers.</summary>
public sealed class BzColorModeTabs : Component
{
    public string AriaLabel { get; set; } = "Fill type";

    internal const string TabClasses =
        "bz-color-mode-tab flex-1 cursor-pointer text-center outline-none transition-colors " +
        "focus-visible:ring-[3px] focus-visible:ring-ring disabled:pointer-events-none pointer-coarse:h-11";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        return Div(
            Attr("role", "radiogroup"),
            Attr("aria-label", AriaLabel),
            Attr("data-slot", "color-mode-tabs"),
            Primitive.Splat(Attributes, "bz-color-mode-tabs flex items-center"),
            Spread(ctx.EnabledModes.Select(mode => (Content)Button(
                Type("button"),
                Attr("role", "radio"),
                Attr("aria-checked", () => ctx.Mode == mode ? "true" : "false"),
                ctx.Disabled ? Attr("disabled", "") : Spread(),
                Html.OnClick(() => ctx.SetMode(mode)),
                Attr("data-slot", "color-mode-tab"),
                Attr("data-active", () => ctx.Mode == mode ? "" : null),
                Class(TabClasses),
                mode.Label())).ToArray()));
    }
}

/// <summary>
/// The gradient stop bar: a <see cref="BaseSlider"/> with a thumb per stop over the ramp itself.
/// Moving or focusing a thumb selects its stop, which the color parts then edit. The trailing
/// buttons add a stop in the widest gap and remove the selected one (two is the floor); Delete on a
/// focused thumb removes it too.
/// </summary>
public sealed class BzColorGradientBar : Component
{
    public string AriaLabel { get; set; } = "Gradient stops";

    public string AddAriaLabel { get; set; } = "Add stop";

    public string RemoveAriaLabel { get; set; } = "Remove selected stop";

    internal const string RootClasses =
        "bz-color-gradient-slider relative flex min-w-0 grow touch-none items-center select-none " +
        "data-disabled:pointer-events-none";

    internal const string ThumbClasses =
        "bz-color-gradient-thumb block shrink-0 cursor-[var(--bz-color-cursor-stop,grab)] " +
        "active:cursor-[var(--bz-color-cursor-grab,grabbing)] focus-visible:outline-hidden " +
        "focus-visible:ring-[3px] focus-visible:ring-ring";

    internal const string ButtonClasses =
        "bz-color-gradient-button flex shrink-0 cursor-pointer items-center justify-center outline-none " +
        "transition-colors focus-visible:ring-[3px] focus-visible:ring-ring " +
        "disabled:pointer-events-none disabled:opacity-40";

    internal const string Size = "var(--bz-color-gradient-thumb-size, 0.875rem)";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        IReadOnlyList<GradientStop> Stops() => ctx.Gradient?.Stops ?? Array.Empty<GradientStop>();

        // Rounded to the slider's step so a write back cannot read as a phantom move.
        IReadOnlyList<double> Positions() => Stops().Select(s => Math.Round(s.Position * 100, 1)).ToArray();
        var positions = ColorPaint.Mirror(Positions, ColorPaint.Sequence);

        void OnChange(IReadOnlyList<double> values)
        {
            // The entry that moved is the stop being dragged, so it doubles as the selection.
            var current = Positions();
            for (var i = 0; i < values.Count && i < current.Count; i++)
            {
                if (values[i] != current[i])
                {
                    ctx.SetStop(i);
                    ctx.MoveStop(i, values[i] / 100);
                    return;
                }
            }
        }

        // Insert where there is the most room, so repeated adds spread out instead of stacking.
        void AddStop()
        {
            var sorted = Stops();
            if (sorted.Count == 0)
            {
                return;
            }

            var (at, widest) = (0.5, 0d);
            for (var i = 1; i < sorted.Count; i++)
            {
                var gap = sorted[i].Position - sorted[i - 1].Position;
                if (gap > widest)
                {
                    (at, widest) = ((sorted[i].Position + sorted[i - 1].Position) / 2, gap);
                }
            }

            ctx.AddStop(at);
        }

        Node Thumb(int index) => new BaseSliderThumb
        {
            Index = index,
            Attributes =
            [
                Attr("data-slot", "color-gradient-thumb"),
                Attr("aria-label", "Stop " + (index + 1).ToString(CultureInfo.InvariantCulture)),
                Attr("data-active", () => ctx.StopIndex == index ? "" : null),
                Class(ThumbClasses),
                Style(() =>
                {
                    var stops = Stops();
                    var color = index < stops.Count ? ColorPaint.Paintable(stops[index].Color) : "#000";
                    return "position:absolute;top:50%;left:calc(var(--bz-slider-thumb-fraction) * (100% - " + Size + "));" +
                        "transform:translateY(-50%);background-image:linear-gradient(" + color + ", " + color + "), " + ColorPaint.Checkerboard + ";" +
                        "background-size:auto, 6px 6px;background-color:#fff";
                }),
                // Focus is the selection signal: the drag script focuses the thumb it grabs.
                On("focusin", () => ctx.SetStop(index)),
                Html.OnKeyDown(e =>
                {
                    if (e.Key is "Delete" or "Backspace")
                    {
                        ctx.RemoveStop(index);
                    }
                }),
            ],
        }.Render();

        Node Tip(string label, string slot, Icon icon, Action click, Func<bool> disabled) => new BzTooltip
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzTooltipTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Spread(p.Attributes),
                        Type("button"),
                        Html.OnClick(click),
                        Attr("disabled", () => disabled() ? "" : null),
                        Attr("aria-label", label),
                        Attr("data-slot", slot),
                        Class(ButtonClasses),
                        new BzIcon { Icon = icon, Attributes = [Class("size-4")] })),
                },
                new BzTooltipContent { ChildContent = new Slot(() => new Content[] { label, new BzTooltipArrow() }) },
            }),
        }.Render();

        return Div(
            Attr("data-slot", "color-gradient-bar"),
            Primitive.Splat(Attributes, "bz-color-gradient-bar flex items-center"),
            new BaseSlider
            {
                Value = positions,
                OnValueChange = OnChange,
                OnValueCommit = _ => ctx.Commit(),
                Min = 0,
                Max = 100,
                Step = 0.1,
                Disabled = ctx.Disabled,
                Attributes = [Attr("data-slot", "color-gradient-slider"), Attr("aria-label", AriaLabel), Attr("dir", "ltr"), Class(RootClasses)],
                ChildContent = new Slot(() => new Content[]
                {
                    new BaseSliderTrack
                    {
                        Attributes =
                        [
                            Attr("data-slot", "color-gradient-track"),
                            Class("bz-color-gradient-track relative w-full grow overflow-hidden"),
                            Style(() => "background-image:" + (ctx.Gradient?.ToRampCss() ?? "none") + ", " + ColorPaint.Checkerboard + ";" +
                                "background-size:auto, 8px 8px;background-color:#fff"),
                        ],
                    },
                    Each(() => Enumerable.Range(0, Stops().Count).ToArray(), i => i, Thumb),
                }),
            },
            Tip(AddAriaLabel, "color-gradient-add", BzGlyphs.Plus, AddStop, () => ctx.Disabled),
            Tip(RemoveAriaLabel, "color-gradient-remove", BzGlyphs.Minus, () => ctx.RemoveStop(ctx.StopIndex),
                () => ctx.Disabled || Stops().Count <= 2));
    }
}

/// <summary>The gradient's shape: a dropdown over Linear / Radial / Angular / Diamond and the angle field (off for the shapes without one).</summary>
public sealed class BzColorGradientType : Component
{
    public string AngleAriaLabel { get; set; } = "Gradient angle";

    public string TypeAriaLabel { get; set; } = "Gradient type";

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        GradientType Type() => ctx.Gradient?.Type ?? GradientType.Linear;
        var selected = ColorPaint.Mirror<string?>(() => Type().ToString());
        var angle = ColorPaint.Mirror<double?>(() => Math.Round(ctx.Gradient?.Angle ?? GradientValue.DefaultAngle));
        var (angleLabel, typeLabel) = (AngleAriaLabel, TypeAriaLabel);

        Node Angle(bool hasAngle) => new BzInputNumber<double?>
        {
            Value = angle,
            OnValueChange = v =>
            {
                if (v is { } degrees)
                {
                    ctx.SetGradientAngle(degrees);
                    ctx.Commit();
                }
            },
            Min = 0,
            Max = 360,
            Step = 1,
            LargeStep = 15,
            Format = "0'°'",
            Culture = CultureInfo.InvariantCulture,
            Buttons = false,
            Disabled = ctx.Disabled || !hasAngle,
            Label = angleLabel,
            FieldClass = "px-1! text-center! font-mono text-xs!",
            Attributes = [Class("h-9 w-16! shrink-0"), Attr("data-slot", "color-gradient-angle")],
        }.Render();

        return Div(
            Attr("data-slot", "color-gradient-type"),
            Primitive.Splat(Attributes, "flex items-center gap-1.5"),
            new BzSelect
            {
                Value = selected,
                OnValueChange = v =>
                {
                    foreach (var t in ColorPickerLabels.GradientTypes)
                    {
                        if (t.ToString() == v)
                        {
                            ctx.SetGradientType(t);
                        }
                    }
                },
                Disabled = ctx.Disabled,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        AriaLabel = typeLabel,
                        Attributes = [Class("h-9 grow")],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Position = SelectPosition.ItemAligned,
                        ChildContent = new Slot(() => ColorPickerLabels.GradientTypes
                            .Select(t => (Content)new BzSelectItem { Value = t.ToString(), ChildContent = new Slot(() => t.Label()) })
                            .ToArray()),
                    },
                }),
            },
            // Only the two directional shapes read the angle; the field is rebuilt when that flips.
            Each(() => new[] { Type() is GradientType.Linear or GradientType.Angular }, b => b, Angle));
    }
}
