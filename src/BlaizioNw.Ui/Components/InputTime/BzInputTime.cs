// Port of Blaizio.Ui/Components/InputTime (BzInputTime.razor, InputTimeHourCycle.cs).
// Left out: @bind-Value (here Value / DefaultValue / OnValueChange), FocusAsync's FocusOptions (here
// Focus()), the JSDisconnectedException handling. TimeOnly does not exist on netstandard2.1: the
// value is a TimeSpan? holding the time of day. Upstream sends its Class to the root and every other
// attribute to the input; here Attributes (class included) go to the root, as on every component,
// and InputAttributes to the native input (Auto) or the segment row.
using System;
using System.Globalization;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How an <see cref="BzInputTime"/> presents the hour.</summary>
public enum InputTimeHourCycle
{
    /// <summary>The browser's own convention (a native time input). The default.</summary>
    Auto,

    /// <summary>Always 12-hour with an AM/PM toggle, whatever the browser locale.</summary>
    TwelveHour,

    /// <summary>Always 24-hour (00-23), whatever the browser locale.</summary>
    TwentyFourHour,
}

/// <summary>
/// Inline time field binding a time of day (<see cref="TimeSpan"/>). <see cref="HourCycle"/> picks
/// the face: <see cref="InputTimeHourCycle.Auto"/> is a native <c>&lt;input type="time"&gt;</c>; the
/// 12- and 24-hour faces are hand-rolled hour : minute (: second) segments: type digits (the focus
/// hops on once the segment is unambiguous), step with the arrow keys, toggle AM/PM by click, arrow,
/// or the A / P keys. Pairs with <see cref="BzCalendar"/> for a date-and-time picker.
/// </summary>
public sealed class BzInputTime : Component
{
    /// <summary>Controlled time of day. Leave unset for uncontrolled.</summary>
    public Signal<TimeSpan?>? Value { get; set; }

    /// <summary>Initial time when uncontrolled.</summary>
    public TimeSpan? DefaultValue { get; set; }

    /// <summary>Called with the new time (or <see langword="null"/> once a segment is cleared).</summary>
    public Action<TimeSpan?>? OnValueChange { get; set; }

    public InputTimeHourCycle HourCycle { get; set; } = InputTimeHourCycle.Auto;

    /// <summary>Show the seconds segment.</summary>
    public bool ShowSeconds { get; set; }

    /// <summary>Minute increment for the stepper when seconds are hidden. Defaults to 1.</summary>
    public int MinuteStep { get; set; } = 1;

    /// <summary>Show a leading clock icon. Defaults to <c>true</c>.</summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>Replaces the default clock icon.</summary>
    public Slot? Icon { get; set; }

    public bool Disabled { get; set; }

    /// <summary>
    /// The form field name. The time is posted as a native time input writes it (<c>14:30</c>, or
    /// <c>14:30:05</c> with <see cref="ShowSeconds"/>); an empty field posts nothing.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>Accessible name for the native time input (Auto face).</summary>
    public string AriaLabel { get; set; } = "Time";

    public string HourAriaLabel { get; set; } = "Hour";

    public string MinuteAriaLabel { get; set; } = "Minute";

    public string SecondAriaLabel { get; set; } = "Second";

    /// <summary>The 12-hour face's AM/PM toggle name; keep the AM / PM text in it.</summary>
    public string MeridiemAriaLabel { get; set; } = "AM or PM";

    public string AmLabel { get; set; } = "AM";

    public string PmLabel { get; set; } = "PM";

    /// <summary>Focus the field (the native input, or the first segment) when it appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Attributes for the native input (Auto) or the segment row (id, aria-*).</summary>
    public Content[] InputAttributes { get; set; } = [];

    private Element? _focusTarget;

    /// <summary>Focuses the native input, or the first segment.</summary>
    public void Focus() => _focusTarget?.Focus();

    // The wrapper draws the bz-input field box; the controls sit inside it chrome-stripped and the
    // box lights up on focus-within.
    internal const string RootClasses =
        "bz-input-time bz-input inline-flex w-fit items-center gap-2 " +
        "focus-within:border-ring focus-within:ring-ring/50 focus-within:ring-2 " +
        "data-disabled:pointer-events-none data-disabled:opacity-50";

    internal const string NativeInputClasses =
        "w-full min-w-0 appearance-none border-0 bg-transparent p-0 text-base shadow-none outline-none " +
        "tabular-nums md:text-sm disabled:cursor-not-allowed " +
        "[&::-webkit-calendar-picker-indicator]:hidden [&::-webkit-calendar-picker-indicator]:appearance-none";

    internal const string SegmentClasses =
        "w-[2.1ch] rounded-sm bg-transparent p-0 text-center text-base tabular-nums outline-none md:text-sm " +
        "placeholder:text-muted-foreground focus:bg-accent focus:text-accent-foreground " +
        "disabled:cursor-not-allowed selection:bg-transparent";

    // Shrunk to segment height: a standing button would tower over the digits it sits beside.
    internal const string MeridiemClasses = "ms-1.5 h-5 px-0.5 text-base tabular-nums md:text-sm";

    internal const string IconClasses = "text-muted-foreground pointer-events-none flex shrink-0 items-center";

    internal const string SeparatorClasses = "text-muted-foreground select-none";

    protected override Node Build()
    {
        var state = new Controllable<TimeSpan?>(Value, DefaultValue, OnValueChange);
        var model = new TimeSegments(HourCycle == InputTimeHourCycle.TwelveHour, ShowSeconds, MinuteStep);
        var disabled = Disabled;
        if (AutoFocus)
        {
            BzGuards.Install();
        }

        var icon = ShowIcon
            ? Span(Attr("data-slot", "input-time-icon"), Class(IconClasses),
                Icon is not null ? (Content)Icon : new BzIcon { Icon = BzGlyphs.Clock, Attributes = [Class("size-4")] })
            : Spread();

        Content body = HourCycle == InputTimeHourCycle.Auto
            ? NativeInput(state, model)
            : Segments(state, model);

        return Div(
            Attr("data-slot", "input-time"),
            disabled ? Attr("data-disabled", "") : Spread(),
            Primitive.Splat(Attributes, RootClasses),
            icon,
            body);
    }

    private Element NativeInput(Controllable<TimeSpan?> state, TimeSegments model)
    {
        var input = Input(
            Type("time"),
            Attr("step", model.StepSeconds.ToString(CultureInfo.InvariantCulture)),
            Html.Value(() => TimeSegments.FormatNative(state.Value, model.Seconds) ?? ""),
            Disabled ? Attr("disabled", "") : Spread(),
            Attr("data-slot", "input-time-input"),
            AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
            Class(NativeInputClasses),
            Attr("aria-label", AriaLabel),
            Name is not null ? Attr("name", Name) : Spread(),
            OnChange(e => state.Set(TimeSegments.ParseNative(e.Value))),
            Splat(InputAttributes));
        _focusTarget = input;
        return input;
    }

    private Content Segments(Controllable<TimeSpan?> state, TimeSegments model)
    {
        var disabled = Disabled;
        model.Load(state.Signal.Peek());
        TimeSpan? synced = state.Signal.Peek();

        // A value set from outside resyncs the buffers; the component's own writes do not.
        _ = new Effect(() =>
        {
            var current = state.Value;
            if (current != synced)
            {
                synced = current;
                model.Load(current);
            }
        });

        void Emit()
        {
            var next = model.Compose();
            synced = next;
            state.Set(next);
        }

        var refs = new Element?[3];

        Element Segment(TimePart part, string label)
        {
            Element? input = null;
            input = Input(
                Attr("inputmode", "numeric"),
                Attr("autocomplete", "off"),
                Attr("maxlength", "2"),
                Attr("placeholder", "--"),
                Html.Value(() => model.Shown(part)),
                disabled ? Attr("disabled", "") : Spread(),
                Attr("aria-label", label),
                Class(SegmentClasses),
                On("focusin", () => input!.Select()),
                On("focusout", () => model.StopTyping()),
                OnInput(e =>
                {
                    var done = model.Type(part, e.Value);
                    Emit();
                    if (done && model.Next(part) is { } next && refs[(int)next] is { } target)
                    {
                        target.Focus();
                    }
                }),
                Html.OnKeyDown(e =>
                {
                    if (model.Arrow(part, e.Key))
                    {
                        Emit();
                    }
                }));
            refs[(int)part] = input;
            return input;
        }

        var hour = Segment(TimePart.Hour, HourAriaLabel);
        var minute = Segment(TimePart.Minute, MinuteAriaLabel);
        var second = model.Seconds ? Segment(TimePart.Second, SecondAriaLabel) : null;
        _focusTarget = hour;

        var (am, pm) = (AmLabel, PmLabel);
        var meridiem = HourCycle == InputTimeHourCycle.TwelveHour
            ? new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.Sm,
                Disabled = disabled,
                OnClick = () =>
                {
                    model.ToggleMeridiem();
                    Emit();
                },
                Attributes =
                [
                    Attr("aria-label", MeridiemAriaLabel),
                    Class(MeridiemClasses),
                    Html.OnKeyDown(e =>
                    {
                        if (model.MeridiemKey(e.Key))
                        {
                            Emit();
                        }
                    }),
                ],
                ChildContent = new Slot(() => Text(() => model.Pm ? pm : am)),
            }
            : null;

        var name = Name;
        return Spread(
            HiddenInputs.Render(name, () => TimeSegments.FormatNative(state.Value, model.Seconds), () => disabled),
            // Time reads left-to-right even in RTL copy, so the segment row pins its direction.
            Div(
                Attr("dir", "ltr"),
                Class("flex items-center"),
                Attr("data-slot", "input-time-input"),
                AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
                Splat(InputAttributes),
                hour,
                Span(Class(SeparatorClasses), ":"),
                minute,
                second is not null ? Spread(Span(Class(SeparatorClasses), ":"), second) : Spread(),
                meridiem is not null ? (Content)meridiem : Spread()));
    }
}

/// <summary>The segments of a <see cref="BzInputTime"/>.</summary>
internal enum TimePart
{
    Hour,
    Minute,
    Second,
}

/// <summary>
/// What a digit segment does with the text it was given: the number it now holds, whether the
/// segment is complete (the focus hops on), and the text to keep showing while it is not.
/// </summary>
internal readonly record struct SegmentEntry(int? Number, bool Done, string? Typed);

/// <summary>Typing into a numeric segment, shared by the time and date fields.</summary>
internal static class DigitSegment
{
    /// <summary>
    /// Reads the segment's text: digits only, the last <paramref name="keep"/> of them, and a number
    /// past <paramref name="max"/> keeps only its last digit ("59" then "7" is 7, not a stuck 59).
    /// Complete once full, or once another digit could not fit (hour "3" on a 24-hour face).
    /// </summary>
    public static SegmentEntry Read(string? text, int keep, int max)
    {
        var digits = new string((text ?? "").Where(c => c is >= '0' and <= '9').ToArray());
        if (digits.Length == 0)
        {
            return new SegmentEntry(null, false, null);
        }

        if (digits.Length > keep)
        {
            digits = digits.Substring(digits.Length - keep);
        }

        var number = int.Parse(digits, CultureInfo.InvariantCulture);
        if (number > max)
        {
            number %= 10;
        }

        var done = digits.Length == keep || number * 10 > max;
        return new SegmentEntry(number, done, done ? null : number.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Wraps <paramref name="value"/> into <c>[min, max]</c>.</summary>
    public static int Wrap(int value, int min, int max)
    {
        var span = max - min + 1;
        return min + ((((value - min) % span) + span) % span);
    }

    public static string Pad(int? value, string format) =>
        value?.ToString(format, CultureInfo.InvariantCulture) ?? "";
}

/// <summary>
/// The segment buffers of a <see cref="BzInputTime"/> (24-hour internally) and the rules for typing
/// and stepping them. Signals, so the segments follow; pure otherwise, so it is tested directly.
/// </summary>
internal sealed class TimeSegments(bool twelveHour, bool seconds, int minuteStep)
{
    private readonly Signal<int?> _hour = new(null);
    private readonly Signal<int?> _minute = new(null);
    private readonly Signal<int?> _second = new(null);
    private readonly Signal<bool> _pm = new(false);
    private readonly Signal<TimePart?> _typing = new(null);
    private string? _typed;

    // Bumped on every keystroke: a segment's text is rewritten even when the value it shows did not
    // change (a letter typed into an empty segment is taken back out).
    private readonly Signal<int> _version = new(0);

    public bool Seconds => seconds;

    public bool Pm => _pm.Value;

    /// <summary>The native input's step in seconds: 1 with seconds, else the minute step.</summary>
    public int StepSeconds => seconds ? 1 : Clamp(minuteStep, 1, 59) * 60;

    public void Load(TimeSpan? time)
    {
        _typing.Value = null;
        _typed = null;
        _hour.Value = time?.Hours;
        _minute.Value = time?.Minutes;
        _second.Value = time?.Seconds;
        _pm.Value = time is { Hours: >= 12 };
    }

    /// <summary>The hour the segment shows: 1-12 on a 12-hour face, 0-23 otherwise.</summary>
    public int? DisplayHour => Display(_hour.Value);

    private int? Display(int? h) => h is not { } v ? null : twelveHour ? (v % 12 == 0 ? 12 : v % 12) : v;

    /// <summary>The text of one segment: what is being typed, else the padded value.</summary>
    public string Shown(TimePart part)
    {
        _ = _version.Value;
        if (_typing.Value == part && _typed is not null)
        {
            return _typed;
        }

        return DigitSegment.Pad(part switch
        {
            TimePart.Hour => DisplayHour,
            TimePart.Minute => _minute.Value,
            _ => _second.Value,
        }, "00");
    }

    public int Max(TimePart part) => part == TimePart.Hour ? (twelveHour ? 12 : 23) : 59;

    public int Min(TimePart part) => part == TimePart.Hour && twelveHour ? 1 : 0;

    /// <summary>Text arrived in a segment. Returns whether the focus should move on.</summary>
    public bool Type(TimePart part, string? text)
    {
        var entry = DigitSegment.Read(text, 2, Max(part));
        SetPart(part, entry.Number);
        _typed = entry.Typed;
        _typing.Value = entry.Typed is null ? null : part;
        _version.Value++;
        return entry.Done;
    }

    public void StopTyping() => _typing.Value = null;

    public TimePart? Next(TimePart part) => part switch
    {
        TimePart.Hour => TimePart.Minute,
        TimePart.Minute when seconds => TimePart.Second,
        _ => null,
    };

    /// <summary>ArrowUp / ArrowDown step a segment, wrapping. Returns whether the key was one.</summary>
    public bool Arrow(TimePart part, string key)
    {
        var step = key switch { "ArrowUp" => 1, "ArrowDown" => -1, _ => 0 };
        if (step == 0)
        {
            return false;
        }

        _typing.Value = null;
        if (part == TimePart.Minute && !seconds)
        {
            step *= Clamp(minuteStep, 1, 59);
        }

        var (min, max) = (Min(part), Max(part));
        var current = part switch
        {
            TimePart.Hour => Display(_hour.Peek()),
            TimePart.Minute => _minute.Peek(),
            _ => _second.Peek(),
        };

        // An empty segment: up starts at the lowest value, down at the last one on the step's grid
        // (59, or 45 for a quarter-hour step).
        var next = current is { } c
            ? DigitSegment.Wrap(c + step, min, max)
            : step > 0 ? min : DigitSegment.Wrap(min + step, min, max);
        SetPart(part, next);
        return true;
    }

    public void ToggleMeridiem()
    {
        var pm = !_pm.Peek();
        _pm.Value = pm;
        if (_hour.Peek() is { } h)
        {
            _hour.Value = pm ? (h % 12) + 12 : h % 12;
        }
    }

    /// <summary>Up / Down toggle AM/PM; A and P pick one. Returns whether anything changed.</summary>
    public bool MeridiemKey(string key)
    {
        var pm = _pm.Peek();
        var toggle = key.ToLowerInvariant() switch
        {
            "arrowup" or "arrowdown" => true,
            "a" => pm,
            "p" => !pm,
            _ => false,
        };
        if (toggle)
        {
            ToggleMeridiem();
        }

        return toggle;
    }

    private void SetPart(TimePart part, int? value)
    {
        switch (part)
        {
            case TimePart.Hour:
                _hour.Value = value is not { } h ? null : twelveHour ? (h % 12) + (_pm.Peek() ? 12 : 0) : h;
                break;
            case TimePart.Minute:
                _minute.Value = value;
                break;
            default:
                _second.Value = value;
                break;
        }
    }

    /// <summary>A time exists once hour and minute are both set (seconds default to 0).</summary>
    public TimeSpan? Compose() =>
        _hour.Peek() is { } h && _minute.Peek() is { } m
            ? new TimeSpan(h, m, seconds ? _second.Peek() ?? 0 : 0)
            : null;

    /// <summary>The 24-hour <c>HH:mm[:ss]</c> a native time input carries, whatever it displays.</summary>
    public static string? FormatNative(TimeSpan? time, bool seconds) =>
        time is { } t
            ? t.Hours.ToString("00", CultureInfo.InvariantCulture) + ":" + t.Minutes.ToString("00", CultureInfo.InvariantCulture)
              + (seconds ? ":" + t.Seconds.ToString("00", CultureInfo.InvariantCulture) : "")
            : null;

    /// <summary>Reads a native time input's value; anything else is no time.</summary>
    public static TimeSpan? ParseNative(string? text)
    {
        var parts = (text ?? "").Split(':');
        if (parts.Length is < 2 or > 3)
        {
            return null;
        }

        var numbers = new int[3];
        for (var i = 0; i < parts.Length; i++)
        {
            // Seconds may carry a fraction ("05.250"); the field keeps whole seconds.
            var part = i == 2 && parts[i].IndexOf('.') is var dot and > 0 ? parts[i].Substring(0, dot) : parts[i];
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return null;
            }
        }

        return numbers[0] < 24 && numbers[1] < 60 && numbers[2] < 60
            ? new TimeSpan(numbers[0], numbers[1], numbers[2])
            : null;
    }

    private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
}
