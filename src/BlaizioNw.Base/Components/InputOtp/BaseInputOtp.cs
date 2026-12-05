// Port of Blaizio.Base/Components/InputOtp/*.
// Left out: @bind-Value plumbing (here Value / DefaultValue / OnValueChange), ElementRefCaptured (here
// Focus()), and the per-render context record: the slots read signals instead, so only the slots
// whose state changed update.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>The display state of one OTP slot, derived from the value and the input's selection.</summary>
/// <param name="Char">The character in this slot, or <see langword="null"/> when empty.</param>
/// <param name="Active">Whether this slot is the focused / selected one.</param>
/// <param name="ShowCaret">Whether this slot shows the blinking caret (active and empty).</param>
public readonly record struct OtpSlotState(char? Char, bool Active, bool ShowCaret);

/// <summary>Ready-made patterns for <see cref="BaseInputOtp.Pattern"/>, tested against the whole value on every edit.</summary>
public static class InputOtpPatterns
{
    /// <summary>Digits only.</summary>
    public const string Digits = "^[0-9]+$";

    /// <summary>Letters only.</summary>
    public const string Chars = "^[a-zA-Z]+$";

    /// <summary>Letters and digits.</summary>
    public const string DigitsAndChars = "^[a-zA-Z0-9]+$";
}

/// <summary>
/// What a <see cref="BaseInputOtp"/> shares with its slots: the value and the input's mirrored
/// selection, from which each slot's state is derived.
/// </summary>
public sealed class InputOtpContext
{
    internal static readonly Context<InputOtpContext> Context = new("BlaizioNw.InputOtp");

    internal InputOtpContext(Controllable<string> value, int maxLength, bool disabled)
    {
        ValueState = value;
        MaxLength = maxLength;
        Disabled = disabled;
    }

    internal Controllable<string> ValueState { get; }

    internal Signal<bool> FocusedSignal { get; } = new(false);

    internal Signal<(int? Start, int? End)> Selection { get; } = new((null, null));

    /// <summary>The code (tracked).</summary>
    public string Value => ValueState.Value ?? "";

    /// <summary>Whether the hidden input has focus (tracked).</summary>
    public bool Focused => FocusedSignal.Value;

    public int MaxLength { get; }

    public bool Disabled { get; }

    /// <summary>The state of slot <paramref name="index"/> (tracked).</summary>
    public OtpSlotState Slot(int index)
    {
        if (index < 0 || index >= MaxLength)
        {
            return default;
        }

        var v = Value;
        char? ch = index < v.Length ? v[index] : null;
        var (s, e) = Selection.Value;
        var active = Focused && s is { } start && e is { } end &&
            ((start == end && index == start) || (index >= start && index < end));
        return new OtpSlotState(ch, active, active && ch is null);
    }

    /// <summary>The OTP field this slot is inside. Call while building.</summary>
    public static InputOtpContext Current => Use(Context);
}

/// <summary>
/// Headless one-time-code field: one transparent <c>&lt;input&gt;</c> laid over a row of slot boxes.
/// The input owns typing, paste and focus; ts/inputOtp.ts mirrors its selection back so the slot the
/// caret is in lights up. Renders the container and the input; the styled layer draws the slots from
/// <see cref="InputOtpContext"/>. <see cref="OnComplete"/> fires when the code fills up.
/// </summary>
public sealed class BaseInputOtp : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    /// <summary>Number of slots and the maximum length. Defaults to 6.</summary>
    public int MaxLength { get; set; } = 6;

    /// <summary>A regular expression the whole value must match on each edit (see <see cref="InputOtpPatterns"/>).</summary>
    public string? Pattern { get; set; }

    public bool Disabled { get; set; }

    /// <summary>The input's <c>name</c>: the code is a native text input's value, posted as it stands.</summary>
    public string? Name { get; set; }

    /// <summary>Called once with the full code when the value reaches <see cref="MaxLength"/>.</summary>
    public Action<string>? OnComplete { get; set; }

    public string InputMode { get; set; } = "numeric";

    /// <summary>Defaults to <c>one-time-code</c>, which lets the OS offer the code from a text message.</summary>
    public string AutoComplete { get; set; } = "one-time-code";

    public string? AriaLabel { get; set; }

    /// <summary>Attributes for the input rather than the container: the ones that name or describe the control.</summary>
    public Content[] InputAttributes { get; set; } = [];

    /// <summary>Classes for the input.</summary>
    public string? InputClass { get; set; }

    public Slot? ChildContent { get; set; }

    private Element? _input;

    /// <summary>Focuses the field, so typing lands in the slots.</summary>
    public void Focus() => _input?.Focus();

    // The transparent input sits over the slots and catches the pointer; the slots are visual only.
    internal const string InputStyle =
        "position:absolute;inset:0;width:100%;height:100%;display:flex;text-align:left;opacity:1;" +
        "color:transparent;pointer-events:all;background:transparent;caret-color:transparent;" +
        "border:0 solid transparent;outline:0 solid transparent;box-shadow:none;line-height:1;" +
        "letter-spacing:-.5em;font-size:var(--bz-otp-root-height);font-family:monospace;font-variant-numeric:tabular-nums;";

    internal const string ContainerStyle = "position:relative;pointer-events:none;user-select:none;-webkit-user-select:none;";

    protected override Node Build()
    {
        var state = new Controllable<string>(Value, DefaultValue, OnValueChange);
        var maxLength = MaxLength;
        var ctx = new InputOtpContext(state, maxLength, Disabled);
        Provide(InputOtpContext.Context, ctx);
        var onComplete = OnComplete;
        var scripts = BzScripts.Current;

        var input = Input(
            Type("text"),
            Attr("data-input-otp", ""),
            Html.Value(() => state.Value ?? ""),
            Attr("maxlength", maxLength.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("inputmode", InputMode),
            Attr("autocomplete", AutoComplete),
            Attr("autocorrect", "off"),
            Attr("autocapitalize", "none"),
            Attr("spellcheck", "false"),
            Disabled ? Attr("disabled", "") : Spread(),
            Name is not null ? Attr("name", Name) : Spread(),
            AriaLabel is not null ? Attr("aria-label", AriaLabel) : Spread(),
            Splat(InputAttributes),
            InputClass is not null ? Class(InputClass) : Spread(),
            Style(InputStyle));
        _input = input;

        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("inputOtp", "createInputOtp", new BzArgs()
            .Element(input)
            .Ref(new BzCallbacks((method, args) =>
            {
                switch (method)
                {
                    case "OnChange":
                        var value = args[0].AsString() ?? "";
                        var previous = state.Signal.Peek() ?? "";
                        state.Set(value);
                        if (value.Length == maxLength && previous.Length < maxLength)
                        {
                            onComplete?.Invoke(value);
                        }

                        break;
                    case "OnFocus":
                        ctx.FocusedSignal.Value = true;
                        ctx.Selection.Value = (Index(args[0]), Index(args[1]));
                        break;
                    case "OnBlur":
                        ctx.FocusedSignal.Value = false;
                        ctx.Selection.Value = (null, null);
                        break;
                    case "OnSelectionChange":
                        ctx.Selection.Value = (Index(args[0]), Index(args[1]));
                        break;
                }
            }))
            .Number(maxLength)
            .String(Pattern)));
        OnCleanup(() => handle?.Dispose());

        return Div(
            Attr("data-slot", "input-otp"),
            Disabled ? Attr("data-disabled", "true") : Spread(),
            Style(ContainerStyle),
            Html.Splat(Attributes, baseStyle: ContainerStyle),
            input,
            ChildContent is null ? Spread() : ChildContent);
    }

    private static int? Index(BzJsonValue value) => value.Kind == BzJsonKind.Number ? value.AsInt() : null;
}
