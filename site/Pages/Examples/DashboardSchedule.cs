using BlaizioNw;
using BlaizioNw.Scheduler;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The dashboard's schedule card: twenty crews and this week's jobs on the family's timeline, read-only,
/// with the scheduler toolbar's navigation and zoom only. Built after the page's first paint (a skeleton
/// stands in for it), so the overview opens as fast as before; "Open scheduler" goes to the full page.
/// </summary>
internal static class DashboardSchedule
{
    public static Node Build()
    {
        // After the first paint: the cards above it show first, then the timeline is scheduled and drawn. Not
        // when the app starts on this page: the prerendered page has the timeline already (the publish waited
        // for it), and a skeleton in the first render would replace it, and then be replaced in turn.
        var ready = new Signal<bool>(Program.Starting);
        if (!ready.Peek())
        {
            Timers.After(60, () => ready.Value = true);
        }

        return Div(Id("dashboard-schedule"), Class("flex min-w-0 flex-col"),
            Each<string, string>(() => ready.Value ? ["timeline"] : ["skeleton"], k => k, k => k == "timeline"
                ? Timeline()
                : Div(Class("flex h-[22rem] flex-col overflow-hidden rounded-lg border border-border/70"),
                    new BzSchedulerSkeleton { Rows = 8, Label = "Loading the schedule" }.Render())));
    }

    private static Node Timeline()
    {
        var today = TimelineModel.LocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)).AddHours(8);
        // Twenty crews and about a hundred jobs' steps over the week.
        var schedule = DemoProject.Create(20, 5, weeks: 3, seed: 7, start: monday);
        var chrome = new BzSchedulerChrome();
        var m = new TimelineModel(schedule, new TimelineOptions
        {
            ColourOf = e => e.Id % 4,
            Now = TimelineModel.LocalNow,
            ReadOnly = true,
            Density = TimelineDensity.Compact,
            Columns = [SchedulerColumns.Name("Crew", 170)],
            // Prerendered: the first screen's rows and bars in the HTML (the card's box is 22rem high), opened on today at
            // 08:00 rather than the start of the week's work.
            InitialViewport = new TimelineViewport(1280, 352) { Start = today.AddHours(8) },
        });
        var toolbar = chrome.Toolbar(m);
        toolbar.AriaLabel = "Schedule tools";
        toolbar.ShowFind = false;
        toolbar.ShowFilter = false;
        toolbar.ShowSelection = false;
        toolbar.ShowHistory = false;
        toolbar.ShowLevel = false;
        toolbar.ShowView = false;
        toolbar.Trailing = new Slot(() => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            RenderAs = new Slot<BzRenderProps>(p => Link("/scheduler", Spread(p.Attributes), Attr("data-dashboard", "open-scheduler"), "Open scheduler", new BzIcon { Icon = BzGlyphs.ArrowRight })),
        });
        return Div(Class("flex min-w-0 flex-col gap-3"),
            toolbar,
            Div(Class("flex h-[22rem] flex-col overflow-hidden rounded-lg border border-border/70"), chrome.View(m)));
    }
}
