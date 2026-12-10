using System;
using System.Collections.Generic;
using Scheduling;

// The unit tests compile this file on its own (no UI types in it), against the scheduler's engine.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>Why an end is later than the start plus the duration (<see cref="SchedulerEventTime.Explain"/>).</summary>
public enum EndReason
{
    /// <summary>Nothing to say: the work runs straight through.</summary>
    None,

    /// <summary>A whole day in between is not a working day (a weekend, a holiday): <see cref="EndExplanation.Day"/>.</summary>
    DayOff,

    /// <summary>Part of a working day is not working time (an afternoon off): <see cref="EndExplanation.Day"/>, morning or afternoon.</summary>
    PartOff,

    /// <summary>The work goes on over a night: it stops at <see cref="EndExplanation.Stop"/> and goes on the next working morning.</summary>
    Overnight,
}

/// <summary>What <see cref="SchedulerEventTime.Explain"/> found.</summary>
public readonly record struct EndExplanation(EndReason Reason, DateTime Day, bool Afternoon, TimeSpan Stop);

/// <summary>
/// The full editor's times, kept consistent with each other and with the working calendar (no UI): the end of a start plus a
/// duration of working time, the duration between two times, the effort of a duration at some units (and back), and why an end
/// falls where it does. The same arithmetic the engine schedules with (<see cref="WorkCalendar.AddWork"/>,
/// <see cref="WorkCalendar.WorkBetween"/>, effort-driven <c>Duration = Work / units</c>), so what the editor shows is what Save gets.
/// </summary>
public static class SchedulerEventTime
{
    /// <summary>The first working instant at or after <paramref name="start"/>: where the engine starts work asked for then.</summary>
    public static DateTime StartOf(WorkCalendar calendar, DateTime start) => calendar.NextWorkingInstant(start);

    /// <summary>When <paramref name="duration"/> of working time from <paramref name="start"/> is done (a milestone: the start itself).</summary>
    public static DateTime EndOf(WorkCalendar calendar, DateTime start, TimeSpan duration)
    {
        var at = calendar.NextWorkingInstant(start);
        return duration <= TimeSpan.Zero ? at : calendar.AddWork(at, duration);
    }

    /// <summary>The working time between two times (zero when the end is not after the start).</summary>
    public static TimeSpan DurationOf(WorkCalendar calendar, DateTime start, DateTime end) =>
        end <= start ? TimeSpan.Zero : calendar.WorkBetween(start, end);

    /// <summary>Person-hours: the duration at the total units (1 = one person full time).</summary>
    public static double EffortHours(TimeSpan duration, double units) => Math.Round(duration.TotalHours * Math.Max(0.01, units), 2);

    /// <summary>The duration that much effort takes at the total units (to the minute, at least one minute when there is effort).</summary>
    public static TimeSpan DurationOfEffort(double effortHours, double units)
    {
        if (effortHours <= 0)
        {
            return TimeSpan.Zero;
        }

        var minutes = Math.Round(effortHours * 60 / Math.Max(0.01, units));
        return TimeSpan.FromMinutes(minutes < 1 ? 1 : minutes);
    }

    /// <summary>
    /// The engine's work for a duration: effort-driven, the work is the effort (it is shared out over the units; kept to the tick, so the engine gives back the same minutes); otherwise
    /// the work is the duration itself.
    /// </summary>
    public static TimeSpan WorkOf(TimeSpan duration, double units, bool effortDriven) =>
        effortDriven && duration > TimeSpan.Zero ? TimeSpan.FromTicks((long)Math.Round(duration.Ticks * Math.Max(0.01, units))) : duration;

    /// <summary>The duration the engine gives <paramref name="work"/> (as <c>ScheduledEvent.Duration</c>).</summary>
    public static TimeSpan DurationOfWork(TimeSpan work, double units, bool effortDriven)
    {
        if (!effortDriven || work <= TimeSpan.Zero)
        {
            return work;
        }

        var minutes = Math.Round(work.TotalMinutes / Math.Max(0.01, units));
        return TimeSpan.FromMinutes(minutes < 1 ? 1 : minutes);
    }

    /// <summary>
    /// Why <paramref name="end"/> is later than <paramref name="start"/> plus the working time between them would suggest: the
    /// first whole day off in between, else the first part of a working day that is not working time, else the night the work
    /// waits over. <see cref="EndReason.None"/> when the work runs straight through.
    /// </summary>
    public static EndExplanation Explain(WorkCalendar calendar, DateTime start, DateTime end)
    {
        if (end <= start || end - start <= calendar.WorkBetween(start, end) + TimeSpan.FromMinutes(1))
        {
            return default;
        }

        var usual = calendar.Hours;
        var overnight = default(EndExplanation);
        for (var day = start.Date; day <= end.Date && day < start.Date.AddDays(400); day = day.AddDays(1))
        {
            var hours = calendar.HoursOf(day);
            var first = day == start.Date;
            var last = day == end.Date;
            if (hours.Count == 0)
            {
                if (!first && !last)
                {
                    return new EndExplanation(EndReason.DayOff, day, false, TimeSpan.Zero);
                }

                continue;
            }

            // A gap in the day's hours that the usual week does not have, inside the event's span.
            if (calendar.IsWorkingDayOfWeek(day.DayOfWeek) && !SameHours(hours, usual))
            {
                var from = first ? start.TimeOfDay : TimeSpan.Zero;
                var to = last ? end.TimeOfDay : TimeSpan.FromDays(1);
                foreach (var gap in Gaps(usual, hours))
                {
                    if (gap.End > from && gap.Start < to)
                    {
                        return new EndExplanation(EndReason.PartOff, day, gap.Start.TotalHours >= 12, TimeSpan.Zero);
                    }
                }
            }

            if (!last && overnight.Reason == EndReason.None)
            {
                overnight = new EndExplanation(EndReason.Overnight, day, false, hours[hours.Count - 1].End);
            }
        }

        return overnight;
    }

    private static bool SameHours(IReadOnlyList<WorkInterval> a, IReadOnlyList<WorkInterval> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i].Start != b[i].Start || a[i].End != b[i].End)
            {
                return false;
            }
        }

        return true;
    }

    // The usual hours that a day's own hours leave out.
    private static IEnumerable<(TimeSpan Start, TimeSpan End)> Gaps(IReadOnlyList<WorkInterval> usual, IReadOnlyList<WorkInterval> day)
    {
        foreach (var u in usual)
        {
            var at = u.Start;
            foreach (var d in day)
            {
                if (d.End <= at || d.Start >= u.End)
                {
                    continue;
                }

                if (d.Start > at)
                {
                    yield return (at, d.Start);
                }

                at = d.End > at ? d.End : at;
            }

            if (at < u.End)
            {
                yield return (at, u.End);
            }
        }
    }
}

/// <summary>The full editor's rules that need no UI: a field's value checked, and a checklist's share done.</summary>
public static class SchedulerEventRules
{
    /// <summary>
    /// What is wrong with a custom field's value (<paramref name="value"/> as the editor holds it: text, a number in the invariant
    /// culture, a select's option, a date as yyyy-MM-dd, "true"/"false"), or null. The words are keys of the chrome's
    /// (<c>FieldRequired</c>, <c>FieldNumber</c>, <c>FieldMin</c>, <c>FieldMax</c>, <c>FieldOption</c>, <c>FieldDate</c>), with the
    /// limit after a colon for the two that name one.
    /// </summary>
    public static string? FieldError(string kind, string? value, bool required, double? min, double? max, IReadOnlyList<string>? options)
    {
        var empty = string.IsNullOrWhiteSpace(value);
        if (empty)
        {
            return required && kind != "switch" ? "FieldRequired" : null;
        }

        switch (kind)
        {
            case "number":
                if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) || double.IsNaN(n) || double.IsInfinity(n))
                {
                    return "FieldNumber";
                }

                if (min is { } lo && n < lo)
                {
                    return "FieldMin:" + lo.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                if (max is { } hi && n > hi)
                {
                    return "FieldMax:" + hi.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                return null;
            case "select":
                if (options is not null)
                {
                    foreach (var o in options)
                    {
                        if (o == value)
                        {
                            return null;
                        }
                    }

                    return "FieldOption";
                }

                return null;
            case "date":
                return DateTime.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _) ? null : "FieldDate";
            case "switch":
                return value is "true" or "false" ? null : "FieldOption";
            default:
                return max is { } len && value!.Length > len ? "FieldMax:" + len.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
        }
    }

    /// <summary>The share of a checklist done, 0 to 100 (an empty one: null, it says nothing).</summary>
    public static double? ChecklistPercent(IReadOnlyList<bool> done)
    {
        if (done.Count == 0)
        {
            return null;
        }

        var n = 0;
        foreach (var d in done)
        {
            if (d)
            {
                n++;
            }
        }

        return Math.Round(100.0 * n / done.Count);
    }

    /// <summary>The engine's priority (0 to 1000, 500 by default) for the editor's four levels, and back.</summary>
    public static int PriorityOf(string level) => level switch { "low" => 250, "high" => 750, "urgent" => 1000, _ => 500 };

    /// <summary>The editor's level for an engine priority.</summary>
    public static string LevelOf(int priority) => priority >= 900 ? "urgent" : priority >= 650 ? "high" : priority <= 350 ? "low" : "normal";

    /// <summary>
    /// Whether linking <paramref name="from"/> → <paramref name="to"/> would close a loop, given the links
    /// (<paramref name="successors"/>: each event's successors).
    /// </summary>
    public static bool MakesCycle(int from, int to, Func<int, IEnumerable<int>> successors)
    {
        if (from == to)
        {
            return true;
        }

        // A loop when `from` is reachable from `to`.
        var seen = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(to);
        while (stack.Count > 0)
        {
            var at = stack.Pop();
            if (at == from)
            {
                return true;
            }

            if (!seen.Add(at))
            {
                continue;
            }

            foreach (var next in successors(at))
            {
                stack.Push(next);
            }
        }

        return false;
    }
}
