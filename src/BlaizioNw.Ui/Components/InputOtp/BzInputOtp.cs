// Port of Blaizio.Ui/Components/InputOtp/*.razor.
// Left out: @bind-Value plumbing, FocusAsync options (here Focus()). Upstream sorts a caller's
// attributes by name (id, name, required, aria-* to the input, the rest to the row); here the row
// takes Attributes and the input takes InputAttributes.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled one-time-code field over <see cref="BaseInputOtp"/>. Compose <see cref="BzInputOtpGroup"/>s of
/// <see cref="BzInputOtpSlot"/>s (each with its <c>Index</c>) and optional <see cref="BzInputOtpSeparator"/>s
/// inside. <see cref="OnComplete"/> fires when the code fills up.
/// </summary>
public sealed class BzInputOtp : Component
{
    internal static readonly Context<string?> MaskContext = new("BlaizioNw.Ui.InputOtpMask", null);

    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    public int MaxLength { get; set; } = 6;

    /// <inheritdoc cref="BaseInputOtp.Pattern"/>
    public string? Pattern { get; set; }

    public bool Disabled { get; set; }

    public string? Name { get; set; }

    /// <summary>Show <see cref="MaskChar"/> in filled slots instead of the character. The value is unaffected.</summary>
    public bool Mask { get; set; }

    public string MaskChar { get; set; } = "•";

    public Action<string>? OnComplete { get; set; }

    public string InputMode { get; set; } = "numeric";

    public string AutoComplete { get; set; } = "one-time-code";

    public string? AriaLabel { get; set; }

    /// <summary>Extra classes for the input (rarely needed).</summary>
    public string? InputClass { get; set; }

    /// <summary>Attributes for the input: <c>id</c>, <c>name</c>, <c>required</c>, <c>aria-describedby</c>, <c>aria-invalid</c>.</summary>
    public Content[] InputAttributes { get; set; } = [];

    /// <summary>Focus the field when it appears.</summary>
    public bool AutoFocus { get; set; }

    public Slot? ChildContent { get; set; }

    private BaseInputOtp? _base;

    /// <summary>Focuses the field.</summary>
    public void Focus() => _base?.Focus();

    internal const string RootClasses = "bz-input-otp group/input-otp flex items-center gap-2 has-[:disabled]:opacity-50";

    protected override Node Build()
    {
        if (AutoFocus)
        {
            BzGuards.Install();
        }

        Provide(MaskContext, Mask ? MaskChar : null);
        _base = new BaseInputOtp
        {
            Value = Value,
            DefaultValue = DefaultValue,
            OnValueChange = OnValueChange,
            MaxLength = MaxLength,
            Pattern = Pattern,
            Disabled = Disabled,
            Name = Name,
            OnComplete = OnComplete,
            InputMode = InputMode,
            AutoComplete = AutoComplete,
            AriaLabel = AriaLabel,
            InputClass = Tw.Merge("disabled:cursor-not-allowed", InputClass),
            InputAttributes = InputAttributes,
            Attributes = [Class(RootClasses), AutoFocus ? Attr("data-bz-autofocus", "") : Spread(), Splat(Attributes)],
            ChildContent = ChildContent,
        };
        return _base.Render();
    }
}

/// <summary>A run of adjacent slots that share borders and round at the group's outer corners.</summary>
public sealed class BzInputOtpGroup : Component
{
    public Slot? ChildContent { get; set; }

    // The soft destructive halo hugs the whole group's outer edge when the field is invalid.
    internal const string BaseClasses =
        "bz-input-otp-group flex items-center " +
        "group-aria-invalid/input-otp:ring-2 group-aria-invalid/input-otp:ring-destructive/20 " +
        "dark:group-aria-invalid/input-otp:ring-destructive/40";

    protected override Node Build() =>
        Div(Attr("data-slot", "input-otp-group"), Primitive.Splat(Attributes, BaseClasses), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A divider between slot groups: a minus glyph unless <see cref="ChildContent"/> gives another.</summary>
public sealed class BzInputOtpSeparator : Component
{
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-input-otp-separator text-muted-foreground [&>svg]:size-4";

    protected override Node Build() => Div(
        Attr("data-slot", "input-otp-separator"),
        Attr("role", "separator"),
        Primitive.Splat(Attributes, BaseClasses),
        ChildContent is null ? new BzIcon { Icon = BzGlyphs.Minus } : ChildContent);
}

/// <summary>
/// One slot box: the character at <see cref="Index"/> (or the mask) and, when it is the active empty
/// slot, a blinking caret.
/// </summary>
public sealed class BzInputOtpSlot : Component
{
    /// <summary>The zero-based index of this slot in the whole field (not just its group).</summary>
    public int Index { get; set; }

    internal const string BaseClasses =
        "bz-input-otp-slot relative flex size-9 items-center justify-center border-y border-e border-input " +
        "text-sm shadow-xs transition-all outline-none first:border-s " +
        "data-[active=true]:z-10 data-[active=true]:border-ring data-[active=true]:ring-2 data-[active=true]:ring-ring/50 " +
        "group-aria-invalid/input-otp:border-destructive " +
        "data-[active=true]:group-aria-invalid/input-otp:border-destructive " +
        "data-[active=true]:group-aria-invalid/input-otp:ring-destructive/20 dark:data-[active=true]:group-aria-invalid/input-otp:ring-destructive/40 " +
        "dark:bg-input/30";

    protected override Node Build()
    {
        var ctx = InputOtpContext.Current;
        var mask = Use(BzInputOtp.MaskContext);
        var index = Index;
        return Div(
            Attr("data-slot", "input-otp-slot"),
            Attr("data-active", () => ctx.Slot(index).Active ? "true" : "false"),
            Primitive.Splat(Attributes, BaseClasses),
            Text(() => ctx.Slot(index).Char is { } c ? mask ?? c.ToString() : ""),
            When(() => ctx.Slot(index).ShowCaret, () => Div(
                Class("pointer-events-none absolute inset-0 flex items-center justify-center"),
                Div(Class("animate-caret-blink bg-foreground h-4 w-px duration-1000")))));
    }
}
