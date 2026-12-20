using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
#if NETWASM
using NetWasm.UI.Browser;
#endif
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Calendar;
#if NETWASM
using Scheduling.Sources;
#endif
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

    /// <summary>0.8.0 part 2: the toolbar's Print and its dialog (<see cref="SchedulerCalendarPrint.UsePrint"/>); null: no Print.</summary>
    public SchedulerCalendarPrinter? Printer { get; set; }

    /// <summary>0.8.0 part 2: "By person" in the toolbar, for the day and days views (a column per resource).</summary>
    public bool ByPerson { get; set; }

    /// <summary>
    /// 0.8.0 part 2: "Split", the timeline and the calendar together (side by side on a wide screen, one over the other on a
    /// phone), kept on the same dates (<see cref="CalendarModel.Sync"/>) with events dragged between them
    /// (<see cref="CalendarOptions.DragWithTimeline"/> and <see cref="ExternalDrag.Connect"/>; give the timeline's options
    /// <c>AllowEventTransfer = true</c> so that its bars can be carried out). With <see cref="SchedulerCalendarMode.Switch"/> a
    /// third choice in the Timeline / Calendar switch; with <see cref="SchedulerCalendarMode.Only"/> a Split toggle in the
    /// calendar's toolbar that brings its timeline onto the page. Set it before <see cref="Create"/>.
    /// </summary>
    public bool AllowSplit { get; set; }

    /// <summary>Whether the timeline and the calendar are shown together (<see cref="Split"/>).</summary>
    public Signal<bool> Splitting { get; } = new(false);

    private IDisposable? _sync;
#if NETWASM
    // The timelines whose drags Scheduling.Sources carries already (once each). Browser only: a server renders no drag.
    private static readonly HashSet<TimelineModel> s_connected = [];
#endif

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
            // 0.8.0 part 2.
            ListSpan = o.ListSpan,
            ShowEmptyDays = o.ShowEmptyDays,
            NoEventsText = o.NoEventsText,
            DayCount = o.DayCount,
            WeekCount = o.WeekCount,
            // The year needs a scale: by hours booked unless the host chose one (the toolbar switches it).
            YearScale = o.YearScale ?? (o.View == CalendarViewKind.Year || Views.Contains(CalendarViewKind.Year) ? SchedulerCalendarOptions.Hours : null),
            ResourceColumns = o.ResourceColumns,
            ResourceColumnWidth = o.ResourceColumnWidth,
            // Split carries events between the two.
            DragWithTimeline = o.DragWithTimeline || AllowSplit,
            OnDragAcross = a =>
            {
                Across(a);
                o.OnDragAcross?.Invoke(a);
            },
        };
    }

    /// <summary>A drag between the calendar and the timeline ended: a refusal says why, a move offers Undo (the chrome's toasts).</summary>
    private void Across(DragAcrossArgs a)
    {
        if (_timeline is not { } t || Chrome.ToastsOrNull is not { } toasts)
        {
            return;
        }

        if (a.Refused is { Length: > 0 } why)
        {
            toasts.Error(t.F(ChromeText.RefusedAcross, a.Name, why), new ToastOptions { RichColors = true });
            return;
        }

        // (A drop the timeline's own drag already made can come back "not moved" with no reason: the event is where it
        // was asked to go, so it did move.)
        var live = a.EventId >= 0 && a.EventId < t.Schedule.Events.Count && !t.Schedule.Events[a.EventId].IsRemoved;
        var landed = live && t.Schedule.Events[a.EventId] is var e
            && (e.ResourceId == a.ResourceId || a.ResourceId < 0)
            && Math.Abs((e.Start - a.Start).TotalMinutes) < 1;
        if (!a.Moved && !landed)
        {
            return;
        }

        // One undo for the move: that step, and only while it is the last one. The words are the timeline's own (its
        // language): who it went to, and when it now starts.
        var label = t.History.NextUndo;
        var who = a.ResourceId >= 0 && a.ResourceId < t.Schedule.Resources.Count ? t.Schedule.Resources[a.ResourceId].Name : a.Name;
        toasts.Show(t.F(ChromeText.MovedAcross, a.Name, who), new ToastOptions
        {
            Description = t.LastAction.Peek() is { Length: > 0 } said ? said : null,
            Action = new ToastAction(t.T(ChromeText.Undo), () =>
            {
                if (ReferenceEquals(t.History.NextUndo, label) && !t.ReadOnly.Peek())
                {
                    t.Undo();
                }
            }),
        });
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
        if (Calendar is not { } c || _timeline is not { } t)
        {
            return;
        }

        if (Splitting.Peek())
        {
            // Out of Split: the view chosen alone (the timeline is already on the page).
            Split(false);
            if (!calendar)
            {
                return;
            }
        }

        if (calendar == Showing.Peek())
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

    /// <summary>
    /// <see cref="AllowSplit"/>: shows the timeline and the calendar together (true), kept on the same dates and with drags
    /// between them, or goes back to one view (false: the timeline with <see cref="SchedulerCalendarMode.Switch"/>, the calendar
    /// alone with <see cref="SchedulerCalendarMode.Only"/>).
    /// </summary>
    public void Split(bool on)
    {
        if (!AllowSplit || Calendar is not { } c || _timeline is not { } t || on == Splitting.Peek())
        {
            return;
        }

        Chrome.Menu.Value = null;
        Chrome.Editor.Value = null;
        More.Value = null;
        if (on)
        {
            if (Mode == SchedulerCalendarMode.Only || Showing.Peek())
            {
                // From the calendar: the timeline comes on the calendar's dates.
                var (start, _) = c.VisibleRange;
                var at = c.Back(c.View.Peek() == CalendarViewKind.Month ? c.Date.Peek() : start).AddHours(8);
                Timers.After(30, () =>
                {
                    // The calendar alone had the timeline out of sight: it comes in at the hours (its first preset), where
                    // a meeting is a bar wide enough to take hold of, rather than the days the calendar already shows.
                    if (Mode == SchedulerCalendarMode.Only)
                    {
                        t.ZoomToPreset(0);
                    }

                    t.GoTo(at);
                });
            }
            else
            {
                var (from, to) = t.VisibleTime;
                c.GoTo(c.Shown(from + TimeSpan.FromTicks((to - from).Ticks / 2)).Date);
            }

            if (Mode == SchedulerCalendarMode.Switch)
            {
                Showing.Value = false;
            }

            Splitting.Value = true;
            // Scheduling.Sources carries a drag between them (a mouse or a pen at once, a finger after a long press).
#if NETWASM
            if (s_connected.Add(t))
            {
                ExternalDrag.Connect(t);
            }
#endif

            // Once both are on the page and the timeline has glided to the dates: the dates in step, both ways.
            Timers.After(600, () =>
            {
                if (Splitting.Peek() && _sync is null)
                {
                    _sync = c.Sync(t);
                }
            });
        }
        else
        {
            _sync?.Dispose();
            _sync = null;
            Splitting.Value = false;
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
            Attr("data-showing", () => Splitting.Value ? "split" : Showing.Value ? "calendar" : "timeline"),
            Div(Class("bz-cal-switch-timeline"), Attr("hidden", () => Showing.Value && !Splitting.Value ? "" : null), timeline),
            // Built only while shown: a page that never opens the calendar pays nothing for it.
            Each(
                () => (Showing.Value || Splitting.Value) && Calendar is not null ? new[] { "calendar" } : Array.Empty<string>(),
                k => k,
                _ => new BzSchedulerCalendar { Part = this, ShowHistory = false, ShowSelection = false, IdPrefix = "scheduler-cal" }.Render()));
    }

    /// <inheritdoc />
    public override Node? Overlay(TimelineModel m) => new BzSchedulerCalendarMore { Part = this, Model = m }.Render();

    /// <summary>The Timeline / Calendar switch (a segmented control).</summary>
    private Node ViewSwitch(TimelineModel m)
    {
        var value = new Signal<string>(Splitting.Peek() ? "split" : Showing.Peek() ? "calendar" : "timeline");
        _ = new Effect(() =>
        {
            var v = Splitting.Value ? "split" : Showing.Value ? "calendar" : "timeline";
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
                    OnValueChange = v =>
                    {
                        if (v == "split")
                        {
                            Split(true);
                        }
                        else
                        {
                            Show(v == "calendar");
                        }
                    },
                    Options = AllowSplit
                        ?
                        [
                            // (On a phone the three show their icons alone, each still named by its aria-label.)
                            new Segment("timeline", m.T(ChromeText.TimelineView), CalendarIcons.Timeline) { AriaLabel = m.T(ChromeText.TimelineView) },
                            new Segment("calendar", m.T(ChromeText.CalendarView), CalendarIcons.Calendar) { AriaLabel = m.T(ChromeText.CalendarView) },
                            new Segment("split", m.T(ChromeText.SplitView), CalendarIcons.Split) { AriaLabel = m.T(ChromeText.SplitView) },
                        ]
                        :
                        [
                            new Segment("timeline", m.T(ChromeText.TimelineView), CalendarIcons.Timeline),
                            new Segment("calendar", m.T(ChromeText.CalendarView), CalendarIcons.Calendar),
                        ],
                    Attributes = [Class(AllowSplit ? "bz-cal-switch bz-cal-switch-3" : "bz-cal-switch"), Attr("data-scheduler", "view-switch"), m.Dir()],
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

#if NETWASM
        try
        {
            using var handle = BrowserDom.GetHandle(_root);
            CalendarChromeJs.Focus(handle);
        }
        catch (InvalidOperationException)
        {
        }
#endif
    }

    (double Left, double Top, double Width, double Height) ISchedulerRangeAnchor.Anchor(SelectArgs range)
    {
        if (_root is not null)
        {
#if NETWASM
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
#endif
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

    public static readonly Icon Printer = new(
        "<path d=\"M17 17h2a2 2 0 0 0 2 -2v-4a2 2 0 0 0 -2 -2h-14a2 2 0 0 0 -2 2v4a2 2 0 0 0 2 2h2\" /><path d=\"M17 9v-4a2 2 0 0 0 -2 -2h-6a2 2 0 0 0 -2 2v4\" /><path d=\"M7 15a2 2 0 0 1 2 -2h6a2 2 0 0 1 2 2v4a2 2 0 0 1 -2 2h-6a2 2 0 0 1 -2 -2z\" />",
        IconKind.Outline);

    public static readonly Icon Adjustments = new(
        "<path d=\"M4 6l8 0\" /><path d=\"M16 6l4 0\" /><path d=\"M14 6m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0\" /><path d=\"M4 12l2 0\" /><path d=\"M10 12l10 0\" /><path d=\"M8 12m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0\" /><path d=\"M4 18l11 0\" /><path d=\"M19 18l1 0\" /><path d=\"M17 18m-2 0a2 2 0 1 0 4 0a2 2 0 1 0 -4 0\" />",
        IconKind.Outline);

    public static readonly Icon Split = new(
        "<path d=\"M4 6a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2z\" /><path d=\"M12 4v16\" />",
        IconKind.Outline);

    public static readonly Icon Users = new(
        "<path d=\"M9 7m-4 0a4 4 0 1 0 8 0a4 4 0 1 0 -8 0\" /><path d=\"M3 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2\" /><path d=\"M16 3.13a4 4 0 0 1 0 7.75\" /><path d=\"M21 21v-2a4 4 0 0 0 -3 -3.85\" />",
        IconKind.Outline);
}
