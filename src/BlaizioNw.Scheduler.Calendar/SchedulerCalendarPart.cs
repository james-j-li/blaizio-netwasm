using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>How the calendar sits with the timeline (<see cref="SchedulerCalendarPart.Mode"/>).</summary>
public enum SchedulerCalendarMode
{
    /// <summary>The calendar alone: the page renders <see cref="BzSchedulerCalendar"/> and no timeline.</summary>
    Only,

    /// <summary>
    /// One planner, two views: the timeline's toolbar gets a Timeline / Calendar switch and <see cref="BzSchedulerChrome.View"/>
    /// shows one or the other, on the same model (selection, undo, filters), keeping the date in view.
    /// </summary>
    Switch,
}

/// <summary>Adds the calendar to the scheduler chrome (BlaizioNw.Scheduler.Calendar).</summary>
public static class SchedulerCalendarChrome
{
    /// <summary>
    /// The calendar part: make the calendar with its <see cref="SchedulerCalendarPart.Create"/> (its "+n more" opens a Blaizio
    /// list, its drawn ranges the quick form, its edits the chrome's toasts), render it with <see cref="BzSchedulerCalendar"/>,
    /// or with <see cref="SchedulerCalendarMode.Switch"/> beside the timeline behind a Timeline / Calendar switch.
    /// </summary>
    /// <example>
    /// <code>
    /// var chrome = new BzSchedulerChrome { SelectMode = SelectMode.Report };
    /// var cal = chrome.UseCalendar();
    /// var timeline = new TimelineModel(schedule, chrome.Options(new TimelineOptions { ColourOf = e => e.ResourceId }));
    /// var calendar = cal.Create(timeline, new CalendarOptions { View = CalendarViewKind.Week });
    /// Div(new BzSchedulerCalendar { Part = cal }, chrome.Overlays(timeline));
    /// </code>
    /// </example>
    public static SchedulerCalendarPart UseCalendar(this BzSchedulerChrome chrome, SchedulerCalendarMode mode = SchedulerCalendarMode.Only) =>
        chrome.Use(new SchedulerCalendarPart { Mode = mode });
}

/// <summary>
/// The calendar's part of the chrome: the <see cref="CalendarModel"/> it made (<see cref="Create"/>), the "+n more" list
/// (<see cref="More"/>), the view on screen for the chrome's menu and editors (<see cref="ActiveView"/>), and with
/// <see cref="SchedulerCalendarMode.Switch"/> the Timeline / Calendar switch.
/// </summary>
public sealed class SchedulerCalendarPart : SchedulerChromePart, ISchedulerView, ISchedulerRangeAnchor
{
    private Element? _root;
    private TimelineModel? _timeline;

    /// <summary>Alone, or behind a Timeline / Calendar switch.</summary>
    public SchedulerCalendarMode Mode { get; init; }

    /// <summary>The views the view switcher offers, in its order (all three by default).</summary>
    public IReadOnlyList<CalendarViewKind> Views { get; set; } = [CalendarViewKind.Month, CalendarViewKind.Week, CalendarViewKind.Day];

    /// <summary>The calendar made by <see cref="Create"/>.</summary>
    public CalendarModel? Calendar { get; private set; }

    /// <summary>With <see cref="SchedulerCalendarMode.Switch"/>: whether the calendar is shown (else the timeline). Change it with <see cref="Show"/>.</summary>
    public Signal<bool> Showing { get; } = new(false);

    /// <summary>"+n more" was pressed: the day and its events, for the list (a popover, a sheet on a phone); null while closed.</summary>
    public Signal<MoreClickArgs?> More { get; } = new(null);

    /// <summary>
    /// A calendar over <paramref name="timeline"/> with the chrome's hooks: "+n more" opens <see cref="More"/> (the host's own
    /// OnMoreClick still runs, after), and the timeline's filters (the row filter, its event filter) apply to it too. Call it
    /// once, after <c>chrome.Options</c> made the timeline's options.
    /// </summary>
    public CalendarModel Create(TimelineModel timeline, CalendarOptions? options = null)
    {
        _timeline = timeline;
        return Made(new CalendarModel(timeline, Wrap(options, () => timeline)));
    }

    /// <summary>
    /// A calendar with no timeline on the page: the timeline model is made over <paramref name="schedule"/> with
    /// <paramref name="timelineOptions"/> (pass them through <c>chrome.Options</c>) and kept out of sight; event sources and
    /// repeating series attached to it load the dates the calendar shows. <see cref="CalendarModel.Timeline"/> is the model
    /// to give <c>chrome.Overlays</c>.
    /// </summary>
    public CalendarModel Create(Schedule schedule, CalendarOptions? options, TimelineOptions timelineOptions)
    {
        CalendarModel? made = null;
        var calendar = new CalendarModel(schedule, Wrap(options, () => made?.Timeline), timelineOptions);
        made = calendar;
        _timeline = calendar.Timeline;
        return Made(calendar);
    }

    private CalendarModel Made(CalendarModel calendar)
    {
        Calendar = calendar;
        Showing.Value = Mode == SchedulerCalendarMode.Only || Showing.Peek();
        // The quick form let go of its range (saved or cancelled): the calendar lets go of it too.
        _ = new Effect(() =>
        {
            if (Chrome.Range.Value is null && calendar.SelectionRange is not null)
            {
                calendar.ClearRange();
            }
        });
        return calendar;
    }

    private CalendarOptions Wrap(CalendarOptions? options, Func<TimelineModel?> timeline)
    {
        var o = options ?? new CalendarOptions();
        var hostMore = o.OnMoreClick;
        var hostFilter = o.EventFilter;
        return new CalendarOptions
        {
            View = o.View,
            Date = o.Date,
            Resources = o.Resources,
            DefaultResource = o.DefaultResource,
            // The timeline's filters, read as signals so that the calendar lays out again when they change.
            EventFilter = e => (timeline() is not { } t || SharedFilter(t, e)) && (hostFilter?.Invoke(e) ?? true),
            SlotMinutes = o.SlotMinutes,
            SnapMinutes = o.SnapMinutes,
            HourHeight = o.HourHeight,
            ScrollToHour = o.ScrollToHour,
            WeekNumbers = o.WeekNumbers,
            MaxEventsPerDay = o.MaxEventsPerDay,
            OnMoreClick = a =>
            {
                Chrome.Menu.Value = null;
                Chrome.Editor.Value = null;
                More.Value = a;
                hostMore?.Invoke(a);
            },
            OnNavLink = o.OnNavLink,
            OnVisibleRangeChanged = a =>
            {
                More.Value = null;
                o.OnVisibleRangeChanged?.Invoke(a);
            },
            DaysOnPhone = o.DaysOnPhone,
            NarrowBelow = o.NarrowBelow,
            MilestonesAllDay = o.MilestonesAllDay,
        };
    }

    /// <summary>
    /// Takes a calendar made elsewhere (its own hooks, as they are): the chrome's menu and editors then act in it while it is
    /// shown. Its "+n more" stays its own; make the calendar with <see cref="Create"/> for the chrome's list.
    /// </summary>
    public CalendarModel Adopt(CalendarModel calendar)
    {
        _timeline = calendar.Timeline;
        Calendar = calendar;
        Showing.Value = Mode == SchedulerCalendarMode.Only || Showing.Peek();
        return calendar;
    }

    // The row filter (rows the timeline keeps) and the timeline's event filter, in the calendar.
    private static bool SharedFilter(TimelineModel timeline, ScheduledEvent e)
    {
        _ = timeline.RowList.Value;
        if (timeline.EventFilter.Value is { } f && timeline.FilterMode.Value == FilterMode.Hide && !f(e))
        {
            return false;
        }

        return timeline.FilterText is null || timeline.HasRow(e.ResourceId);
    }

    /// <summary>With <see cref="SchedulerCalendarMode.Switch"/>: shows the calendar or the timeline, keeping the selection and the date in view.</summary>
    public void Show(bool calendar)
    {
        if (Calendar is not { } c || _timeline is not { } t || calendar == Showing.Peek())
        {
            return;
        }

        Chrome.Menu.Value = null;
        Chrome.Editor.Value = null;
        More.Value = null;
        if (calendar)
        {
            // The selected event's day when it is on screen, else the middle of what the timeline shows.
            var (from, to) = t.VisibleTime;
            var day = from + TimeSpan.FromTicks((to - from).Ticks / 2);
            if (t.Selected.Peek() is int id && id < t.Schedule.Events.Count && !t.Schedule.Events[id].IsRemoved
                && t.Schedule.Events[id].Start < to && t.Schedule.Events[id].End > from)
            {
                day = t.Schedule.Events[id].Start;
            }

            c.GoTo(c.Shown(day).Date);
            Showing.Value = true;
        }
        else
        {
            var (start, end) = c.VisibleRange;
            var at = c.Back(c.View.Peek() == CalendarViewKind.Month ? c.Date.Peek() : start).AddHours(8);
            if (t.Selected.Peek() is int id && id < t.Schedule.Events.Count && !t.Schedule.Events[id].IsRemoved
                && c.Shown(t.Schedule.Events[id].Start) < end && c.Shown(t.Schedule.Events[id].End) > start)
            {
                at = t.Schedule.Events[id].Start;
            }

            Showing.Value = false;
            // Once the timeline is on the page again (it cannot scroll while out of it).
            Timers.After(30, () => t.GoTo(at));
        }
    }

    // ---- the chrome's part --------------------------------------------------------------------------------------------

    /// <inheritdoc />
    public override ISchedulerView? ActiveView => Calendar is not null && (Mode == SchedulerCalendarMode.Only || Showing.Value) ? this : null;

    /// <inheritdoc />
    public override SchedulerToolbarItem? ToolbarItem(TimelineModel m) => Mode == SchedulerCalendarMode.Switch
        ? new SchedulerToolbarItem(Div(Class("bz-cal-switch-wrap"), Attr("data-scheduler", "view-switch-group"), ViewSwitch(m)))
        : null;

    /// <inheritdoc />
    public override Node WrapView(TimelineModel m, Node timeline)
    {
        if (Mode != SchedulerCalendarMode.Switch)
        {
            return timeline;
        }

        return Div(
            Class("bz-cal-switch-stage"),
            Attr("data-scheduler", "views"),
            Attr("data-showing", () => Showing.Value ? "calendar" : "timeline"),
            Div(Class("bz-cal-switch-timeline"), Attr("hidden", () => Showing.Value ? "" : null), timeline),
            // Built only while shown: a page that never opens the calendar pays nothing for it.
            Each(
                () => Showing.Value && Calendar is not null ? new[] { "calendar" } : Array.Empty<string>(),
                k => k,
                _ => new BzSchedulerCalendar { Part = this, ShowHistory = false, ShowSelection = false, IdPrefix = "scheduler-cal" }.Render()));
    }

    /// <inheritdoc />
    public override Node? Overlay(TimelineModel m) => new BzSchedulerCalendarMore { Part = this, Model = m }.Render();

    /// <summary>The Timeline / Calendar switch (a segmented control).</summary>
    private Node ViewSwitch(TimelineModel m)
    {
        var value = new Signal<string>(Showing.Peek() ? "calendar" : "timeline");
        _ = new Effect(() =>
        {
            var v = Showing.Value ? "calendar" : "timeline";
            if (value.Peek() != v)
            {
                value.Value = v;
            }
        });
        // Its words follow the language: built again when it changes.
        return Div(
            Class("bz-scheduler-contents"),
            Each(
                () => new[] { m.LocaleRevision.Value },
                k => k,
                _ => new BzSegmentedControl
                {
                    Value = value,
                    Label = m.T(ChromeText.ShowAs),
                    OnValueChange = v => Show(v == "calendar"),
                    Options =
                    [
                        new Segment("timeline", m.T(ChromeText.TimelineView), CalendarIcons.Timeline),
                        new Segment("calendar", m.T(ChromeText.CalendarView), CalendarIcons.Calendar),
                    ],
                    Attributes = [Class("bz-cal-switch"), Attr("data-scheduler", "view-switch"), m.Dir()],
                }.Render()));
    }

    // ---- the view on screen, for the chrome's menu and editors ----------------------------------------------------------

    /// <summary>The calendar's element (set by <see cref="BzSchedulerCalendar"/>).</summary>
    internal Element? Root
    {
        get => _root;
        set => _root = value;
    }

    bool ISchedulerView.RequestEdit(int eventId) => Calendar?.RequestEdit(eventId) ?? false;

    void ISchedulerView.StartRename(int eventId) => Calendar?.StartRename(eventId);

    void ISchedulerView.GoToToday() => Calendar?.Today();

    void ISchedulerView.Reveal(int eventId)
    {
        if (Calendar is not { } c || eventId < 0 || eventId >= c.Schedule.Events.Count)
        {
            return;
        }

        c.GoTo(c.Shown(c.Schedule.Events[eventId].Start).Date);
        c.Timeline.Select(eventId.ToString(CultureInfo.InvariantCulture));
    }

    (DateTime Start, DateTime End) ISchedulerView.VisibleTime
    {
        get
        {
            if (Calendar is not { } c)
            {
                return (DateTime.MinValue, DateTime.MaxValue);
            }

            var (start, end) = c.VisibleRange;
            return (c.Back(start), c.Back(end));
        }
    }

    void ISchedulerView.Focus()
    {
        if (_root is null)
        {
            return;
        }

        try
        {
            using var handle = BrowserDom.GetHandle(_root);
            CalendarChromeJs.Focus(handle);
        }
        catch (InvalidOperationException)
        {
        }
    }

    (double Left, double Top, double Width, double Height) ISchedulerRangeAnchor.Anchor(SelectArgs range)
    {
        if (_root is not null)
        {
            try
            {
                using var handle = BrowserDom.GetHandle(_root);
                var p = CalendarChromeJs.Anchor(handle).Split(',');
                if (p.Length == 4)
                {
                    static double N(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
                    return (N(p[0]), N(p[1]), N(p[2]), N(p[3]));
                }
            }
            catch (InvalidOperationException)
            {
            }
        }

        return (range.Left, range.Top, range.Width, range.Height);
    }
}

/// <summary>The calendar chrome's icons (Tabler outline paths, as the rest of the chrome's).</summary>
internal static class CalendarIcons
{
    public static readonly Icon Calendar = new(
        "<path d=\"M4 7a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-12z\" /><path d=\"M16 3v4\" /><path d=\"M8 3v4\" /><path d=\"M4 11h16\" /><path d=\"M8 15h2v2h-2z\" />",
        IconKind.Outline);

    public static readonly Icon Timeline = new(
        "<path d=\"M4 6h9\" /><path d=\"M8 12h10\" /><path d=\"M6 18h8\" /><path d=\"M4 3v18\" />",
        IconKind.Outline);

    public static readonly Icon Users = new(
        "<path d=\"M9 7m-4 0a4 4 0 1 0 8 0a4 4 0 1 0 -8 0\" /><path d=\"M3 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2\" /><path d=\"M16 3.13a4 4 0 0 1 0 7.75\" /><path d=\"M21 21v-2a4 4 0 0 0 -3 -3.85\" />",
        IconKind.Outline);
}
