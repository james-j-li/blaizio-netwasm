using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Locales;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/showcase, "Everything together": one schedule seen three ways at once. The planner's chrome (timeline and
/// calendar, the full event editor, languages, Ask the schedule) on the left; on the right, one of the studio's people in My
/// schedule (BzMySchedule in a phone frame) and the requests inbox between them. A change on either side shows on the other.
/// </summary>
public static class SchedulerShowcasePage
{
    public const string Href = "/scheduler/showcase";

    public static Node Build()
    {
        SiteJs.SetTitle("Everything together - Scheduler - BlaizioNw");
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var now = today.AddHours(10).AddMinutes(52);
        var schedule = SchedulerMyPage.Rota(monday, today);

        var chrome = new BzSchedulerChrome { TopInset = 57 };
        TimelineLocales.RegisterAll();
        chrome.UseLanguages();
        chrome.UseRepeats();
        chrome.UseEventDialog();
        var calendarPart = chrome.UseCalendar(SchedulerCalendarMode.Switch);
        calendarPart.AllowSplit = true;
        var assistant = chrome.UseAssistant(new SchedulerAssistantOptions
        {
            Calendar = () => calendarPart.ActiveView is not null ? calendarPart.Calendar : null,
            Assistant = new Scheduling.Assistant.AssistantOptions { Now = () => now },
        });
        var m = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId,
            Now = () => now,
            EditOnDoubleClick = true,
            // Prerendered: the first screen's rows and bars in the HTML (the box below is 40rem high), opened on today at
            // 07:00, where the page stays once it runs.
            InitialViewport = new TimelineViewport(1280, 640) { Start = today.AddHours(7) },
        }));
        // The zoom, about the opened time (scheduler 0.10.1 keeps the opening on that time at the new scale).
        m.SetScale(9, m.X(today.AddHours(7)));
        calendarPart.Create(m, new Scheduling.Calendar.CalendarOptions { View = Scheduling.Calendar.CalendarViewKind.Week, ScrollToHour = 8 });

        var requests = new SchedulerRequests(m) { Now = () => now };
        var app = new BzMySchedule
        {
            Timeline = m,
            Requests = requests,
            Now = () => now,
            CalendarFile = (r, id) => Ics.ExportPerson(schedule, r, null, new IcsExportOptions { Include = e => e.Id == id }),
        };

        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "showcase";
        toolbar.Attributes = [Id("showcase-toolbar"), Class("mb-3")];

        return Main(Id("main"), Class("mx-auto w-full max-w-[96rem] flex-1 px-4 py-10 sm:px-6 lg:py-14"), Attr("data-showcase-page", ""),
            SchedulerAssistantPage.Breadcrumb("Everything together"),
            Div(Class("mb-6 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scheduler · showcase") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Everything together"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "One schedule, three seats: the planner with the timeline, the calendar and Ask the schedule; Maya on her phone in My schedule; ",
                    "and the requests between them. Drag a bar and Maya's bell rings; she finishes a session and the bar fills; she asks for a day off and it waits in the inbox."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    SchedulerAssistantPage.PageLink("/scheduler", "showcase-scheduler-link", "The full scheduler"),
                    SchedulerAssistantPage.PageLink(SchedulerAssistantPage.Href, "showcase-assistant-link", "Ask the schedule"),
                    SchedulerAssistantPage.PageLink(SchedulerMyPage.Href, "showcase-my-link", "My schedule"))),
            Div(Class("grid gap-6 xl:grid-cols-[minmax(0,1fr)_400px] xl:items-start"),
                Div(Class("flex min-w-0 flex-col"),
                    toolbar,
                    Div(Id("showcase-demo"), Class("flex h-[40rem] min-w-0 overflow-hidden rounded-xl border border-border"),
                        Div(Class("flex min-w-0 flex-1 flex-col"), chrome.View(m))),
                    chrome.Overlays(m)),
                Div(Class("flex min-w-0 flex-col items-center gap-6 xl:items-stretch"),
                    Div(Id("showcase-phone"), Class("h-[720px] w-full max-w-[390px] overflow-hidden rounded-[2.25rem] border-[10px] border-foreground/85 bg-background shadow-xl"),
                        Attr("data-my-frame", ""),
                        app),
                    Div(Id("showcase-inbox"), Class("w-full rounded-xl border border-border bg-card p-4"), new BzSchedulerRequests { Requests = requests }))),
            new BzToastProvider { Attributes = [Id("showcase-toasts")] });
    }
}
