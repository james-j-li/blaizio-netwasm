using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using Scheduling.Demos;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /scheduler/demos: every feature demo of the scheduler (its Scheduling.Demos catalog), one section per
/// group and one card per demo. Each card opens the demo's own page (<see cref="SchedulerDemoPage"/>).
/// </summary>
public static class SchedulerDemosPage
{
    public const string Href = "/scheduler/demos";

    /// <summary>The page of one demo.</summary>
    public static string HrefOf(FeatureDemo demo) => Href + "/" + demo.Id;

    /// <summary>"editing", "rich-events": an id for a group's heading.</summary>
    public static string Slug(string group) => group.ToLowerInvariant().Replace(' ', '-');

    public static Node Build()
    {
        SiteJs.SetTitle("Scheduler demos - BlaizioNw");
        var all = DemoCatalog.All;
        return Main(Id("main"), Attr("data-demos-index", ""), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Breadcrumb(null),
            Div(Class("mb-10 flex max-w-3xl flex-col gap-3"),
                Div(new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => $"{all.Count} demos in {DemoCatalog.Groups.Count} groups") }),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Scheduler demos"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "Every feature of the scheduler on its own page: a small schedule where the feature is in plain sight, a few things to try that tick themselves, ",
                    "the switches that matter, and the C# that sets it up."),
                P(Class("m-0 text-muted-foreground"),
                    "Each one runs the live timeline with this site's chrome around it: the toolbar, the context menu, the editors and the toasts, in the site's theme. ",
                    "The ones about the raw hooks or theming show the bare timeline, so the feature stays in view."),
                Div(Class("flex flex-wrap gap-2 pt-1"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link("/scheduler", Spread(p.Attributes), "The full scheduler page")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerCalendarPage.Href, Id("demos-calendar-link"), Spread(p.Attributes), "The team calendar")),
                    }.Render(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(SchedulerEventDialogPage.Href, Id("demos-event-dialog-link"), Spread(p.Attributes), "The full event editor")),
                    }.Render(),
                    SchedulerAssistantPage.NewPages("demos"))),
            Div([Class("flex flex-col gap-12"), .. DemoCatalog.Groups.Select(g => (Content)Group(g))]));
    }

    /// <summary>Scheduler › Demos (› the demo's title, when <paramref name="current"/> is given).</summary>
    public static Node Breadcrumb(string? current)
    {
        var chevron = new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5 shrink-0")] };
        var crumb = "relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5";
        return Nav(Class("mb-4 flex min-w-0 items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
            Link("/scheduler", Class(crumb), "Scheduler"),
            chevron.Render(),
            current is null
                ? Span(Class("text-foreground"), Attr("aria-current", "page"), "Demos")
                : Link(Href, Attr("data-demos-back", ""), Class(crumb), "Demos"),
            current is null ? Spread() : new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5 shrink-0")] }.Render(),
            current is null ? Spread() : Span(Class("truncate text-foreground"), Attr("aria-current", "page"), current));
    }

    /// <summary>Scheduler › Calendar, for /scheduler/calendar.</summary>
    public static Node CalendarBreadcrumb()
    {
        var crumb = "relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5";
        return Nav(Class("mb-4 flex min-w-0 items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
            Link("/scheduler", Class(crumb), "Scheduler"),
            new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5 shrink-0")] }.Render(),
            Span(Class("text-foreground"), Attr("aria-current", "page"), "Calendar"));
    }

    private static Node Group(string group)
    {
        var demos = DemoCatalog.InGroup(group);
        var slug = Slug(group);
        return Section(Attr("aria-labelledby", "group-" + slug), Attr("data-demo-group", slug), Class("flex flex-col gap-4"),
            Div(Class("flex flex-col gap-1"),
                H2(Id("group-" + slug), Class("m-0 flex items-baseline gap-2 text-xl font-semibold tracking-tight"),
                    group, Span(Class("text-sm font-normal text-muted-foreground"), demos.Count == 1 ? "1 demo" : $"{demos.Count} demos")),
                P(Class("m-0 max-w-3xl text-sm text-muted-foreground"), DemoCatalog.Description(group))),
            Div([Class("grid gap-3 sm:grid-cols-2 lg:grid-cols-3"), .. demos.Select(d => (Content)Card(d))]));
    }

    private static Node Card(FeatureDemo demo) =>
        Link(HrefOf(demo),
            Attr("data-demo-card", demo.Id),
            Class("group block rounded-xl outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"),
            new BzCard
            {
                Size = CardSize.Sm,
                Attributes = [Class("h-full transition-colors group-hover:border-primary/40 group-hover:bg-accent/40")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCardHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCardTitle { ChildContent = new Slot(() => demo.Title) },
                            new BzCardDescription { Attributes = [Class("line-clamp-3")], ChildContent = new Slot(() => demo.Summary) },
                        }),
                    },
                    new BzCardFooter
                    {
                        Attributes = [Class("mt-auto justify-between text-xs text-muted-foreground")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Span(demo.Steps.Count switch { 0 => "A card, no steps", 1 => "1 thing to try", var n => $"{n} things to try" }),
                            Span(Class("inline-flex items-center gap-1 font-medium text-foreground group-hover:text-primary"),
                                "Open", new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5")] }),
                        }),
                    },
                }),
            });
}
