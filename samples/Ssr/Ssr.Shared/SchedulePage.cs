using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using Scheduling;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Ssr;

/// <summary>
/// /schedule?team=N: a team's jobs on the scheduler with BlaizioNw's chrome (the toolbar, the menus, the editors, the toasts)
/// and a week calendar below it, rendered per request on the server and hydrated. The jobs come through a keyed resource:
/// on the server from the store for this request, written into the page; in the browser read back from the page (no
/// request). /schedule/csr is the same page rendered in the browser only (the server sends the bare shell), to compare.
/// </summary>
public static class SchedulePage
{
    public static Node Build(RouteParams p)
    {
        var source = Inject<ICrewScheduleSource>();
        string? asked = RouteQuery.Parse(p.Query)["team"];
        var team = string.IsNullOrEmpty(asked) ? "1" : asked;
        var data = NetWasm.UI.Reactive.Resource.Create("crew-schedule", ct => source.LoadAsync(team, ct), CrewSchedule.Write, CrewSchedule.Read);
        return Div(Class("flex flex-col gap-4"),
            When(() => data.Value is not null,
                () => new CrewView(data.Value!).Render(),
                () => P(Id("loading"), "Loading the schedule...")));
    }
}

/// <summary>The page once the data is there. The models are made here, inside the render, so their ids count per render.</summary>
public sealed class CrewView(CrewSchedule data) : Component
{
    protected override Node Build()
    {
        var monday = data.Today.AddDays(-(((int)data.Today.DayOfWeek + 6) % 7));
        var schedule = new Schedule(WorkCalendar.Standard(), monday.AddDays(-21));
        foreach (var person in data.Crew)
        {
            schedule.AddResource(person);
        }

        foreach (var j in data.Jobs)
        {
            schedule.AddEvent(j.Name, j.Person, TimeSpan.FromHours(j.Hours), j.Start);
        }

        schedule.ScheduleAll();
        var chrome = new BzSchedulerChrome();
        var calendar = chrome.UseCalendar();
        var m = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId % 4,
            Columns = [SchedulerColumns.Name("Crew", 160)],
            // The box below is 1024 x 420 on a desktop (the page is max-w-5xl); a phone gets the same HTML and the
            // stylesheets fold the grid. Opened on the server's today at 08:00: the HTML has the bars the page shows.
            InitialViewport = new TimelineViewport(1024, 420) { Start = data.Today.AddHours(8) },
        }));
        calendar.Create(m, new CalendarOptions { View = CalendarViewKind.Week, Date = data.Today, ScrollToHour = 7 });
        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "schedule";
        toolbar.ShowLevel = false;
        return Div(Class("flex flex-col gap-4"), Attr("data-team", data.Team),
            H1(Id("title"), Class("text-2xl font-semibold"), "Team " + data.Team + ": " + data.Crew.Count + " people, " + data.Jobs.Count + " jobs"),
            toolbar,
            Div(Id("timeline"), Class("flex h-[420px] min-w-0 flex-col overflow-hidden rounded-xl border"), chrome.View(m)),
            H2(Class("text-lg font-semibold"), "This week"),
            Div(Id("calendar"), Class("flex h-[520px] min-w-0 flex-col overflow-hidden rounded-xl border"),
                new BzSchedulerCalendar { Part = calendar, IdPrefix = "cal", ShowHistory = false, ShowSelection = false }.Render()),
            chrome.Overlays(m),
            new BzToastProvider());
    }
}
