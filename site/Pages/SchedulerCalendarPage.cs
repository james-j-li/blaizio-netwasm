using System.Globalization;
using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Calendar;
using Scheduling.Locales;
using Scheduling.Recurrence;
using Scheduling.Sources;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/calendar: a small team's calendar (week, day and month) with BlaizioNw.Scheduler.Calendar's chrome: the title,
/// previous, today and next, the date jump, the view switcher, the resource picker and Hide weekends; editing through the
/// chrome's menu, event editor (with Repeat), quick form, conflict and repeating-event dialogs and toasts; the "+n more"
/// list; and the language and zone pickers. No timeline on the page: the calendar's model makes one it never draws.
/// </summary>
public static class SchedulerCalendarPage
{
    public const string Href = "/scheduler/calendar";

    private static readonly string[] Team = ["Ana", "Ben", "Chen", "Dara", "Eli"];

    // A week of meetings: (day from Monday, hour, minutes, name, who).
    private static readonly (int Day, double Hour, int Minutes, string Name, int Who)[] Week =
    [
        (0, 9, 30, "Planning", 0), (0, 11, 60, "Design review", 1), (0, 14, 90, "Client call", 2), (0, 16, 60, "Hiring sync", 3),
        (1, 9.5, 120, "Workshop", 1), (1, 13, 60, "1:1 Dara", 3), (1, 15, 45, "Budget", 4),
        (2, 10, 60, "Sprint review", 0), (2, 10.5, 60, "Supplier", 2), (2, 13.5, 120, "Prototype", 4), (2, 16, 60, "Retro", 1),
        (3, 9, 90, "Roadmap", 0), (3, 11, 60, "Interview", 3), (3, 14, 60, "Support rota", 2), (3, 15.5, 90, "Demo prep", 4),
        (4, 10, 60, "Demo", 0), (4, 12, 60, "Team lunch", 1), (4, 14, 120, "Focus time", 2),
    ];

    public static Node Build()
    {
        SiteJs.SetTitle("Team calendar - Scheduler - BlaizioNw");
        // ?view=day|month opens in that view; ?lang=de in a language; ?empty=1 with no events; ?loading=1 shows the loading state.
        var view = SiteJs.Query("view") switch
        {
            "day" => CalendarViewKind.Day,
            "month" => CalendarViewKind.Month,
            "list" => CalendarViewKind.List,
            "year" => CalendarViewKind.Year,
            _ => CalendarViewKind.Week,
        };
        var empty = SiteJs.Query("empty") == "1";
        var loading = SiteJs.Query("loading") == "1";
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        // An office's week, 08:00 to 18:00; the times are instants, shown in UTC until the zone picker picks another.
        var office = new WorkCalendar(TimeSpan.FromHours(8), TimeSpan.FromHours(18),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday);
        var schedule = new Schedule(office, monday.AddDays(-35)) { TimeKind = TimeKind.Utc };
        foreach (var name in Team)
        {
            schedule.AddResource(name);
        }

        // Everyone's: the offsite has a row of its own, so it overlaps nobody's meetings.
        schedule.AddResource("Everyone");

        if (!empty)
        {
            AddMeetings(schedule, monday);
        }

        schedule.ScheduleAll();

        // The chrome: a range drawn on empty time asks for a name and a person (the quick form); the editor opens on a
        // double-click; the editor's Repeat section and the "which ones?" dialog for repeating events.
        var chrome = new BzSchedulerChrome { TopInset = 57, SelectMode = SelectMode.Report };
        TimelineLocales.RegisterAll();
        var repeats = chrome.UseRepeats();
        // "More options" in the editor opens the full event editor (BlaizioNw.Scheduler.EventDialog).
        chrome.UseEventDialog();
        var part = chrome.UseCalendar();
        // 0.8.0 part 2: the list and the year in the switcher, "By person" (a column each) in the day view, Print with a
        // preview, and Split (its timeline beside it, on the same dates, with events dragged between the two).
        part.Views = [CalendarViewKind.Month, CalendarViewKind.Week, CalendarViewKind.Day, CalendarViewKind.List, CalendarViewKind.Year];
        part.ByPerson = true;
        part.UsePrint("Team calendar");
        part.AllowSplit = true;
        // 0.9.0: Ask the schedule beside the calendar (BlaizioNw.Scheduler.Assistant): proposals are previewed on it.
        var assistant = chrome.UseAssistant(new SchedulerAssistantOptions { Calendar = () => part.Calendar });
        var calendar = part.Create(schedule, new CalendarOptions
        {
            View = view,
            ScrollToHour = 8,
            MaxEventsPerDay = 3,
        }, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId,
            Now = TimelineModel.LocalNow,
            EditOnDoubleClick = true,
            // Split: a bar may be carried out of the timeline into the calendar.
            AllowEventTransfer = true,
        }));
        if (SiteJs.Query("split") == "1")
        {
            Timers.After(1, () => part.Split(true));
        }
        var m = calendar.Timeline;
        if (SiteJs.Query("lang") is { Length: > 0 } lang && TimelineLocale.Find(lang) is { } locale)
        {
            m.SetLocale(locale);
        }

        // A weekly team sync on Mondays at 10:00 (the calendar loads the weeks it shows), ending in spring.
        var series = new SeriesSet(schedule, m.History, new SeriesSetOptions { OnRecurringEdit = repeats.Ask });
        repeats.Series = series;
        if (!empty)
        {
            series.LoadSeries(new RecurringSeries("team-sync", "Team sync", 4, monday.AddDays(-28).AddHours(10.5), TimeSpan.FromMinutes(30),
                RecurrenceRule.Weekly([DayOfWeek.Monday], until: monday.AddDays(120))));
        }

        SeriesTimeline.Attach(series, m);

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"), Attr("data-calendar-page", ""),
            SchedulerDemosPage.CalendarBreadcrumb(),
            Div(Class("mb-6 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scheduler · calendar views") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Team calendar"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "The scheduler's week, day and month views, with Blaizio's chrome around them. It is the timeline's own model underneath: ",
                    "the same selection, undo, rules and dialogs."),
                P(Class("m-0 text-muted-foreground"),
                    "Drag across the hours to add a meeting, drag one to move it, drag its edge to change its length. Double-click one for the editor, ",
                    "right-click for its menu (on a phone: tap to select, hold to lift, hold an empty slot to draw). In the month, a busy day's ",
                    Strong(Class("text-foreground"), "+n more"), " lists the rest, and a day's number opens that day."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link("/scheduler", Id("calendar-scheduler-link"), Spread(p.Attributes), "The timeline, with a Calendar switch")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerDemosPage.Href + "#group-calendar", Spread(p.Attributes), "Calendar demos")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerEventDialogPage.Href, Id("calendar-event-dialog-link"), Spread(p.Attributes), "Full event editor")),
                    }.Render(),
                    SchedulerAssistantPage.NewPages("calendar"))),
            // The language and the zone the times are shown in.
            Div(Class("mb-4 flex flex-wrap items-end justify-between gap-4"),
                Div(Id("calendar-settings"), Class("grid w-full max-w-xl gap-4 sm:grid-cols-2"),
                    new BzSchedulerLanguagePicker { Model = m, Part = "calendar-language" },
                    new BzSchedulerZonePicker { Model = m, Part = "calendar-zone" }),
                Div(Id("calendar-ask"), assistant.ToolbarItem(m)!.Node)),
            Div(Id("calendar-demo"), Class("flex h-[44rem] min-w-0 flex-col"),
                assistant.WrapView(m, new BzSchedulerCalendar
                {
                    Part = part,
                    IdPrefix = "calendar",
                    ShowResources = true,
                    ShowHideWeekends = true,
                    Loading = loading ? () => true : null,
                }.Render())),
            chrome.Overlays(m),
            new BzToastProvider { Attributes = [Id("calendar-toasts")] },
            P(Id("calendar-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"), Text(() => calendar.Status.Value)),
            Usage());
    }

    // Meetings in the weeks around this one (a few left out, so that the weeks differ), a two-day offsite, a release, and a
    // busy Thursday whose month cell says "+n more".
    private static void AddMeetings(Schedule schedule, DateTime monday)
    {
        for (var w = -4; w <= 4; w++)
        {
            for (var i = 0; i < Week.Length; i++)
            {
                var (day, hour, minutes, name, who) = Week[i];
                if (w != 0 && (i + w) % 4 == 0)
                {
                    continue;
                }

                schedule.AddEvent(name, who, TimeSpan.FromMinutes(minutes), monday.AddDays(7 * w + day).AddHours(hour));
            }
        }

        schedule.AddEvent("Offsite", Team.Length, TimeSpan.FromHours(20), monday.AddDays(8).AddHours(8));
        schedule.AddEvent("Release", 0, TimeSpan.Zero, monday.AddDays(4).AddHours(17));
        string[] visits = ["Site visit", "Vendor call", "Check-in", "Review", "Standup", "Tour", "Wrap-up"];
        for (var i = 0; i < visits.Length; i++)
        {
            schedule.AddEvent(visits[i], i % Team.Length, TimeSpan.FromMinutes(30), monday.AddDays(10).AddHours(8 + i * 1.25));
        }
    }

    private const string Code = """
        using BlaizioNw.Scheduler;     // BlaizioNw.Scheduler.Calendar: reference it for the calendar views
        using Scheduling.Calendar;

        var chrome = new BzSchedulerChrome { SelectMode = SelectMode.Report };   // a drawn range asks for a name
        var part = chrome.UseCalendar();                // or UseCalendar(SchedulerCalendarMode.Switch) beside a timeline
        var calendar = part.Create(schedule, new CalendarOptions { View = CalendarViewKind.Week, ScrollToHour = 8 },
            chrome.Options(new TimelineOptions { ColourOf = e => e.ResourceId, EditOnDoubleClick = true }));

        Div(
            Div(Class("flex h-[44rem] flex-col"),
                new BzSchedulerCalendar { Part = part, ShowResources = true, ShowHideWeekends = true }),
            chrome.Overlays(calendar.Timeline),   // the menu, the editors, the dialogs, the "+n more" list
            new BzToastProvider());
        """;

    private static Node Usage() =>
        Section(Class("mt-12 flex flex-col gap-3"), Attr("aria-labelledby", "calendar-code-title"),
            H2(Id("calendar-code-title"), Class("m-0 text-xl font-semibold tracking-tight"), "Use it"),
            P(Class("m-0 max-w-3xl text-muted-foreground"),
                "The calendar chrome is its own project, BlaizioNw.Scheduler.Calendar, so an app that shows only the timeline does not carry ",
                "the calendar's code. Its words are the chrome's, in the eleven languages, and it mirrors right to left."),
            new BzCodeBlock
            {
                Attributes = [Id("calendar-code"), Class("max-w-full min-w-0 overflow-auto")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "TeamCalendar.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = Code, Language = "csharp" },
                }),
            }.Render());
}
