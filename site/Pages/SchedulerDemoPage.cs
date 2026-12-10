using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using Scheduling.Calendar;
using Scheduling.Demos;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/demos/{id}: one feature demo of the scheduler. A rail of every demo by group (a select
/// below lg), the demo's title and summary, the things to try (each ticks itself, from
/// <see cref="DemoInstance.IsDone"/>), its controls as Blaizio components, the live timeline in a box
/// (<c>data-demo-box</c>, with the instance's BoxClass, BoxStyle and Css, as the scheduler's own gallery
/// applies them), its notes and log, its code, and Reset, Previous and Next.
/// </summary>
public static class SchedulerDemoPage
{
    // The box fits its rows (with the minimap and the summary row when shown, and room for a
    // scrollbar), up to the demo's Height; past that the timeline scrolls. As the scheduler's gallery.
    private static int BoxHeight(FeatureDemo demo, TimelineModel model)
    {
        var content = TimelineModel.HeaderHeight + model.Height + 20
            + (model.ShowMinimap.Value ? 56 : 0)
            + (model.SummaryMode.Value != SummaryMode.Off ? 30 : 0);
        return (int)Math.Max(140, Math.Min(demo.Height, Math.Ceiling(content)));
    }

    public static Node Build(FeatureDemo demo)
    {
        SiteJs.SetTitle($"{demo.Title} - Scheduler demos - BlaizioNw");
        var all = DemoCatalog.All;
        var index = DemoCatalog.IndexOf(demo);
        var previous = DemoCatalog.Step(demo, -1);
        var next = DemoCatalog.Step(demo, +1);
        // Reset builds the demo again: a new instance, a new timeline, nothing ticked.
        var reset = new Signal<int>(0);
        var today = TimelineModel.LocalNow().Date;
        SiteJs.CenterInBox("[data-demo-aside]", "[aria-current=page]");

        // The gap only beside the rail (lg): below it the toasts' section after main would still take 40 px of a phone's width.
        return Div(Class("mx-auto flex w-full max-w-7xl flex-1 gap-0 px-4 lg:gap-10 sm:px-6"), Attr("data-demo-page", demo.Id),
            El("aside", Attr("data-demo-aside", ""), Class("sticky top-14 hidden h-[calc(100dvh-3.5rem)] w-56 shrink-0 overflow-y-auto py-8 pe-2 lg:block"),
                Rail(demo)),
            Main(Id("main"), Class("min-w-0 flex-1 py-8 lg:py-10"),
                SchedulerDemosPage.Breadcrumb(demo.Title),
                Div(Class("mb-6 lg:hidden"), Picker(demo)),
                Div(Class("mb-6 flex flex-col gap-3"),
                    Div(Class("flex flex-wrap items-center gap-2"),
                        new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => demo.Group) }.Render(),
                        Span(Class("text-xs text-muted-foreground"), $"{index + 1} of {all.Count}")),
                    Div(Class("flex flex-wrap items-start justify-between gap-x-6 gap-y-3"),
                        H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), demo.Title),
                        Div(Class("flex items-center gap-1.5"),
                            new BzButton
                            {
                                Variant = ButtonVariant.Outline,
                                Size = ButtonSize.Sm,
                                OnClick = () => reset.Value = reset.Peek() + 1,
                                Attributes = [Id("demo-reset"), Attr("title", "Build this demo again from the start")],
                                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Refresh }, "Reset" }),
                            }.Render(),
                            StepButton(previous, "Previous", BzGlyphs.ChevronLeft),
                            StepButton(next, "Next", BzGlyphs.ChevronRight))),
                    P(Class("m-0 max-w-3xl text-lg text-muted-foreground"), demo.Summary)),
                // A fresh instance per Reset: the old timeline goes, a new one is built.
                Each(() => new[] { "run-" + reset.Value }, k => k, _ => Live(demo, today)),
                Code(demo),
                Div(Class("mt-12 grid gap-4 border-t border-border pt-8 sm:grid-cols-2"),
                    previous is null ? Div() : Neighbour(previous, "Previous", "demo-prev", alignEnd: false),
                    next is null ? Div() : Neighbour(next, "Next", "demo-next", alignEnd: true))),
            new BzToastProvider { Attributes = [Id("demo-toasts")] });
    }

    /// <summary>The demo itself: steps, controls, the box (with the chrome around the timeline), notes, log, popup.</summary>
    private static Node Live(FeatureDemo demo, DateTime today)
    {
        var chrome = SchedulerDemoChrome.For(demo);
        var run = demo.Start(new DemoContext(today, chrome.Wrap));
        var model = run.Model;

        return Div(Class("flex flex-col gap-6"), Attr("data-controls", run.Controls.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("data-chrome", chrome.ModeName),
            demo.Steps.Count == 0 && run.Controls.Count == 0
                ? Spread()
                : Div(Class(demo.Steps.Count > 0 && run.Controls.Count > 0 ? "grid gap-4 md:grid-cols-2" : "grid gap-4"),
                    demo.Steps.Count > 0 ? Steps(demo, run) : Spread(),
                    run.Controls.Count > 0 ? Controls(run) : Spread()),
            run.Items is { } items ? Items(run, items) : Spread(),
            Div(Class("flex min-w-0 flex-col gap-3"),
                run.Calendars.Count > 0 ? chrome.CalendarToolbar(run) : chrome.Toolbar(model),
                run.Titles is { } titles ? H2(Class("m-0 text-sm font-semibold"), Attr("data-demo-box-title", "1"), titles.First) : Spread(),
                run.MySchedule is { } my ? MyBox(demo, my) : run.Calendars.Count > 0 ? Calendars(demo, run, chrome) : Box(demo, run, chrome),
                run.Second is { } second ? Second(demo, run, second) : Spread(),
                run.Notes is { } notes
                    ? P(Id("demo-notes"), Class("m-0 min-h-5 text-sm text-muted-foreground"), Attr("role", "status"), Attr("aria-live", "polite"), Text(notes))
                    : Spread(),
                run.Results is { } results ? Results(run, results) : Spread(),
                run.Preview is { } preview ? new DemoPreviewBox(preview).Render() : Spread(),
                run.Log is { } log
                    ? El("pre", Id("demo-log"), Class("m-0 max-h-80 overflow-auto rounded-lg border border-border bg-muted/40 p-3 font-mono text-xs leading-relaxed whitespace-pre-wrap text-foreground"), Text(log))
                    : Spread()),
            run.Css is { } css ? El("style", Attr("data-demo-css", ""), Text(css)) : Spread(),
            chrome.Overlays(model),
            chrome.ShowsOwnPopup(demo)
                ? Each(() => run.Popup?.Invoke() is { } p ? new[] { p } : Array.Empty<DemoPopup>(), p => p, Popup)
                : Spread());
    }

    /// <summary>
    /// 0.9.0: a My schedule demo's screen (<see cref="DemoInstance.MySchedule"/>) in the timeline's place: a phone-sized frame
    /// on a desktop (the screen is made for a phone), the page's width on a phone.
    /// </summary>
    private static Node MyBox(FeatureDemo demo, Scheduling.MySchedule.MyScheduleModel my) =>
        Div(Class("flex justify-center rounded-xl border border-border bg-muted/30 p-0 sm:p-6"), Attr("data-demo-my-frame", ""),
            Div(Attr("data-demo-box", ""), Attr("data-demo-id", demo.Id),
                Class("bz-my-frame flex w-full min-w-0 flex-col overflow-hidden rounded-xl bg-background sm:max-w-[390px] sm:rounded-[2rem] sm:border-8 sm:border-foreground/85 sm:shadow-lg"),
                Style("height:" + demo.Height.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px"),
                new Scheduling.MySchedule.MyScheduleView(my).Render()));

    /// <summary>
    /// 0.9.0: a demo's answers (<see cref="DemoInstance.Results"/>: events found, free slots, facts, changes, tools) as a list of
    /// Blaizio rows; a row that picks something is a button (<c>data-result</c>, <c>aria-pressed</c> while picked), its tone a
    /// mark at its start.
    /// </summary>
    private static Node Results(DemoInstance run, Func<IReadOnlyList<DemoResult>> results) =>
        Section(Class("flex min-w-0 flex-col gap-2"), Attr("aria-labelledby", "demo-results-title"),
            H2(Id("demo-results-title"), Class("m-0 text-sm font-semibold"), Text(() => run.ResultsTitle?.Invoke() ?? "Results")),
            Ul(Id("demo-results"), Attr("data-demo-results", ""), Attr("aria-live", "polite"),
                Class("m-0 flex max-h-80 list-none flex-col gap-1.5 overflow-y-auto overscroll-contain p-0"),
                Each(results, r => r.Key + (r.Picked ? "*" : "") + r.Tone + r.Text + r.Detail, r => Li(Class("min-w-0"), ResultRow(r)))));

    private static Node ResultRow(DemoResult r)
    {
        var tone = r.Tone switch
        {
            "warn" => "border-s-amber-500",
            "ok" => "border-s-emerald-500",
            _ => "border-s-border",
        };
        var look = "flex w-full min-w-0 flex-wrap items-baseline gap-x-3 gap-y-0.5 rounded-lg border border-s-[3px] border-border px-3 py-2 text-start text-sm "
            + tone + (r.Picked ? " bg-accent text-accent-foreground border-primary/50" : " bg-card");
        Content[] body =
        [
            Span(Class("min-w-0 font-medium [overflow-wrap:anywhere]"), r.Text),
            r.Detail.Length > 0 ? Span(Class("min-w-0 text-xs text-muted-foreground [overflow-wrap:anywhere]"), r.Detail) : Spread(),
        ];
        return r.Pick is { } pick
            ? Button([Type("button"), Attr("data-result", r.Key), Attr("aria-pressed", r.Picked ? "true" : "false"), OnClick(pick),
                Class(look + " min-h-11 cursor-pointer transition-colors outline-none hover:border-primary/40 hover:bg-accent/60 focus-visible:ring-[3px] focus-visible:ring-ring/50 sm:min-h-9"),
                .. body])
            : Div([Attr("data-result", r.Key), Class(look), .. body]);
    }

    private static Node Box(FeatureDemo demo, DemoInstance run, SchedulerDemoChrome chrome)
    {
        if (!demo.HasTimeline)
        {
            // A card without a timeline of its own: its notes and log are below, its links in the controls.
            return Div(Attr("data-demo-box", ""), Attr("data-demo-id", demo.Id),
                Class(() => "flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed border-border bg-muted/30 px-6 py-10 text-center " + (run.BoxClass?.Invoke() ?? "")),
                Style(() => run.BoxStyle?.Invoke() ?? ""),
                P(Class("m-0 text-sm font-medium"), demo.Title),
                P(Class("m-0 max-w-md text-sm text-muted-foreground"), "This one is a page of its own: open it with the links above. The numbers below are from its benchmark."));
        }

        return Div(Attr("data-demo-box", ""), Attr("data-demo-id", demo.Id),
            Class(() => "flex flex-col overflow-hidden rounded-xl border border-border bg-background " + (run.BoxClass?.Invoke() ?? "")),
            Style(() => "height:" + BoxHeight(demo, run.Model).ToString(System.Globalization.CultureInfo.InvariantCulture) + "px;" + (run.BoxStyle?.Invoke() ?? "")),
            chrome.View(run.Model));
    }

    /// <summary>
    /// 0.8.0: a Calendar demo's calendars (one box each, side by side from md up; the first is <c>data-demo-box</c>, the others
    /// <c>data-demo-cal1</c>, <c>data-demo-cal2</c>), each with its heading when the demo gives them, and the timeline beside them
    /// when it asks (<c>data-demo-box2</c>). The calendar toolbar above drives them all.
    /// </summary>
    private static Node Calendars(FeatureDemo demo, DemoInstance run, SchedulerDemoChrome chrome)
    {
        var height = demo.Height.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var boxes = new List<Content>
        {
            Class(run.CalendarWithTimeline ? "grid gap-3 lg:grid-cols-2" : run.Calendars.Count > 1 ? "grid gap-3 md:grid-cols-3" : "grid gap-3"),
            Attr("data-demo-calendars", run.Calendars.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        };
        for (var i = 0; i < run.Calendars.Count; i++)
        {
            var cal = run.Calendars[i];
            var n = i;
            boxes.Add(Div(Class("flex min-w-0 flex-col gap-2"),
                run.CalendarTitles is { } t && n < t.Count ? H2(Class("m-0 text-sm font-semibold"), Attr("data-demo-cal-title", (n + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), t[n]) : Spread(),
                Div(
                    n == 0 ? Attr("data-demo-box", "") : Attr("data-demo-cal" + n.ToString(System.Globalization.CultureInfo.InvariantCulture), ""),
                    n == 0 ? Attr("data-demo-id", demo.Id) : Spread(),
                    Class(() => "bz-cal flex min-w-0 flex-col " + (run.BoxClass?.Invoke() ?? "")),
                    Style(() => "height:" + height + "px;" + (run.BoxStyle?.Invoke() ?? "")),
                    new CalendarView(cal).Render())));
        }

        if (run.CalendarWithTimeline)
        {
            boxes.Add(Div(Class("flex min-w-0 flex-col gap-2"),
                Div(Attr("data-demo-box2", ""),
                    Class("flex flex-col overflow-hidden rounded-xl border border-border bg-background"),
                    Style("height:" + height + "px"),
                    chrome.View(run.Model))));
        }

        return Div([.. boxes]);
    }

    /// <summary>
    /// 0.7.0 part 2: the demo's list of things to drag onto the timeline (<see cref="DemoInstance.Items"/>), each an item with
    /// <c>data-drag-key</c> inside <c>.g-items</c>, the selector the demo's <c>ExternalDrag.Make</c> listens on. The list
    /// scrolls sideways on a phone rather than widen the page; a long press on an item lifts it, a swipe scrolls.
    /// </summary>
    private static Node Items(DemoInstance run, Func<IReadOnlyList<DemoItem>> items) =>
        Section(Class("flex min-w-0 flex-col gap-2"), Attr("aria-labelledby", "demo-items-title"),
            H2(Id("demo-items-title"), Class("m-0 text-sm font-semibold"), run.ItemsTitle ?? "Items"),
            Ul(
                Class("g-items m-0 flex list-none gap-2 overflow-x-auto p-0 pb-1"),
                Attr("data-demo-items", ""),
                Attr("aria-label", run.ItemsTitle ?? "Items"),
                Each(items, i => i, i => Li(
                    Class("bz-scheduler-backlog-item flex shrink-0 cursor-grab flex-col gap-0.5 rounded-lg border border-border bg-card px-3 py-2 text-sm shadow-xs"),
                    Attr("data-drag-key", i.Key),
                    Attr("data-drag-label", i.Label),
                    Attr("tabindex", "0"),
                    Span(Class("font-medium"), i.Label),
                    i.Detail.Length > 0 ? Span(Class("text-xs text-muted-foreground"), i.Detail) : Spread()))));

    /// <summary>0.7.0 part 2: the demo's second timeline (<see cref="DemoInstance.Second"/>), bare, in a box of its own.</summary>
    private static Node Second(FeatureDemo demo, DemoInstance run, TimelineModel second) =>
        Div(Class("flex min-w-0 flex-col gap-3"),
            run.Titles is { } t ? H2(Class("m-0 text-sm font-semibold"), Attr("data-demo-box-title", "2"), t.Second) : Spread(),
            Div(Attr("data-demo-box2", ""),
                Class("flex flex-col overflow-hidden rounded-xl border border-border bg-background"),
                Style(() => "height:" + BoxHeight(demo, second).ToString(System.Globalization.CultureInfo.InvariantCulture) + "px"),
                new TimelineView(second).Render()));

    private static Node Steps(FeatureDemo demo, DemoInstance run)
    {
        var total = demo.Steps.Count;
        var items = new List<Content> { Class("m-0 flex list-none flex-col gap-2.5 p-0"), Attr("aria-label", "Things to try") };
        for (var i = 0; i < total; i++)
        {
            var n = i;
            var number = (n + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            items.Add(Li(
                Attr("data-step", number),
                Attr("data-done", () => run.IsDone(n) ? "true" : "false"),
                Class("flex items-start gap-3 text-sm"),
                Span(
                    Attr("aria-hidden", "true"),
                    Class(() => "mt-px flex size-5 shrink-0 items-center justify-center rounded-full border text-[0.7rem] font-semibold transition-colors " +
                        (run.IsDone(n) ? "border-primary bg-primary text-primary-foreground" : "border-border text-muted-foreground")),
                    Span(Attr("hidden", () => run.IsDone(n) ? null : ""), new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-3.5")] }),
                    Span(Attr("hidden", () => run.IsDone(n) ? "" : null), number)),
                // A step that names a key, a hover or a right-click has words for a finger too (DemoStep.Touch): the
                // stylesheet shows those under (hover: none) and (pointer: coarse).
                Span(Class(() => run.IsDone(n) ? "text-muted-foreground" : "text-foreground"),
                    demo.Steps[n].Touch is { } touch
                        ? Span(Class("contents"),
                            Span(Class("demo-step-pointer"), demo.Steps[n].Text),
                            Span(Class("demo-step-touch"), Attr("data-step-touch", ""), touch))
                        : Text(demo.Steps[n].Text),
                    Span(Class("sr-only"), Text(() => run.IsDone(n) ? " (done)" : "")))));
        }

        return new BzCard
        {
            Size = CardSize.Sm,
            Attributes = [Id("demo-steps")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzCardHeader
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzCardTitle { ChildContent = new Slot(() => "Try it") },
                        new BzCardAction
                        {
                            ChildContent = new Slot(() => Span(Id("demo-done"),
                                Class(() => "rounded-full px-2 py-0.5 text-xs font-medium " + (run.DoneCount == total ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground")),
                                Text(() => $"{run.DoneCount} of {total} done"))),
                        },
                    }),
                },
                new BzCardContent { ChildContent = new Slot(() => Ol([.. items])) },
            }),
        }.Render();
    }

    private static Node Controls(DemoInstance run) =>
        new BzCard
        {
            Size = CardSize.Sm,
            Attributes = [Id("demo-controls")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzCardHeader { ChildContent = new Slot(() => new BzCardTitle { ChildContent = new Slot(() => "Controls") }) },
                new BzCardContent
                {
                    ChildContent = new Slot(() => Div([Class("flex flex-wrap items-end gap-x-5 gap-y-3"), Attr("role", "group"), Attr("aria-label", "Controls"),
                        .. run.Controls.Select(c => (Content)SchedulerDemoControls.Render(c))])),
                },
            }),
        }.Render();

    /// <summary>A demo's own small menu or editor (its Popup), at the point it asks for; Escape or a click outside closes it.</summary>
    private static Node Popup(DemoPopup p)
    {
        Element? layer = null;
        SiteJs.FocusSoon("[data-demo-popup] input, [data-demo-popup] [role=menuitem]:not([disabled])");
        return layer = Div(
            Class("fixed inset-0 z-50"),
            OnClick(e =>
            {
                if (e.IsTarget(layer!))
                {
                    p.Close();
                }
            }),
            Div([
                Attr("data-demo-popup", ""),
                Attr("role", "menu"),
                Attr("aria-label", p.Title),
                Class("fixed flex w-64 flex-col gap-0.5 rounded-lg border border-border bg-popover p-1 text-popover-foreground shadow-md"),
                Style("left:min(" + Px(p.ClientX) + ", calc(100vw - 17rem));top:min(" + Px(p.ClientY) + ", calc(100vh - 14rem))"),
                OnKeyDown(e =>
                {
                    if (e.Key == "Escape")
                    {
                        p.Close();
                        SiteJs.FocusSoon("[data-demo-box] .tl-viewport");
                    }
                }),
                Div(Class("px-2 py-1.5 text-xs font-medium text-muted-foreground"), p.Title),
                .. p.Items.Select(c => (Content)SchedulerDemoControls.Render(c, inMenu: true)),
            ]));
    }

    private static string Px(double v) => Math.Round(v).ToString(System.Globalization.CultureInfo.InvariantCulture) + "px";

    private static Node Code(FeatureDemo demo) =>
        Section(Class("mt-10 flex flex-col gap-3"), Attr("aria-labelledby", "demo-code-title"),
            H2(Id("demo-code-title"), Class("m-0 text-lg font-semibold tracking-tight"), "The code"),
            new BzCodeBlock
            {
                // It scrolls inside itself, both ways: a long line never widens the page.
                Attributes = [Id("demo-code"), Class("max-h-[36rem] max-w-full min-w-0 overflow-auto")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => demo.Id + ".cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = demo.Code, Language = "csharp" },
                }),
            }.Render());

    /// <summary>Every demo by group, the current one marked (from lg up).</summary>
    private static Node Rail(FeatureDemo current) =>
        Nav([Class("flex flex-col gap-5"), Attr("aria-label", "Scheduler demos"), Attr("data-demo-rail", ""),
            Link(SchedulerDemosPage.Href, Class("block rounded-md px-2 py-1 text-sm font-medium text-muted-foreground transition-colors hover:bg-accent/60 hover:text-foreground"), "All demos"),
            .. DemoCatalog.Groups.Select(group => (Content)Div(
                H3(Class("mb-1 px-2 text-xs font-semibold uppercase tracking-wide text-muted-foreground"), group),
                Ul([Class("flex flex-col"),
                    .. DemoCatalog.InGroup(group).Select(d => (Content)Li(
                        Link(SchedulerDemosPage.HrefOf(d),
                            Attr("data-demo", d.Id),
                            d == current ? Attr("aria-current", "page") : Spread(),
                            Class(d == current
                                ? "block rounded-md bg-accent px-2 py-1 text-sm font-medium text-accent-foreground"
                                : "block rounded-md px-2 py-1 text-sm text-muted-foreground transition-colors hover:bg-accent/60 hover:text-foreground"),
                            d.Title)))])))]);

    /// <summary>Below lg the rail is a select: every demo, by group.</summary>
    private static Node Picker(FeatureDemo current)
    {
        var value = new Signal<string?>(current.Id);
        return new BzSelect
        {
            Value = value,
            OnValueChange = v =>
            {
                if (v is not null && v != current.Id && DemoCatalog.Find(v) is { } d)
                {
                    Router.Current?.Navigate(SchedulerDemosPage.HrefOf(d));
                }
            },
            ChildContent = new Slot(() => new Content[]
            {
                new BzSelectTrigger { AriaLabel = "Go to a demo", Attributes = [Id("demo-picker"), Class("w-full")], ChildContent = new Slot(() => new BzSelectValue()) },
                new BzSelectContent
                {
                    ChildContent = new Slot(() => DemoCatalog.Groups.Select(g => (Content)new BzSelectGroup
                    {
                        ChildContent = new Slot(() =>
                        {
                            Content[] items =
                            [
                                new BzSelectLabel { ChildContent = new Slot(() => g) },
                                .. DemoCatalog.InGroup(g).Select(d => (Content)new BzSelectItem { Value = d.Id, ChildContent = new Slot(() => d.Title) }),
                            ];
                            return items;
                        }),
                    }).ToArray()),
                },
            }),
        }.Render();
    }

    private static Node StepButton(FeatureDemo? to, string label, Icon icon) =>
        to is null
            ? new BzButton { Variant = ButtonVariant.Ghost, Size = ButtonSize.IconSm, Disabled = true, Attributes = [Attr("aria-label", label)], ChildContent = new Slot(() => new BzIcon { Icon = icon }) }.Render()
            : new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerDemosPage.HrefOf(to), Attr("aria-label", label + ": " + to.Title), Attr("title", label + ": " + to.Title), Spread(p.Attributes),
                    new BzIcon { Icon = icon })),
            }.Render();

    private static Node Neighbour(FeatureDemo demo, string label, string id, bool alignEnd) =>
        Link(SchedulerDemosPage.HrefOf(demo), Id(id),
            Class("group flex flex-col gap-1 rounded-xl border border-border p-4 transition-colors hover:bg-accent/50 " + (alignEnd ? "sm:items-end sm:text-end" : "")),
            Span(Class("text-xs text-muted-foreground"), label + " · " + demo.Group),
            Span(Class("font-medium"), demo.Title),
            Span(Class("line-clamp-2 text-sm text-muted-foreground"), demo.Summary));
}


/// <summary>
/// 0.7.0 part 2: the box a demo draws its picture or its pages into (<see cref="DemoInstance.Preview"/>), once it is on the
/// page, again whenever a signal it read changes. It scrolls inside itself, so a wide picture never widens the page.
/// </summary>
internal sealed class DemoPreviewBox(Action<string> preview) : Component
{
    protected override Node Build()
    {
        OnMount(() => _ = new Effect(() => preview(DemoInstance.PreviewSelector)));
        return Div(Id(DemoInstance.PreviewSelector[1..]), Attr("data-demo-preview", ""), Attr("aria-label", "Preview"),
            Class("max-h-[32rem] max-w-full min-w-0 overflow-auto rounded-xl border border-border bg-muted/30 p-3"));
    }
}
