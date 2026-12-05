// Port of Blaizio.Ui/Components/InputDate/BzInputDate.razor.
// Left out: @bind-Value / @bind-CalendarOpen (here Value / DefaultValue / OnValueChange and
// CalendarOpen / DefaultCalendarOpen / OnCalendarOpenChange), FocusAsync's FocusOptions (here
// Focus()), the JSDisconnectedException handling. DateOnly does not exist on netstandard2.1: the
// value is a DateTime? whose date part counts. Upstream sends its Class to the root and every other
// attribute to the segment row; here Attributes (class included) go to the root, and
// InputAttributes to the segment row.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Inline date field, the date sibling of <see cref="BzInputTime"/>. <see cref="Format"/> drives the
/// segment order and separators (<c>"yyyy-MM-dd"</c> by default; any mix of d / M / y runs with
/// literal separators, such as <c>"dd/MM/yyyy"</c>). Type digits (the focus hops on once the segment
/// is unambiguous) or step with the arrow keys. <see cref="ShowCalendar"/> adds a trailing button
/// that opens a <see cref="BzCalendar"/> popup; picking a day fills the field and closes it.
/// </summary>
public sealed class BzInputDate : Component
{
    /// <summary>Controlled date (the date part counts). Leave unset for uncontrolled.</summary>
    public Signal<DateTime?>? Value { get; set; }

    /// <summary>Initial date when uncontrolled.</summary>
    public DateTime? DefaultValue { get; set; }

    /// <summary>Called with the new date (or <see langword="null"/> once a segment is cleared).</summary>
    public Action<DateTime?>? OnValueChange { get; set; }

    /// <summary>Segment layout: runs of <c>d</c>, <c>M</c> and <c>y</c> with literal separators between them.</summary>
    public string Format { get; set; } = "yyyy-MM-dd";

    /// <summary>Show a trailing button that opens a <see cref="BzCalendar"/> popup.</summary>
    public bool ShowCalendar { get; set; }

    /// <summary>Controlled open state of the calendar popup. It turns false when a day is picked, on Escape and on a press outside.</summary>
    public Signal<bool>? CalendarOpen { get; set; }

    public bool DefaultCalendarOpen { get; set; }

    public Action<bool>? OnCalendarOpenChange { get; set; }

    /// <summary>Earliest selectable day in the calendar popup.</summary>
    public DateTime? Min { get; set; }

    /// <summary>Latest selectable day in the calendar popup.</summary>
    public DateTime? Max { get; set; }

    /// <summary>Culture for the calendar popup's month and weekday names.</summary>
    public CultureInfo? Culture { get; set; }

    public string DayAriaLabel { get; set; } = "Day";

    public string MonthAriaLabel { get; set; } = "Month";

    public string YearAriaLabel { get; set; } = "Year";

    public string CalendarButtonAriaLabel { get; set; } = "Open calendar";

    public string CalendarAriaLabel { get; set; } = "Calendar";

    public string PreviousMonthAriaLabel { get; set; } = "Go to the previous month";

    public string NextMonthAriaLabel { get; set; } = "Go to the next month";

    /// <summary>Show a leading calendar icon. Defaults to <c>true</c>.</summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>Replaces the default leading icon.</summary>
    public Slot? Icon { get; set; }

    public bool Disabled { get; set; }

    /// <summary>The form field name: a hidden input posts the date as a native date input writes it (<c>2026-11-19</c>).</summary>
    public string? Name { get; set; }

    /// <summary>Focus the first segment when the field appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Attributes for the segment row (id, aria-*).</summary>
    public Content[] InputAttributes { get; set; } = [];

    private Element? _first;

    /// <summary>Focuses the first segment.</summary>
    public void Focus() => _first?.Focus();

    internal const string RootClasses =
        "bz-input-date bz-input inline-flex w-fit items-center gap-2 " +
        "focus-within:border-ring focus-within:ring-ring/50 focus-within:ring-2 " +
        "data-disabled:pointer-events-none data-disabled:opacity-50";

    internal const string SegmentClasses =
        "w-[2.1ch] rounded-sm bg-transparent p-0 text-center text-base tabular-nums outline-none md:text-sm " +
        "placeholder:text-muted-foreground focus:bg-accent focus:text-accent-foreground " +
        "disabled:cursor-not-allowed selection:bg-transparent";

    internal const string YearSegmentClasses =
        "w-[4.2ch] rounded-sm bg-transparent p-0 text-center text-base tabular-nums outline-none md:text-sm " +
        "placeholder:text-muted-foreground focus:bg-accent focus:text-accent-foreground " +
        "disabled:cursor-not-allowed selection:bg-transparent";

    // Only what the button does not already supply: the muted resting ink and the pull into the
    // field's end padding.
    internal const string CalendarButtonClasses = "text-muted-foreground -me-1 shrink-0";

    protected override Node Build()
    {
        var state = new Controllable<DateTime?>(Value, DefaultValue, OnValueChange);
        var model = new DateSegments(DateSegments.Tokenize(Format));
        var disabled = Disabled;
        if (AutoFocus)
        {
            BzGuards.Install();
        }

        model.Load(state.Signal.Peek());
        DateTime? synced = state.Signal.Peek()?.Date;
        _ = new Effect(() =>
        {
            var current = state.Value?.Date;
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

        var refs = new Dictionary<DatePart, Element>();
        Element Segment(DatePart part)
        {
            Element? input = null;
            input = Input(
                Attr("inputmode", "numeric"),
                Attr("autocomplete", "off"),
                Attr("maxlength", part == DatePart.Year ? "4" : "2"),
                Attr("placeholder", part == DatePart.Year ? "----" : "--"),
                Html.Value(() => model.Shown(part)),
                disabled ? Attr("disabled", "") : Spread(),
                Attr("aria-label", part switch { DatePart.Day => DayAriaLabel, DatePart.Month => MonthAriaLabel, _ => YearAriaLabel }),
                Class(part == DatePart.Year ? YearSegmentClasses : SegmentClasses),
                On("focusin", () => input!.Select()),
                On("focusout", () => model.StopTyping()),
                OnInput(e =>
                {
                    var done = model.Type(part, e.Value);
                    Emit();
                    if (done && model.Next(part) is { } next && refs.TryGetValue(next, out var target))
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
            refs[part] = input;
            _first ??= input;
            return input;
        }

        var row = model.Tokens
            .Select(t => t.Part is { } p ? (Content)Segment(p) : Span(Class("text-muted-foreground select-none"), t.Literal ?? ""))
            .ToArray();

        var icon = ShowIcon
            ? Span(Attr("data-slot", "input-date-icon"), Class("text-muted-foreground pointer-events-none flex shrink-0 items-center"),
                Icon is not null ? (Content)Icon : new BzIcon { Icon = BzGlyphs.Calendar, Attributes = [Class("size-4")] })
            : Spread();

        return Div(
            Attr("data-slot", "input-date"),
            disabled ? Attr("data-disabled", "") : Spread(),
            Primitive.Splat(Attributes, RootClasses),
            icon,
            HiddenInputs.Render(Name, () => state.Value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), () => disabled),
            // A date reads left-to-right even in RTL copy, so the segment row pins its direction.
            Div(
                Attr("dir", "ltr"),
                Class("flex items-center"),
                Attr("data-slot", "input-date-input"),
                AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
                Splat(InputAttributes),
                Spread(row)),
            ShowCalendar ? CalendarPopup(state, model, () => synced = model.Compose()) : Spread());
    }

    private Content CalendarPopup(Controllable<DateTime?> state, DateSegments model, Action markSynced)
    {
        var open = new Controllable<bool>(CalendarOpen, DefaultCalendarOpen, OnCalendarOpenChange);
        var disabled = Disabled;
        var buttonLabel = CalendarButtonAriaLabel;

        // The calendar gets a signal of its own: a press on the selected day reports null there (a
        // lone calendar toggles its date off), which in a field means "this one".
        var picked = new Signal<DateTime?>(state.Signal.Peek());
        _ = new Effect(() =>
        {
            var current = state.Value;
            if (picked.Peek() != current)
            {
                picked.Value = current;
            }
        });

        void OnPicked(DateTime? date)
        {
            if (date is { } day)
            {
                // The value first, then the close: a listener on both sees the pick while it is open.
                model.Load(day.Date);
                markSynced();
                state.Set(day.Date);
            }
            else
            {
                picked.Value = state.Signal.Peek();
            }

            open.Set(false);
        }

        // The popover writes a signal of its own and reports through OnOpenChange, which then
        // reaches the field's state and its caller.
        var popoverOpen = ColorPaint.Mirror(() => open.Value);

        return new BzPopover
        {
            Open = popoverOpen,
            OnOpenChange = open.Set,
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    // The trigger is a real BzButton wearing the popover's attributes: the style's
                    // radius, focus ring, disabled treatment and the aria-expanded fill come free.
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.IconXs,
                        Disabled = disabled,
                        Attributes = [Class(CalendarButtonClasses), Splat(p.Attributes), Attr("aria-label", buttonLabel)],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.CalendarDown, Attributes = [Class("size-4")] }),
                    }),
                },
                new BzPopoverContent
                {
                    Attributes = [Class("w-auto p-0"), Attr("aria-label", CalendarAriaLabel)],
                    ChildContent = new Slot(() => new BzCalendar
                    {
                        Value = picked,
                        OnValueChange = OnPicked,
                        DefaultMonth = state.Signal.Peek(),
                        Min = Min,
                        Max = Max,
                        Culture = Culture,
                        PreviousMonthAriaLabel = PreviousMonthAriaLabel,
                        NextMonthAriaLabel = NextMonthAriaLabel,
                        Attributes = [Class("p-3")],
                    }),
                },
            }),
        };
    }
}

/// <summary>The segments of a <see cref="BzInputDate"/>.</summary>
internal enum DatePart
{
    Day,
    Month,
    Year,
}

/// <summary>One piece of a date format: a segment, or a literal separator.</summary>
internal readonly record struct DateToken(DatePart? Part, string? Literal);

/// <summary>
/// The segment buffers of a <see cref="BzInputDate"/> and the rules for typing and stepping them.
/// Signals, so the segments follow; pure otherwise, so it is tested directly.
/// </summary>
internal sealed class DateSegments(IReadOnlyList<DateToken> tokens)
{
    private readonly Signal<int?> _day = new(null);
    private readonly Signal<int?> _month = new(null);
    private readonly Signal<int?> _year = new(null);
    private readonly Signal<DatePart?> _typing = new(null);
    private readonly Signal<int> _version = new(0);
    private string? _typed;

    public IReadOnlyList<DateToken> Tokens => tokens;

    /// <summary>
    /// Runs of d / M / y become segments; anything else is a literal separator. A format without all
    /// three falls back to <c>yyyy-MM-dd</c> rather than rendering nothing.
    /// </summary>
    public static IReadOnlyList<DateToken> Tokenize(string? format)
    {
        var tokens = new List<DateToken>();
        var literal = new StringBuilder();
        var seen = new HashSet<DatePart>();

        void FlushLiteral()
        {
            if (literal.Length > 0)
            {
                tokens.Add(new DateToken(null, literal.ToString()));
                literal.Clear();
            }
        }

        foreach (var c in format ?? "")
        {
            DatePart? part = c switch
            {
                'd' or 'D' => DatePart.Day,
                'M' => DatePart.Month,
                'y' or 'Y' => DatePart.Year,
                _ => null,
            };
            if (part is { } p)
            {
                // Repeated pattern characters (the "dd" run) collapse into the one segment.
                if (seen.Add(p))
                {
                    FlushLiteral();
                    tokens.Add(new DateToken(p, null));
                }
            }
            else
            {
                literal.Append(c);
            }
        }

        FlushLiteral();
        return seen.Count == 3
            ? tokens
            :
            [
                new DateToken(DatePart.Year, null), new DateToken(null, "-"),
                new DateToken(DatePart.Month, null), new DateToken(null, "-"),
                new DateToken(DatePart.Day, null),
            ];
    }

    public void Load(DateTime? date)
    {
        _typing.Value = null;
        _typed = null;
        _day.Value = date?.Day;
        _month.Value = date?.Month;
        _year.Value = date?.Year;
    }

    public string Shown(DatePart part)
    {
        _ = _version.Value;
        if (_typing.Value == part && _typed is not null)
        {
            return _typed;
        }

        return part switch
        {
            DatePart.Day => DigitSegment.Pad(_day.Value, "00"),
            DatePart.Month => DigitSegment.Pad(_month.Value, "00"),
            _ => DigitSegment.Pad(_year.Value, "0000"),
        };
    }

    public static int Max(DatePart part) => part switch { DatePart.Day => 31, DatePart.Month => 12, _ => 9999 };

    /// <summary>Text arrived in a segment. Returns whether the focus should move on.</summary>
    public bool Type(DatePart part, string? text)
    {
        var entry = DigitSegment.Read(text, part == DatePart.Year ? 4 : 2, Max(part));
        SetPart(part, entry.Number);
        _typed = entry.Typed;
        _typing.Value = entry.Typed is null ? null : part;
        _version.Value++;
        return entry.Done;
    }

    public void StopTyping() => _typing.Value = null;

    /// <summary>The segment after <paramref name="part"/> in the format's order.</summary>
    public DatePart? Next(DatePart part)
    {
        var order = tokens.Where(t => t.Part is not null).Select(t => t.Part!.Value).ToList();
        var index = order.IndexOf(part);
        return index >= 0 && index + 1 < order.Count ? order[index + 1] : null;
    }

    /// <summary>ArrowUp / ArrowDown step a segment, wrapping; the first arrow on an empty one lands on min / max.</summary>
    public bool Arrow(DatePart part, string key)
    {
        var step = key switch { "ArrowUp" => 1, "ArrowDown" => -1, _ => 0 };
        if (step == 0)
        {
            return false;
        }

        _typing.Value = null;
        var max = Max(part);
        var current = (part switch { DatePart.Day => _day.Peek(), DatePart.Month => _month.Peek(), _ => _year.Peek() })
            ?? (step > 0 ? max : 1);
        SetPart(part, DigitSegment.Wrap(current + step, 1, max));
        return true;
    }

    private void SetPart(DatePart part, int? value)
    {
        switch (part)
        {
            case DatePart.Day:
                _day.Value = value;
                break;
            case DatePart.Month:
                _month.Value = value;
                break;
            default:
                _year.Value = value;
                break;
        }
    }

    /// <summary>
    /// A date exists once all three segments hold a real part (a lone "0" is the start of "05", not
    /// a day yet); the day clamps to the month's length.
    /// </summary>
    public DateTime? Compose()
    {
        if (_day.Peek() is { } d and >= 1 && _month.Peek() is { } m and >= 1 && _year.Peek() is { } y and >= 1)
        {
            return new DateTime(y, m, Math.Min(d, DateTime.DaysInMonth(y, m)));
        }

        return null;
    }
}
