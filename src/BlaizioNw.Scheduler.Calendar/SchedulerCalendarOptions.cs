using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// 0.8.0 part 2: the calendar toolbar's settings for the view on screen, built the same for the wide toolbar's second row and
/// for the phone's View sheet: the list's span (day, week, month) and "Show empty days" in the list; what tints the year
/// (hours booked or the number of events) with a legend of the five steps; "By person" (a column per resource) in the day
/// views. Each shows only while its view does.
/// </summary>
internal static class SchedulerCalendarOptions
{
    /// <summary>The year tinted by hours booked (the chrome's own instance, so that the toolbar can tell which one is shown).</summary>
    public static readonly YearScale Hours = YearScale.Hours();

    /// <summary>The year tinted by the number of events.</summary>
    public static readonly YearScale Count = YearScale.Count();

    public static string Key(CalendarViewKind v) => v switch
    {
        CalendarViewKind.Month => "month",
        CalendarViewKind.Day => "day",
        CalendarViewKind.List => "list",
        CalendarViewKind.Year => "year",
        CalendarViewKind.Days => "days",
        CalendarViewKind.Weeks => "weeks",
        _ => "week",
    };

    /// <summary>A view's name in the switcher: "List", "Year", "4 days", "2 weeks".</summary>
    public static string Label(CalendarModel c, CalendarViewKind v)
    {
        var m = c.Timeline;
        return v switch
        {
            CalendarViewKind.Month => m.T(ChromeText.ViewMonth),
            CalendarViewKind.Day => m.T(ChromeText.ViewDay),
            CalendarViewKind.List => m.T(ChromeText.ViewList),
            CalendarViewKind.Year => m.T(ChromeText.ViewYear),
            CalendarViewKind.Days => m.F(ChromeText.ViewDaysN, c.DayCount.ToString(CultureInfo.InvariantCulture)),
            CalendarViewKind.Weeks => m.F(ChromeText.ViewWeeksN, c.WeekCount.ToString(CultureInfo.InvariantCulture)),
            _ => m.T(ChromeText.ViewWeek),
        };
    }

    public static bool IsDayView(CalendarViewKind v) => v is CalendarViewKind.Day or CalendarViewKind.Days;

    private static string SpanKey(ListSpan s) => s == ListSpan.Day ? "day" : s == ListSpan.Month ? "month" : "week";

    /// <summary>Whether any of the options applies to <paramref name="view"/> (the View sheet's button and the row show then).</summary>
    public static bool Any(CalendarViewKind view, bool byPerson) =>
        view is CalendarViewKind.List or CalendarViewKind.Year || (byPerson && IsDayView(view));

    /// <summary>
    /// The options for the calendar on screen (<paramref name="all"/> applies a change to every calendar the toolbar drives).
    /// <paramref name="where"/> tells the wide row ("row") from the sheet ("sheet") in ids.
    /// </summary>
    public static Node Build(CalendarModel c, Action<Action<CalendarModel>> all, bool byPerson, IReadOnlyList<CalendarModel> others, string where)
    {
        var m = c.Timeline;
        var view = c.View;

        // ---- the list ----
        var span = new Signal<string>(SpanKey(c.ListSpan.Peek()));
        var empty = new Signal<bool>(c.ShowEmptyDays.Peek());
        _ = new Effect(() =>
        {
            var s = SpanKey(c.ListSpan.Value);
            if (span.Peek() != s)
            {
                span.Value = s;
            }

            var e = c.ShowEmptyDays.Value;
            if (empty.Peek() != e)
            {
                empty.Value = e;
            }
        });
        var emptyLabel = "bz-cal-empty-days-" + where + "-" + Ids.Next();
        var list = Div(
            Class("bz-cal-option-group"),
            Attr("data-scheduler", "cal-list-options"),
            Attr("hidden", () => view.Value == CalendarViewKind.List ? null : ""),
            Each(
                () => new[] { m.LocaleRevision.Value },
                k => k,
                _ => new BzSegmentedControl
                {
                    Value = span,
                    Small = true,
                    Label = m.T(ChromeText.ListSpan),
                    OnValueChange = v => all(k => k.ListSpan.Value = v switch { "day" => ListSpan.Day, "month" => ListSpan.Month, _ => ListSpan.Week }),
                    Options =
                    [
                        new Segment("day", m.T(ChromeText.ViewDay)),
                        new Segment("week", m.T(ChromeText.ViewWeek)),
                        new Segment("month", m.T(ChromeText.ViewMonth)),
                    ],
                    Attributes = [Class("bz-cal-span"), Attr("data-scheduler", "cal-list-span"), m.Dir()],
                }.Render()),
            Div(
                Class("bz-scheduler-switch bz-cal-option-switch"),
                Span(Id(emptyLabel), Text(() => m.T(ChromeText.ShowEmptyDays))),
                new BzSwitch
                {
                    Checked = empty,
                    Size = SwitchSize.Sm,
                    AriaLabelledBy = emptyLabel,
                    OnCheckedChange = v => all(k => k.ShowEmptyDays.Value = v),
                    Attributes = [Attr("data-scheduler", "cal-empty-days")],
                }));

        // ---- the year ----
        var tint = new Signal<string>(ReferenceEquals(c.YearScaleShown, Count) ? "count" : "hours");
        _ = new Effect(() =>
        {
            _ = view.Value;
            var t = ReferenceEquals(c.YearScaleShown, Count) ? "count" : "hours";
            if (tint.Peek() != t)
            {
                tint.Value = t;
            }
        });
        var year = Div(
            Class("bz-cal-option-group"),
            Attr("data-scheduler", "cal-year-options"),
            Attr("hidden", () => view.Value == CalendarViewKind.Year ? null : ""),
            Each(
                () => new[] { m.LocaleRevision.Value },
                k => k,
                _ => new BzSegmentedControl
                {
                    Value = tint,
                    Small = true,
                    Label = m.T(ChromeText.TintBy),
                    OnValueChange = v =>
                    {
                        tint.Value = v;
                        all(k => k.SetYearScale(v == "count" ? Count : Hours));
                    },
                    Options = [new Segment("hours", m.T(ChromeText.TintHours)), new Segment("count", m.T(ChromeText.TintCount))],
                    Attributes = [Class("bz-cal-tint"), Attr("data-scheduler", "cal-tint"), m.Dir()],
                }.Render()),
            Legend(m));

        // ---- by person ----
        Content person = Spread();
        if (byPerson)
        {
            var on = new Signal<bool>(c.ResourceColumns.Peek());
            _ = new Effect(() =>
            {
                var v = c.ResourceColumns.Value;
                if (on.Peek() != v)
                {
                    on.Value = v;
                }
            });
            var personLabel = "bz-cal-by-person-" + where + "-" + Ids.Next();
            person = Div(
                Class("bz-cal-option-group"),
                Attr("data-scheduler", "cal-person-options"),
                Attr("hidden", () => IsDayView(view.Value) ? null : ""),
                Div(
                    Class("bz-scheduler-switch bz-cal-option-switch"),
                    Attr("title", () => m.T(ChromeText.ByPersonHint)),
                    new BzIcon { Icon = CalendarIcons.Users, Attributes = [Class("bz-cal-option-icon")] },
                    Span(Id(personLabel), Text(() => m.T(ChromeText.ByPerson))),
                    new BzSwitch
                    {
                        Checked = on,
                        Size = SwitchSize.Sm,
                        AriaLabelledBy = personLabel,
                        OnCheckedChange = v => all(k => k.ResourceColumns.Value = v),
                        Attributes = [Attr("data-scheduler", "cal-by-person"), Attr("aria-description", () => m.T(ChromeText.ByPersonHint))],
                    }));
        }

        return Div(Class("bz-scheduler-contents"), list, year, person);
    }

    /// <summary>The five steps of the year's tint, from "Less" to "More", and what they mean.</summary>
    public static Node Legend(TimelineModel m) => Div(
        Class("bz-cal-legend"),
        Attr("data-scheduler", "cal-year-legend"),
        Attr("role", "img"),
        Attr("aria-label", () => m.T(ChromeText.LoadLegend)),
        Attr("title", () => m.T(ChromeText.LoadLegend)),
        Span(Class("bz-cal-legend-word"), Attr("aria-hidden", "true"), Text(() => m.T(ChromeText.LoadLess))),
        Span(Class("bz-cal-legend-steps"), Attr("aria-hidden", "true"),
            Span(Class("bz-cal-legend-step"), Style("background:var(--cal-load-1)")),
            Span(Class("bz-cal-legend-step"), Style("background:var(--cal-load-2)")),
            Span(Class("bz-cal-legend-step"), Style("background:var(--cal-load-3)")),
            Span(Class("bz-cal-legend-step"), Style("background:var(--cal-load-4)")),
            Span(Class("bz-cal-legend-step"), Style("background:var(--cal-load-5)"))),
        Span(Class("bz-cal-legend-word"), Attr("aria-hidden", "true"), Text(() => m.T(ChromeText.LoadMore))));

    private static class Ids
    {
        // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
        private static readonly RenderLocal<int[]> s_next = new(() => new int[1]);

        public static string Next() => (++s_next.Value[0]).ToString(CultureInfo.InvariantCulture);
    }
}
