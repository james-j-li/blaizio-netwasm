using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Scheduling.Recurrence;

// The unit tests compile this file on their own (it has no timeline or UI types in it), under the namespace they give
// SchedulerChromeText.cs.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>How often a repeating event comes back, as the Repeat section asks it.</summary>
public enum RepeatKind
{
    None,
    Daily,
    Weekly,
    Monthly,
    Yearly,
}

/// <summary>Which day of the month a monthly event comes back on: the same date, or the same weekday ("the second Tuesday").</summary>
public enum RepeatMonthly
{
    DayOfMonth,
    WeekdayOfMonth,
}

/// <summary>When the repeating stops.</summary>
public enum RepeatEnd
{
    Never,
    OnDate,
    After,
}

/// <summary>
/// The Repeat section's answers in plain words, to and from a <see cref="RecurrenceRule"/> (<see cref="FromRule"/>,
/// <see cref="ToRule"/>), with the dates skipped; <see cref="RepeatSummary"/> says it in one line in the chrome's language.
/// </summary>
public sealed class RepeatForm
{
    /// <summary>None: it does not repeat.</summary>
    public RepeatKind Kind { get; set; }

    /// <summary>Every how many days, weeks, months or years (1 or more).</summary>
    public int Interval { get; set; } = 1;

    /// <summary>The weekdays of a weekly event.</summary>
    public SortedSet<DayOfWeek> Days { get; } = new();

    /// <summary>A monthly event's day: the date, or the weekday.</summary>
    public RepeatMonthly Monthly { get; set; }

    /// <summary>The date of the month (1-31) of a monthly or yearly event.</summary>
    public int DayOfMonth { get; set; } = 1;

    /// <summary>Which weekday of the month: 1 to 4, or -1 for the last.</summary>
    public int Ordinal { get; set; } = 1;

    /// <summary>The weekday of <see cref="RepeatMonthly.WeekdayOfMonth"/>.</summary>
    public DayOfWeek Weekday { get; set; }

    /// <summary>The month (1-12) of a yearly event.</summary>
    public int Month { get; set; } = 1;

    /// <summary>When it stops.</summary>
    public RepeatEnd End { get; set; }

    /// <summary>The last day it may come back on (<see cref="RepeatEnd.OnDate"/>).</summary>
    public DateTime? Until { get; set; }

    /// <summary>How many times in all (<see cref="RepeatEnd.After"/>).</summary>
    public int Count { get; set; } = 10;

    /// <summary>The days it does not come back on (the series' exceptions, by day).</summary>
    public SortedSet<DateTime> Skips { get; } = new();

    /// <summary>A form for an event that starts at <paramref name="start"/>: weekly on its weekday, monthly on its date, and so on.</summary>
    public static RepeatForm For(DateTime start)
    {
        var f = new RepeatForm
        {
            DayOfMonth = start.Day,
            Weekday = start.DayOfWeek,
            Ordinal = start.Day > 28 || start.AddDays(7).Month != start.Month ? -1 : (start.Day - 1) / 7 + 1,
            Month = start.Month,
        };
        f.Days.Add(start.DayOfWeek);
        return f;
    }

    /// <summary>The form for <paramref name="rule"/> (null: does not repeat) of an event that starts at <paramref name="start"/>.</summary>
    public static RepeatForm FromRule(RecurrenceRule? rule, DateTime start, IEnumerable<DateTime>? exceptions = null)
    {
        var f = For(start);
        if (exceptions is not null)
        {
            foreach (var d in exceptions)
            {
                f.Skips.Add(d.Date);
            }
        }

        if (rule is null)
        {
            return f;
        }

        f.Interval = rule.Interval;
        f.Kind = rule.Frequency switch
        {
            Frequency.Daily => RepeatKind.Daily,
            Frequency.Weekly => RepeatKind.Weekly,
            Frequency.Monthly => RepeatKind.Monthly,
            _ => RepeatKind.Yearly,
        };
        if (rule.Frequency == Frequency.Weekly && rule.ByDay.Count > 0)
        {
            f.Days.Clear();
            foreach (var d in rule.ByDay)
            {
                f.Days.Add(d.Day);
            }
        }

        if (rule.Frequency is Frequency.Monthly or Frequency.Yearly)
        {
            if (rule.ByDay.Count > 0 && rule.ByDay[0].Ordinal != 0)
            {
                f.Monthly = RepeatMonthly.WeekdayOfMonth;
                f.Weekday = rule.ByDay[0].Day;
                f.Ordinal = rule.ByDay[0].Ordinal;
            }
            else if (rule.ByMonthDay.Count > 0)
            {
                f.Monthly = RepeatMonthly.DayOfMonth;
                f.DayOfMonth = rule.ByMonthDay[0];
            }

            if (rule.ByMonth.Count > 0)
            {
                f.Month = rule.ByMonth[0];
            }
        }

        if (rule.Count is int count)
        {
            f.End = RepeatEnd.After;
            f.Count = count;
        }
        else if (rule.Until is DateTime until)
        {
            f.End = RepeatEnd.OnDate;
            f.Until = until.Date;
        }

        return f;
    }

    /// <summary>What to fix before it can be saved, in <paramref name="language"/>, or null.</summary>
    public string? Error(string? language) =>
        Kind == RepeatKind.Weekly && Days.Count == 0 ? SchedulerChromeText.Get(language, ChromeText.RepeatNeedsDay) : null;

    /// <summary>The rule (null when it does not repeat, or cannot be saved yet).</summary>
    public RecurrenceRule? ToRule()
    {
        var n = Math.Max(1, Interval);
        RecurrenceRule? rule = Kind switch
        {
            RepeatKind.Daily => new RecurrenceRule(Frequency.Daily, n),
            RepeatKind.Weekly when Days.Count > 0 => RecurrenceRule.Weekly(Days, null, n),
            RepeatKind.Monthly => Monthly == RepeatMonthly.WeekdayOfMonth
                ? new RecurrenceRule(Frequency.Monthly, n, byDay: new[] { new WeekdayRule(Weekday, Ordinal) })
                : new RecurrenceRule(Frequency.Monthly, n, byMonthDay: new[] { Math.Clamp(DayOfMonth, 1, 31) }),
            RepeatKind.Yearly => Monthly == RepeatMonthly.WeekdayOfMonth
                ? new RecurrenceRule(Frequency.Yearly, n, byDay: new[] { new WeekdayRule(Weekday, Ordinal) }, byMonth: new[] { Math.Clamp(Month, 1, 12) })
                : new RecurrenceRule(Frequency.Yearly, n, byMonthDay: new[] { Math.Clamp(DayOfMonth, 1, 31) }, byMonth: new[] { Math.Clamp(Month, 1, 12) }),
            _ => null,
        };
        return End switch
        {
            _ when rule is null => null,
            RepeatEnd.After => rule.WithEnd(Math.Max(1, Count), null),
            // The whole of the last day.
            RepeatEnd.OnDate when Until is DateTime until => rule.WithEnd(null, until.Date.AddDays(1).AddSeconds(-1)),
            _ => rule,
        };
    }

    /// <summary>The series' exceptions for the skipped days (each at the event's time of day).</summary>
    public IEnumerable<DateTime> Exceptions(DateTime start) => Skips.Select(d => d.Date + start.TimeOfDay);
}

/// <summary>A repeat in one line, in the chrome's language: "Every 2 weeks on Monday and Thursday, until 30 June".</summary>
public static class RepeatSummary
{
    /// <summary>
    /// <paramref name="form"/> in one line: <paramref name="days"/> are the weekday names from Sunday, <paramref name="months"/>
    /// the month names from January, <paramref name="weekStart"/> the first day of the week (days are listed from it), and
    /// <paramref name="dayMonth"/> how a date reads ("{d} {m}", German "{d}. {m}", Japanese "{m}{d}日": the locale's own).
    /// </summary>
    public static string Of(RepeatForm form, string? language, IReadOnlyList<string> days, IReadOnlyList<string> months, DayOfWeek weekStart = DayOfWeek.Monday,
        string dayMonth = "{d} {m}")
    {
        string T(ChromeText key) => SchedulerChromeText.Get(language, key);
        string F(ChromeText key, string a, string b = "", string c = "") => SchedulerChromeText.Format(language, key, a, b, c);
        string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
        string DayMonth(int day, int month) => dayMonth.Replace("{d}", Num(day)).Replace("{m}", months[Math.Clamp(month, 1, 12) - 1]);
        string Date(DateTime d) => DayMonth(d.Day, d.Month);
        string Ordinal(int n) => n switch
        {
            1 => T(ChromeText.Ordinal1),
            2 => T(ChromeText.Ordinal2),
            3 => T(ChromeText.Ordinal3),
            4 => T(ChromeText.Ordinal4),
            _ => T(ChromeText.OrdinalLast),
        };

        if (form.Kind == RepeatKind.None)
        {
            return T(ChromeText.DoesNotRepeat);
        }

        var n = Math.Max(1, form.Interval);
        var line = form.Kind switch
        {
            RepeatKind.Daily => n == 1 ? T(ChromeText.SumDaily) : F(ChromeText.SumEveryNDays, Num(n)),
            RepeatKind.Weekly => n == 1
                ? F(ChromeText.SumWeekly, List(language, Ordered(form.Days, weekStart).Select(d => days[(int)d])))
                : F(ChromeText.SumEveryNWeeks, Num(n), List(language, Ordered(form.Days, weekStart).Select(d => days[(int)d]))),
            RepeatKind.Monthly when form.Monthly == RepeatMonthly.WeekdayOfMonth => n == 1
                ? F(ChromeText.SumMonthlyWeekday, Ordinal(form.Ordinal), days[(int)form.Weekday])
                : F(ChromeText.SumEveryNMonthsWeekday, Num(n), Ordinal(form.Ordinal), days[(int)form.Weekday]),
            RepeatKind.Monthly => n == 1 ? F(ChromeText.SumMonthlyDay, Num(form.DayOfMonth)) : F(ChromeText.SumEveryNMonthsDay, Num(n), Num(form.DayOfMonth)),
            _ => n == 1
                ? F(ChromeText.SumYearly, form.Monthly == RepeatMonthly.WeekdayOfMonth
                    ? F(ChromeText.OnWeekdayOfMonth, Ordinal(form.Ordinal), days[(int)form.Weekday]) + " · " + months[Math.Clamp(form.Month, 1, 12) - 1]
                    : DayMonth(form.DayOfMonth, form.Month))
                : F(ChromeText.SumEveryNYears, Num(n), DayMonth(form.DayOfMonth, form.Month)),
        };
        if (form.End == RepeatEnd.OnDate && form.Until is DateTime until)
        {
            line = F(ChromeText.SumUntil, line, Date(until));
        }
        else if (form.End == RepeatEnd.After)
        {
            line = F(ChromeText.SumCount, line, Num(Math.Max(1, form.Count)));
        }

        if (form.Skips.Count > 0)
        {
            var shown = form.Skips.Take(3).Select(Date).ToList();
            if (form.Skips.Count > 3)
            {
                shown.Add("…");
            }

            line = F(ChromeText.SumSkips, line, List(language, shown));
        }

        return line;
    }

    /// <summary>"a, b and c" in the language (its own comma and "and").</summary>
    public static string List(string? language, IEnumerable<string> items)
    {
        var list = items.ToList();
        if (list.Count == 0)
        {
            return "";
        }

        var text = list[^1];
        if (list.Count == 1)
        {
            return text;
        }

        text = SchedulerChromeText.Format(language, ChromeText.ListAnd, list[^2], text);
        for (var i = list.Count - 3; i >= 0; i--)
        {
            text = SchedulerChromeText.Format(language, ChromeText.ListJoin, list[i], text);
        }

        return text;
    }

    /// <summary>The days in the week's order from <paramref name="weekStart"/>.</summary>
    public static IEnumerable<DayOfWeek> Ordered(IEnumerable<DayOfWeek> days, DayOfWeek weekStart) =>
        days.OrderBy(d => ((int)d - (int)weekStart + 7) % 7);
}
