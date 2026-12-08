using BlaizioNw;
using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The family's scheduler (netwasm-scheduler, a submodule in external/): its timeline component, live,
/// on BlaizioNw buttons and in the site's theme. The timeline's colours are --tl-* tokens that default
/// to this theme's own (--background, --border, --primary, --chart-*), so it needs no styling here
/// beyond the two dark-mode shades in site.css.
/// </summary>
public static class SchedulerPage
{
    // 6,000 events: enough to show the scrolling, small enough to start at once on a phone. The
    // scheduler's own demo opens with 20,000 and takes ?resources=5000&events=20 for 100,000.
    private const int Resources = 300;
    private const int EventsPerResource = 20;

    private const string Usage = """
        using Scheduling;
        using Scheduling.Timeline;

        var schedule = new Schedule(WorkCalendar.Standard(), projectStart);
        var crew = schedule.AddResource("Crew 1");
        var paint = schedule.AddResource("Paint", new WorkCalendar(TimeSpan.FromHours(6), TimeSpan.FromHours(14),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday));
        var cut = schedule.AddEvent("Cut", crew.Id, TimeSpan.FromHours(6));
        var coat = schedule.AddEvent("Paint", paint.Id, TimeSpan.FromHours(4));
        schedule.AddDependency(cut.Id, coat.Id);
        schedule.ScheduleAll();

        var timeline = new TimelineModel(schedule, new TimelineOptions { ColourOf = e => e.ResourceId % 4 });

        // In a component; the view fills its parent, so give the parent a height.
        Div(Class("flex h-[34rem] flex-col"), new TimelineView(timeline).Render());

        // Edits from your own code are undoable and animated like a drag.
        timeline.Move(coat.Id, notBefore: projectStart.AddDays(1), resourceId: paint.Id);
        timeline.FindNext("Paint");   // scroll to it, select it, pulse it
        """;

    public static Node Build()
    {
        SiteJs.SetTitle("Scheduler - BlaizioNw");
        var schedule = DemoProject.Create(Resources, EventsPerResource, shifts: true);
        // The demo's jobs are four steps, created in order: colour each bar by its step.
        var m = new TimelineModel(schedule, new TimelineOptions { ColourOf = e => e.Id % 4 });

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => $"In the family · v{TimelineModel.Version}") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Scheduler"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "A resource timeline for NetWasm.UI, over a scheduling engine that runs the same in the browser and on a server. ",
                    "Below are ", Strong(Class("text-foreground"), $"{schedule.Events.Count:N0} events"),
                    " on ", $"{Resources} resources", ", scheduled in WebAssembly as the page opened. It takes this site's theme: switch it."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    LinkButton(Links.SchedulerDemo, "Full demo: 20,000 events", ButtonVariant.Default),
                    LinkButton(Links.Scheduler, "Source on GitHub", ButtonVariant.Outline))),
            Toolbar(m),
            Div(Id("scheduler-demo"), Class("flex h-[34rem] flex-col overflow-hidden rounded-xl border border-border"),
                new TimelineView(m).Render()),
            // A new span per message, so each one slides in.
            P(Id("scheduler-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"),
                Each(() => new[] { Status(m) }, s => s, s => Span(Class("inline-block animate-in fade-in-0 slide-in-from-bottom-1 duration-300"), s))),
            KeyboardHint(),
            Features(),
            UsageBlock());
    }

    private static Node Toolbar(TimelineModel m)
    {
        var query = "";
        return Div(Class("mb-3 flex flex-wrap items-center gap-2"),
            Input(
                Type("search"),
                Id("scheduler-find"),
                Class("h-8 w-48 rounded-md border border-input bg-background px-3 text-sm text-foreground shadow-xs outline-none transition-[width,box-shadow,border-color] duration-200 placeholder:text-muted-foreground focus:w-60 focus:border-ring focus:ring-[3px] focus:ring-ring/50"),
                Attr("placeholder", "Find a job, e.g. Job 42"),
                Attr("aria-label", "Find an event by name (Enter for the next match)"),
                OnInput(e => query = e.Value ?? ""),
                OnKeyDown(e =>
                {
                    if (e.Key == "Enter")
                    {
                        m.FindNext(query);
                    }
                })),
            Div([Class("inline-flex gap-1 rounded-lg border border-border p-0.5"), Attr("role", "group"), Attr("aria-label", "Zoom"),
                .. TimelineModel.Zooms.Select((z, i) => (Content)ZoomButton(m, z, i))]),
            HistoryButton(m, "scheduler-undo", "Undo", "Ctrl+Z", () => m.History.NextUndo, m.Undo),
            HistoryButton(m, "scheduler-redo", "Redo", "Ctrl+Shift+Z", () => m.History.NextRedo, m.Redo),
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Attributes = [Id("scheduler-level"), Attr("title", "Delay events until none overlaps another on its resource, keeping every dependency and calendar")],
                OnClick = m.Level,
                ChildContent = new Slot(() => "Level"),
            }.Render(),
            ToggleButton("scheduler-deps", "Dependencies", m.ShowDependencies, () => m.ShowDependencies.Value = !m.ShowDependencies.Peek()),
            ToggleButton("scheduler-critical", "Critical path", m.ShowCritical, () => m.ToggleCritical()));
    }

    private static Node KeyboardHint() =>
        P(Class("m-0 flex flex-wrap items-center gap-x-1.5 gap-y-1 text-xs text-muted-foreground"),
            "Click an event, then", Key("←"), Key("→"), "move it (", Key("Shift"), "a day),", Key("↑"), Key("↓"),
            "change its resource,", Key("+"), Key("−"), "its work,", Key("["), Key("]"), "its neighbours.",
            Key("Ctrl"), "+ wheel zooms about the pointer;", Key("Ctrl"), Key("Z"), "undoes.");

    private static Node Key(string label) =>
        Span(Class("inline-flex h-5 min-w-5 items-center justify-center rounded border border-border bg-muted px-1 font-sans text-[0.68rem] font-medium text-foreground"), label);

    private static Node ZoomButton(TimelineModel m, Zoom zoom, int index) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Ghost,
            Attributes =
            [
                Attr("data-zoom", zoom.Name),
                Class(() => m.ZoomIndex.Value == index ? "bg-secondary text-secondary-foreground" : "text-muted-foreground"),
                Attr("aria-pressed", () => m.ZoomIndex.Value == index ? "true" : "false"),
            ],
            OnClick = () =>
            {
                if (m.ZoomIndex.Peek() != index)
                {
                    m.ZoomTo(index);
                }
            },
            ChildContent = new Slot(() => zoom.Name),
        }.Render();

    private static Node ToggleButton(string id, string label, Signal<bool> on, Action toggle) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Outline,
            Attributes =
            [
                Id(id),
                Class(() => on.Value ? "border-primary text-primary" : ""),
                Attr("aria-pressed", () => on.Value ? "true" : "false"),
            ],
            OnClick = toggle,
            ChildContent = new Slot(() => label),
        }.Render();

    /// <summary>Undo or redo: disabled with nothing to do, and its tooltip names what it would do.</summary>
    private static Node HistoryButton(TimelineModel m, string id, string label, string keys, Func<string?> next, Action run) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Outline,
            Attributes =
            [
                Id(id),
                Attr("disabled", () =>
                {
                    _ = m.Revision.Value;
                    return next() is null ? "" : null;
                }),
                Attr("title", () =>
                {
                    _ = m.Revision.Value;
                    return next() is { } what ? $"{label} “{what}” ({keys})" : $"Nothing to {label.ToLowerInvariant()} ({keys})";
                }),
            ],
            OnClick = run,
            ChildContent = new Slot(() => label),
        }.Render();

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

    private static Node Features() =>
        Section(Class("mt-14 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), Attr("aria-label", "What it does"),
            Feature("Drag, resize, undo", "Move a bar in time or onto another resource, stretch it by its right edge. A pill says when and where it will land; everything that depends on it glides to its new place, and every edit undoes."),
            Feature("Keyboard and find", "Arrows move the selected event, + and − change its work, [ and ] walk its resource. Find scrolls to a job, selects it and pulses it. A card on hover tells the rest."),
            Feature("Lanes and levelling", "Overlapping events stack in lanes and keep a red edge; a drop onto another event shakes. Level delays events until nothing overlaps and the bars ripple into place: one undo."),
            Feature("Calendars per resource", "A crew can keep its own hours and days. Here Paint works 06–14 and Logistics six days a week; their rows shade their own nights. A marker shows where the project ends."),
            Feature("Dependencies and the critical path", "Finish-to-start with lag, drawn as lines. Select an event and its lines draw in and its neighbours are outlined. The critical path stays current through every edit."),
            Feature("Tens of thousands of events", "Only what is on screen is rendered, Weeks zoom is a canvas, Ctrl+wheel zooms about the pointer, and motion uses transforms only: the full demo keeps 100,000 events smooth. Reduced motion is respected."));

    private static Node Feature(string title, string body) =>
        Div(Class("flex flex-col gap-2 rounded-2xl border border-border p-5"),
            H3(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), body));

    private static Node UsageBlock() =>
        Section(Class("mt-14 flex max-w-3xl flex-col gap-4"), Attr("aria-labelledby", "scheduler-use"),
            H2(Id("scheduler-use"), Class("m-0 text-2xl font-bold tracking-tight"), "Use it"),
            P(Class("m-0 text-muted-foreground"),
                "Add the NuGet package ", Code("NetWasmScheduler.Timeline"), " (", Code("dotnet add package NetWasmScheduler.Timeline --prerelease"),
                "; it brings ", Code("NetWasmScheduler.Engine"), ", which a server can use on its own). Its stylesheet and script come with it; inside BlaizioNw it takes the theme with nothing to configure."),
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
