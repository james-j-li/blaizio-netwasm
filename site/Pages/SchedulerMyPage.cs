using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Locales;
using Scheduling.MySchedule;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/my, "My schedule": a studio's rota seen by one of its people on their phone (BzMySchedule from
/// BlaizioNw.Scheduler.MySchedule) next to the planner's side: the requests inbox (BzSchedulerRequests) and the timeline the
/// two share. On a desktop the app sits in a phone-sized frame; on a phone it fills the screen. A switcher picks whose
/// schedule it is; a start or a finish, a note, a swap or time off shows on the planner's side as it happens.
/// </summary>
public static class SchedulerMyPage
{
    public const string Href = "/scheduler/my";

    internal static readonly string[] Studio = ["Maya Lin", "Leo Park", "Sam Ortiz", "Priya Nair"];

    public static Node Build()
    {
        SiteJs.SetTitle("My schedule - Scheduler - BlaizioNw");
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        // A little before eleven, so the 11:00 session is up next and its reminder shows.
        var now = today.AddHours(10).AddMinutes(52);
        var schedule = Rota(monday, today);

        // No conflict question here: the page's own "since you last looked" edits, and a swap the inbox approves, may
        // overlap, and the planner's side is the inbox, not the timeline.
        var chrome = new BzSchedulerChrome { TopInset = 57, ConflictPrompts = false };
        TimelineLocales.RegisterAll();
        chrome.UseLanguages();
        var m = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId,
            Now = () => now,
            // Prerendered: the planner's first rows and bars in the HTML (its box is 26rem high), opened on today at 07:00,
            // where the page stays once it runs.
            InitialViewport = new TimelineViewport(1280, 416) { Start = today.AddHours(7) },
        }));
        // The zoom, about the opened time (scheduler 0.10.1 keeps the opening on that time at the new scale).
        m.SetScale(9, m.X(today.AddHours(7)));
        if (SiteJs.Query("lang") is { Length: > 0 } lang && TimelineLocale.Find(lang) is { } locale)
        {
            m.SetLocale(locale);
        }

        var requests = new SchedulerRequests(m) { Now = () => now };
        var person = new Signal<int>(int.TryParse(SiteJs.Query("person"), out var p) && p >= 0 && p < Studio.Length ? p : 0);
        var seeded = new HashSet<int>();
        var app = new BzMySchedule
        {
            Timeline = m,
            Requests = requests,
            Person = person,
            Now = () => now,
            StartTab = SiteJs.Query("tab") switch { "week" => MyShellTab.Week, "month" => MyShellTab.Month, "requests" => MyShellTab.Requests, _ => MyShellTab.Today },
            // The person's calendar file for one event (Scheduling.Ics).
            CalendarFile = (r, id) => Ics.ExportPerson(schedule, r, null, new IcsExportOptions { Include = e => e.Id == id }),
            OnRefresh = () => Task.Delay(400),
            Created = my => Seed(m, my, seeded, today),
        };

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-0 pb-10 sm:px-6 sm:py-10 lg:py-14"), Attr("data-my-page", ""),
            Div(Class("px-4 sm:px-0"),
                SchedulerAssistantPage.Breadcrumb("My schedule"),
                Div(Class("mb-6 hidden max-w-3xl flex-col gap-3 sm:flex"),
                    new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scheduler · my schedule") }.Render(),
                    H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "My schedule"),
                    P(Class("m-0 text-lg text-muted-foreground"),
                        "The schedule as one of its people sees it on their phone: what is next, the week, the month and their requests. ",
                        "Start and finish work, leave a note for the planner, ask to swap or for time off. The planner answers on the right."),
                    Links())),
            Div(Class("grid gap-6 sm:grid-cols-[400px_minmax(0,1fr)] sm:items-start"),
                // The phone: a frame on a desktop, the whole screen on a phone.
                Div(Id("my-phone"), Class("h-[calc(100dvh-57px)] w-full overflow-hidden border-y border-border bg-background sm:sticky sm:top-20 sm:h-[780px] sm:w-[390px] sm:rounded-[2.25rem] sm:border-[10px] sm:border-foreground/85 sm:shadow-xl"),
                    Attr("data-my-frame", ""),
                    app),
                Div(Class("flex min-w-0 flex-col gap-6 px-4 sm:px-0"),
                    H1(Class("m-0 text-2xl font-bold tracking-tight sm:hidden"), "My schedule"),
                    Div(Id("my-switcher"), Class("flex flex-col gap-2"),
                        P(Class("m-0 text-sm font-medium"), "Whose schedule"),
                        Div(Class("flex flex-wrap gap-2"), Attr("role", "group"), Attr("aria-label", "Whose schedule"),
                            Spread(Studio.Select((name, i) => (Content)new BzButton
                            {
                                Variant = ButtonVariant.Outline,
                                Size = ButtonSize.Sm,
                                OnClick = () => person.Value = i,
                                Attributes =
                                [
                                    Id("my-person-" + i), Class("min-h-11 sm:min-h-8 aria-pressed:bg-accent aria-pressed:text-accent-foreground aria-pressed:border-primary/50"),
                                    Attr("aria-pressed", () => person.Value == i ? "true" : "false"),
                                ],
                                ChildContent = new Slot(() => Text(name)),
                            }).ToArray())),
                        Div(Class("w-48"), new BzSchedulerLanguagePicker { Model = m, Part = "my-language" })),
                    Div(Id("my-inbox"), Class("rounded-xl border border-border bg-card p-4"), new BzSchedulerRequests { Requests = requests }),
                    El("section", Class("flex min-w-0 flex-col gap-2"), Attr("aria-labelledby", "my-planner-title"),
                        H2(Id("my-planner-title"), Class("m-0 text-lg font-semibold"), "The planner's timeline"),
                        P(Class("m-0 text-sm text-muted-foreground"), "The same schedule: progress, a swap given to someone else and a moved event show here at once."),
                        Div(Id("my-planner"), Class("flex h-[26rem] min-w-0 overflow-hidden rounded-xl border border-border"),
                            Div(Class("flex min-w-0 flex-1 flex-col"), chrome.View(m))),
                        chrome.Overlays(m)),
                    Div(Class("sm:hidden"), Links()))),
            // At the top: the app's tabs are at the foot of a phone, where a toast would cover them.
            new BzToastProvider { Position = ToastPosition.TopCenter, Attributes = [Id("my-toasts")] });
    }

    private static Node Links() => Div(Class("flex flex-wrap gap-2 pt-1"),
        SchedulerAssistantPage.PageLink("/scheduler", "my-scheduler-link", "The full scheduler"),
        SchedulerAssistantPage.PageLink(SchedulerAssistantPage.Href, "my-assistant-link", "Ask the schedule"),
        SchedulerAssistantPage.PageLink(SchedulerShowcasePage.Href, "my-showcase-link", "Everything together"));

    // Since the person last looked, the planner moved one of today's sessions and added one tomorrow: the bell has news.
    private static void Seed(TimelineModel m, MyScheduleModel my, HashSet<int> seeded, DateTime today)
    {
        if (!seeded.Add(my.ResourceId))
        {
            return;
        }

        var s = m.Schedule;
        var mine = s.Events.Where(e => !e.IsRemoved && e.ResourceId == my.ResourceId).ToList();
        if (mine.FirstOrDefault(e => e.Start.Date == today && e.Start.Hour >= 14) is { } later)
        {
            m.Edit(later.Id, notBefore: later.Start.AddHours(1));
        }

        m.History.AddEvent("Client walkthrough", my.ResourceId, TimeSpan.FromHours(1), today.AddDays(1).AddHours(15));
        m.Refresh();
        m.History.Clear();
    }

    /// <summary>A design studio's rota over three weeks: daily stand-ups, sessions, reviews and focus time for four people.</summary>
    internal static Schedule Rota(DateTime monday, DateTime today)
    {
        var schedule = new Schedule(WorkCalendar.Standard(), monday.AddDays(-7).AddHours(8));
        var r = Studio.Select(n => schedule.AddResource(n).Id).ToArray();
        string[][] days =
        [
            ["Stand-up|9|0.5", "Design session|11|2", "Lunch & learn|13|1", "Prototype review|15|1.5"],
            ["Stand-up|9|0.5", "Client call|10|1", "Focus: layouts|11|3", "Critique|15|1"],
            ["Stand-up|9|0.5", "User interviews|11|2", "Synthesis|14|2", "1:1|16.5|0.5"],
            ["Stand-up|9|0.5", "Workshop|10|3", "Design session|14|2"],
            ["Stand-up|9|0.5", "Demo prep|11|1.5", "Sprint demo|14|1", "Retro|15.5|1"],
        ];
        for (var day = -7; day < 14; day++)
        {
            var date = monday.AddDays(day);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            for (var who = 0; who < r.Length; who++)
            {
                var plan = days[((int)date.DayOfWeek - 1 + who) % days.Length];
                foreach (var item in plan)
                {
                    var parts = item.Split('|');
                    var at = date.AddHours(double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) + (who == 0 || parts[0] == "Stand-up" ? 0 : 0.5 * (who % 2)));
                    var e = schedule.AddEvent(parts[0], r[who], TimeSpan.FromHours(double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture)), at);
                    if (date < today)
                    {
                        schedule.SetPercentDone(e.Id, 1);
                    }
                }
            }
        }

        schedule.ScheduleAll();
        return schedule;
    }
}
