using System.Globalization;
using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Locales;
using Scheduling.Recurrence;
using Scheduling.Sources;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/event-dialog ("Full event editor"): a small team planner whose events carry rich details (types, colours, tags,
/// checklists, files, comments, custom fields), edited in BlaizioNw.Scheduler.EventDialog's full editor. "New event" and "New
/// from template" open it on a new event; a double-click, the quick editor's "More options" or the event menu on an event.
/// </summary>
public static class SchedulerEventDialogPage
{
    public const string Href = "/scheduler/event-dialog";

    private static readonly string[] Team = ["Ana", "Ben", "Chen", "Dara", "Eli", "Farah"];

    public static Node Build()
    {
        SiteJs.SetTitle("Full event editor - Scheduler - BlaizioNw");
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var office = new WorkCalendar(TimeSpan.FromHours(9), TimeSpan.FromHours(17),
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday);
        // A public holiday next Monday: a move across it says so.
        office.AddHoliday(monday.AddDays(7));
        var schedule = new Schedule(office, monday.AddDays(-7));
        foreach (var name in Team)
        {
            schedule.AddResource(name);
        }

        var store = new SchedulerEventStore();
        Plan(schedule, store, monday);
        schedule.ScheduleAll();

        TimelineLocales.RegisterAll();
        var chrome = new BzSchedulerChrome { TopInset = 57 };
        chrome.UseLanguages();
        chrome.UseZones(secondZone: false);
        var repeats = chrome.UseRepeats();
        var saved = new Signal<int>(0);
        var dialog = chrome.UseEventDialog(new SchedulerEventDialogOptions
        {
            Store = store,
            Fields = Fields,
            Templates = Templates,
            OnSaveTemplate = _ => saved.Value++,
            Who = () => "Ana",
            TimeZoneField = mm => new BzSchedulerZonePicker { Model = mm, Part = "event-dialog-zone" }.Render(),
        });

        TimelineModel? model = null;
        var m = model = new TimelineModel(schedule, chrome.Options(new TimelineOptions
        {
            // The colour chosen in the editor, else the type's, else the person's.
            ColourOf = e => ColourOf(store, e),
            Now = TimelineModel.LocalNow,
            BarContent = e => new BarContent(e.Name, Badge: Badge(store, e.Id)),
            EditOnDoubleClick = true,
            // Prerendered: the first screen's rows and bars in the HTML (the box below is 26rem high), opened on this week's
            // Monday at 08:00, where the page stays once it runs.
            InitialViewport = new TimelineViewport(1280, 416) { Start = monday.AddHours(8) },
        }));
        // The model's first zoom (6 px an hour). This page used to set m.Scale.Value = 14, which changed the signal the
        // toolbar reads but not the zoom the bars are drawn at (SetScale does both): what visitors saw was this zoom.
        store.Changed += () => model?.Refresh();
        if (SiteJs.Query("lang") is { Length: > 0 } lang && TimelineLocale.Find(lang) is { } locale)
        {
            m.SetLocale(locale);
        }

        // A weekly design review, so that "this one, the following or all" has something to ask about.
        var series = new SeriesSet(schedule, m.History, new SeriesSetOptions { OnRecurringEdit = repeats.Ask });
        repeats.Series = series;
        series.LoadSeries(new RecurringSeries("design-review", "Design review", 1, monday.AddDays(3).AddHours(14), TimeSpan.FromHours(1),
            RecurrenceRule.Weekly([DayOfWeek.Thursday], until: monday.AddDays(56))));
        SeriesTimeline.Attach(series, m);

        var toolbar = chrome.Toolbar(m);
        toolbar.IdPrefix = "event-dialog";
        toolbar.Attributes = [Id("event-dialog-toolbar"), Class("mb-3")];

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"), Attr("data-event-dialog-page", ""),
            Breadcrumb(),
            Div(Class("mb-6 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scheduler · full event editor") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Full event editor"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "Everything about an event in one place: details, time, people, rules, links, a checklist, files and notes, its history ",
                    "and your own fields. Save is one undo step."),
                P(Class("m-0 text-muted-foreground"),
                    "Double-click a bar, or choose ", Strong(Class("text-foreground"), "More options"), " in the quick editor or ",
                    Strong(Class("text-foreground"), "Open in the full editor"), " in its menu. A change of time says what moved; ",
                    "find a free time for everyone; tick the checklist to move the percent done.")),
            Div(Class("mb-3 flex flex-wrap items-center gap-2"),
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    OnClick = () => dialog.OpenNew(new EventDefaults { Start = NextSlot(m, office) }),
                    Attributes = [Id("event-dialog-new"), Attr("aria-haspopup", "dialog")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, Span("New event") }),
                }.Render(),
                TemplateMenu(dialog, m, office, saved),
                Span(Class("text-sm text-muted-foreground"), "Shortcuts in the editor: ", Kbd("Ctrl"), " + ", Kbd("Enter"), " saves, ", Kbd("Esc"), " closes.")),
            toolbar,
            Div(Id("event-dialog-demo"), Class("flex h-[26rem] min-w-0 flex-col overflow-hidden rounded-xl border border-border"), chrome.View(m)),
            chrome.Overlays(m),
            new BzToastProvider { Attributes = [Id("event-dialog-toasts")] },
            P(Id("event-dialog-status"), Class("mt-2 min-h-6 text-sm text-muted-foreground"), Attr("aria-live", "polite"), Text(() => m.LastAction.Value ?? "")),
            Usage());
    }

    private static Node Breadcrumb()
    {
        var crumb = "relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5";
        return Nav(Class("mb-4 flex min-w-0 items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
            Link("/scheduler", Class(crumb), "Scheduler"),
            new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5 shrink-0")] }.Render(),
            Span(Class("text-foreground"), Attr("aria-current", "page"), "Full event editor"));
    }

    private static Node Kbd(string key) => new BzKbd { ChildContent = new Slot(() => key) }.Render();

    private static Node TemplateMenu(SchedulerEventDialogPart dialog, TimelineModel m, WorkCalendar office, Signal<int> saved) => new BzDropdownMenu
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzDropdownMenuTrigger
            {
                RenderAs = new Slot<BzRenderProps>(p => new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    // The trigger keeps the menu's own id (its list is labelled by it).
                    Attributes = [Splat(p.Attributes), Attr("data-event-dialog", "template")],
                    ChildContent = new Slot(() => new Content[] { Span("New from template"), new BzIcon { Icon = BzGlyphs.ChevronDown } }),
                }),
            },
            new BzDropdownMenuContent
            {
                Align = Align.Start,
                Attributes = [Id("event-dialog-templates")],
                ChildContent = new Slot(() => new Content[]
                {
                    Div(Class("contents"), Each(
                        () =>
                        {
                            _ = saved.Value;
                            return dialog.Templates().Select(t => t.Name).ToArray();
                        },
                        name => name,
                        name => new BzDropdownMenuItem
                        {
                            Attributes = [Attr("data-template", name)],
                            OnSelect = _ =>
                            {
                                var t = dialog.Templates().FirstOrDefault(x => x.Name == name);
                                Timers.After(1, () => dialog.OpenNew(new EventDefaults { Start = NextSlot(m, office), Template = t }));
                            },
                            ChildContent = new Slot(() => new Content[]
                            {
                                Span(Class("flex-1"), name),
                                dialog.Templates().FirstOrDefault(x => x.Name == name)?.Saved == true
                                    ? new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Saved") }.Render()
                                    : Spread(),
                            }),
                        }.Render())),
                }),
            },
        }),
    }.Render();

    // The next whole working hour from now.
    private static DateTime NextSlot(TimelineModel m, WorkCalendar office)
    {
        var now = (m.Options.Now ?? TimelineModel.LocalNow)();
        var next = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);
        return office.NextWorkingInstant(next);
    }

    private static int ColourOf(SchedulerEventStore store, ScheduledEvent e)
    {
        if (store.Peek(e.Id) is { } d)
        {
            if (d.Colour is int c)
            {
                return c;
            }

            switch (d.Type)
            {
                case "meeting": return 2;
                case "shift": return 4;
                case "milestone": return 6;
            }
        }

        return e.IsMilestone ? 6 : e.ResourceId % 8;
    }

    private static string? Badge(SchedulerEventStore store, int id) =>
        store.Peek(id) is { Checklist.Count: > 0 } d
            ? d.Checklist.Count(i => i.Done).ToString(CultureInfo.InvariantCulture) + "/" + d.Checklist.Count.ToString(CultureInfo.InvariantCulture)
            : null;

    private static readonly IReadOnlyList<EventField> Fields =
    [
        new EventField { Key = "client", Label = "Client", Kind = EventFieldKind.Select, InDetails = true, Options = [("northwind", "Northwind"), ("contoso", "Contoso"), ("fabrikam", "Fabrikam"), ("internal", "Internal")] },
        new EventField { Key = "budget", Label = "Budget (EUR)", Kind = EventFieldKind.Number, Min = 0, Max = 100_000, Hint = "Up to 100,000" },
        new EventField { Key = "ticket", Label = "Ticket", Kind = EventFieldKind.Text, Max = 12, Hint = "Like OPS-1234", Validate = v => string.IsNullOrEmpty(v) || v.Contains('-') ? null : "Use the form OPS-1234" },
        new EventField { Key = "billable", Label = "Billable", Kind = EventFieldKind.Switch, Hint = "Counts towards the client's invoice", Default = "false" },
        new EventField { Key = "review", Label = "Review on", Kind = EventFieldKind.Date },
        new EventField
        {
            Key = "confidence",
            Label = "Confidence",
            Kind = EventFieldKind.Custom,
            Hint = "How sure the estimate is",
            Render = Confidence,
        },
    ];

    // A host-drawn field: three choices as a segmented control.
    private static Node Confidence(Signal<string?> value)
    {
        var shown = new Signal<string>(value.Peek() ?? "medium");
        return new BzSegmentedControl
        {
            Value = shown,
            OnValueChange = v => value.Value = v,
            Small = true,
            Label = "Confidence",
            Options = [new Segment("low", "Low"), new Segment("medium", "Medium"), new Segment("high", "High")],
            Attributes = [Attr("data-ed", "confidence")],
        }.Render();
    }

    private static readonly IReadOnlyList<EventTemplate> Templates =
    [
        new EventTemplate
        {
            Name = "Client workshop",
            Work = TimeSpan.FromHours(3),
            People = [(0, 1), (2, 1)],
            Details = new SchedulerEventDetails
            {
                Type = "meeting",
                Location = "Room Aurora",
                Tags = ["client", "workshop"],
                Checklist = [new("Send the agenda", false), new("Book the room", false), new("Share the notes", false)],
                ChecklistDrivesProgress = true,
                Fields = new(StringComparer.Ordinal) { ["client"] = "northwind", ["billable"] = "true" },
            },
            Priority = 750,
        },
        new EventTemplate
        {
            Name = "Weekly report",
            Work = TimeSpan.FromHours(2),
            People = [(3, 1)],
            Details = new SchedulerEventDetails { Type = "task", Tags = ["reporting"], Fields = new(StringComparer.Ordinal) { ["client"] = "internal" } },
        },
        new EventTemplate
        {
            Name = "On-call shift",
            Work = TimeSpan.FromHours(8),
            People = [(4, 1)],
            Details = new SchedulerEventDetails { Type = "shift", Tags = ["support"], Colour = 5 },
        },
    ];

    // A week of a small studio's work: client meetings, tasks with checklists, a shift, a milestone and links between them.
    private static void Plan(Schedule s, SchedulerEventStore store, DateTime monday)
    {
        DateTime At(int day, double hour) => monday.AddDays(day).AddHours(hour);
        int Add(string name, int who, double hours, DateTime at, SchedulerEventDetails d)
        {
            var e = s.AddEvent(name, who, TimeSpan.FromHours(hours), at);
            s.SetConstraint(e.Id, ConstraintType.StartNoEarlierThan, at);
            store.Set(e.Id, d);
            // A checklist that drives the percent done starts in step with it.
            if (d.ChecklistDrivesProgress && d.Checklist.Count > 0)
            {
                s.SetPercentDone(e.Id, (double)d.Checklist.Count(x => x.Done) / d.Checklist.Count);
            }

            return e.Id;
        }

        var kickoff = Add("Kick-off", 0, 2, At(0, 9.5), new SchedulerEventDetails
        {
            Type = "meeting",
            Status = "done",
            Location = "Room Aurora",
            Description = "**Goals** for the quarter and who does what.\n\n- Scope\n- Risks\n- Dates",
            Tags = ["client", "planning"],
            Activity = [new("Dara", At(-3, 10), "Dara created it")],
            Fields = new(StringComparer.Ordinal) { ["client"] = "northwind", ["budget"] = "1200", ["billable"] = "true" },
        });
        var research = Add("User research", 1, 10, At(0, 13), new SchedulerEventDetails
        {
            Type = "task",
            Status = "doing",
            Tags = ["research"],
            Checklist = [new("Recruit five people", true), new("Write the script", true), new("Run the sessions", false), new("Sum up", false)],
            ChecklistDrivesProgress = true,
            Files = [new("interview-script.docx", 48_200), new("consent-form.pdf", 120_400)],
            Comments = [new("Ben", At(-1, 16), "Two sessions are booked for Tuesday morning.")],
            Fields = new(StringComparer.Ordinal) { ["client"] = "northwind", ["ticket"] = "UX-212" },
        });
        var sketches = Add("Sketches", 2, 6, At(1, 9), new SchedulerEventDetails { Type = "task", Tags = ["design"], Fields = new(StringComparer.Ordinal) { ["client"] = "northwind" } });
        var prototype = Add("Prototype", 2, 12, At(2, 9), new SchedulerEventDetails
        {
            Type = "task",
            Tags = ["design", "build"],
            Checklist = [new("Flows", false), new("Clickable screens", false), new("Hand-off notes", false)],
            Fields = new(StringComparer.Ordinal) { ["client"] = "northwind", ["budget"] = "4800" },
        });
        Add("Support rota", 4, 8, At(1, 9), new SchedulerEventDetails { Type = "shift", Tags = ["support"] });
        // Ana's Tuesday is full twice over: the People section says so.
        Add("Budget review", 0, 6, At(1, 9), new SchedulerEventDetails { Type = "meeting", Tags = ["finance"], Fields = new(StringComparer.Ordinal) { ["client"] = "internal" } });
        Add("Hiring panel", 0, 4, At(1, 13), new SchedulerEventDetails { Type = "meeting", Tags = ["hiring"] });
        Add("Copy deck", 3, 5, At(2, 10), new SchedulerEventDetails { Type = "task", Tags = ["writing"], Fields = new(StringComparer.Ordinal) { ["client"] = "contoso" } });
        Add("Vendor call", 5, 1, At(0, 15), new SchedulerEventDetails { Type = "meeting", Location = "Video call" });
        Add("Accessibility audit", 5, 8, At(2, 9), new SchedulerEventDetails { Type = "task", Tags = ["quality"], Fields = new(StringComparer.Ordinal) { ["client"] = "fabrikam" } });
        var demo = s.AddEvent("Client demo", 0, TimeSpan.Zero, At(4, 16));
        store.Set(demo.Id, new SchedulerEventDetails { Type = "milestone", Tags = ["client"], Fields = new(StringComparer.Ordinal) { ["client"] = "northwind" } });
        s.SetConstraint(demo.Id, ConstraintType.StartNoEarlierThan, At(4, 16));

        s.AddDependency(kickoff, research);
        s.AddDependency(research, prototype);
        s.AddDependency(sketches, prototype);
        s.AddDependency(prototype, demo.Id);
    }

    private const string Code = """
        using BlaizioNw.Scheduler;     // reference BlaizioNw.Scheduler.EventDialog for the full editor

        var store = new SchedulerEventStore();      // the details beside the engine's fields, in step with Undo
        var dialog = chrome.UseEventDialog(new SchedulerEventDialogOptions
        {
            Store = store,
            Fields = [new EventField { Key = "budget", Label = "Budget", Kind = EventFieldKind.Number, Min = 0 }],
            Templates = [new EventTemplate { Name = "Client workshop", Work = TimeSpan.FromHours(3) }],
            OnAttach = async id => await PickAndUpload(id),     // returns a SchedulerEventFile, or null
            Who = () => currentUser.Name,
        });

        dialog.OpenNew(new EventDefaults { Start = DateTime.Today.AddHours(9) });   // or dialog.Open(eventId)
        """;

    private static Node Usage() =>
        Section(Class("mt-12 flex flex-col gap-3"), Attr("aria-labelledby", "event-dialog-code-title"),
            H2(Id("event-dialog-code-title"), Class("m-0 text-xl font-semibold tracking-tight"), "Use it"),
            P(Class("m-0 max-w-3xl text-muted-foreground"),
                "The full editor is its own project, BlaizioNw.Scheduler.EventDialog, over the base chrome only: an app with the quick editor ",
                "alone does not carry it. Sections can be hidden; fields the editor does not show keep their values."),
            new BzCodeBlock
            {
                Attributes = [Id("event-dialog-code"), Class("max-w-full min-w-0 overflow-auto")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "Planner.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = Code, Language = "csharp" },
                }),
            }.Render());
}
