// Port of Blaizio.Ui/Components/InputColor/BzInputColor.razor.
// Left out: @bind-Value / @bind-Format (here Value / DefaultValue / OnValueChange and Format /
// DefaultFormat / OnFormatChange), FocusAsync's FocusOptions (here Focus()), the
// JSDisconnectedException handling. Upstream sends its Class to the root and every other attribute
// to the text field; here Attributes (class included) go to the root, and InputAttributes to the
// text field.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Inline color field binding a color string, the color sibling of <see cref="BzInputDate"/>. A
/// swatch dot leads; a monospace text field shows the color in <see cref="Format"/> and accepts any
/// parseable color on change (blur / Enter), converted into the format. Clearing the field clears the
/// value; text that does not parse stays in the field, flagged invalid, until it does.
/// <see cref="ShowPicker"/> adds a trailing button that opens a <see cref="BzColorPicker"/> popup;
/// dragging there writes straight into the field.
/// </summary>
public sealed class BzInputColor : Component
{
    /// <summary>Controlled color string in <see cref="Format"/>; <see langword="null"/> is an empty field.</summary>
    public Signal<string?>? Value { get; set; }

    /// <summary>Initial color when uncontrolled. Any parseable color.</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Called with the new color (in <see cref="Format"/>), or <see langword="null"/> when the field is cleared.</summary>
    public Action<string?>? OnValueChange { get; set; }

    /// <summary>Controlled format the field shows and Value is written in. The popup's format dropdown changes it.</summary>
    public Signal<ColorFormat>? Format { get; set; }

    public ColorFormat DefaultFormat { get; set; } = ColorFormat.Hex;

    public Action<ColorFormat>? OnFormatChange { get; set; }

    /// <summary>Serialize transparency and give the popup an alpha slider.</summary>
    public bool ShowAlpha { get; set; }

    /// <summary>Show a trailing button that opens a <see cref="BzColorPicker"/> popup. Defaults to <c>true</c>.</summary>
    public bool ShowPicker { get; set; } = true;

    /// <summary>Show the format dropdown in the popup.</summary>
    public bool ShowFormatPicker { get; set; }

    /// <summary>Show the native eye dropper button in the popup (desktop Chromium; hidden elsewhere).</summary>
    public bool ShowEyeDropper { get; set; }

    /// <summary>Preset colors rendered as swatches under the popup's picker.</summary>
    public IReadOnlyList<string>? Swatches { get; set; }

    /// <summary>Show the leading swatch dot. Defaults to <c>true</c>.</summary>
    public bool ShowSwatch { get; set; } = true;

    public string? Placeholder { get; set; } = "#000000";

    public bool Disabled { get; set; }

    /// <summary>The form field name, on the text input itself: the color is posted as the field shows it.</summary>
    public string? Name { get; set; }

    public string AriaLabel { get; set; } = "Color";

    public string PickerButtonAriaLabel { get; set; } = "Open color picker";

    public string PickerAriaLabel { get; set; } = "Color picker";

    /// <summary>Focus the field when it appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Attributes for the text field (id, aria-*).</summary>
    public Content[] InputAttributes { get; set; } = [];

    private Element? _field;

    /// <summary>Focuses the text field.</summary>
    public void Focus() => _field?.Focus();

    internal const string RootClasses =
        "bz-input-color bz-input inline-flex w-fit items-center gap-2 " +
        "focus-within:border-ring focus-within:ring-ring/50 focus-within:ring-2 " +
        "data-disabled:pointer-events-none data-disabled:opacity-50";

    internal const string FieldBase =
        "min-w-0 grow bg-transparent p-0 font-mono text-base outline-none md:text-sm " +
        "placeholder:text-muted-foreground disabled:cursor-not-allowed " +
        "aria-invalid:text-destructive ";

    // Width follows the format's longest serialization; hex reads uppercase. One literal each.
    internal static string FieldWidth(ColorFormat format, bool alpha) => format switch
    {
        ColorFormat.Hex => alpha ? "uppercase w-[9ch]" : "uppercase w-[7ch]",
        ColorFormat.Cmyk or ColorFormat.Oklab => alpha ? "w-[30ch]" : "w-[24ch]",
        _ => alpha ? "w-[24ch]" : "w-[18ch]",
    };

    internal const string PickerButtonClasses = "text-muted-foreground -me-1 shrink-0";

    internal const string SwatchClasses = "size-4 shrink-0 rounded-full border border-black/10";

    protected override Node Build()
    {
        var state = new Controllable<string?>(Value, DefaultValue, OnValueChange);
        var format = new Controllable<ColorFormat>(Format, DefaultFormat, OnFormatChange);
        var alpha = ShowAlpha;
        var disabled = Disabled;

        // Text that did not parse: shown flagged until the next valid entry or a value from outside.
        var pending = new Signal<string?>(null);
        var version = new Signal<int>(0);
        string? synced = state.Signal.Peek();
        _ = new Effect(() =>
        {
            var current = state.Value;
            if (current != synced)
            {
                synced = current;
                pending.Value = null;
            }
        });

        void Set(string? next)
        {
            pending.Value = null;
            synced = next;
            state.Set(next);
        }

        if (AutoFocus)
        {
            BzGuards.Install();
        }

        _field = Input(
            Html.Value(() =>
            {
                _ = version.Value;
                return InputColorText.Display(pending.Value, state.Value, format.Value, alpha);
            }),
            OnChange(e =>
            {
                var result = InputColorText.Read(e.Value, format.Signal.Peek(), alpha);
                if (result.Invalid)
                {
                    pending.Value = result.Text;
                }
                else
                {
                    Set(result.Text);
                }

                version.Value++;
            }),
            Type("text"),
            Attr("spellcheck", "false"),
            Attr("autocomplete", "off"),
            Attr("autocorrect", "off"),
            Attr("autocapitalize", "off"),
            Placeholder is not null ? Attr("placeholder", Placeholder) : Spread(),
            disabled ? Attr("disabled", "") : Spread(),
            Attr("aria-label", AriaLabel),
            Attr("aria-invalid", () => pending.Value is not null ? "true" : null),
            Attr("data-slot", "input-color-input"),
            AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
            Name is not null ? Attr("name", Name) : Spread(),
            Class(() => FieldBase + FieldWidth(format.Value, alpha)),
            Splat(InputAttributes));

        return Div(
            Attr("data-slot", "input-color"),
            disabled ? Attr("data-disabled", "") : Spread(),
            Primitive.Splat(Attributes, RootClasses),
            ShowSwatch
                ? Span(
                    Attr("data-slot", "input-color-swatch"),
                    Attr("aria-hidden", "true"),
                    Class(SwatchClasses),
                    Style(() => ColorPaint.OverChecker(InputColorText.SwatchPaint(state.Value, alpha), 6)))
                : Spread(),
            _field,
            ShowPicker ? Picker(state, format, Set) : Spread());
    }

    private Content Picker(Controllable<string?> state, Controllable<ColorFormat> format, Action<string?> set)
    {
        var disabled = Disabled;
        var buttonLabel = PickerButtonAriaLabel;
        var (alpha, showFormat, showEye, swatches) = (ShowAlpha, ShowFormatPicker, ShowEyeDropper, Swatches);

        // The picker always holds a color: an empty field opens it on its own default.
        var color = new Signal<string>(state.Signal.Peek() ?? "#2563eb");
        _ = new Effect(() =>
        {
            if (state.Value is { } current && color.Peek() != current)
            {
                color.Value = current;
            }
        });

        // The picker writes a signal of its own and reports through OnFormatChange, which then
        // reaches the field's state and its caller.
        var pickerFormat = ColorPaint.Mirror(() => format.Value);

        return new BzPopover
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.IconXs,
                        Disabled = disabled,
                        Attributes = [Class(PickerButtonClasses), Splat(p.Attributes), Attr("aria-label", buttonLabel)],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Palette, Attributes = [Class("size-4")] }),
                    }),
                },
                new BzPopoverContent
                {
                    Attributes = [Class("w-auto p-3"), Attr("aria-label", PickerAriaLabel)],
                    // The field already shows the text, so the popup's own input stands down.
                    ChildContent = new Slot(() => new BzColorPicker
                    {
                        Value = color,
                        OnValueChange = c => set(c),
                        Format = pickerFormat,
                        OnFormatChange = format.Set,
                        ShowAlpha = alpha,
                        ShowInput = false,
                        ShowFormatPicker = showFormat,
                        ShowEyeDropper = showEye,
                        Swatches = swatches,
                        Bordered = false,
                        Size = ColorPickerSize.Sm,
                        Disabled = disabled,
                    }),
                },
            }),
        };
    }
}

/// <summary>What a <see cref="BzInputColor"/> field shows and makes of what is typed. Pure, so it is tested directly.</summary>
internal static class InputColorText
{
    internal readonly record struct Entry(string? Text, bool Invalid);

    /// <summary>
    /// The field's text: an unparsed entry, else the color in the active format. A value already in
    /// that format is shown verbatim (an oklch() string carries reach and precision sRGB would round away).
    /// </summary>
    public static string Display(string? pending, string? value, ColorFormat format, bool alpha)
    {
        if (pending is not null)
        {
            return pending;
        }

        if (value is null)
        {
            return "";
        }

        if (ColorMath.PerceptualFormat(value) == format)
        {
            return value;
        }

        return ColorMath.TryParse(value, out var h, out var s, out var v, out var a)
            ? ColorMath.Format(h, s, v, alpha ? a : 1, format)
            : value;
    }

    /// <summary>
    /// A committed entry: empty clears the value, a parseable color becomes the value in the format,
    /// anything else is kept as typed and flagged invalid.
    /// </summary>
    public static Entry Read(string? typed, ColorFormat format, bool alpha)
    {
        var text = (typed ?? "").Trim();
        if (text.Length == 0)
        {
            return new Entry(null, false);
        }

        if (!ColorMath.TryParse(text, out var h, out var s, out var v, out var a))
        {
            return new Entry(text, true);
        }

        return new Entry(ColorMath.PerceptualFormat(text) == format ? text : ColorMath.Format(h, s, v, alpha ? a : 1, format), false);
    }

    /// <summary>The swatch's paint: the color as rgb(), or transparent while there is none.</summary>
    public static string SwatchPaint(string? value, bool alpha) =>
        value is not null && ColorMath.TryParse(value, out var h, out var s, out var v, out var a)
            ? ColorMath.Format(h, s, v, alpha ? a : 1, ColorFormat.Rgb)
            : "transparent";
}
