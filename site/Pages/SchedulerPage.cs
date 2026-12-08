using BlaizioNw;
using System.Globalization;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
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
        var cut = schedule.AddEvent("Cut", crew.Id, TimeSpan.FromHours(6));
        var coat = schedule.AddEvent("Paint", paint.Id, TimeSpan.FromHours(4));
        var ship = schedule.AddEvent("Ship", paint.Id, TimeSpan.Zero);       // no work: a milestone
        schedule.AddDependency(cut.Id, coat.Id);
        schedule.AddDependency(coat.Id, ship.Id, TimeSpan.FromHours(2));     // two working hours of lag
        schedule.ScheduleAll();
        schedule.SetPercentDone(cut.Id, 0.5);

        // The chrome makes the timeline's hooks: right-click opens its menu, Shift+Enter its editor,
        // a double-click on a dependency line the link editor.
        var chrome = new BzSchedulerChrome();
        var timeline = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId % 4,
            Now = () => DateTime.Now,
            BarContent = e => new BarContent(e.Name, Badge: e.PercentDone >= 1 ? "Done" : null),
        }));
        // Shown behind the bars, not scheduled: the View popover hides them, by tone.
        timeline.AddRange(new TimeRange("audit", "Audit", projectStart.AddDays(2), projectStart.AddDays(3), Tone: RangeTone.Warning));

        // In a component; the view fills its parent, so give the parent a height.
        return Div(
            chrome.Toolbar(timeline),
            Div(Class("flex h-[34rem] flex-col"), chrome.View(timeline)),
            chrome.Overlays(timeline),       // the menu, the two editors and the toasts
            new BzToastProvider());          // where the toasts show: once per app
        """;

    /// <summary>The usage snippet, compiled, so that it stays true.</summary>
    internal static Node Example(DateTime projectStart)
    {
        var schedule = new Schedule(WorkCalendar.Standard(), projectStart);
        var crew = schedule.AddResource("Crew 1");
        var paint = schedule.AddResource("Paint", new WorkCalendar(TimeSpan.FromHours(6), TimeSpan.FromHours(14),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday));
        var cut = schedule.AddEvent("Cut", crew.Id, TimeSpan.FromHours(6));
        var coat = schedule.AddEvent("Paint", paint.Id, TimeSpan.FromHours(4));
        var ship = schedule.AddEvent("Ship", paint.Id, TimeSpan.Zero);       // no work: a milestone
        schedule.AddDependency(cut.Id, coat.Id);
        schedule.AddDependency(coat.Id, ship.Id, TimeSpan.FromHours(2));     // two working hours of lag
        schedule.ScheduleAll();
        schedule.SetPercentDone(cut.Id, 0.5);

        // The chrome makes the timeline's hooks: right-click opens its menu, Shift+Enter its editor,
        // a double-click on a dependency line the link editor.
        var chrome = new BzSchedulerChrome();
        var timeline = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.ResourceId % 4,
            Now = () => DateTime.Now,
            BarContent = e => new BarContent(e.Name, Badge: e.PercentDone >= 1 ? "Done" : null),
        }));
        // Shown behind the bars, not scheduled: the View popover hides them, by tone.
        timeline.AddRange(new TimeRange("audit", "Audit", projectStart.AddDays(2), projectStart.AddDays(3), Tone: RangeTone.Warning));

        // In a component; the view fills its parent, so give the parent a height.
        return Div(
            chrome.Toolbar(timeline),
            Div(Class("flex h-[34rem] flex-col"), chrome.View(timeline)),
            chrome.Overlays(timeline),       // the menu, the two editors and the toasts
            new BzToastProvider());          // where the toasts show: once per app
    }

    public static Node Build()
    {
        SiteJs.SetTitle("Scheduler - BlaizioNw");
        // ?loading=1 shows the skeleton the page would show while a schedule loads; ?empty=1 starts with
        // no events, to show the empty state (both for the browser checks, and to look at).
        var loading = SiteJs.Query("loading") == "1";
        var empty = SiteJs.Query("empty") == "1";
        // The project starts this week, so that Today has something to show.
        var today = DateTime.Today;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)).AddHours(8);
        var schedule = DemoProject.Create(Resources, empty ? 0 : EventsPerResource, shifts: true, start: monday);
        var shipBy = empty ? monday.AddDays(60) : AddProgressAndMilestones(schedule);
        var chrome = new BzSchedulerChrome();
        TimelineModel? model = null;
        // The demo's jobs are four steps, created in order: colour each bar by its step, milestones amber.
        var m = model = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            ColourOf = e => e.IsMilestone ? 6 : e.Id % 4,
            Now = () => DateTime.Now,
            // With the critical path shown: "Late" on a critical event that ends after the "Ship by" deadline.
            BarContent = e => new BarContent(e.Name, Badge: model is { } tm && tm.ShowCritical.Peek() && e.Critical && e.End > shipBy ? "Late" : null),
        }));
        m.SetRanges(Ranges(schedule, monday, shipBy));
        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "scheduler";
        toolbar.Attributes = [Id("scheduler-toolbar"), Class("mb-3")];
        // The View popover names the tones after what they mean here.
        toolbar.ToneLabels = new Dictionary<RangeTone, string>
        {
            [RangeTone.Neutral] = "Crews away",
            [RangeTone.Warning] = "Maintenance",
            [RangeTone.Danger] = "Deadlines",
        };
        // The trailing slot holds the page's own control: read-only hides Undo, Redo and Level.
        toolbar.Trailing = new Slot(() => Label(Class("flex items-center gap-2 text-sm text-muted-foreground"),
            new BzSwitch { Checked = m.ReadOnly, Size = SwitchSize.Sm, Attributes = [Id("scheduler-readonly")] },
            "Read-only"));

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
                    "double-click it (or press ", Key("Enter"), ") to set its lag. ", Strong(Class("text-foreground"), "View"),
                    " switches every line on, sets the row density and shows or hides the time ranges."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    LinkButton(Links.SchedulerDemo, "Full demo: 20,000 events", ButtonVariant.Default),
                    LinkButton(Links.Scheduler, "Source on GitHub", ButtonVariant.Outline))),
            toolbar,
            Div(Id("scheduler-demo"), Class("flex h-[34rem] flex-col overflow-hidden rounded-xl border border-border"),
                loading ? new BzSchedulerSkeleton { Rows = 14 }.Render() : chrome.View(m)),
            chrome.Overlays(m),
            // The chrome's toasts (Deleted, Levelled, Pasted, Removed link, each with Undo) need a host:
            // the site has none of its own, so this page brings one.
            new BzToastProvider { Attributes = [Id("scheduler-toasts")] },
            // A new span per message, so each one slides in.
            P(Id("scheduler-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"),
                Each(() => new[] { Status(m) }, s => s, s => Span(Class("inline-block animate-in fade-in-0 slide-in-from-bottom-1 duration-300"), s))),
            KeyboardHint(),
            Features(),
            UsageBlock());
    }

    /// <summary>
    /// Progress on what has started (or starts in the next few days), and a "Ship" milestone after the
    /// first three jobs. Returns the "Ship by" deadline: two days before the plan ends, so the critical
    /// path shows what makes it late.
    /// </summary>
    private static DateTime AddProgressAndMilestones(Schedule schedule)
    {
        var soon = DateTime.Now.AddDays(3);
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

    private static Node KeyboardHint() =>
        P(Class("m-0 flex flex-wrap items-center gap-x-1.5 gap-y-1 text-xs text-muted-foreground"),
            "Click an event, then", Key("←"), Key("→"), "move it (", Key("Shift"), "further),", Key("↑"), Key("↓"),
            "change its resource,", Key("+"), Key("−"), "its work,", Key("["), Key("]"), "its neighbours,",
            Key(","), Key("."), "its progress,", Key("F2"), "renames,", Key("Del"), "deletes,", Key("Shift"), Key("Enter"), "edits,",
            Key("Shift"), Key("F10"), "opens the menu.", Key("Ctrl"), "+ click or", Key("Shift"), "+ drag selects several;",
            Key("Ctrl"), Key("C"), Key("X"), Key("V"), "copy, cut and paste;", Key("Alt"), "+ click adds a milestone;",
            Key("Ctrl"), "+ wheel zooms about the pointer;", Key("Ctrl"), Key("Z"), "undoes.");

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

    private static Node Features() =>
        Section(Class("mt-14 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), Attr("aria-label", "What it does"),
            Feature("Create, drag, resize, undo", "Drag on empty space to add an event and type its name. Move a bar in time or onto another resource, stretch it by either edge. Everything that depends on it glides to its new place, and every edit undoes; a delete, a paste or Level says so in a toast with Undo."),
            Feature("Menu and editors", "Right-click (or long-press, or Shift+F10) for a Blaizio menu: edit, rename, mark as done, copy, cut, paste, delete. The editor sets the name, resource, earliest start, work, progress and whether it is a milestone, in one undo step."),
            Feature("Links you draw", "Drag the dot at a bar's end onto another event to make it wait; a link that would loop says so before you let go. Click a line to select it, Delete removes it, a double-click opens the link editor for its lag."),
            Feature("Progress and milestones", "A bar fills as work is done: drag its grip, press , and ., or use the editor's slider. A milestone has no work and is a diamond; here a Ship milestone follows the first three jobs."),
            Feature("Time ranges", "Maintenance across every crew, a Ship by deadline, crews away: named stretches drawn behind the bars and never scheduled. View hides them all, or one tone at a time. With the critical path on, Late marks what ends after the deadline."),
            Feature("Select several, copy and paste", "Ctrl+click or Shift+drag selects several events; the toolbar counts them. Drag or arrow them together, copy, cut and paste them with their links, delete them in one undo."),
            Feature("Keyboard and find", "Arrows move the selected event, + and − change its work, [ and ] walk its resource, L then Enter links it. Find scrolls to a job, selects it and pulses it. A card on hover tells the rest."),
            Feature("Lanes and levelling", "Overlapping events stack in lanes and keep a red edge; a drop onto another event shakes. Level delays events until nothing overlaps and the bars ripple into place: one undo."),
            Feature("Calendars per resource", "A crew can keep its own hours and days. Here Paint works 06–14 and Logistics six days a week; their rows shade their own nights. A marker shows where the project ends."),
            Feature("Dependencies and the critical path", "Finish-to-start with lag. Lines draw for the event under the pointer and the selected one, or all of them from View. The critical path stays current through every edit."),
            Feature("Density, bars and themes", "Compact, default or comfortable rows, soft or solid bars, zebra rows. Its colours are tokens on the theme's own: light and dark, Nova and Nova Calm, with nothing to set."),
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
                "; it brings ", Code("NetWasmScheduler.Engine"), ", which a server can use on its own), and reference ", Code("src/BlaizioNw.Scheduler"),
                " from this repository (not on NuGet yet) for the toolbar, the menu, the event and link editors, the toasts and a loading skeleton. Their stylesheets and scripts come with them; inside BlaizioNw it takes the theme with nothing to configure."),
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
