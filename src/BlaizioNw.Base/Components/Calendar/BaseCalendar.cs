// Port of Blaizio.Base/Components/Calendar/*.
//
// Differences from upstream, all forced by the platform:
// - Days are System.DateTime (the date part; the time is ignored and dropped), not DateOnly:
//   BlaizioNw.Base targets netstandard2.1, which has no DateOnly. CalendarSystem does its day
//   arithmetic in whole days, like upstream's DayNumber.
// - BaseCalendarMonth and BaseCalendarDay are not components a caller composes: upstream's root
//   renders them itself, and so does BaseCalendar here (CalendarMonthView / CalendarDayView, internal).
// - Left out: @bind plumbing (here Signal / Default* / On*Change per value), BlaizioOptions (app-wide
//   culture, week start and digits: here the culture's own, digits native by default as upstream's
//   options default), and Blazor's render/focus cycle: the grid rebuilds when the visible month
//   changes, every day's modifiers are reactive attributes, and focus moves straight to the day's
//   button (or once it is rendered, when the month had to change first).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>How a <see cref="BaseCalendar"/> interprets day clicks.</summary>
public enum CalendarMode
{
    /// <summary>One date. Another click replaces it; clicking the selected one clears it.</summary>
    Single,

    /// <summary>Any number of dates, each toggled by a click.</summary>
    Multiple,

    /// <summary>A start..end range in two clicks (a third starts over).</summary>
    Range,
}

/// <summary>How the month caption is rendered.</summary>
public enum CalendarCaptionLayout
{
    /// <summary>A read-only "Month Year" label (default).</summary>
    Label,

    /// <summary>Month and year pickers.</summary>
    Dropdown,

    /// <summary>A month picker; the year stays a label.</summary>
    DropdownMonths,

    /// <summary>A year picker; the month stays a label.</summary>
    DropdownYears,
}

/// <summary>
/// An inclusive span of days. Either end may be <see langword="null"/> mid-selection (the first click
/// sets <see cref="Start"/>).
/// </summary>
public readonly record struct DateRange(DateTime? Start, DateTime? End)
{
    /// <summary>Both ends are set.</summary>
    public bool IsComplete => Start is not null && End is not null;

    /// <summary>The two ends in order (both must be set).</summary>
    public (DateTime Low, DateTime High) Ordered()
    {
        var start = Start!.Value.Date;
        var end = End!.Value.Date;
        return start <= end ? (start, end) : (end, start);
    }

    /// <summary>With only a start, that day; with both ends, every day between them, inclusive.</summary>
    public bool Contains(DateTime date)
    {
        if (Start is not { } start)
        {
            return false;
        }

        date = date.Date;
        if (End is null)
        {
            return date == start.Date;
        }

        var (low, high) = Ordered();
        return date >= low && date <= high;
    }

    /// <summary>
    /// The range after a click on <paramref name="date"/>: the first click (or one after a complete
    /// range) starts over; the next sets the end, swapped when it lands before the start.
    /// </summary>
    public DateRange Click(DateTime date)
    {
        date = date.Date;
        if (Start is not { } start || IsComplete)
        {
            return new DateRange(date, null);
        }

        return date < start.Date ? new DateRange(date, start.Date) : new DateRange(start.Date, date);
    }
}

/// <summary>One option of a caption month or year picker.</summary>
public readonly record struct CalendarOption(int Value, string Label);

/// <summary>
/// What a <c>MonthCaption</c> template receives, so a styled layer can render the month and year pickers
/// with its own dropdown: the current month and year, the options, and the callbacks to commit a pick.
/// </summary>
public sealed class CalendarCaptionContext
{
    public int Year { get; init; }

    public int MonthNumber { get; init; }

    public string MonthName { get; init; } = "";

    /// <summary>The year in the culture's digits.</summary>
    public string YearLabel { get; init; } = "";

    public bool ShowMonthDropdown { get; init; }

    public bool ShowYearDropdown { get; init; }

    public IReadOnlyList<CalendarOption> Months { get; init; } = [];

    public IReadOnlyList<CalendarOption> Years { get; init; } = [];

    /// <summary>Jump to this month number in the current year.</summary>
    public Action<int> MonthSelected { get; init; } = _ => { };

    /// <summary>Jump to the current month in this year.</summary>
    public Action<int> YearSelected { get; init; } = _ => { };
}

/// <summary>What a <c>DayContent</c> template receives for one day.</summary>
public readonly record struct CalendarDayContext(
    DateTime Date,
    string DayLabel,
    bool IsToday,
    bool IsSelected,
    bool IsOutside,
    bool IsDisabled);

/// <summary>Per-part class names a styled layer threads through <see cref="BaseCalendar"/>. All optional.</summary>
public sealed record CalendarClassNames
{
    public string? Months { get; init; }

    public string? Month { get; init; }

    public string? ButtonPrevious { get; init; }

    public string? ButtonNext { get; init; }

    public string? MonthCaption { get; init; }

    public string? CaptionLabel { get; init; }

    public string? MonthGrid { get; init; }

    public string? Weekdays { get; init; }

    public string? Weekday { get; init; }

    public string? WeekNumberHeader { get; init; }

    public string? WeekNumber { get; init; }

    public string? Week { get; init; }

    public string? Day { get; init; }

    public string? DayButton { get; init; }
}

/// <summary>
/// Day arithmetic in a culture's own calendar: Gregorian for most locales, Persian for <c>fa-IR</c>,
/// Hijri (Umm al-Qura) for <c>ar-SA</c>. The value stays an absolute day; every month and year
/// decomposition goes through the culture's <see cref="Calendar"/>, so the grid lays out that locale's
/// months. A day outside the calendar's span is read as its nearest end, so nothing here throws.
/// </summary>
public readonly struct CalendarSystem
{
    private readonly Calendar _calendar;

    public CalendarSystem(CultureInfo culture) => _calendar = culture.DateTimeFormat.Calendar;

    /// <summary>The first day this calendar can express.</summary>
    public DateTime MinDate => _calendar.MinSupportedDateTime.Date;

    /// <summary>The last day this calendar can express.</summary>
    public DateTime MaxDate => _calendar.MaxSupportedDateTime.Date;

    public bool Supports(DateTime date) => date.Date >= MinDate && date.Date <= MaxDate;

    private DateTime Clamp(DateTime date)
    {
        date = date.Date;
        var (min, max) = (MinDate, MaxDate);
        return date < min ? min : date > max ? max : date;
    }

    private int ClampYear(int year) =>
        Math.Min(Math.Max(year, _calendar.GetYear(_calendar.MinSupportedDateTime)), _calendar.GetYear(_calendar.MaxSupportedDateTime));

    /// <summary>The day's number: days since 1 January of year 1 (upstream's <c>DateOnly.DayNumber</c>).</summary>
    public static long DayNumber(DateTime date) => date.Date.Ticks / TimeSpan.TicksPerDay;

    public static DateTime FromDayNumber(long number) => new(number * TimeSpan.TicksPerDay);

    public int GetYear(DateTime date) => _calendar.GetYear(Clamp(date));

    public int GetMonth(DateTime date) => _calendar.GetMonth(Clamp(date));

    public int GetDayOfMonth(DateTime date) => _calendar.GetDayOfMonth(Clamp(date));

    public int MonthsInYear(int year) => _calendar.GetMonthsInYear(ClampYear(year));

    /// <summary>Adds days, stopping at the calendar's first or last day.</summary>
    public DateTime AddDays(DateTime date, int days) =>
        FromDayNumber(Math.Min(Math.Max(DayNumber(date) + days, DayNumber(MinDate)), DayNumber(MaxDate)));

    public DateTime FirstOfMonth(DateTime date)
    {
        var d = Clamp(date);
        return _calendar.ToDateTime(_calendar.GetYear(d), _calendar.GetMonth(d), 1, 0, 0, 0, 0);
    }

    public DateTime LastOfMonth(DateTime date)
    {
        var d = Clamp(date);
        var year = _calendar.GetYear(d);
        var month = _calendar.GetMonth(d);
        return _calendar.ToDateTime(year, month, _calendar.GetDaysInMonth(year, month), 0, 0, 0, 0);
    }

    /// <summary>Adds calendar months (the day clamped to the new month's length), stopping at either end.</summary>
    public DateTime AddMonths(DateTime date, int months)
    {
        try
        {
            return _calendar.AddMonths(Clamp(date), months).Date;
        }
        catch (ArgumentException)
        {
            return months < 0 ? MinDate : MaxDate;
        }
    }

    public DateTime AddYears(DateTime date, int years)
    {
        try
        {
            return _calendar.AddYears(Clamp(date), years).Date;
        }
        catch (ArgumentException)
        {
            return years < 0 ? MinDate : MaxDate;
        }
    }

    public bool SameMonth(DateTime a, DateTime b)
    {
        var (da, db) = (Clamp(a), Clamp(b));
        return _calendar.GetYear(da) == _calendar.GetYear(db) && _calendar.GetMonth(da) == _calendar.GetMonth(db);
    }

    /// <summary>The first day of a calendar year and month (both clamped to valid ranges).</summary>
    public DateTime FromYearMonth(int year, int month)
    {
        year = ClampYear(year);
        month = Math.Min(Math.Max(month, 1), _calendar.GetMonthsInYear(year));
        try
        {
            return _calendar.ToDateTime(year, month, 1, 0, 0, 0, 0);
        }
        catch (ArgumentException)
        {
            // The first or last year of a system need not hold every month (Umm al-Qura ends mid-year).
            return year <= _calendar.GetYear(_calendar.MinSupportedDateTime) ? MinDate : FirstOfMonth(MaxDate);
        }
    }

    public int WeekOfYear(DateTime date, CultureInfo culture, DayOfWeek weekStart) =>
        _calendar.GetWeekOfYear(Clamp(date), culture.DateTimeFormat.CalendarWeekRule, weekStart);

    // Native month names for the calendars whose names a reduced ICU romanizes.
    private static readonly string[] PersianMonths =
        ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];

    private static readonly string[] HijriMonths =
        ["محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
         "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"];

    /// <summary>The month's name (1-based), in native script for Persian and Hijri calendars.</summary>
    public string MonthName(CultureInfo culture, int month)
    {
        if (month is >= 1 and <= 12)
        {
            if (_calendar is PersianCalendar)
            {
                return PersianMonths[month - 1];
            }

            if (_calendar is HijriCalendar or UmAlQuraCalendar)
            {
                return HijriMonths[month - 1];
            }
        }

        return culture.DateTimeFormat.GetMonthName(month);
    }

    /// <summary>ASCII digits in <paramref name="value"/> as the culture's native digits (a no-op for Latin ones).</summary>
    public static string Digits(string value, CultureInfo culture)
    {
        var native = culture.NumberFormat.NativeDigits;
        if (native.Length < 10 || native[0] == "0")
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            builder.Append(ch is >= '0' and <= '9' ? native[ch - '0'] : ch.ToString());
        }

        return builder.ToString();
    }

    public static string Digits(int value, CultureInfo culture) => Digits(value.ToString(CultureInfo.InvariantCulture), culture);

    /// <summary>
    /// The weeks of the grid for <paramref name="month"/>: whole weeks from the one holding its first day
    /// until its last day is covered. A padding day the calendar cannot express is <see langword="null"/>.
    /// </summary>
    public IReadOnlyList<DateTime?[]> Weeks(DateTime month, DayOfWeek weekStart)
    {
        month = FirstOfMonth(month);
        var first = DayNumber(MinDate);
        var last = DayNumber(MaxDate);
        var lastOfMonth = DayNumber(LastOfMonth(month));
        var lead = (7 + (int)month.DayOfWeek - (int)weekStart) % 7;
        var weeks = new List<DateTime?[]>();
        for (var start = DayNumber(month) - lead; start <= lastOfMonth; start += 7)
        {
            var week = new DateTime?[7];
            for (var i = 0; i < 7; i++)
            {
                var number = start + i;
                if (number >= first && number <= last)
                {
                    week[i] = FromDayNumber(number);
                }
            }

            weeks.Add(week);
        }

        return weeks;
    }

    /// <summary>
    /// Where a grid navigation key moves focus from <paramref name="origin"/>: a day, a week, the week's
    /// ends, a month (a year with Shift). Left and right swap under RTL.
    /// </summary>
    public DateTime Navigate(DateTime origin, string key, bool shift, bool rtl, DayOfWeek weekStart)
    {
        var offset = (7 + (int)origin.DayOfWeek - (int)weekStart) % 7;
        return key switch
        {
            "ArrowUp" => AddDays(origin, -7),
            "ArrowDown" => AddDays(origin, 7),
            "ArrowLeft" => AddDays(origin, rtl ? 1 : -1),
            "ArrowRight" => AddDays(origin, rtl ? -1 : 1),
            "Home" => AddDays(origin, -offset),
            "End" => AddDays(origin, 6 - offset),
            "PageUp" => shift ? AddYears(origin, -1) : AddMonths(origin, -1),
            "PageDown" => shift ? AddYears(origin, 1) : AddMonths(origin, 1),
            _ => origin.Date,
        };
    }
}

/// <summary>
/// What a <see cref="BaseCalendar"/> shares with its months and days: the visible month, the selection
/// and its modifiers, the roving focus and the rules for enabled days. Reads are tracked.
/// </summary>
public sealed class CalendarContext
{
    internal static readonly Context<CalendarContext> Context = new("BlaizioNw.Calendar");

    internal CalendarContext(BaseCalendar.CalendarRoot root) => Root = root;

    internal BaseCalendar.CalendarRoot Root { get; }

    public CalendarMode Mode => Root.Mode;

    /// <summary>First day of the leading visible month (tracked).</summary>
    public DateTime DisplayMonth => Root.DisplayMonth;

    public int NumberOfMonths => Root.NumberOfMonths;

    public DayOfWeek WeekStartsOn => Root.WeekStartsOn;

    public DateTime Today => Root.Today;

    public CultureInfo Culture => Root.Culture;

    public CalendarSystem System => Root.System;

    public bool NativeDigits => Root.NativeDigits;

    public bool Disabled => Root.Disabled;

    /// <summary>The roving day while it is on screen, else <see langword="null"/> (tracked).</summary>
    public DateTime? FocusedDate => Root.FocusedDate;

    /// <summary>The tab stop before any focus: the selection in view, else today in view, else the first day (tracked).</summary>
    public DateTime DefaultFocusable => Root.DefaultFocusable;

    public bool CanGoPrevious => Root.CanGoPrevious;

    public bool CanGoNext => Root.CanGoNext;

    public DateTime? Single => Root.Single.Value;

    public IReadOnlyList<DateTime> Multiple => Root.Multiple.Value;

    public DateRange Range => Root.Range.Value;

    /// <summary>A number in the culture's digits when <see cref="NativeDigits"/>, else Latin.</summary>
    public string Number(int value) =>
        NativeDigits ? CalendarSystem.Digits(value, Culture) : value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The digits of formatted text in the culture's digits when <see cref="NativeDigits"/>.</summary>
    public string Text(string value) => NativeDigits ? CalendarSystem.Digits(value, Culture) : value;

    public bool IsDisabled(DateTime date) => Root.IsDisabled(date);

    public bool IsSelected(DateTime date) => Mode switch
    {
        CalendarMode.Single => Single is { } s && s.Date == date.Date,
        CalendarMode.Multiple => Multiple.Contains(date.Date),
        CalendarMode.Range => Range.Contains(date),
        _ => false,
    };

    public bool IsRangeStart(DateTime date) => Mode == CalendarMode.Range && Range.IsComplete && Range.Ordered().Low == date.Date;

    public bool IsRangeEnd(DateTime date) => Mode == CalendarMode.Range && Range.IsComplete && Range.Ordered().High == date.Date;

    public bool IsRangeMiddle(DateTime date)
    {
        if (Mode != CalendarMode.Range || !Range.IsComplete)
        {
            return false;
        }

        var (low, high) = Range.Ordered();
        return date.Date > low && date.Date < high;
    }

    /// <summary>Commits a day click under the mode's rules.</summary>
    public void Select(DateTime date) => Root.Select(date);

    /// <summary>Shows the month containing <paramref name="date"/>.</summary>
    public void GoToMonth(DateTime date) => Root.GoToMonth(date);

    public void GoToPreviousMonth() => Root.GoToPreviousMonth();

    public void GoToNextMonth() => Root.GoToNextMonth();

    /// <summary>The calendar this part is inside. Call while building.</summary>
    public static CalendarContext Current => Use(Context);
}

/// <summary>
/// Headless calendar. Owns the visible month and the selection, one of three shapes chosen by
/// <see cref="Mode"/>: a single day (<see cref="Value"/>), a list (<see cref="Values"/>) or a
/// <see cref="DateRange"/> (<see cref="Range"/>). Renders the months, their captions, weekday headers
/// and day grids (a <c>role="grid"</c> table of day buttons with a roving tab stop), with the modifiers
/// as data attributes and no look of its own. Arrow keys, Home / End and PageUp / PageDown (Shift for a
/// year) move focus; ts/calendar.ts only prevents their default. Enter and Space press the focused
/// day's native button.
/// </summary>
public sealed class BaseCalendar : Component
{
    public CalendarMode Mode { get; set; } = CalendarMode.Single;

    /// <summary>Controlled single selection.</summary>
    public Signal<DateTime?>? Value { get; set; }

    public DateTime? DefaultValue { get; set; }

    public Action<DateTime?>? OnValueChange { get; set; }

    /// <summary>Controlled multiple selection (sorted).</summary>
    public Signal<IReadOnlyList<DateTime>>? Values { get; set; }

    public IReadOnlyList<DateTime>? DefaultValues { get; set; }

    public Action<IReadOnlyList<DateTime>>? OnValuesChange { get; set; }

    /// <summary>Controlled range selection.</summary>
    public Signal<DateRange>? Range { get; set; }

    public DateRange DefaultRange { get; set; }

    public Action<DateRange>? OnRangeChange { get; set; }

    /// <summary>Controlled visible month (any day in it).</summary>
    public Signal<DateTime>? Month { get; set; }

    /// <summary>Initial visible month when uncontrolled. Defaults to the selection, else today.</summary>
    public DateTime? DefaultMonth { get; set; }

    /// <summary>Called with the first day of the new visible month when the user navigates.</summary>
    public Action<DateTime>? OnMonthChange { get; set; }

    /// <summary>How many consecutive months to show. Defaults to 1.</summary>
    public int NumberOfMonths { get; set; } = 1;

    /// <summary>The first column of the week. Defaults to the culture's first day of week.</summary>
    public DayOfWeek? WeekStartsOn { get; set; }

    public CalendarCaptionLayout CaptionLayout { get; set; } = CalendarCaptionLayout.Label;

    /// <summary>First year in the year picker. Defaults to Min's year, else 100 years back.</summary>
    public int? FromYear { get; set; }

    /// <summary>Last year in the year picker. Defaults to Max's year, else 10 years ahead.</summary>
    public int? ToYear { get; set; }

    /// <summary>Render greyed days of the adjacent months. Defaults to <see langword="true"/>.</summary>
    public bool ShowOutsideDays { get; set; } = true;

    /// <summary>Show a leading week-of-year column.</summary>
    public bool ShowWeekNumber { get; set; }

    /// <summary>The week-number column's header, for screen readers only.</summary>
    public string WeekNumberLabel { get; set; } = "Week";

    public string PreviousMonthAriaLabel { get; set; } = "Go to the previous month";

    public string NextMonthAriaLabel { get; set; } = "Go to the next month";

    /// <summary>Earliest selectable day; navigation stops at its month.</summary>
    public DateTime? Min { get; set; }

    /// <summary>Latest selectable day; navigation stops at its month.</summary>
    public DateTime? Max { get; set; }

    /// <summary>Disables individual days (weekends, say).</summary>
    public Func<DateTime, bool>? DisabledSelector { get; set; }

    public bool Disabled { get; set; }

    /// <summary>Culture for names, digits, the calendar system and the first day of week. Defaults to the current culture.</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>Numbers in the culture's native digits (Persian, Arabic). Defaults to <see langword="true"/>.</summary>
    public bool NativeDigits { get; set; } = true;

    /// <summary>Custom content for each day cell.</summary>
    public Slot<CalendarDayContext>? DayContent { get; set; }

    /// <summary>The month and year pickers for a dropdown <see cref="CaptionLayout"/>. Without it the caption is a label.</summary>
    public Slot<CalendarCaptionContext>? MonthCaption { get; set; }

    /// <summary>The day treated as today. Defaults to the system date.</summary>
    public DateTime? Today { get; set; }

    /// <summary>Reading direction; defaults to the one provided above.</summary>
    public Direction? Dir { get; set; }

    public CalendarClassNames? ClassNames { get; set; }

    public Slot? PreviousIcon { get; set; }

    public Slot? NextIcon { get; set; }

    protected override Node Build()
    {
        var root = new CalendarRoot(this, Dir ?? BaseDirectionProvider.Current);
        var ctx = new CalendarContext(root);
        Provide(CalendarContext.Context, ctx);
        var scripts = BzScripts.Current;
        var classes = root.ClassNames;
        var count = root.NumberOfMonths;
        var system = root.System;

        var element = Div(
            Attr("data-slot", "calendar"),
            Attr("data-mode", Mode switch
            {
                CalendarMode.Multiple => "multiple",
                CalendarMode.Range => "range",
                _ => "single",
            }),
            root.Dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            Disabled ? Attr("data-disabled", "") : Spread(),
            Splat(Attributes),
            Div(
                Attr("data-slot", "calendar-months"),
                classes.Months is { } months ? Class(months) : Spread(),
                Style("position:relative"),
                // Keyed by position and month: a month that changes is rebuilt, with its buttons.
                Each(
                    () =>
                    {
                        var display = root.DisplayMonth;
                        return Enumerable.Range(0, count)
                            .Select(i => (Index: i, Month: system.FirstOfMonth(system.AddMonths(display, i))))
                            .ToArray();
                    },
                    m => m,
                    m => CalendarMonthView.Build(ctx, m.Index, m.Month))));

        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("calendar", "createCalendar", new BzArgs()
            .Element(element)
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method == "OnNavigate")
                {
                    root.Navigate(args[0].AsString() ?? "", args[1].AsBool());
                }
            }))));
        OnCleanup(() => handle?.Dispose());
        return element;
    }

    internal sealed class CalendarRoot
    {
        private readonly Dictionary<DateTime, Element> _days = new();
        private readonly Signal<DateTime?> _focused = new(null);
        private readonly Func<DateTime, bool>? _disabledSelector;
        private DateTime? _pendingFocus;

        public CalendarRoot(BaseCalendar p, Direction? dir)
        {
            Mode = p.Mode;
            Dir = dir;
            Culture = p.Culture ?? CultureInfo.CurrentCulture;
            System = new CalendarSystem(Culture);
            NumberOfMonths = Math.Max(1, p.NumberOfMonths);
            WeekStartsOn = p.WeekStartsOn ?? Culture.DateTimeFormat.FirstDayOfWeek;
            Today = (p.Today ?? DateTime.Today).Date;
            NativeDigits = p.NativeDigits;
            Disabled = p.Disabled;
            Min = p.Min?.Date;
            Max = p.Max?.Date;
            _disabledSelector = p.DisabledSelector;
            ShowOutsideDays = p.ShowOutsideDays;
            ShowWeekNumber = p.ShowWeekNumber;
            WeekNumberLabel = p.WeekNumberLabel;
            PreviousMonthAriaLabel = p.PreviousMonthAriaLabel;
            NextMonthAriaLabel = p.NextMonthAriaLabel;
            CaptionLayout = p.CaptionLayout;
            ClassNames = p.ClassNames ?? new CalendarClassNames();
            PreviousIcon = p.PreviousIcon;
            NextIcon = p.NextIcon;
            DayContent = p.DayContent;
            CaptionContent = p.MonthCaption;
            FromYear = p.FromYear ?? (Min is { } min ? System.GetYear(min) : System.GetYear(Today) - 100);
            ToYear = p.ToYear ?? (Max is { } max ? System.GetYear(max) : System.GetYear(Today) + 10);

            Single = new Controllable<DateTime?>(p.Value, p.DefaultValue?.Date, p.OnValueChange);
            Multiple = new Controllable<IReadOnlyList<DateTime>>(p.Values, p.DefaultValues?.Select(d => d.Date).OrderBy(d => d).ToArray() ?? [], p.OnValuesChange);
            Range = new Controllable<DateRange>(p.Range, p.DefaultRange, p.OnRangeChange);
            var anchor = p.DefaultMonth ?? Mode switch
            {
                CalendarMode.Single => p.DefaultValue ?? p.Value?.Peek() ?? Today,
                CalendarMode.Multiple => (p.DefaultValues ?? p.Values?.Peek())?.OrderBy(d => d).Cast<DateTime?>().FirstOrDefault() ?? Today,
                _ => (p.Range?.Peek() ?? p.DefaultRange).Start ?? Today,
            };
            MonthState = new Controllable<DateTime>(p.Month, System.FirstOfMonth(anchor), p.OnMonthChange);
        }

        public CalendarMode Mode { get; }

        public Direction? Dir { get; }

        public CultureInfo Culture { get; }

        public CalendarSystem System { get; }

        public int NumberOfMonths { get; }

        public DayOfWeek WeekStartsOn { get; }

        public DateTime Today { get; }

        public bool NativeDigits { get; }

        public bool Disabled { get; }

        public DateTime? Min { get; }

        public DateTime? Max { get; }

        public bool ShowOutsideDays { get; }

        public bool ShowWeekNumber { get; }

        public string WeekNumberLabel { get; }

        public string PreviousMonthAriaLabel { get; }

        public string NextMonthAriaLabel { get; }

        public CalendarCaptionLayout CaptionLayout { get; }

        public int FromYear { get; }

        public int ToYear { get; }

        public CalendarClassNames ClassNames { get; }

        public Slot? PreviousIcon { get; }

        public Slot? NextIcon { get; }

        public Slot<CalendarDayContext>? DayContent { get; }

        public Slot<CalendarCaptionContext>? CaptionContent { get; }

        public Controllable<DateTime?> Single { get; }

        public Controllable<IReadOnlyList<DateTime>> Multiple { get; }

        public Controllable<DateRange> Range { get; }

        public Controllable<DateTime> MonthState { get; }

        /// <summary>A controlled Month may be any day of it: the grid starts at its first.</summary>
        public DateTime DisplayMonth => System.FirstOfMonth(MonthState.Value);

        private DateTime PeekMonth => System.FirstOfMonth(MonthState.Signal.Peek());

        public DateTime LastVisibleDay(DateTime displayMonth) =>
            System.LastOfMonth(System.AddMonths(displayMonth, NumberOfMonths - 1));

        // A focused day no longer on screen (the month was paged, or a controlled Month moved) cannot
        // hold the tab stop: the default day takes it, or Tab would skip the grid.
        public DateTime? FocusedDate
        {
            get
            {
                var display = DisplayMonth;
                return _focused.Value is { } f && f >= display && f <= LastVisibleDay(display) ? f : null;
            }
        }

        public DateTime DefaultFocusable
        {
            get
            {
                var display = DisplayMonth;
                var last = LastVisibleDay(display);
                bool InView(DateTime d) => d >= display && d <= last;
                DateTime? anchor = Mode switch
                {
                    CalendarMode.Single => Single.Value?.Date,
                    CalendarMode.Multiple => Multiple.Value.Count > 0 ? Multiple.Value.Min().Date : null,
                    _ => Range.Value.Start?.Date,
                };
                if (anchor is { } a && InView(a))
                {
                    return a;
                }

                return InView(Today) ? Today : display;
            }
        }

        // Paging also stops at the ends of the calendar system itself.
        public bool CanGoPrevious => CanGoBefore(DisplayMonth);

        public bool CanGoNext => CanGoAfter(DisplayMonth);

        private bool CanGoBefore(DateTime display) =>
            !Disabled && display > System.MinDate && (Min is not { } min || display > System.FirstOfMonth(min));

        private bool CanGoAfter(DateTime display) =>
            !Disabled && LastVisibleDay(display) < System.MaxDate && (Max is not { } max || LastVisibleDay(display) < System.FirstOfMonth(max));

        public bool IsDisabled(DateTime date)
        {
            date = date.Date;
            return Disabled
                || (Min is { } min && date < min)
                || (Max is { } max && date > max)
                || (_disabledSelector?.Invoke(date) ?? false);
        }

        public void Select(DateTime date)
        {
            date = date.Date;
            if (IsDisabled(date))
            {
                return;
            }

            switch (Mode)
            {
                case CalendarMode.Single:
                    Single.Set(Single.Signal.Peek()?.Date == date ? null : date);   // the selected day clears
                    break;
                case CalendarMode.Multiple:
                    var list = Multiple.Signal.Peek().ToList();
                    if (!list.Remove(date))
                    {
                        list.Add(date);
                    }

                    list.Sort();
                    Multiple.Set(list);
                    break;
                case CalendarMode.Range:
                    Range.Set(Range.Signal.Peek().Click(date));
                    break;
            }

            _focused.Value = date;   // the clicked button holds DOM focus: keep the tab stop on it
        }

        /// <summary>ts/calendar.ts forwards a navigation key: move the tab stop and DOM focus.</summary>
        public void Navigate(string key, bool shift)
        {
            var display = PeekMonth;
            var origin = Tracked(display);
            var target = System.Navigate(origin, key, shift, Dir == Direction.Rtl, WeekStartsOn);
            if (Min is { } min && target < min)
            {
                target = min;
            }

            if (Max is { } max && target > max)
            {
                target = max;
            }

            EnsureVisible(target);
            _focused.Value = target;
            if (_days.TryGetValue(target, out var element))
            {
                element.Focus();
            }
            else
            {
                _pendingFocus = target;   // its month is being rendered: focus it when its button is
            }
        }

        // The day holding the tab stop now (not tracked: a key handler, not a binding).
        private DateTime Tracked(DateTime display)
        {
            var focused = _focused.Peek();
            if (focused is { } f && f >= display && f <= LastVisibleDay(display))
            {
                return f;
            }

            DateTime? anchor = Mode switch
            {
                CalendarMode.Single => Single.Signal.Peek()?.Date,
                CalendarMode.Multiple => Multiple.Signal.Peek().Count > 0 ? Multiple.Signal.Peek().Min().Date : null,
                _ => Range.Signal.Peek().Start?.Date,
            };
            var last = LastVisibleDay(display);
            if (anchor is { } a && a >= display && a <= last)
            {
                return a;
            }

            return Today >= display && Today <= last ? Today : display;
        }

        // Shift the months so target shows: it becomes the first month when paging back, the last
        // when paging forward.
        private void EnsureVisible(DateTime target)
        {
            var anchor = PeekMonth;
            if (target < anchor)
            {
                MonthState.Set(System.FirstOfMonth(target));
            }
            else if (target > LastVisibleDay(anchor))
            {
                MonthState.Set(System.AddMonths(System.FirstOfMonth(target), -(NumberOfMonths - 1)));
            }
        }

        public void GoToMonth(DateTime date)
        {
            MonthState.Set(System.FirstOfMonth(date));
            _focused.Value = null;   // a deliberate jump does not drag the tab stop off screen
        }

        public void GoToPreviousMonth()
        {
            var display = PeekMonth;
            if (CanGoBefore(display))
            {
                MonthState.Set(System.AddMonths(display, -1));
            }
        }

        public void GoToNextMonth()
        {
            var display = PeekMonth;
            if (CanGoAfter(display))
            {
                MonthState.Set(System.AddMonths(display, 1));
            }
        }

        public void RegisterDay(DateTime date, Element button)
        {
            _days[date] = button;
            if (_pendingFocus == date)
            {
                _pendingFocus = null;
                Html.OnMount(button.Focus);
            }

            Html.OnCleanup(() =>
            {
                if (_days.TryGetValue(date, out var current) && ReferenceEquals(current, button))
                {
                    _days.Remove(date);
                }
            });
        }
    }
}

/// <summary>
/// One month: the caption (a label, or the pickers through <c>MonthCaption</c>), the weekday header, an
/// optional week-number column and the weeks of days. The previous button rides the first month and
/// the next button the last, so a Tab sweep reads previous, caption, next, then the grid.
/// </summary>
internal static class CalendarMonthView
{
    public static Node Build(CalendarContext ctx, int index, DateTime month)
    {
        var root = ctx.Root;
        var system = root.System;
        var cn = root.ClassNames;
        var year = system.GetYear(month);
        var monthNumber = system.GetMonth(month);
        var monthName = system.MonthName(root.Culture, monthNumber);
        var showMonthDropdown = root.CaptionLayout is CalendarCaptionLayout.Dropdown or CalendarCaptionLayout.DropdownMonths;
        var showYearDropdown = root.CaptionLayout is CalendarCaptionLayout.Dropdown or CalendarCaptionLayout.DropdownYears;

        Content caption = root.CaptionLayout != CalendarCaptionLayout.Label && root.CaptionContent is { } captionContent
            ? captionContent.With(new CalendarCaptionContext
            {
                Year = year,
                MonthNumber = monthNumber,
                MonthName = monthName,
                YearLabel = ctx.Number(year),
                ShowMonthDropdown = showMonthDropdown,
                ShowYearDropdown = showYearDropdown,
                Months = Enumerable.Range(1, system.MonthsInYear(year))
                    .Select(m => new CalendarOption(m, system.MonthName(root.Culture, m))).ToArray(),
                Years = Enumerable.Range(root.FromYear, Math.Max(0, root.ToYear - root.FromYear + 1))
                    .Select(y => new CalendarOption(y, ctx.Number(y))).ToArray(),
                MonthSelected = m => ctx.GoToMonth(system.FromYearMonth(year, m)),
                YearSelected = y => ctx.GoToMonth(system.FromYearMonth(y, monthNumber)),
            })
            : Span(
                Attr("data-slot", "calendar-caption-label"),
                ClassOf(cn.CaptionLabel),
                Attr("aria-live", "polite"),
                $"{monthName} {ctx.Number(year)}");

        var weekdays = Enumerable.Range(0, 7).Select(i => (DayOfWeek)(((int)root.WeekStartsOn + i) % 7)).ToArray();
        var names = root.Culture.DateTimeFormat;

        return Div(
            Attr("data-slot", "calendar-month"),
            ClassOf(cn.Month),
            Div(
                Attr("data-slot", "calendar-month-caption"),
                ClassOf(cn.MonthCaption),
                index == 0
                    ? Button(
                        Type("button"),
                        Attr("data-slot", "calendar-button-previous"),
                        ClassOf(cn.ButtonPrevious),
                        Attr("aria-label", root.PreviousMonthAriaLabel),
                        Attr("aria-disabled", () => ctx.CanGoPrevious ? null : "true"),
                        OnClick(ctx.GoToPreviousMonth),
                        root.PreviousIcon is { } prev ? prev : "‹")
                    : Spread(),
                caption,
                index == root.NumberOfMonths - 1
                    ? Button(
                        Type("button"),
                        Attr("data-slot", "calendar-button-next"),
                        ClassOf(cn.ButtonNext),
                        Attr("aria-label", root.NextMonthAriaLabel),
                        Attr("aria-disabled", () => ctx.CanGoNext ? null : "true"),
                        OnClick(ctx.GoToNextMonth),
                        root.NextIcon is { } next ? next : "›")
                    : Spread()),
            Table(
                Attr("data-slot", "calendar-month-grid"),
                ClassOf(cn.MonthGrid),
                Attr("role", "grid"),
                Thead(Tr(
                    Attr("data-slot", "calendar-weekdays"),
                    ClassOf(cn.Weekdays),
                    root.ShowWeekNumber
                        ? Th(Attr("data-slot", "calendar-week-number-header"), ClassOf(cn.WeekNumberHeader), Attr("scope", "col"), VisuallyHidden(root.WeekNumberLabel))
                        : Spread(),
                    Spread(weekdays.Select(day => (Content)Th(
                        Attr("data-slot", "calendar-weekday"),
                        ClassOf(cn.Weekday),
                        Attr("scope", "col"),
                        Attr("abbr", names.DayNames[(int)day]),
                        names.ShortestDayNames[(int)day])).ToArray()))),
                Tbody(Spread(system.Weeks(month, root.WeekStartsOn).Select(week => (Content)Tr(
                    Attr("data-slot", "calendar-week"),
                    ClassOf(cn.Week),
                    root.ShowWeekNumber
                        ? Td(
                            Attr("data-slot", "calendar-week-number"),
                            ClassOf(cn.WeekNumber),
                            ctx.Number(system.WeekOfYear(week.First(d => d is not null)!.Value, root.Culture, root.WeekStartsOn)))
                        : Spread(),
                    Spread(week.Select(day =>
                    {
                        // A padding day the calendar cannot express, or a hidden outside day: an empty cell.
                        if (day is not { } date)
                        {
                            return (Content)EmptyCell(cn);
                        }

                        var outside = !system.SameMonth(date, month);
                        return outside && !root.ShowOutsideDays ? EmptyCell(cn) : CalendarDayView.Build(ctx, date, outside);
                    }).ToArray()))).ToArray()))));
    }

    private static Element EmptyCell(CalendarClassNames cn) =>
        Td(Attr("data-slot", "calendar-day"), ClassOf(cn.Day), Attr("aria-hidden", "true"));

    internal static Content ClassOf(string? classes) => classes is null ? Spread() : Class(classes);

    internal static Element VisuallyHidden(string text) => Span(
        Style("position:absolute;border:0;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);white-space:nowrap;word-wrap:normal"),
        text);
}

/// <summary>
/// One day: a <c>td</c> (<c>calendar-day</c>, where a range band lives) around a native button
/// (<c>calendar-day-button</c>). Its modifiers are data attributes on both; it holds the roving tab
/// stop when it is the focused (or default) in-month day. Disabled days use <c>aria-disabled</c> so they
/// stay reachable by the keyboard while refusing selection.
/// </summary>
internal static class CalendarDayView
{
    public static Element Build(CalendarContext ctx, DateTime date, bool outside)
    {
        var root = ctx.Root;
        var cn = root.ClassNames;
        var dayLabel = ctx.Number(root.System.GetDayOfMonth(date));
        // The same digits as the cell: a voice-control user reads out the number they see.
        var dateName = ctx.Text(date.ToString("D", root.Culture));
        var today = date == root.Today;
        bool Selected() => ctx.IsSelected(date);
        bool RangeStart() => ctx.IsRangeStart(date);
        bool RangeMiddle() => ctx.IsRangeMiddle(date);
        bool RangeEnd() => ctx.IsRangeEnd(date);
        bool DisabledDay() => ctx.IsDisabled(date);

        Content Modifiers() => Spread(
            Attr("data-selected", () => Selected() ? "" : null),
            today ? Attr("data-today", "") : Spread(),
            outside ? Attr("data-outside", "") : Spread(),
            Attr("data-disabled", () => DisabledDay() ? "" : null),
            Attr("data-range-start", () => RangeStart() ? "" : null),
            Attr("data-range-middle", () => RangeMiddle() ? "" : null),
            Attr("data-range-end", () => RangeEnd() ? "" : null));

        Content label = root.DayContent is { } content
            ? Spread(
                // Rebuilt when any of the day's modifiers changes, as upstream re-renders it.
                Each(
                    () => new[] { new CalendarDayContext(date, dayLabel, today, Selected(), outside, DisabledDay()) },
                    c => c,
                    c => Span(Style("display:contents"), content.With(c))),
                // No aria-label then: it would hide what the template shows. The name is that plus the date.
                CalendarMonthView.VisuallyHidden(dateName))
            : dayLabel;

        var button = Button(
            Attr("data-slot", "calendar-day-button"),
            Type("button"),
            // The one tab stop: the focused (or default) day. An outside twin never holds it.
            Attr("tabindex", () => !outside && (ctx.FocusedDate ?? ctx.DefaultFocusable) == date ? "0" : "-1"),
            root.DayContent is null ? Attr("aria-label", dateName) : Spread(),
            Modifiers(),
            Attr("data-selected-single", () => Selected() && !RangeStart() && !RangeMiddle() && !RangeEnd() ? "" : null),
            Attr("aria-disabled", () => DisabledDay() ? "true" : null),
            CalendarMonthView.ClassOf(cn.DayButton),
            OnClick(() => ctx.Select(date)),
            label);

        if (!outside)
        {
            root.RegisterDay(date, button);
        }

        return Td(
            Attr("data-slot", "calendar-day"),
            CalendarMonthView.ClassOf(cn.Day),
            Modifiers(),
            // Selection belongs to the gridcell: role=button does not allow aria-selected.
            Attr("aria-selected", () => Selected() ? "true" : null),
            button);
    }
}
