using System.Globalization;
using System.Runtime.CompilerServices;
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
/// /scheduler/assistant, "Ask the schedule": a small team's three weeks with the chrome's assistant panel open beside the
/// chart (BlaizioNw.Scheduler.Assistant). Questions are read by rule (QuickAsk) with no model; a switch puts a scripted
/// "demo model" in its place (clearly labelled: a script plays a model's part, nothing is sent anywhere) that thinks,
/// calls tools through SchedulerAssistantTools and writes a summary, to show the whole chat with no key.
/// </summary>
public static class SchedulerAssistantPage
{
    public const string Href = "/scheduler/assistant";

    internal static readonly string[] Team = ["Ana", "Ben", "Chen", "Dara", "Eli", "Fay"];

    public static Node Build()
    {
        SiteJs.SetTitle("Ask the schedule - Scheduler - BlaizioNw");
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var schedule = TeamPlan(monday);
        var now = today.AddHours(11);

        var chrome = new BzSchedulerChrome { TopInset = 57 };
        TimelineLocales.RegisterAll();
        chrome.UseLanguages();
        var calendarPart = chrome.UseCalendar(SchedulerCalendarMode.Switch);
        var scripted = new Signal<bool>(SiteJs.Query("model") == "demo");
        var options = new SchedulerAssistantOptions
        {
            // Open beside the chart from the start on a wide screen; on a phone the Ask button opens the sheet.
            StartOpen = SiteJs.Query("open") != "0",
            Calendar = () => calendarPart.ActiveView is not null ? calendarPart.Calendar : null,
            Assistant = new Scheduling.Assistant.AssistantOptions { Now = () => now },
        };
        var assistant = chrome.UseAssistant(options);
        var m = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId,
            Now = () => now,
            EditOnDoubleClick = true,
            // Prerendered: the first screen's rows and bars in the HTML (the box below is 40rem high), opened on this week's
            // Monday at 08:00, where the page stays once it runs.
            InitialViewport = new TimelineViewport(1280, 640) { Start = monday.AddHours(8) },
        }));
        // Above the overview (canvas) threshold: the bars are elements with their names.
        // The zoom, about the opened time (scheduler 0.10.1 keeps the opening on that time at the new scale).
        m.SetScale(7, m.X(monday.AddHours(8)));
        calendarPart.Create(m, new Scheduling.Calendar.CalendarOptions { View = Scheduling.Calendar.CalendarViewKind.Week, ScrollToHour = 8 });
        if (SiteJs.Query("lang") is { Length: > 0 } lang && TimelineLocale.Find(lang) is { } locale)
        {
            m.SetLocale(locale);
        }

        void UseScript(bool on)
        {
            options.Responder = on ? DemoModel.Respond(assistant, () => monday) : null;
            options.Footer = on ? () => "Scripted demo model: a script plays a model's part here. No AI, nothing is sent." : null;
            assistant.Session.Clear();
        }

        UseScript(scripted.Peek());

        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "assist";
        toolbar.Attributes = [Id("assist-toolbar"), Class("mb-3")];

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"), Attr("data-assistant-page", ""),
            Breadcrumb("Ask the schedule"),
            Div(Class("mb-6 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scheduler · assistant") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Ask the schedule"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "Ask what is late, where the conflicts are, who is overloaded or when two people are free, and get the answer as cards you can act on: ",
                    "select the events, show only them, use a free slot, propose a fix."),
                P(Class("m-0 text-muted-foreground"),
                    "A change is a proposal: its ghosts show on the chart, and nothing moves until you press ", Strong(Class("text-foreground"), "Accept"),
                    " (one Undo takes it back). The questions are read by rules on this page, with no model and nothing sent; ",
                    "the switch below plays a model's part with a script, to show tool calls and a written summary."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    PageLink("/scheduler", "assist-scheduler-link", "The full scheduler"),
                    PageLink(SchedulerMyPage.Href, "assist-my-link", "My schedule"),
                    PageLink(SchedulerShowcasePage.Href, "assist-showcase-link", "Everything together"))),
            Div(Id("assist-settings"), Class("mb-4 flex flex-wrap items-end gap-x-6 gap-y-3"),
                Label(Class("flex min-h-11 items-center gap-2 text-sm sm:min-h-0"),
                    new BzSwitch
                    {
                        Checked = scripted,
                        Size = SwitchSize.Sm,
                        OnCheckedChange = on =>
                        {
                            scripted.Value = on;
                            UseScript(on);
                        },
                        Attributes = [Id("assist-demo-model")],
                    },
                    Span(Strong("Scripted demo model"), Span(Class("text-muted-foreground"), " · a script, not AI"))),
                Div(Class("w-48"), new BzSchedulerLanguagePicker { Model = m, Part = "assist-language" })),
            toolbar,
            Div(Id("assist-demo"), Class("flex h-[40rem] min-w-0 overflow-hidden rounded-xl border border-border"),
                Div(Class("flex min-w-0 flex-1 flex-col"), chrome.View(m))),
            chrome.Overlays(m),
            new BzToastProvider { Attributes = [Id("assist-toasts")] },
            Wiring());
    }

    /// <summary>Scheduler › current.</summary>
    internal static Node Breadcrumb(string current)
    {
        var crumb = "relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5";
        return Nav(Class("mb-4 flex min-w-0 items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
            Link("/scheduler", Class(crumb), "Scheduler"),
            new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5 shrink-0")] }.Render(),
            Span(Class("truncate text-foreground"), Attr("aria-current", "page"), current));
    }

    /// <summary>The three 0.9.0 pages (Ask the schedule, My schedule, Everything together) as buttons, with ids under <paramref name="prefix"/>.</summary>
    internal static Content NewPages(string prefix) => Spread(
        PageLink(Href, prefix + "-assistant-link", "Ask the schedule"),
        PageLink(SchedulerMyPage.Href, prefix + "-my-link", "My schedule"),
        PageLink(SchedulerShowcasePage.Href, prefix + "-showcase-link", "Everything together"));

    internal static Node PageLink(string href, string id, string text, ButtonVariant variant = ButtonVariant.Outline) => new BzButton
    {
        Variant = variant,
        Size = ButtonSize.Sm,
        RenderAs = new Slot<BzRenderProps>(p => Link(href, Id(id), Spread(p.Attributes), text)),
    }.Render();

    /// <summary>
    /// A small product team's three weeks: a design review that overlaps a client call, a build that testing waits for (and
    /// a deadline testing misses), docs, a support rota that double-books Ben, a launch, the next sprint, and some progress,
    /// so that "late", "conflicts this week", "free time" and "who is overloaded" all have answers.
    /// </summary>
    internal static Schedule TeamPlan(DateTime monday)
    {
        var start = monday.AddHours(8);
        var schedule = new Schedule(WorkCalendar.Standard(), start.AddDays(-7));
        var r = Team.Select(n => schedule.AddResource(n).Id).ToArray();
        var (ana, ben, chen, dara, eli, fay) = (r[0], r[1], r[2], r[3], r[4], r[5]);
        int Add(string name, int who, double hours, DateTime? at = null) => schedule.AddEvent(name, who, TimeSpan.FromHours(hours), at).Id;
        var kickoff = Add("Kick-off", ana, 2, start.AddDays(-5));
        var research = Add("User research", fay, 14, start.AddDays(-4));
        var design = Add("Design review", ana, 10, start);
        Add("Client call", ana, 3, start.AddHours(5));
        var build = Add("Build", ben, 18, start);
        var api = Add("API changes", eli, 12, start.AddHours(2));
        var testing = Add("Testing", chen, 12);
        schedule.AddDependency(build, testing);
        schedule.AddDependency(design, testing);
        schedule.AddDependency(api, testing);
        schedule.SetDeadline(testing, start.AddDays(3).AddHours(4));
        Add("Write docs", dara, 14, start.AddDays(1));
        Add("Support rota", ben, 12, start.AddDays(1).AddHours(4));
        var notes = Add("Release notes", dara, 6);
        schedule.AddDependency(testing, notes);
        var launch = Add("Launch", ana, 0);
        schedule.AddDependency(notes, launch);
        Add("Security audit", eli, 8, start.AddDays(2));
        Add("Onboarding", fay, 6, start.AddDays(2).AddHours(2));
        Add("Data migration", chen, 10, start.AddDays(-3));
        Add("Plan next sprint", chen, 10, start.AddDays(7));
        Add("Training", dara, 10, start.AddDays(8));
        Add("Retro", ana, 2, start.AddDays(9).AddHours(6));
        Add("Performance pass", ben, 16, start.AddDays(8));
        Add("Accessibility fixes", fay, 12, start.AddDays(7).AddHours(1));
        Add("Customer webinar", eli, 3, start.AddDays(10).AddHours(2));
        Add("Roadmap draft", ana, 8, start.AddDays(14));
        schedule.SetPercentDone(kickoff, 1);
        schedule.SetPercentDone(research, 0.7);
        schedule.SetPercentDone(design, 0.4);
        schedule.SetPercentDone(build, 0.3);
        schedule.SetPercentDone(api, 0.2);
        schedule.ScheduleAll();
        return schedule;
    }

    private const string WiringCode = """
        using BlaizioNw.Scheduler;   // BlaizioNw.Scheduler.Assistant

        var assistant = chrome.UseAssistant(new SchedulerAssistantOptions
        {
            Responder = MyModel,     // leave it out: questions are read by rule (QuickAsk), no model at all
        });

        // Your model: any that calls tools. The key stays on your server; the browser calls your own endpoint.
        async IAsyncEnumerable<ChatUpdate> MyModel(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            var tools = assistant.Tools;                       // SchedulerAssistantTools: RequireHumanAccept is on
            var body = new { messages = request.Messages.Select(m => new { role = m.Role.ToString().ToLowerInvariant(), content = m.Content }),
                             tools = JsonDocument.Parse(tools.DescribeJson()).RootElement };
            while (true)
            {
                var reply = await http.PostAsJsonAsync("/api/model", body, ct);   // your model endpoint
                var turn = await reply.Content.ReadFromJsonAsync<ModelTurn>(ct);
                if (turn!.ToolCalls is not { Count: > 0 } calls)
                {
                    yield return turn.Text;                    // the model's answer
                    yield break;
                }

                foreach (var call in calls)
                {
                    // The call and its card in the panel; a proposal shows its ghosts and waits for the person's Accept.
                    await foreach (var update in tools.Call(call.Name, call.Arguments, call.Id, ct))
                        yield return update;
                    body = body.WithToolResult(call.Id, tools.LastResult);   // the JSON answer goes back to the model
                }
            }
        }
        """;

    private static Node Wiring() =>
        Section(Class("mt-12 flex flex-col gap-3"), Attr("aria-labelledby", "assist-code-title"),
            H2(Id("assist-code-title"), Class("m-0 text-xl font-semibold tracking-tight"), "Wire your own model"),
            P(Class("m-0 max-w-3xl text-muted-foreground"),
                "The panel holds no model, key or network call. Give it a responder and it hands your model the scheduler's 19 tools as JSON Schema; ",
                "each call runs here, shows as a tool call with its result, and a proposed change waits for the person's Accept. Any tool-calling model works."),
            new BzCodeBlock
            {
                Attributes = [Id("assist-code"), Class("max-w-full min-w-0 overflow-auto")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "AskTheSchedule.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = WiringCode, Language = "csharp" },
                }),
            }.Render());

    /// <summary>
    /// The scripted demo model (this site only, and labelled so): it plays a model's part with a script. It streams a short
    /// thinking line, calls two or three tools through <see cref="SchedulerAssistantTools.Call"/> (the same path a real
    /// model's calls take), and writes a summary from their answers. Nothing is sent anywhere.
    /// </summary>
    internal static class DemoModel
    {
        public static ChatResponder Respond(BzSchedulerAssistant assistant, Func<DateTime> monday) =>
            (request, ct) => Run(assistant, monday(), request.Prompt?.Content ?? "", ct);

        private static async IAsyncEnumerable<ChatUpdate> Run(BzSchedulerAssistant assistant, DateTime monday, string prompt, [EnumeratorCancellation] CancellationToken ct)
        {
            var tools = assistant.Tools;
            var from = monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var to = monday.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            yield return new ChatUpdate(Status: "Thinking");
            foreach (var piece in Pieces("They ask about “" + Short(prompt) + "”. I will look at this week's conflicts and the team's load, then propose a fix for the first conflict."))
            {
                await Task.Delay(18, ct);
                yield return new ChatUpdate(Thinking: piece);
            }

            await foreach (var u in tools.Call("list_conflicts", "{\"from\":\"" + from + "\",\"to\":\"" + to + "\"}", "demo-1", ct))
            {
                yield return u;
            }

            var conflicts = tools.LastStep?.Answer;
            await Task.Delay(120, ct);
            await foreach (var u in tools.Call("load_summary", "{\"from\":\"" + from + "\",\"to\":\"" + to + "\"}", "demo-2", ct))
            {
                yield return u;
            }

            var load = tools.LastStep?.Answer;
            SchedulerAnswer? proposal = null;
            if (conflicts?.Conflicts is { Count: > 0 } list)
            {
                await Task.Delay(120, ct);
                await foreach (var u in tools.Call("propose_resolve", "{\"conflict\":\"" + list[0].Key + "\"}", "demo-3", ct))
                {
                    yield return u;
                }

                proposal = tools.LastStep?.Answer;
            }

            var busiest = load?.Load.OrderByDescending(l => l.Percent).FirstOrDefault();
            var summary = (conflicts?.Conflicts.Count ?? 0) switch
            {
                0 => "This week has no conflicts. ",
                1 => "This week has one conflict: " + conflicts!.Conflicts[0].Reason + ". ",
                var n => "This week has " + n.ToString(CultureInfo.InvariantCulture) + " conflicts; the first is " + conflicts!.Conflicts[0].Reason + ". ",
            };
            if (busiest is not null)
            {
                summary += busiest.Resource + " is the busiest, at " + busiest.Percent.ToString(CultureInfo.InvariantCulture) + " % of their hours. ";
            }

            summary += proposal is { Refused: false }
                ? "I proposed a fix: its ghosts are on the chart. Accept it to apply it, or Reject it."
                : "There is nothing for me to change.";
            yield return new ChatUpdate(Status: "");
            foreach (var piece in Pieces(summary))
            {
                await Task.Delay(16, ct);
                yield return piece;
            }
        }

        private static string Short(string text) => text.Length > 60 ? text[..57] + "…" : text;

        private static IEnumerable<string> Pieces(string text)
        {
            for (var i = 0; i < text.Length; i += 6)
            {
                yield return text.Substring(i, Math.Min(6, text.Length - i));
            }
        }
    }
}
