// Port of Blaizio.Base/Components/InputNumber/*.
// Left out: Blazor's ControllableState echo bookkeeping (_selfEdited / _lastSeen across renders):
// here an effect watches the value and rewrites the text only for a change the component did not make
// itself, which is the same rule without a render cycle. BlaizioOptions (the app-wide culture) does not
// exist here: Culture falls back to the current culture. The hold-to-repeat loop runs on Task.Delay and
// batches its writes, since there is no Blazor render to request.
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>Which way a <see cref="BaseInputNumberStep"/> button moves the value.</summary>
public enum InputNumberStepDirection
{
    /// <summary>Step up, towards <c>Max</c>.</summary>
    Increment,

    /// <summary>Step down, towards <c>Min</c>.</summary>
    Decrement,
}

/// <summary>
/// What a <see cref="BaseInputNumber{TValue}"/> shares with its group, input and step buttons. The root
/// owns the value and all the math (parse, clamp, snap to the step grid) and the press-and-hold
/// repeat; the parts read this and call its methods. The value rides as <see cref="decimal"/>, the
/// root's math type whatever its <c>TValue</c>, which keeps the parts non-generic.
/// </summary>
public sealed class InputNumberContext
{
    internal static readonly Context<InputNumberContext> Context = new("BlaizioNw.InputNumber");

    private readonly IInputNumberRoot _root;

    internal InputNumberContext(IInputNumberRoot root, string inputId) => (_root, InputId) = (root, inputId);

    /// <summary>The value, or <see langword="null"/> for an empty field (tracked).</summary>
    public decimal? Value => _root.Current;

    public decimal? Min => _root.MinBound;

    public decimal? Max => _root.MaxBound;

    public bool Disabled => _root.Disabled;

    public bool ReadOnly => _root.ReadOnly;

    /// <summary>Stepping up is possible now: enabled, editable, below <see cref="Max"/> (tracked).</summary>
    public bool CanIncrement => _root.CanIncrement;

    /// <summary>Stepping down is possible now (tracked).</summary>
    public bool CanDecrement => _root.CanDecrement;

    /// <summary>The input's id (the step buttons aim <c>aria-controls</c> at it).</summary>
    public string InputId { get; }

    public string? Label => _root.Label;

    /// <summary>What the input shows: the raw editable number while focused, the formatted value at rest (tracked).</summary>
    public string DisplayText => _root.Text;

    /// <summary>A decimal separator can be typed: false for a whole-number <c>TValue</c>.</summary>
    public bool AllowDecimal => _root.AllowDecimal;

    /// <summary>A minus sign can be typed: false when <see cref="Min"/> rules out negatives.</summary>
    public bool AllowNegative => _root.AllowNegative;

    public string DecimalSeparator => _root.DecimalSeparator;

    /// <summary>The input raised new text: parsed into the value, the text kept as typed.</summary>
    public void OnInput(string text) => _root.OnInput(text);

    /// <summary>The input gained focus: it shows the raw editable number.</summary>
    public void OnFocus() => _root.OnFocus();

    /// <summary>The input lost focus: a typed value is clamped, snapped and formatted.</summary>
    public void OnBlur() => _root.OnBlur();

    /// <summary>One step (<paramref name="direction"/> +1 or -1); <paramref name="large"/> for the large step.</summary>
    public void Step(int direction, bool large = false) => _root.StepBy(direction, large);

    public void GoToMin() => _root.GoToMin();

    public void GoToMax() => _root.GoToMax();

    /// <summary>A pointer pressed a step button: step once, then repeat until <see cref="PressEnd"/>.</summary>
    public void PressStart(int direction) => _root.PressStart(direction);

    public void PressEnd() => _root.PressEnd();

    /// <summary>The number field this part is inside. Call while building.</summary>
    public static InputNumberContext Current => Use(Context);
}

internal interface IInputNumberRoot
{
    decimal? Current { get; }
    decimal? MinBound { get; }
    decimal? MaxBound { get; }
    bool Disabled { get; }
    bool ReadOnly { get; }
    bool CanIncrement { get; }
    bool CanDecrement { get; }
    string? Label { get; }
    string Text { get; }
    bool AllowDecimal { get; }
    bool AllowNegative { get; }
    string DecimalSeparator { get; }
    void OnInput(string text);
    void OnFocus();
    void OnBlur();
    void StepBy(int direction, bool large);
    void GoToMin();
    void GoToMax();
    void PressStart(int direction);
    void PressEnd();
}

/// <summary>
/// Headless number field root (the WAI-ARIA spinbutton pattern). Renders no box: it owns the value,
/// the optional [<see cref="Min"/>, <see cref="Max"/>] bounds, the <see cref="Step"/> grid and the
/// disabled / read-only flags, and shares them with <see cref="BaseInputNumberGroup"/>,
/// <see cref="BaseInputNumberInput"/> and <see cref="BaseInputNumberStep"/>. The input shows the raw
/// editable number while focused and the <see cref="Format"/>ted value at rest, so grouping never
/// fights the caret. A step button pressed and held repeats.
/// </summary>
/// <typeparam name="TValue"><c>int</c>, <c>long</c>, <c>short</c>, <c>float</c>, <c>double</c> or
/// <c>decimal</c>, bare or nullable (only a nullable one can be empty). All math is decimal.</typeparam>
public sealed class BaseInputNumber<TValue> : Component
{
    /// <summary>Controlled value. Leave unset for uncontrolled. For a nullable <typeparamref name="TValue"/>, <see langword="null"/> is an empty field.</summary>
    public Signal<TValue>? Value { get; set; }

    /// <summary>Initial value when uncontrolled.</summary>
    public TValue DefaultValue { get; set; } = default!;

    /// <summary>Called with the new value when the user changes it.</summary>
    public Action<TValue>? OnValueChange { get; set; }

    /// <summary>Lowest allowed value. Omit for unbounded below (the type's own range still applies).</summary>
    public double? Min { get; set; }

    /// <summary>Highest allowed value.</summary>
    public double? Max { get; set; }

    /// <summary>The grid the value snaps to and one arrow or button press moves. Defaults to <c>1</c>.</summary>
    public double Step { get; set; } = 1;

    /// <summary>The jump for Shift+Arrow. Defaults to <c>10</c>.</summary>
    public double LargeStep { get; set; } = 10;

    /// <summary>.NET format string for the display at rest (<c>"N2"</c>, <c>"C"</c>, <c>"P0"</c>). Omit for a plain number.</summary>
    public string? Format { get; set; }

    /// <summary>Culture for formatting and parsing. Defaults to the current culture.</summary>
    public CultureInfo? Culture { get; set; }

    public bool Disabled { get; set; }

    /// <summary>
    /// The form field name. When set, a hidden input posts the number as a native number input writes
    /// it (<c>1234.5</c>); an empty field posts nothing.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>Show the value but block any change.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Accessible label for the input, when there is no visible one.</summary>
    public string? Label { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var root = new NumberRoot(this);
        var context = new InputNumberContext(root, UseId("bz-input-number") + "-input");
        Provide(InputNumberContext.Context, context);
        OnCleanup(root.PressEnd);
        root.WatchValue();

        var name = Name;
        var disabled = Disabled;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => new Content[]
        {
            child is null ? Spread() : child,
            name is null
                ? Spread()
                : When(() => root.Current is not null, () => Input(
                    Type("hidden"),
                    Attr("name", name),
                    Html.Value(() => root.Current?.ToString(CultureInfo.InvariantCulture) ?? ""),
                    disabled ? Attr("disabled", "") : Spread())),
        }));
    }

    private sealed class NumberRoot(BaseInputNumber<TValue> p) : IInputNumberRoot
    {
        // The hold-to-repeat cadence: a press steps once, waits, then repeats.
        private const int RepeatDelay = 300;
        private const int RepeatInterval = 60;

        private readonly Controllable<TValue> _state = new(p.Value, p.DefaultValue, p.OnValueChange);
        private readonly Signal<string> _text = new("");
        private readonly CultureInfo _culture = p.Culture ?? CultureInfo.CurrentCulture;
        private readonly string? _format = p.Format;
        private bool _focused;
        private bool _typed;
        private decimal? _lastSeen;
        private bool _seen;
        private CancellationTokenSource? _repeat;

        public decimal? Current => InputNumberValue<TValue>.ToDecimal(_state.Value);

        private decimal? Peek => InputNumberValue<TValue>.ToDecimal(_state.Signal.Peek());

        public decimal? MinBound { get; } = p.Min is { } m ? InputNumberValue<TValue>.Saturate(m) : null;

        public decimal? MaxBound { get; } = p.Max is { } m ? InputNumberValue<TValue>.Saturate(m) : null;

        private decimal EffectiveStep => p.Step > 0 ? InputNumberValue<TValue>.Saturate(p.Step) : 1;

        private decimal EffectiveLargeStep => p.LargeStep > 0 ? InputNumberValue<TValue>.Saturate(p.LargeStep) : EffectiveStep;

        public bool Disabled { get; } = p.Disabled;

        public bool ReadOnly { get; } = p.ReadOnly;

        public string? Label { get; } = p.Label;

        public bool CanIncrement => !Disabled && !ReadOnly && (MaxBound is not { } max || (Current ?? MinBound ?? 0) < max);

        public bool CanDecrement => !Disabled && !ReadOnly && (MinBound is not { } min || (Current ?? MaxBound ?? 0) > min);

        public string Text => _text.Value;

        public bool AllowDecimal => !InputNumberValue<TValue>.Integral;

        public bool AllowNegative => MinBound is not { } floor || floor < 0;

        public string DecimalSeparator => _culture.NumberFormat.NumberDecimalSeparator;

        // At rest the text follows the value. While the user is mid-edit the text is theirs, except
        // for a change the caller drove (a reset button): that has to reach the display, unless the
        // text already spells that value ("40." while 40 lands is the user's).
        public void WatchValue() => _ = new Effect(() =>
        {
            var current = Current;   // the one tracked read; the rest peeks
            {
                if (!_focused)
                {
                    _text.Value = FormatValue(current);
                }
                else if (_seen && current != _lastSeen && !TextRepresents(current))
                {
                    _text.Value = RawValue(current);
                }

                _lastSeen = current;
                _seen = true;
            }
        });

        private bool TextRepresents(decimal? value) =>
            string.IsNullOrWhiteSpace(_text.Peek()) ? value is null : TryParse(_text.Peek(), out var typed) && typed == value;

        // The user typed: keep the text as typed (so the caret holds) and parse it into the value,
        // clamped live; snapping waits for blur so partial decimals ("1.") survive.
        public void OnInput(string text)
        {
            if (Disabled || ReadOnly)
            {
                return;
            }

            _text.Value = text;
            _typed = true;
            if (string.IsNullOrWhiteSpace(text))
            {
                if (InputNumberValue<TValue>.Nullable)
                {
                    Commit(null);
                }

                return;
            }

            if (TryParse(text, out var parsed))
            {
                Commit(Clamp(parsed));
            }
        }

        public void OnFocus()
        {
            _focused = true;
            _typed = false;
            _text.Value = RawValue(Peek);   // strip grouping and currency so it is cleanly editable
        }

        // Leaving commits what was typed: clamp, snap, then show it formatted. An empty or
        // unparseable field on a non-nullable TValue reverts to the last good value. A field the user
        // only passed through keeps the value as the app set it, off-grid or not.
        public void OnBlur()
        {
            _focused = false;
            PressEnd();
            var typed = _typed;
            _typed = false;
            if (Disabled || ReadOnly || !typed)
            {
                _text.Value = FormatValue(Peek);
                return;
            }

            var text = _text.Peek();
            decimal? committed =
                string.IsNullOrWhiteSpace(text) ? (InputNumberValue<TValue>.Nullable ? null : Peek)
                : TryParse(text, out var parsed) ? Snap(Clamp(parsed))
                : Peek;
            Commit(committed);
            _text.Value = FormatValue(committed);
        }

        public void StepBy(int direction, bool large)
        {
            if (Disabled || ReadOnly)
            {
                return;
            }

            SetValue((Peek ?? StartFrom()) + (direction * (large ? EffectiveLargeStep : EffectiveStep)));
        }

        public void GoToMin()
        {
            if (!Disabled && !ReadOnly && MinBound is { } m)
            {
                SetValue(m);
            }
        }

        public void GoToMax()
        {
            if (!Disabled && !ReadOnly && MaxBound is { } m)
            {
                SetValue(m);
            }
        }

        public void PressStart(int direction)
        {
            if (Disabled || ReadOnly)
            {
                return;
            }

            PressEnd();
            _repeat = new CancellationTokenSource();
            var seed = SetValue((Peek ?? StartFrom()) + (direction * EffectiveStep));
            _ = RepeatAsync(direction, seed, _repeat.Token);
        }

        public void PressEnd()
        {
            _repeat?.Cancel();
            _repeat?.Dispose();
            _repeat = null;
        }

        // Carries the running total rather than re-reading the value, which a controlling caller may
        // not have written back yet.
        private async Task RepeatAsync(int direction, decimal seed, CancellationToken token)
        {
            try
            {
                await Task.Delay(RepeatDelay, token);
                var pending = seed;
                while (!token.IsCancellationRequested)
                {
                    var next = Snap(Clamp(pending + (direction * EffectiveStep)));
                    if (next == pending)
                    {
                        break;   // pinned at a bound
                    }

                    pending = next;
                    Scheduler.Batch(() => SetValue(next));
                    await Task.Delay(RepeatInterval, token);
                }
            }
            catch (OperationCanceledException)
            {
                // released
            }
        }

        private decimal SetValue(decimal raw)
        {
            var next = Snap(Clamp(raw));
            Commit(next);
            // A step replaces the shown text too: raw while editing, formatted at rest.
            _text.Value = _focused ? RawValue(next) : FormatValue(next);
            return next;
        }

        // Sets the value only, never the text, so live typing keeps the caret.
        private void Commit(decimal? next)
        {
            if (next == Peek)
            {
                return;
            }

            _lastSeen = next;   // our own change: the watcher must not rewrite the text for it
            _state.Set(InputNumberValue<TValue>.FromDecimal(next));
        }

        // Where stepping starts from an empty field: the nearest bound to 0, else 0.
        private decimal StartFrom() => MinBound ?? MaxBound ?? 0;

        internal decimal Clamp(decimal value)
        {
            if (MinBound is { } min)
            {
                value = Math.Max(value, min);
            }

            if (MaxBound is { } max)
            {
                value = Math.Min(value, max);
            }

            return Math.Min(Math.Max(value, InputNumberValue<TValue>.RangeMin), InputNumberValue<TValue>.RangeMax);
        }

        // Snap to the Step grid measured from Min (or 0), in decimal end to end.
        internal decimal Snap(decimal value)
        {
            try
            {
                var origin = MinBound ?? 0;
                var steps = decimal.Round((value - origin) / EffectiveStep, MidpointRounding.AwayFromZero);
                var snapped = Clamp(origin + (steps * EffectiveStep));
                return decimal.Round(snapped, Math.Max(DecimalsOf(EffectiveStep), DecimalsOf(origin)));
            }
            catch (OverflowException)
            {
                return Clamp(value);
            }
        }

        private static int DecimalsOf(decimal value)
        {
            var text = value.ToString(CultureInfo.InvariantCulture);
            var dot = text.IndexOf('.');
            return dot < 0 ? 0 : Math.Min(text.Length - dot - 1, 15);
        }

        private bool TryParse(string text, out decimal value) => InputNumberValue<TValue>.TryParse(text, _culture, out value);

        private string FormatValue(decimal? value) => value is { } v ? v.ToString(_format ?? "0.######", _culture) : "";

        // Every decimal the value has: the edit text is what blur parses back.
        private string RawValue(decimal? value) =>
            value is { } v ? v.ToString("0.############################", InputNumberValue<TValue>.EditFormat(_culture)) : "";
    }
}

/// <summary>
/// The group (<c>role="group"</c>) that lines the input up with the step buttons and reads as one
/// control; <c>data-disabled</c> / <c>data-readonly</c> let the style dim the whole shell.
/// </summary>
public sealed class BaseInputNumberGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = InputNumberContext.Current;
        var dir = BaseDirectionProvider.Current;
        return Div(
            Attr("role", "group"),
            Attr("data-bz-input-number-group", ""),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            ctx.Disabled ? Attr("data-disabled", "") : Spread(),
            ctx.ReadOnly ? Attr("data-readonly", "") : Spread(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The text box of a number field (<c>role="spinbutton"</c>). Shows the value (raw while focused,
/// formatted at rest) and reports it through <c>aria-valuenow</c> / <c>valuemin</c> / <c>valuemax</c>.
/// The arrow keys step (Shift for the large step), Home / End jump to the bounds. It is
/// <c>type="text"</c>: ts/inputNumber.ts refuses characters that can never be part of a number.
/// </summary>
public sealed class BaseInputNumberInput : Component
{
    private Element? _element;

    /// <summary>Focuses the input.</summary>
    public void Focus() => _element?.Focus();

    protected override Node Build()
    {
        var ctx = InputNumberContext.Current;
        var scripts = BzScripts.Current;
        var input = Input(
            Id(ctx.InputId),
            Type("text"),
            Attr("role", "spinbutton"),
            Attr("inputmode", "decimal"),
            Attr("autocomplete", "off"),
            Attr("autocorrect", "off"),
            Attr("spellcheck", "false"),
            Html.Value(() => ctx.DisplayText),
            ctx.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("aria-valuenow", () => ctx.Value is { } v ? Num(v) : null),
            ctx.Min is { } mn ? Attr("aria-valuemin", Num(mn)) : Spread(),
            ctx.Max is { } mx ? Attr("aria-valuemax", Num(mx)) : Spread(),
            Attr("data-bz-input-number-input", ""),
            // A number reads left-to-right, minus first, even inside an RTL page.
            Attr("dir", "auto"),
            ctx.Disabled ? Attr("disabled", "") : Spread(),
            ctx.ReadOnly ? Attr("readonly", "") : Spread(),
            Splat(Attributes),
            OnInput(e => ctx.OnInput(e.Value)),
            On("focusin", ctx.OnFocus),
            On("focusout", ctx.OnBlur),
            OnKeyDown(e =>
            {
                if (ctx.Disabled || ctx.ReadOnly)
                {
                    return;
                }

                switch (e.Key)
                {
                    case "ArrowUp":
                        ctx.Step(1, e.Shift);
                        break;
                    case "ArrowDown":
                        ctx.Step(-1, e.Shift);
                        break;
                    case "Home":
                        ctx.GoToMin();
                        break;
                    case "End":
                        ctx.GoToMax();
                        break;
                }
            }));
        _element = input;

        var guarded = false;
        OnMount(() =>
        {
            guarded = true;
            scripts.Call("inputNumber", "guardNumeric", new BzArgs()
                .Element(input)
                .Object(o => o
                    .Name("decimal").Bool(ctx.AllowDecimal)
                    .Name("negative").Bool(ctx.AllowNegative)
                    .Name("separator").String(ctx.DecimalSeparator)));
        });
        OnCleanup(() =>
        {
            if (guarded)
            {
                scripts.Call("inputNumber", "releaseNumeric", new BzArgs().Element(input));
            }
        });
        return input;
    }

    private static string Num(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// A step button. Pressing it steps once, then repeats while held. The press keeps focus in the input
/// (its default is prevented), it is outside the tab order (the arrow keys step from the input), and
/// it disables itself at the bound it moves towards.
/// </summary>
public sealed class BaseInputNumberStep : Component
{
    public InputNumberStepDirection StepDirection { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = InputNumberContext.Current;
        var dir = BaseDirectionProvider.Current;
        var up = StepDirection == InputNumberStepDirection.Increment;
        return Button(
            Type("button"),
            Attr("tabindex", "-1"),
            Attr("aria-label", up ? "Increase" : "Decrease"),
            Attr("data-bz-input-number-step", ""),
            Attr("data-direction", up ? "increment" : "decrement"),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            Attr("disabled", () => (up ? ctx.CanIncrement : ctx.CanDecrement) ? null : ""),
            Splat(Attributes),
            On("pointerdown", e =>
            {
                if (e.Button == 0)
                {
                    ctx.PressStart(up ? 1 : -1);
                }
            }, NetWasm.UI.Dom.ListenerFlags.PreventDefault),
            On("pointerup", ctx.PressEnd),
            On("pointerleave", ctx.PressEnd),
            On("pointercancel", ctx.PressEnd),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The per-<typeparamref name="TValue"/> seam of <see cref="BaseInputNumber{TValue}"/>: validates the
/// type once (<c>int</c>, <c>long</c>, <c>short</c>, <c>float</c>, <c>double</c>, <c>decimal</c>, bare
/// or nullable) and converts between it and the <see cref="decimal"/> all the math runs in. Parsing is
/// per type: an integral <typeparamref name="TValue"/> rejects "2.7" instead of truncating it.
/// </summary>
internal static class InputNumberValue<TValue>
{
    /// <summary>Whether <typeparamref name="TValue"/> is nullable: only then does an empty field mean "no value".</summary>
    public static readonly bool Nullable;

    public static readonly decimal RangeMin;

    public static readonly decimal RangeMax;

    private static readonly TypeCode Code;

    /// <summary>A whole-number type: a decimal separator can never be part of a valid entry.</summary>
    public static bool Integral => Code is TypeCode.Int32 or TypeCode.Int64 or TypeCode.Int16;

    static InputNumberValue()
    {
        var target = System.Nullable.GetUnderlyingType(typeof(TValue));
        Nullable = target is not null;
        target ??= typeof(TValue);
        Code = System.Type.GetTypeCode(target);

        (RangeMin, RangeMax) = Code switch
        {
            TypeCode.Int32 => (int.MinValue, (decimal)int.MaxValue),
            TypeCode.Int64 => (long.MinValue, (decimal)long.MaxValue),
            TypeCode.Int16 => (short.MinValue, (decimal)short.MaxValue),
            TypeCode.Single or TypeCode.Double or TypeCode.Decimal => (decimal.MinValue, decimal.MaxValue),
            _ => throw new InvalidOperationException($"The type '{typeof(TValue)}' is not a supported numeric type."),
        };
    }

    public static decimal? ToDecimal(TValue value) => value switch
    {
        null => null,
        int i => i,
        long l => l,
        short s => s,
        float f => Saturate(f),
        double d => Saturate(d),
        decimal m => m,
        _ => null,
    };

    /// <summary>Converts back. <see langword="null"/> only flows for a nullable <typeparamref name="TValue"/>.</summary>
    public static TValue FromDecimal(decimal? value)
    {
        if (value is null)
        {
            return default!;
        }

        var v = Math.Min(Math.Max(value.Value, RangeMin), RangeMax);
        object boxed = Code switch
        {
            TypeCode.Int32 => (int)decimal.Round(v),
            TypeCode.Int64 => (long)decimal.Round(v),
            TypeCode.Int16 => (short)decimal.Round(v),
            TypeCode.Single => (float)v,
            TypeCode.Double => (double)v,
            _ => v,
        };
        return (TValue)boxed;
    }

    /// <summary>
    /// Parses the edit text in <typeparamref name="TValue"/>'s terms. The text never carries grouping,
    /// and "." always means the decimal point (numeric keypads emit it in every culture).
    /// </summary>
    public static bool TryParse(string text, CultureInfo culture, out decimal value)
    {
        var format = EditFormat(culture);
        var separator = format.NumberDecimalSeparator;
        if (separator != "." && text.IndexOf(separator, StringComparison.Ordinal) < 0)
        {
            text = text.Replace(".", separator);
        }

        switch (Code)
        {
            case TypeCode.Int32 when int.TryParse(text, IntegerStyles, format, out var i):
                value = i;
                return true;
            case TypeCode.Int64 when long.TryParse(text, IntegerStyles, format, out var l):
                value = l;
                return true;
            case TypeCode.Int16 when short.TryParse(text, IntegerStyles, format, out var s):
                value = s;
                return true;
            case TypeCode.Single or TypeCode.Double
                when double.TryParse(text, DecimalStyles, format, out var d) && !double.IsNaN(d) && !double.IsInfinity(d):
                value = Saturate(d);
                return true;
            case TypeCode.Decimal when decimal.TryParse(text, DecimalStyles, format, out var m):
                value = m;
                return true;
            default:
                value = 0;
                return false;
        }
    }

    /// <summary>The culture's number format with a plain "-" for the minus sign, which is what a keyboard types.</summary>
    internal static NumberFormatInfo EditFormat(CultureInfo culture)
    {
        var format = culture.NumberFormat;
        if (format.NegativeSign == "-")
        {
            return format;
        }

        format = (NumberFormatInfo)format.Clone();
        format.NegativeSign = "-";
        return format;
    }

    private const NumberStyles IntegerStyles = NumberStyles.Integer;
    private const NumberStyles DecimalStyles = NumberStyles.Integer | NumberStyles.AllowDecimalPoint;

    /// <summary>decimal's range is smaller than double's: clamp instead of throwing (NaN lands on 0).</summary>
    public static decimal Saturate(double value)
    {
        if (double.IsNaN(value))
        {
            return 0;
        }

        if (value >= (double)decimal.MaxValue)
        {
            return decimal.MaxValue;
        }

        if (value <= (double)decimal.MinValue)
        {
            return decimal.MinValue;
        }

        return (decimal)value;
    }

    /// <summary>A float through its shortest round-tripping text, so 0.1f is 0.1 and not 0.100000001490116.</summary>
    public static decimal Saturate(float value)
    {
        if (float.IsNaN(value))
        {
            return 0;
        }

        if (value >= (float)decimal.MaxValue)
        {
            return decimal.MaxValue;
        }

        if (value <= (float)decimal.MinValue)
        {
            return decimal.MinValue;
        }

        return decimal.Parse(value.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
