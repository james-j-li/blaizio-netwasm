using System.Globalization;
using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Sources;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/data: the scheduler with its events from "a server" (functions that answer after a while), through
/// BlaizioNw.Scheduler.Data's sources part: the Sources popover (a switch, Load again and the count for each), the loading
/// line under the toolbar while a stretch of time is fetched, a source that fails with a toast and Retry, and Save with the
/// count of unsaved changes, which sends them and gives the new events their ids.
/// </summary>
public static class SchedulerDataPage
{
    public const string Href = "/scheduler/data";

    private static readonly string[] Crews = ["North crew", "South crew", "Night crew", "Fitters", "Electricians", "Painters"];
    private static readonly string[] Jobs = ["Survey", "Install", "Inspect", "Repair", "Wire", "Paint", "Test", "Fit out"];

    public static Node Build()
    {
        SiteJs.SetTitle("Scheduler data - BlaizioNw");
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        // ?delay=ms: how long "the server" takes (the browser checks make it quick).
        var delay = int.TryParse(SiteJs.Query("delay"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : 700;
        var saveFails = new Signal<bool>(false);
        var sent = new Signal<string>("");
        var supplierCalls = 0;
        var saves = 0;

        var schedule = new Schedule(WorkCalendar.Standard(), monday.AddDays(-28));
        foreach (var crew in Crews)
        {
            schedule.AddResource(crew);
        }

        schedule.ScheduleAll();

        // What the page shows for each source, and its Save: it waits like a server, then answers with ids for the new events.
        var sources = new SchedulerSourcesOptions
        {
            Names = { ["jobs"] = "Jobs", ["maintenance"] = "Maintenance", ["supplier"] = "Supplier deliveries" },
            SaveSourceId = "jobs",
            OnSave = async changes =>
            {
                await Task.Delay(Math.Min(delay, 900));
                if (saveFails.Peek())
                {
                    throw new InvalidOperationException("the server answered 409 (someone else changed it)");
                }

                sent.Value = changes.ToJson();
                var n = ++saves;
                return id => "job-new-" + n.ToString(CultureInfo.InvariantCulture) + "-" + id.ToString(CultureInfo.InvariantCulture);
            },
        };
        var loader = new SourceLoader(schedule, sources.Hook(new SourceLoaderOptions { End = monday.AddDays(120) }));

        // Jobs: two working days each, per crew, from a slow server.
        loader.Add(new FunctionSource("jobs", async (range, cancel) =>
        {
            await Task.Delay(delay, cancel);
            return new SourceResult(JobsIn(range, monday));
        }) { Colour = 1 });

        // Maintenance: a slot a week per crew, read-only.
        loader.Add(new FunctionSource("maintenance", async (range, cancel) =>
        {
            await Task.Delay(delay / 2, cancel);
            return new SourceResult(MaintenanceIn(range));
        }) { Colour = 6, EditFlags = new EventEditFlags { Editable = false } });

        // Supplier deliveries: the first answer is an error; Retry (or Load again) gets them.
        loader.Add(new FunctionSource("supplier", async (range, cancel) =>
        {
            await Task.Delay(delay, cancel);
            if (++supplierCalls == 1)
            {
                throw new HttpRequestException("the supplier's server did not answer (503)");
            }

            return new SourceResult(DeliveriesIn(range));
        }) { Colour = 3 });

        var chrome = new BzSchedulerChrome { TopInset = 57 };
        var part = chrome.UseSources(loader, sources);
        var m = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => loader.ColourOf(e) ?? 0,
            Now = TimelineModel.LocalNow,
        }));
        loader.Attach(m);
        Timers.After(1, () => m.GoTo(today.AddHours(8)));

        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "data";
        toolbar.Attributes = [Id("data-toolbar"), Class("mb-3")];
        toolbar.ShowLevel = false;

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex max-w-3xl flex-col gap-3"),
                Nav(Class("flex items-center gap-2 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
                    Link("/scheduler", Class("hover:text-foreground"), "Scheduler"), Span("/"), Span(Class("text-foreground"), "Data")),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Data from a server"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "The events below come from three sources that answer after a moment, as a server would, and only for the weeks on screen (and a margin). ",
                    "Scroll along the timeline: a thin line under the toolbar runs while a stretch is fetched."),
                P(Class("m-0 text-muted-foreground"),
                    Strong(Class("text-foreground"), "Sources"), " lists them, each with its colour, a switch, Load again and how many events it holds. ",
                    "Supplier deliveries fails at first: a toast says why, with Retry. Move or draw some jobs, then ",
                    Strong(Class("text-foreground"), "Save"), " sends what changed (the badge counts it) and the new events get the ids the server gave.")),
            toolbar,
            Div(Class("mb-3 flex flex-wrap items-center gap-x-4 gap-y-2"),
                Label(Class("flex items-center gap-2 text-sm text-muted-foreground"),
                    new BzSwitch { Checked = saveFails, Size = SwitchSize.Sm, Attributes = [Id("data-save-fails")] },
                    "Make the next save fail")),
            Div(Id("data-demo"), Class("flex h-[30rem] flex-col overflow-hidden rounded-xl border border-border"), chrome.View(m)),
            chrome.Overlays(m),
            new BzToastProvider { Attributes = [Id("data-toasts")] },
            P(Id("data-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"), Text(() =>
                part.Pending.Value + " unsaved · " + loader.Held.Value.ToString("N0", CultureInfo.InvariantCulture) + " events held · " + m.LastAction.Value)),
            Div(Class("mt-6 flex flex-col gap-2"),
                H2(Class("m-0 text-lg font-semibold"), "What the last Save sent"),
                Pre(Id("data-sent"), Class("m-0 max-h-64 overflow-auto rounded-lg border border-border bg-muted/40 p-3 font-mono text-xs"),
                    Text(() => sent.Value.Length == 0 ? "Nothing yet." : sent.Value))));
    }

    // Per crew, a job of two working days, then a day off, again and again: the same each time a stretch is asked for.
    private static List<SourceEvent> JobsIn(SourceRange range, DateTime origin)
    {
        var list = new List<SourceEvent>();
        for (var day = range.Start.Date.AddDays(-3); day < range.End; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var n = (int)((day - origin.Date).Ticks / TimeSpan.TicksPerDay);
            for (var c = 0; c < Crews.Length; c++)
            {
                if (((n + c) % 3 + 3) % 3 != 0)
                {
                    continue;
                }

                var start = day.AddHours(8);
                if (start >= range.Start.AddDays(-3) && start < range.End)
                {
                    list.Add(new SourceEvent("job-" + c + "-" + n, Jobs[((n * 7 + c) % Jobs.Length + Jobs.Length) % Jobs.Length] + " " + (n + 100), c.ToString(CultureInfo.InvariantCulture), start, TimeSpan.FromHours(12)));
                }
            }
        }

        return list;
    }

    // A two-hour slot each Friday morning per crew.
    private static List<SourceEvent> MaintenanceIn(SourceRange range)
    {
        var list = new List<SourceEvent>();
        for (var day = range.Start.Date; day < range.End; day = day.AddDays(1))
        {
            if (day.DayOfWeek != DayOfWeek.Friday)
            {
                continue;
            }

            for (var c = 0; c < Crews.Length; c += 2)
            {
                list.Add(new SourceEvent("check-" + c + "-" + day.ToString("yyyyMMdd", CultureInfo.InvariantCulture), "Tool check", c.ToString(CultureInfo.InvariantCulture), day.AddHours(15), TimeSpan.FromHours(2)));
            }
        }

        return list;
    }

    // A delivery on Mondays and Wednesdays to the fitters.
    private static List<SourceEvent> DeliveriesIn(SourceRange range)
    {
        var list = new List<SourceEvent>();
        for (var day = range.Start.Date; day < range.End; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday)
            {
                list.Add(new SourceEvent("delivery-" + day.ToString("yyyyMMdd", CultureInfo.InvariantCulture), "Delivery", "3", day.AddHours(7), TimeSpan.FromHours(1)));
            }
        }

        return list;
    }
}
