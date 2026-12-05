// Port of Blaizio.Ui/Components/Calendar/BzCalendar.razor.
// Left out / changed:
// - Days are DateTime (see BaseCalendar).
// - @bind-ValueFormatted is OnValueFormattedChange: called with the formatted single value whenever
//   it changes.
using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled calendar over <see cref="BaseCalendar"/>: forwards the API, supplies the chevrons and the
/// per-part classes. The cell size and radius come from <c>--cell-size</c> / <c>--cell-radius</c> on
/// the style's <c>.bz-calendar</c>.
/// </summary>
public sealed class BzCalendar : Component
{
    public CalendarMode Mode { get; set; } = CalendarMode.Single;

    public Signal<DateTime?>? Value { get; set; }

    public DateTime? DefaultValue { get; set; }

    public Action<DateTime?>? OnValueChange { get; set; }

    /// <summary>Called with the selected day formatted in the calendar's own culture, calendar and digits (single mode).</summary>
    public Action<string?>? OnValueFormattedChange { get; set; }

    public Signal<IReadOnlyList<DateTime>>? Values { get; set; }

    public IReadOnlyList<DateTime>? DefaultValues { get; set; }

    public Action<IReadOnlyList<DateTime>>? OnValuesChange { get; set; }

    public Signal<DateRange>? Range { get; set; }

    public DateRange DefaultRange { get; set; }

    public Action<DateRange>? OnRangeChange { get; set; }

    /// <summary>Accessible name of the caption's month picker.</summary>
    public string MonthDropdownLabel { get; set; } = "Month";

    /// <summary>Accessible name of the caption's year picker.</summary>
    public string YearDropdownLabel { get; set; } = "Year";

    public string PreviousMonthAriaLabel { get; set; } = "Go to the previous month";

    public string NextMonthAriaLabel { get; set; } = "Go to the next month";

    public Signal<DateTime>? Month { get; set; }

    public DateTime? DefaultMonth { get; set; }

    public Action<DateTime>? OnMonthChange { get; set; }

    public int NumberOfMonths { get; set; } = 1;

    public DayOfWeek? WeekStartsOn { get; set; }

    public CalendarCaptionLayout CaptionLayout { get; set; } = CalendarCaptionLayout.Label;

    public int? FromYear { get; set; }

    public int? ToYear { get; set; }

    public bool ShowOutsideDays { get; set; } = true;

    public bool ShowWeekNumber { get; set; }

    public string WeekNumberLabel { get; set; } = "Week";

    public DateTime? Min { get; set; }

    public DateTime? Max { get; set; }

    public Func<DateTime, bool>? DisabledSelector { get; set; }

    public bool Disabled { get; set; }

    public CultureInfo? Culture { get; set; }

    public bool NativeDigits { get; set; } = true;

    public Slot<CalendarDayContext>? DayContent { get; set; }

    public DateTime? Today { get; set; }

    public Direction? Dir { get; set; }

    internal const string RootClasses = "bz-calendar group/calendar w-fit";

    // The caption pickers, stripped to a compact borderless caption button.
    internal const string CaptionTrigger =
        "!h-8 w-auto gap-1 rounded-md !border-0 !bg-transparent !px-2 !shadow-none font-medium transition-colors " +
        "hover:!bg-accent hover:!text-accent-foreground";

    internal const string NavButton =
        "absolute top-0 z-10 inline-flex size-(--cell-size) items-center justify-center rounded-md bg-transparent p-0 text-sm " +
        "font-medium transition-colors outline-none select-none hover:bg-accent hover:text-accent-foreground " +
        "focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:border-ring " +
        "aria-disabled:pointer-events-none aria-disabled:opacity-50 " +
        "[&>svg]:size-4 [&>svg]:shrink-0 rtl:[&>svg]:-scale-x-100";

    internal const string DayCell =
        "relative aspect-square h-full w-full p-0 text-center select-none " +
        "[&[data-range-middle]]:bg-accent " +
        "[&[data-range-start]]:bg-accent [&[data-range-start]]:rounded-l-(--cell-radius) " +
        "[&[data-range-end]]:bg-accent [&[data-range-end]]:rounded-r-(--cell-radius)";

    internal const string DayButton =
        "relative flex aspect-square size-auto w-full min-w-(--cell-size) items-center justify-center " +
        "rounded-(--cell-radius) text-sm leading-none font-normal transition-colors outline-none select-none " +
        "hover:bg-accent hover:text-accent-foreground " +
        "focus-visible:z-10 focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:border-ring " +
        // Today is a marker (primary text, heavier), not a fill, so it never competes with the selection.
        "data-[today]:font-semibold data-[today]:text-primary " +
        "data-[range-middle]:bg-accent data-[range-middle]:text-accent-foreground data-[range-middle]:rounded-none " +
        "data-[selected-single]:bg-primary data-[selected-single]:text-primary-foreground data-[selected-single]:hover:bg-primary " +
        "data-[range-start]:bg-primary data-[range-start]:text-primary-foreground data-[range-start]:rounded-l-(--cell-radius) " +
        "data-[range-end]:bg-primary data-[range-end]:text-primary-foreground data-[range-end]:rounded-r-(--cell-radius) " +
        // Dark: the button's 85% primary fill, for AA contrast at 14px.
        "dark:data-[selected-single]:bg-[color-mix(in_oklab,var(--primary)_85%,black)] " +
        "dark:data-[selected-single]:hover:bg-[color-mix(in_oklab,var(--primary)_85%,black)] " +
        "dark:data-[range-start]:bg-[color-mix(in_oklab,var(--primary)_85%,black)] " +
        "dark:data-[range-end]:bg-[color-mix(in_oklab,var(--primary)_85%,black)] " +
        "data-[today]:data-[selected-single]:text-primary-foreground " +
        "data-[today]:data-[range-start]:text-primary-foreground data-[today]:data-[range-end]:text-primary-foreground " +
        "data-[today]:data-[range-middle]:text-accent-foreground " +
        // Outside days: muted-foreground alone, which stays above 4.5:1.
        "data-[outside]:text-muted-foreground " +
        "aria-disabled:text-muted-foreground aria-disabled:opacity-50 aria-disabled:pointer-events-none";

    internal static readonly CalendarClassNames Classes = new()
    {
        Months = "relative flex flex-col gap-4 md:flex-row",
        Month = "flex w-full flex-col gap-4",
        ButtonPrevious = NavButton + " start-0",
        ButtonNext = NavButton + " end-0",
        MonthCaption = "relative flex h-(--cell-size) w-full items-center justify-center px-(--cell-size)",
        CaptionLabel = "text-sm font-medium select-none",
        MonthGrid = "w-full border-collapse",
        Weekdays = "flex",
        Weekday = "text-muted-foreground flex-1 rounded-(--cell-radius) text-[0.8rem] font-normal select-none",
        WeekNumberHeader = "me-2 flex w-(--cell-size) items-center justify-center text-[0.8rem] select-none",
        WeekNumber = "text-muted-foreground me-2 flex w-(--cell-size) items-center justify-center text-[0.8rem] select-none",
        Week = "mt-2 flex w-full",
        Day = DayCell,
        DayButton = DayButton,
    };

    protected override Node Build()
    {
        // Single mode keeps its value here when uncontrolled, so the formatted output can follow it.
        var value = Value ?? new Signal<DateTime?>(DefaultValue);
        var onFormatted = OnValueFormattedChange;
        if (onFormatted is not null && Mode == CalendarMode.Single)
        {
            var (culture, digits) = (Culture, NativeDigits);
            string? last = null;
            var first = true;
            _ = new Effect(() =>
            {
                var formatted = value.Value is { } date ? FormatValue(date, culture ?? CultureInfo.CurrentCulture, digits) : null;
                if (first || formatted != last)
                {
                    first = false;
                    last = formatted;
                    onFormatted(formatted);
                }
            });
        }

        var (monthLabel, yearLabel) = (MonthDropdownLabel, YearDropdownLabel);
        // A pick moves the grid, which rebuilds the caption: the picker that was used takes focus back
        // in its new caption, as upstream's re-rendered select keeps it.
        string? refocus = null;
        return new BaseCalendar
        {
            Mode = Mode,
            Value = value,
            OnValueChange = OnValueChange,
            Values = Values,
            DefaultValues = DefaultValues,
            OnValuesChange = OnValuesChange,
            Range = Range,
            DefaultRange = DefaultRange,
            OnRangeChange = OnRangeChange,
            Month = Month,
            DefaultMonth = DefaultMonth,
            OnMonthChange = OnMonthChange,
            NumberOfMonths = NumberOfMonths,
            WeekStartsOn = WeekStartsOn,
            ShowOutsideDays = ShowOutsideDays,
            ShowWeekNumber = ShowWeekNumber,
            WeekNumberLabel = WeekNumberLabel,
            PreviousMonthAriaLabel = PreviousMonthAriaLabel,
            NextMonthAriaLabel = NextMonthAriaLabel,
            CaptionLayout = CaptionLayout,
            FromYear = FromYear,
            ToYear = ToYear,
            Min = Min,
            Max = Max,
            DisabledSelector = DisabledSelector,
            Disabled = Disabled,
            Culture = Culture,
            NativeDigits = NativeDigits,
            Today = Today,
            Dir = Dir,
            DayContent = DayContent,
            ClassNames = Classes,
            Attributes = [Class(RootClasses), Splat(Attributes)],
            PreviousIcon = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronLeft }),
            NextIcon = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronRight }),
            MonthCaption = new Slot<CalendarCaptionContext>(caption =>
            {
                var row = Div(
                    Class("flex items-center justify-center gap-1 text-sm font-medium"),
                    caption.ShowMonthDropdown
                        ? Picker(monthLabel, caption.MonthNumber, caption.Months, m => { refocus = "month"; caption.MonthSelected(m); })
                        : Span(Class("px-1"), caption.MonthName),
                    caption.ShowYearDropdown
                        ? Picker(yearLabel, caption.Year, caption.Years, y => { refocus = "year"; caption.YearSelected(y); })
                        : Span(Class("px-1"), caption.YearLabel));
                if (refocus is { } which)
                {
                    refocus = null;
                    OnMount(() =>
                    {
                        // The month picker comes first in the caption, the year picker last.
                        if (which == "month")
                        {
                            row.FocusFirst();
                        }
                        else
                        {
                            row.FocusLast();
                        }
                    });
                }

                return row;
            }),
        }.Render();
    }

    // A caption picker: a BzSelect whose trigger is stripped to a compact caption button.
    private static Node Picker(string label, int current, IReadOnlyList<CalendarOption> options, Action<int> commit)
    {
        var items = new Content[options.Count];
        for (var i = 0; i < options.Count; i++)
        {
            var o = options[i];
            items[i] = new BzSelectItem { Value = o.Value.ToString(CultureInfo.InvariantCulture), ChildContent = new Slot(() => o.Label) };
        }

        return new BzSelect
        {
            DefaultValue = current.ToString(CultureInfo.InvariantCulture),
            OnValueChange = v =>
            {
                if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    commit(number);
                }
            },
            ChildContent = new Slot(() => new Content[]
            {
                new BzSelectTrigger
                {
                    AriaLabel = label,
                    Attributes = [Class(CaptionTrigger)],
                    ChildContent = new Slot(() => new BzSelectValue()),
                },
                new BzSelectContent { ChildContent = new Slot(() => items) },
            }),
        }.Render();
    }

    /// <summary>
    /// Formats a day in a culture's own calendar (Gregorian, Persian, Hijri) with native month names and
    /// digits, the way the grid draws it. Omit the culture for the invariant one.
    /// </summary>
    public static string FormatValue(DateTime date, CultureInfo? culture = null, bool nativeDigits = true)
    {
        var effective = culture ?? CultureInfo.InvariantCulture;
        var system = new CalendarSystem(effective);
        string Number(int value) =>
            nativeDigits ? CalendarSystem.Digits(value, effective) : value.ToString(CultureInfo.InvariantCulture);
        return $"{system.MonthName(effective, system.GetMonth(date))} {Number(system.GetDayOfMonth(date))}, {Number(system.GetYear(date))}";
    }
}
