using BlaizioNw;
using System.Globalization;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Calendar;
using Scheduling.Demos;
using Scheduling.Locales;
using Scheduling.Recurrence;
using Scheduling.Sources;
using Scheduling.Timeline;
using Resource = Scheduling.Resource;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The family's scheduler (netwasm-scheduler, a submodule in external/): its timeline component, live,
/// with BlaizioNw.Scheduler's chrome around it (a toolbar, a context menu and an event editor, all
/// Blaizio components) and in the site's theme. The timeline's colours are --tl-* tokens that default
/// to this theme's own (--background, --border, --primary, --chart-*) and carry their own dark mode, so
/// it needs no styling here; Nova Calm's quieter values are in styles/preset-calm.css.
/// </summary>
public static class SchedulerPage
{
    // 6,000 events: enough to show the scrolling, small enough to start at once on a phone. The
    // scheduler's own demo opens with 20,000 and takes ?resources=5000&events=20 for 100,000.
    private const int Resources = 300;
    private const int EventsPerResource = 20;

    // Kept the same as Example() below, which compiles: change both together.
    private const string Usage = """
        using BlaizioNw.Scheduler;
        using Scheduling;
        using Scheduling.Timeline;

        var schedule = new Schedule(WorkCalendar.Standard(), projectStart);
        var crew = schedule.AddResource("Crew 1");
        var paint = schedule.AddResource("Paint", new WorkCalendar(TimeSpan.FromHours(6), TimeSpan.FromHours(14),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday));
        crew.Tag = new Crew("Assembly", "Lead", "Active", RangeTone.Accent);
        paint.Tag = new Crew("Finishing", "Painter", "Overtime", RangeTone.Warning);
        var cut = schedule.AddEvent("Cut", crew.Id, TimeSpan.FromHours(6));
        var coat = schedule.AddEvent("Paint", paint.Id, TimeSpan.FromHours(4));
        var ship = schedule.AddEvent("Ship", paint.Id, TimeSpan.Zero);       // no work: a milestone
        schedule.AddDependency(cut.Id, coat.Id);
        schedule.AddDependency(coat.Id, ship.Id, TimeSpan.FromHours(2));     // two working hours of lag
        schedule.ScheduleAll();
        schedule.SetPercentDone(cut.Id, 0.5);

        Func<Resource, string> department = r => ((Crew)r.Tag!).Department;
        Func<Resource, string> role = r => ((Crew)r.Tag!).Role;

        // The chrome makes the timeline's hooks: right-click opens its menu, Shift+Enter its editor,
        // a double-click on a dependency line the link editor.
        var chrome = new BzSchedulerChrome { TopInset = 57 };   // the page's sticky header
        var timeline = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId % 4,
            Now = TimelineModel.LocalNow,
            BarContent = e => new BarContent(e.Name, Badge: e.PercentDone >= 1 ? "Done" : null),
            // The grid: click a header to sort by it, drag its edge to resize it.
            Columns =
            [
                SchedulerColumns.Avatar("Crew", detail: role),
                SchedulerColumns.Badge("status", "Status", r => (((Crew)r.Tag!).Status, ((Crew)r.Tag!).Tone)),
                SchedulerColumns.Load(),
            ],
            GroupBy = department,
            Minimap = true,
            Summary = SummaryMode.Events,
        }));
        // Shown behind the bars, not scheduled: the View popover hides them, by tone.
        timeline.AddRange(new TimeRange("audit", "Audit", projectStart.AddDays(2), projectStart.AddDays(3), Tone: RangeTone.Warning));
        // Only what is not finished; View can dim the rest instead of hiding it.
        timeline.EventFilter.Value = e => e.PercentDone < 1;

        var toolbar = chrome.Toolbar(timeline);
        toolbar.GroupOptions = [("Department", department), ("Role", role)];

        // In a component; the view fills its parent, so give the parent a height.
        return Div(
            toolbar,
            Div(Class("flex h-[34rem] flex-col"), chrome.View(timeline)),
            chrome.Overlays(timeline),       // the menu, the two editors and the toasts
            new BzToastProvider());          // where the toasts show: once per app

        // Who each crew is: anything you like, kept on the resource (Resource.Tag).
        record Crew(string Department, string Role, string Status, RangeTone Tone);
        """;

    /// <summary>Who a crew is in <see cref="Example"/>: kept on the resource (<see cref="Resource.Tag"/>).</summary>
    private sealed record Crew(string Department, string Role, string Status, RangeTone Tone);

    /// <summary>The usage snippet, compiled, so that it stays true.</summary>
    internal static Node Example(DateTime projectStart)
    {
        var schedule = new Schedule(WorkCalendar.Standard(), projectStart);
        var crew = schedule.AddResource("Crew 1");
        var paint = schedule.AddResource("Paint", new WorkCalendar(TimeSpan.FromHours(6), TimeSpan.FromHours(14),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday));
        crew.Tag = new Crew("Assembly", "Lead", "Active", RangeTone.Accent);
        paint.Tag = new Crew("Finishing", "Painter", "Overtime", RangeTone.Warning);
        var cut = schedule.AddEvent("Cut", crew.Id, TimeSpan.FromHours(6));
        var coat = schedule.AddEvent("Paint", paint.Id, TimeSpan.FromHours(4));
        var ship = schedule.AddEvent("Ship", paint.Id, TimeSpan.Zero);       // no work: a milestone
        schedule.AddDependency(cut.Id, coat.Id);
        schedule.AddDependency(coat.Id, ship.Id, TimeSpan.FromHours(2));     // two working hours of lag
        schedule.ScheduleAll();
        schedule.SetPercentDone(cut.Id, 0.5);

        Func<Resource, string> department = r => ((Crew)r.Tag!).Department;
        Func<Resource, string> role = r => ((Crew)r.Tag!).Role;

        // The chrome makes the timeline's hooks: right-click opens its menu, Shift+Enter its editor,
        // a double-click on a dependency line the link editor.
        var chrome = new BzSchedulerChrome { TopInset = 57 };   // the page's sticky header
        var timeline = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId % 4,
            Now = TimelineModel.LocalNow,
            BarContent = e => new BarContent(e.Name, Badge: e.PercentDone >= 1 ? "Done" : null),
            // The grid: click a header to sort by it, drag its edge to resize it.
            Columns =
            [
                SchedulerColumns.Avatar("Crew", detail: role),
                SchedulerColumns.Badge("status", "Status", r => (((Crew)r.Tag!).Status, ((Crew)r.Tag!).Tone)),
                SchedulerColumns.Load(),
            ],
            GroupBy = department,
            Minimap = true,
            Summary = SummaryMode.Events,
        }));
        // Shown behind the bars, not scheduled: the View popover hides them, by tone.
        timeline.AddRange(new TimeRange("audit", "Audit", projectStart.AddDays(2), projectStart.AddDays(3), Tone: RangeTone.Warning));
        // Only what is not finished; View can dim the rest instead of hiding it.
        timeline.EventFilter.Value = e => e.PercentDone < 1;

        var toolbar = chrome.Toolbar(timeline);
        toolbar.GroupOptions = [("Department", department), ("Role", role)];

        // In a component; the view fills its parent, so give the parent a height.
        return Div(
            toolbar,
            Div(Class("flex h-[34rem] flex-col"), chrome.View(timeline)),
            chrome.Overlays(timeline),       // the menu, the two editors and the toasts
            new BzToastProvider());          // where the toasts show: once per app
    }

    public static Node Build()
    {
        SiteJs.SetTitle("Scheduler - BlaizioNw");
        // ?loading=1 shows the skeleton the page would show while a schedule loads; ?empty=1 starts with
        // no events, to show the empty state (both for the browser checks, and to look at); ?group=0
        // starts ungrouped.
        var loading = SiteJs.Query("loading") == "1";
        var empty = SiteJs.Query("empty") == "1";
        // ?group=0 starts with the rows ungrouped (the browser checks that need many bars on screen).
        var grouped = SiteJs.Query("group") != "0";
        // ?select=report: a drag on empty space draws a range and asks for a name and a resource (the chrome's quick
        // "New event" form) instead of making an event at once.
        var report = SiteJs.Query("select") == "report";
        // Today has something to show: the project started two weeks ago.
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)).AddHours(8);
        // Two weeks in: the jobs start over the first ten weeks, so this week is a busy one.
        var schedule = DemoProject.Create(Resources, empty ? 0 : EventsPerResource, shifts: true, start: empty ? monday : monday.AddDays(-14));
        foreach (var r in schedule.Resources)
        {
            r.Tag = CrewInfo.For(r);
        }

        // 0.7.0 part 3: the plan's times are instants, shown in UTC until View picks another zone (the workshop's hours stay
        // where they are; the header and the texts move).
        schedule.TimeKind = TimeKind.Utc;

        // One of each of the scheduler's rules this week, on the first rows, from events already there.
        var showcase = empty ? null : Showcase.Add(schedule, monday);
        var shipBy = empty ? monday.AddDays(60) : AddProgressAndMilestones(schedule);
        // Below the site's sticky header (h-14 and its border).
        var chrome = new BzSchedulerChrome { TopInset = 57, SelectMode = report ? SelectMode.Report : SelectMode.Create };
        // The chrome's optional parts: Export and Import in the toolbar, the language and the time zones in View, repeating
        // events in the editor, and the unplanned jobs beside the chart.
        chrome.UseExport(new SchedulerExportOptions { FileName = "workshop-plan", Title = "Workshop plan" });
        // The ten shipped languages besides English (Scheduling.Locales), for View's language picker; ?lang=de opens in one.
        TimelineLocales.RegisterAll();
        chrome.UseLanguages();
        chrome.UseZones();
        var repeats = chrome.UseRepeats();
        // The full event editor behind the quick editor's "More options" and the event menu (BlaizioNw.Scheduler.EventDialog).
        chrome.UseEventDialog(new SchedulerEventDialogOptions
        {
            TimeZoneField = mm => new BzSchedulerZonePicker { Model = mm, Part = "editor-zone" }.Render(),
        });
        // One planner, two views: a Timeline / Calendar switch in the toolbar, on the same model (built when first shown).
        var calendarPart = chrome.UseCalendar(SchedulerCalendarMode.Switch);
        // Split: the timeline and the calendar together, on the same dates, with bars and blocks dragged between them.
        calendarPart.AllowSplit = true;
        // 0.9.0: Ask the schedule (BlaizioNw.Scheduler.Assistant): the toolbar's Ask (or Ctrl+/) opens the panel beside the chart;
        // questions are read by rule, with no model. A proposal is previewed on the calendar while it shows.
        chrome.UseAssistant(new SchedulerAssistantOptions { Calendar = () => calendarPart.ActiveView is not null ? calendarPart.Calendar : null });
        var backlog = chrome.UseBacklog(empty ? [] : Unplanned.Jobs(), new SchedulerBacklogOptions
        {
            Title = "Unplanned jobs",
            Refuse = Unplanned.Refuse,
        });
        // Shut at first (its button in the toolbar counts the jobs): the chart keeps the page's whole width.
        backlog.Open.Value = false;
        TimelineModel? model = null;
        // The demo's jobs are four steps, created in order: colour each bar by its step, milestones amber.
        var m = model = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.IsMilestone ? 6 : e.Id % 4,
            Now = TimelineModel.LocalNow,
            // With the critical path shown: "Late" on a critical event that ends after the "Ship by" deadline.
            BarContent = e => new BarContent(e.Name, Badge: model is { } tm && tm.ShowCritical.Peek() && e.Critical && e.End > shipBy ? "Late" : null),
            // The same columns on every screen: the page is prerendered, where there is no screen to measure, and
            // the first render must match it. On a phone the timeline is compact (TimelineOptions.CompactBelow): the
            // grid shows the crew alone, leaving room for the bars, and its header's handle opens the rest.
            Columns =
            [
                SchedulerColumns.Avatar("Crew", r => ((CrewInfo)r.Tag!).Role),
                SchedulerColumns.Badge("status", "Status", r => (((CrewInfo)r.Tag!).Status, ((CrewInfo)r.Tag!).Tone)),
                SchedulerColumns.Load(),
            ],
            GroupBy = grouped ? CrewInfo.ByDepartment : null,
            Summary = SummaryMode.Events,
            // A bar may be carried out of the timeline into the calendar beside it (Split).
            AllowEventTransfer = true,
            // The page is prerendered: with a size to assume, its HTML has the first screen's rows, header and bars, not only
            // the frame (a page as wide as max-w-7xl, the box below 34rem high). The browser's first render is the same, so
            // hydration keeps them; a phone gets the same HTML and the scheduler's stylesheet draws its compact grid.
            // 0.10.0: opened on today at 08:00 (a third of the way across, as GoTo puts it), so those are the bars the page
            // shows once it runs too, with no scroll from the start of the axis.
            InitialViewport = new TimelineViewport(1280, 544) { Start = loading || empty ? null : today.AddHours(8) },
        }));
        m.SetRanges(Ranges(schedule, monday, shipBy));
        if (SiteJs.Query("lang") is { Length: > 0 } lang && TimelineLocale.Find(lang) is { } locale)
        {
            m.SetLocale(locale);
        }

        // One repeating event: a weekly safety walk on the first crew until the ship date (loaded as it is, so it is no undo
        // step). It ends: the project's end counts the occurrences held, so an endless series would carry it away from Fit.
        var series = new SeriesSet(schedule, m.History, new SeriesSetOptions { OnRecurringEdit = repeats.Ask });
        repeats.Series = series;
        var walk = empty ? null : new RecurringSeries("safety-walk", "Safety walk", 0, monday.Date.AddDays(1).AddHours(8), TimeSpan.FromHours(1),
            RecurrenceRule.Weekly([DayOfWeek.Tuesday], until: shipBy.Date));
        if (walk is not null)
        {
            series.LoadSeries(walk);
        }

        SeriesTimeline.Attach(series, m);
        // The calendar over the same model: the selection, undo, filters and dialogs are the timeline's.
        calendarPart.Create(m, new CalendarOptions { View = CalendarViewKind.Week, ScrollToHour = 7, MaxEventsPerDay = 3 });
        if (SiteJs.Query("view") == "calendar")
        {
            calendarPart.Show(true);
        }
        else if (SiteJs.Query("view") == "split")
        {
            Timers.After(1, () => calendarPart.Split(true));
        }

        // The minimap needs the room of a wide screen (View turns it on anywhere): read on mount, as the first
        // render must match the prerendered page, which has no screen.
        OnMount(() =>
        {
            if (BrowserReadings.MatchMedia?.Invoke("(min-width: 1024px)") == true)
            {
                m.SetMinimap(true);
            }
        });

        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "scheduler";
        toolbar.Attributes = [Id("scheduler-toolbar"), Class("mb-3")];
        toolbar.GroupOptions = [("Department", CrewInfo.ByDepartment), ("Role", CrewInfo.ByRole)];
        // 0.7.0: View's Hide weekends and Working hours only (both off until turned on).
        toolbar.ShowHideWeekends = true;
        toolbar.ShowWorkingHours = true;
        // The View popover names the tones after what they mean here.
        toolbar.ToneLabels = new Dictionary<RangeTone, string>
        {
            [RangeTone.Neutral] = "Crews away",
            [RangeTone.Warning] = "Maintenance",
            [RangeTone.Danger] = "Deadlines",
        };

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => $"In the family · v{TimelineModel.Version}") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Scheduler"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "A resource timeline for NetWasm.UI, over a scheduling engine that runs the same in the browser and on a server. ",
                    "Below are ", Strong(Class("text-foreground"), $"{schedule.Events.Count:N0} events"),
                    " on ", $"{Resources} resources", ", scheduled in WebAssembly as the page opened. It takes this site's theme: switch it."),
                P(Class("m-0 text-muted-foreground"),
                    "Drag on empty space to add an event, then type its name. Right-click a bar for its menu, or select it and press ",
                    Key("Shift"), " ", Key("Enter"), " for the editor (name, resource, start, work, progress, milestone); ", Key("F2"), " renames it, ",
                    Key("Del"), " deletes it, and a toast offers Undo. Drag the dot at a bar's end onto another to link them; click a line to select it, ",
                    "double-click it (or press ", Key("Enter"), ") to set its lag."),
                P(Class("m-0 text-muted-foreground"),
                    "The editor has tabs for the schedule (a date rule, a deadline, pinned, priority, buffers), the resources and the links. ",
                    "An edit that breaks a rule asks what to do; ", Strong(Class("text-foreground"), "Level"),
                    "'s arrow has its options, and a right-click on a crew offers its histogram and Level this resource."),
                P(Class("m-0 text-muted-foreground"),
                    "The crews are grouped by department: click a column header to sort, type in ", Strong(Class("text-foreground"), "Filter rows"),
                    " to narrow them down, and drag the zoom slider (or ", Key("Ctrl"), " + wheel) from hours to quarters; the menu beside it has the presets and ",
                    Strong(Class("text-foreground"), "Fit"), ". ", Strong(Class("text-foreground"), "View"),
                    " groups by role instead, packs or overlaps the lanes, shows the minimap, the summary row and every histogram, and dims what the event filter leaves out."),
                P(Class("m-0 text-muted-foreground"),
                    Strong(Class("text-foreground"), "Timeline / Calendar"),
                    " in the toolbar shows the same plan as a week, a day or a month: the selection, Undo, the row filter and the dialogs are shared, ",
                    "and the date in view stays."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerDemosPage.Href, Id("scheduler-feature-demos"), Spread(p.Attributes), $"Feature demos ({DemoCatalog.All.Count})")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerCalendarPage.Href, Id("scheduler-calendar-link"), Spread(p.Attributes), "Team calendar")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerDataPage.Href, Id("scheduler-data-link"), Spread(p.Attributes), "Data from a server")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerEventDialogPage.Href, Id("scheduler-event-dialog-link"), Spread(p.Attributes), "Full event editor")),
                    }.Render(),
                    SchedulerAssistantPage.NewPages("scheduler"),
                    LinkButton(Links.SchedulerSite, "Scheduler home page", ButtonVariant.Outline),
                    LinkButton(Links.SchedulerDocs, "Scheduler docs", ButtonVariant.Outline),
                    LinkButton(Links.SchedulerDemo, "Full demo: 20,000 events", ButtonVariant.Outline),
                    LinkButton(Links.Scheduler, "Source on GitHub", ButtonVariant.Outline))),
            toolbar,
            // The page's own controls, under the toolbar: the event filter, and read-only (which hides
            // Undo, Redo and Level).
            Div(Class("mb-3 flex flex-wrap items-center justify-between gap-x-4 gap-y-2"),
                EventFilters(m),
                Label(Class("flex items-center gap-2 text-sm text-muted-foreground"),
                    new BzSwitch { Checked = m.ReadOnly, Size = SwitchSize.Sm, Attributes = [Id("scheduler-readonly")] },
                    "Read-only")),
            // The timeline, and beside it the unplanned jobs (a drawer from the foot of the screen on a phone).
            Div(Id("scheduler-demo"), Class("flex h-[34rem] overflow-hidden rounded-xl border border-border"),
                Div(Class("flex min-w-0 flex-1 flex-col"), loading ? new BzSchedulerSkeleton { Rows = 14 }.Render() : chrome.View(m)),
                loading || empty ? Spread() : backlog.Panel(m)),
            chrome.Overlays(m),
            // The chrome's toasts (Deleted, Levelled, Pasted, Removed link, each with Undo) need a host:
            // the site has none of its own, so this page brings one.
            new BzToastProvider { Attributes = [Id("scheduler-toasts")] },
            // A new span per message, so each one slides in.
            P(Id("scheduler-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"),
                Each(() => new[] { Status(m) }, s => s, s => Span(Class("inline-block animate-in fade-in-0 slide-in-from-bottom-1 duration-300"), s))),
            showcase is null || loading ? Spread() : Legend(m, showcase, walk),
            KeyboardHint(),
            FeatureDemos(),
            Features(),
            PerformanceSection(),
            UsageBlock());
    }

    /// <summary>
    /// The row under the timeline that names this week's examples, each a button that shows it: a
    /// deadline, a pinned event, a start-to-start pair, an event on two crews, a split one, a locked one, a holiday.
    /// </summary>
    private static Node Legend(TimelineModel m, Showcase c, RecurringSeries? walk)
    {
        var s = m.Schedule;
        var items = new List<Content>();
        void Add(string part, string what, int? id, string? name = null)
        {
            if (id is not int e)
            {
                return;
            }

            items.Add(new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => m.Reveal(e),
                // A long pair of names is cut short instead of pushing the page wider than a phone.
                Attributes = [Class("max-w-full"), Attr("data-showcase", part), Attr("title", "Show it on the timeline")],
                ChildContent = new Slot(() => new Content[]
                {
                    Span(Class("text-muted-foreground"), what + ":"),
                    Span(Class("min-w-0 truncate"), name ?? s.Events[e].Name),
                }),
            }.Render());
        }

        Add("deadline", "Deadline flag", c.Deadline);
        Add("pinned", "Pinned", c.Pinned);
        if (c.StartToStart is var (from, to))
        {
            Add("start-to-start", "Start to start", to, s.Events[from].Name + " → " + s.Events[to].Name);
        }

        Add("shared", "On two crews", c.Shared);
        Add("split", "Split", c.Split);
        Add("locked", "Locked", c.Locked);
        items.Add(new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            OnClick = () => m.GoTo(c.Holiday.AddHours(8)),
            Attributes = [Attr("data-showcase", "holiday"), Attr("title", "Go to that day")],
            ChildContent = new Slot(() => new Content[]
            {
                Span(Class("text-muted-foreground"), "Holiday:"),
                Span(c.Holiday.ToString("ddd d MMM", CultureInfo.InvariantCulture)),
            }),
        }.Render());
        if (walk is not null)
        {
            items.Add(new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => m.GoTo(walk.Start),
                Attributes = [Attr("data-showcase", "repeats"), Attr("title", "Go to it")],
                ChildContent = new Slot(() => new Content[]
                {
                    Span(Class("text-muted-foreground"), "Repeats:"),
                    Span(Class("min-w-0 truncate"), walk.Name + " · " + walk.Start.ToString("ddd", CultureInfo.InvariantCulture)),
                }),
            }.Render());
        }

        return Div(
            Id("scheduler-legend"),
            Class("mt-1 mb-4 flex flex-wrap items-center gap-2"),
            Attr("aria-label", "This week's examples"),
            Span(Class("text-sm text-muted-foreground"), "This week:"),
            Div([Class("contents"), .. items]));
    }

    /// <summary>
    /// One of each rule on the first rows this week, made from events already there (the page stays
    /// at its size): a deadline, a pinned event, two events tied start to start, one on two crews, a split
    /// one, a locked one, and a holiday on the standard calendar (every crew but the early shift and the six-day one).
    /// </summary>
    private sealed record Showcase(int? Deadline, int? Pinned, (int From, int To)? StartToStart, int? Shared, int? Split, int? Locked, DateTime Holiday)
    {
        public static Showcase Add(Schedule schedule, DateTime monday)
        {
            // Friday: in view when the page opens on this week.
            var holiday = monday.Date.AddDays(4);
            schedule.Calendar.AddHoliday(holiday);
            schedule.ScheduleAll();

            // The first rows when grouped by department: Assembly 001, 002, 003, ... (every eighth crew).
            var rows = Enumerable.Range(0, 8).Select(i => i * 8).Where(r => r < schedule.Resources.Count).ToArray();
            var used = new HashSet<int>();
            ScheduledEvent? Pick(Func<ScheduledEvent, bool>? ok = null, int from = 0)
            {
                foreach (var r in rows.Skip(from))
                {
                    foreach (var e in schedule.EventsOn(r))
                    {
                        if (!e.IsMilestone && e.Start >= monday && e.Start < monday.AddDays(4) && !used.Contains(e.Id) && (ok is null || ok(e)))
                        {
                            used.Add(e.Id);
                            return e;
                        }
                    }
                }

                return null;
            }

            var deadline = Pick();
            if (deadline is not null)
            {
                schedule.SetDeadline(deadline.Id, deadline.End.Date.AddDays(1).AddHours(17));
            }

            var pinned = Pick(from: 1);
            if (pinned is not null)
            {
                schedule.Pin(pinned.Id);
            }

            (int, int)? pair = null;
            if (Pick(from: 2) is { } a && Pick(e => e.ResourceId != a.ResourceId && e.Start > a.Start && schedule.CycleIfLinked(a.Id, e.Id).Length == 0, 2) is { } b)
            {
                schedule.AddDependency(a.Id, b.Id, TimeSpan.Zero, DependencyType.StartToStart);
                pair = (a.Id, b.Id);
            }

            var shared = Pick(from: 3);
            if (shared is not null && rows.FirstOrDefault(r => r != shared.ResourceId) is var other)
            {
                schedule.AddAssignment(shared.Id, other, 0.5);
            }

            var split = Pick(e => e.Work >= TimeSpan.FromHours(6));
            if (split is not null)
            {
                var at = schedule.CalendarOf(split).AddWork(split.Start, TimeSpan.FromTicks(split.Work.Ticks / 2));
                schedule.Split(split.Id, new DateTime(at.Ticks / TimeSpan.TicksPerHour * TimeSpan.TicksPerHour), TimeSpan.FromHours(4));
            }

            // 0.7.0: one that cannot be changed from the timeline (a lock on its bar).
            // One that overlaps nothing on its row: Level works around it, as around a pinned one.
            var locked = Pick(e => !schedule.EventsOn(e.ResourceId).Any(o => o.Id != e.Id && o.Start < e.End && e.Start < o.End), 4);
            if (locked is not null)
            {
                schedule.SetEditFlags(locked.Id, new EventEditFlags { Editable = false });
            }

            return new Showcase(deadline?.Id, pinned?.Id, pair, shared?.Id, split?.Id, locked?.Id, holiday);
        }
    }

    /// <summary>
    /// Progress on what has started (or starts in the next few days), and a "Ship" milestone after the
    /// first three jobs. Returns the "Ship by" deadline: two days before the plan ends, so the critical
    /// path shows what makes it late.
    /// </summary>
    private static DateTime AddProgressAndMilestones(Schedule schedule)
    {
        var soon = TimelineModel.LocalNow().AddDays(3);
        foreach (var e in schedule.Events)
        {
            if (e.Start < soon)
            {
                var done = Math.Clamp((soon - e.Start).TotalHours / Math.Max(1, (e.End - e.Start).TotalHours), 0, 1);
                schedule.SetPercentDone(e.Id, Math.Round(done * 20) / 20);
            }
        }

        for (var j = 0; j < 3; j++)
        {
            var inspect = schedule.Events[j * 4 + 3];
            var ship = schedule.AddEvent($"Job {j + 1} · Ship", inspect.ResourceId, TimeSpan.Zero);
            schedule.AddDependency(inspect.Id, ship.Id);
            schedule.Reschedule(ship.Id);
        }

        return schedule.ProjectEnd.Date.AddDays(-2).AddHours(17);
    }

    /// <summary>Maintenance across every crew, the "Ship by" deadline, and two crews away for a while.</summary>
    private static List<TimeRange> Ranges(Schedule schedule, DateTime monday, DateTime shipBy)
    {
        var day = monday.Date;
        var ranges = new List<TimeRange>
        {
            new("maintenance", "Maintenance", day.AddDays(7).AddHours(8), day.AddDays(8).AddHours(17), null, RangeTone.Warning),
            new("ship-by", "Ship by", shipBy, shipBy, null, RangeTone.Danger),
            new("training", "Training", day.AddDays(1).AddHours(8), day.AddDays(3).AddHours(17), 0, RangeTone.Neutral),
        };
        if (schedule.Resources.Count > 7)
        {
            ranges.Add(new("service", "Machine service", day.AddDays(3), day.AddDays(5), 7, RangeTone.Neutral));
        }

        return ranges;
    }

    /// <summary>The jobs not yet planned (the unplanned list), each for one department's crews.</summary>
    private static class Unplanned
    {
        public static IEnumerable<SchedulerBacklogItem> Jobs() =>
        [
            Job("weld-bracket", "Weld frame bracket", 6, "Welding"),
            Job("respray-door", "Respray door panel", 4, "Paint"),
            Job("rewire-cabinet", "Rewire control cabinet", 8, "Electrical"),
            Job("audit-batch", "Audit batch 14", 3, "QA"),
            Job("mill-spindle", "Mill spindle housing", 5, "Machining"),
            Job("crate-order", "Crate order 2231", 2, "Packing"),
            Job("fit-guard", "Fit safety guard", 4, "Assembly"),
            Job("ship-spares", "Ship spare parts", 2, "Logistics"),
        ];

        private static SchedulerBacklogItem Job(string key, string name, int hours, string department) =>
            new(key, name, TimeSpan.FromHours(hours)) { Detail = department, Tag = department, Colour = Array.IndexOf(Departments, department) % 8 };

        private static readonly string[] Departments = ["Assembly", "Welding", "Paint", "Electrical", "QA", "Logistics", "Machining", "Packing"];

        /// <summary>A job goes to its own department's crews, and not on a weekend.</summary>
        public static string? Refuse(ExternalDropArgs a, SchedulerBacklogItem job)
        {
            var row = a.Timeline.Schedule.Resources[a.ResourceId];
            if (a.SnappedTime.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                return "nothing is planned on a weekend";
            }

            return row.Tag is CrewInfo crew && crew.Department != (string)job.Tag! ? "“" + job.Name + "” needs " + ("AEIOU".Contains(((string)job.Tag!)[0]) ? "an " : "a ") + job.Tag + " crew" : null;
        }
    }

    /// <summary>What the page knows about a crew, kept in <see cref="Resource.Tag"/>: its department, role and status.</summary>
    private sealed record CrewInfo(string Department, string Role, string Status, RangeTone Tone)
    {
        private static readonly string[] Roles = ["Lead", "Technician", "Operator", "Apprentice", "Specialist"];

        /// <summary>The grouping functions (one instance each, so the View popover knows which is on).</summary>
        public static readonly Func<Resource, string> ByDepartment = r => ((CrewInfo)r.Tag!).Department;

        public static readonly Func<Resource, string> ByRole = r => ((CrewInfo)r.Tag!).Role;

        /// <summary>"Assembly 012" is in Assembly; its role and status follow from its number.</summary>
        public static CrewInfo For(Resource r)
        {
            var space = r.Name.IndexOf(' ');
            var (status, tone) = (r.Id * 7 % 11) switch
            {
                0 => ("Away", RangeTone.Danger),
                1 or 2 => ("Overtime", RangeTone.Warning),
                3 => ("Training", RangeTone.Neutral),
                _ => ("Active", RangeTone.Accent),
            };
            return new CrewInfo(space > 0 ? r.Name[..space] : r.Name, Roles[r.Id / 8 % Roles.Length], status, tone);
        }

        /// <summary>A short description (records print every member, which costs download size in WebAssembly).</summary>
        public override string ToString() => Department;
    }

    /// <summary>
    /// A filter over the events, above the timeline: all of them, the critical path (shown with it), those
    /// that overlap another on their resource, or those not finished. View says whether the rest hide or dim.
    /// </summary>
    private static Node EventFilters(TimelineModel m)
    {
        var value = new Signal<string?>("all");
        void Apply(string? v)
        {
            if (v is null)
            {
                // Pressing the one that is on: back to All.
                value.Value = "all";
                v = "all";
            }

            if (v == "critical" && !m.ShowCritical.Peek())
            {
                m.ToggleCritical();
            }

            m.EventFilter.Value = v switch
            {
                "critical" => e => e.Critical,
                "overlapping" => e => e.Conflict,
                "unfinished" => e => e.PercentDone < 1,
                _ => null,
            };
        }

        return Div(Class("flex flex-wrap items-center gap-x-3 gap-y-2"),
            Span(Id("scheduler-events-label"), Class("text-sm text-muted-foreground"), "Events"),
            new BzToggleGroup
            {
                Value = value,
                OnValueChange = Apply,
                Variant = ToggleVariant.Outline,
                Size = ToggleSize.Sm,
                Spacing = 0,
                Attributes = [Id("scheduler-event-filter"), Attr("aria-labelledby", "scheduler-events-label")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzToggleGroupItem { Value = "all", ChildContent = new Slot(() => "All") },
                    new BzToggleGroupItem { Value = "critical", ChildContent = new Slot(() => "Critical") },
                    new BzToggleGroupItem { Value = "overlapping", ChildContent = new Slot(() => "Overlapping") },
                    new BzToggleGroupItem { Value = "unfinished", ChildContent = new Slot(() => "Unfinished") },
                }),
            }.Render());
    }

    private static Node KeyboardHint() =>
        P(Class("m-0 flex flex-wrap items-center gap-x-1.5 gap-y-1 text-xs text-muted-foreground"),
            "Click an event, then", Key("←"), Key("→"), "move it (", Key("Shift"), "further),", Key("↑"), Key("↓"),
            "change its resource,", Key("+"), Key("−"), "its work,", Key("["), Key("]"), "its neighbours,",
            Key(","), Key("."), "its progress,", Key("F2"), "renames,", Key("Del"), "deletes,", Key("Shift"), Key("Enter"), "edits,",
            Key("Shift"), Key("F10"), "opens the menu.", Key("Ctrl"), "+ click or", Key("Shift"), "+ drag selects several;",
            Key("Ctrl"), Key("C"), Key("X"), Key("V"), "copy, cut and paste;", Key("Alt"), "+ click adds a milestone;",
            Key("Ctrl"), "+ wheel zooms about the pointer,", Key("Ctrl"), Key("="), Key("−"), "zoom in and out,", Key("Ctrl"), Key("0"), "fits the project;",
            Key("Ctrl"), Key("Z"), "undoes. In the grid,", Key("↑"), Key("↓"), "move between rows,", Key("←"), Key("→"), "fold and unfold a group,",
            Key("H"), "shows a row's histogram.");

    private static Node Key(string label) =>
        Span(Class("inline-flex h-5 min-w-5 items-center justify-center rounded border border-border bg-muted px-1 font-sans text-[0.68rem] font-medium text-foreground"), label);

    private static string Status(TimelineModel m)
    {
        _ = m.Revision.Value;
        var s = m.Schedule;
        var line = m.LastAction.Value;
        if (m.Selected.Value is int id)
        {
            var e = s.Events[id];
            line = string.Create(CultureInfo.InvariantCulture,
                $"{e.Name} on {s.Resources[e.ResourceId].Name}: {e.Start:ddd d MMM HH:mm} – {e.End:ddd d MMM HH:mm}{(e.Conflict ? ", overlaps" : "")}.");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{line} · {s.ConflictCount:N0} overlapping");
    }

    private static Node LinkButton(string href, string label, ButtonVariant variant) =>
        new BzButton
        {
            Variant = variant,
            Size = ButtonSize.Sm,
            RenderAs = new Slot<BzRenderProps>(p => A(Href(href), Attr("target", "_blank"), Attr("rel", "noopener"), Spread(p.Attributes), label)),
        }.Render();

    /// <summary>The way into the feature demos (/scheduler/demos): each group, with its demos.</summary>
    private static Node FeatureDemos() =>
        Section(Id("scheduler-demos"), Class("mt-14 flex flex-col gap-4"), Attr("aria-labelledby", "scheduler-demos-title"),
            Div(Class("flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex max-w-3xl flex-col gap-2"),
                    H2(Id("scheduler-demos-title"), Class("m-0 text-2xl font-bold tracking-tight"), "Feature demos"),
                    P(Class("m-0 text-muted-foreground"),
                        $"Every feature on a page of its own: {DemoCatalog.All.Count} small schedules, each with a few things to try that tick themselves, its switches and its code.")),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerDemosPage.Href, Spread(p.Attributes), "All demos")),
                }.Render()),
            Div([Class("grid gap-3 sm:grid-cols-2 lg:grid-cols-4"),
                .. DemoCatalog.Groups.Select(g => (Content)Div(Attr("data-demo-group", SchedulerDemosPage.Slug(g)), Class("flex flex-col gap-2 rounded-xl border border-border p-4"),
                    H3(Class("m-0 flex items-baseline justify-between gap-2 text-sm font-semibold"), g,
                        Span(Class("text-xs font-normal text-muted-foreground"), $"{DemoCatalog.InGroup(g).Count}")),
                    Ul([Class("m-0 flex list-none flex-col gap-0.5 p-0 text-sm"),
                        .. DemoCatalog.InGroup(g).Select(d => (Content)Li(
                            Link(SchedulerDemosPage.HrefOf(d), Class("text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"), d.Title)))])))]));

    private static Node Features() =>
        Section(Class("mt-14 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), Attr("aria-label", "What it does"),
            Feature("Create, drag, resize, undo", "Drag on empty space to add an event and type its name. Move a bar in time or onto another resource, stretch it by either edge. Everything that depends on it glides to its new place, and every edit undoes; a delete, a paste or Level says so in a toast with Undo."),
            Feature("Menu and editors", "Right-click (or long-press, or Shift+F10) for a Blaizio menu: edit, rename, mark as done, copy, cut, paste, delete. The editor sets the name, resource, earliest start, work, progress and whether it is a milestone, in one undo step."),
            Feature("Links you draw", "Drag the dot at a bar's end onto another event to make it wait; a link that would loop says so before you let go. Click a line to select it, Delete removes it, a double-click opens the link editor for its lag."),
            Feature("Progress and milestones", "A bar fills as work is done: drag its grip, press , and ., or use the editor's slider. A milestone has no work and is a diamond; here a Ship milestone follows the first three jobs."),
            Feature("Time ranges", "Maintenance across every crew, a Ship by deadline, crews away: named stretches drawn behind the bars and never scheduled. View hides them all, or one tone at a time. With the critical path on, Late marks what ends after the deadline."),
            Feature("Select several, copy and paste", "Ctrl+click or Shift+drag selects several events; the toolbar counts them. Drag or arrow them together, copy, cut and paste them with their links, delete them in one undo."),
            Feature("Keyboard and find", "Arrows move the selected event, + and − change its work, [ and ] walk its resource, L then Enter links it. Find scrolls to a job, selects it and pulses it. A card on hover tells the rest."),
            Feature("Lanes, layouts and levelling", "Overlapping events stack in lanes and keep a red edge; Pack keeps every row one height with thinner lanes, Overlap draws them over each other. Level delays events until nothing overlaps and the bars ripple into place: one undo."),
            Feature("A grid of columns", "Avatars with each crew's role, a status badge and a load bar for what is on screen, from SchedulerColumns. Click a header to sort (again for descending, a third time for off), drag an edge to resize."),
            Feature("Filter, group and fold", "Filter rows as you type and see how many are left. Group by department or role from View, each group with a load strip across the time; fold one, or Collapse all. The event filter above hides or dims what it leaves out."),
            Feature("Continuous zoom", "From five minutes to a quarter in one slider, logarithmic so every preset sits evenly along it; Ctrl+wheel and pinch zoom about the pointer. The menu has Hours to Quarters, Fit project (Ctrl+0) and Fit selection."),
            Feature("Minimap, summary and histograms", "The minimap shows the whole project and how busy each moment is; drag its frame to move. A summary row counts events or booked hours per column, and a histogram under a row shows its load against its hours."),
            Feature("Calendars per resource", "A crew can keep its own hours and days. Here Paint works 06–14 and Logistics six days a week; their rows shade their own nights. A marker shows where the project ends."),
            Feature("Dependencies and the critical path", "Finish-to-start with lag. Lines draw for the event under the pointer and the selected one, or all of them from View. The critical path stays current through every edit."),
            Feature("Density, bars and themes", "Compact, default or comfortable rows, soft or solid bars, zebra rows. Its colours are tokens on the theme's own: light and dark, Nova and Nova Calm, with nothing to set."),
            Feature("Tens of thousands of events", "Only what is on screen is rendered, far-out zooms draw on a canvas, and motion uses transforms only: the full demo keeps 100,000 events smooth. Reduced motion is respected."));

    private static Node Feature(string title, string body) =>
        Div(Class("flex flex-col gap-2 rounded-2xl border border-border p-5"),
            H3(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), body));

    /// <summary>The numbers: the stress benchmark, and first paint browser only, prerendered and rendered per request.</summary>
    private static Node PerformanceSection() =>
        Section(Id("scheduler-performance"), Class("mt-14 flex max-w-5xl flex-col gap-4"), Attr("aria-labelledby", "scheduler-performance-title"),
            H2(Id("scheduler-performance-title"), Class("m-0 text-2xl font-bold tracking-tight"), "Performance"),
            P(Class("m-0 text-muted-foreground"), SchedulerBenchmark.StressSummary),
            BenchTable(SchedulerBenchmark.StressHeader, SchedulerBenchmark.StressRows, "Stress benchmark"),
            P(Class("m-0 text-sm text-muted-foreground"), SchedulerBenchmark.StressMethod),
            H3(Class("m-0 mt-4 text-lg font-semibold"), "Server rendering against client rendering"),
            P(Class("m-0 text-muted-foreground"), SchedulerBenchmark.RenderSummary),
            BenchTable(SchedulerBenchmark.RenderHeader, SchedulerBenchmark.RenderRows, "First paint: browser only, prerendered and rendered per request"),
            P(Class("m-0 text-sm text-muted-foreground"), SchedulerBenchmark.RenderMethod));

    // Scrolls sideways inside its box on a phone, so the page never grows wider than the screen.
    private static Node BenchTable(string[] header, string[][] rows, string label) =>
        Div(Class("overflow-x-auto rounded-xl border border-border"), Attr("tabindex", "0"), Attr("role", "region"), Attr("aria-label", label),
            Table(Class("w-full border-collapse text-sm"),
                Thead(Tr([Class("border-b border-border text-left"),
                    .. header.Select(h => (Content)Th(Class("px-3 py-2 font-medium whitespace-nowrap"), h))])),
                Tbody([.. rows.Select(r => (Content)Tr([Class("border-b border-border last:border-0"),
                    .. r.Select((c, i) => (Content)Td(Class(i == 0 ? "px-3 py-2 font-medium whitespace-nowrap" : "px-3 py-2 tabular-nums whitespace-nowrap"), c))]))])));

    private static Node UsageBlock() =>
        Section(Class("mt-14 flex max-w-3xl flex-col gap-4"), Attr("aria-labelledby", "scheduler-use"),
            H2(Id("scheduler-use"), Class("m-0 text-2xl font-bold tracking-tight"), "Use it"),
            P(Class("m-0 text-muted-foreground"),
                "Add the NuGet package ", Code("NetWasmScheduler.Timeline"), " (", Code("dotnet add package NetWasmScheduler.Timeline --prerelease"),
                "; it brings ", Code("NetWasmScheduler.Engine"), ", which a server can use on its own), and ", Code("BlaizioNw.Scheduler"),
                " (", Code("dotnet add package BlaizioNw.Scheduler --prerelease"), ") for the toolbar, the menu, the event and link editors, the toasts and a loading skeleton. Their stylesheets and scripts come with them; inside BlaizioNw it takes the theme with nothing to configure."),
            new BzCodeBlock
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "Timeline.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = Usage, Language = "csharp" },
                }),
            }.Render(),
            P(Class("m-0 text-sm text-muted-foreground"),
                "The scheduler is built on ", A(Href(Links.NetWasmUi), Class("underline underline-offset-4 hover:text-foreground"), "NetWasm.UI"),
                ", by ", A(Href(Links.NetWasmUiCreator), Class("underline underline-offset-4 hover:text-foreground"), "matengo"), "."));
}
