using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Routing;
using Scheduling.Demos;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The site: a header on every page, then the routed page. The examples are whole apps with their
/// own shell, so they take the page without the site's header and footer; so do the grid and plot
/// benchmarks, as the pages they are compared with are bare too.
/// </summary>
public sealed class App : Component
{
    protected override Node Build()
    {
        ThemeService.Current.Follow();
        return Div(Class("flex min-h-dvh flex-col"),
            When(
                () => Router.Current?.PathName is { } path
                    && (path.StartsWith(DashboardExample.Base, StringComparison.OrdinalIgnoreCase) || path.StartsWith(ErpExample.Base, StringComparison.OrdinalIgnoreCase)),
                () => Div(Class("contents"), Routes(
                    NotFoundPage.Build,
                    Route(DashboardExample.Base + "/*", _ => DashboardExample.Build()),
                    Route(ErpExample.Base + "/*", _ => ErpExample.Build()))),
                () => Div(Class("contents"), When(
                    // The benchmarks' pages are bare: the grid's element count is its own, and the plot's
                    // first draw does not include painting the site's header and footer.
                    () => Router.Current?.PathName.StartsWith("/grid/bench/", StringComparison.OrdinalIgnoreCase) == true
                        || Router.Current?.PathName.StartsWith("/plot/bench/", StringComparison.OrdinalIgnoreCase) == true,
                    () => Div(Class("contents"), Routes(
                        NotFoundPage.Build,
                        Route("/grid/bench/{n}", p => GridBenchPage.Build(int.TryParse(p.Get("n"), out var n) ? n : 100_000)),
                        Route("/plot/bench/{n}", p => PlotBenchPage.Build(int.TryParse(p.Get("n"), out var n) ? n : 1_000_000)))),
                    () => Div(Class("contents"), Spread(Docs()))))));
    }

    private static Content[] Docs() =>
    [
        new SiteHeader(),
        Routes(
            NotFoundPage.Build,
            Route("/", LandingPage.Build),
            Route("/components", ComponentsIndexPage.Build),
            Route("/scheduler", SchedulerPage.Build),
            Route(SchedulerDataPage.Href, SchedulerDataPage.Build),
            Route(SchedulerCalendarPage.Href, SchedulerCalendarPage.Build),
            Route(SchedulerEventDialogPage.Href, SchedulerEventDialogPage.Build),
            Route(SchedulerAssistantPage.Href, SchedulerAssistantPage.Build),
            Route(SchedulerMyPage.Href, SchedulerMyPage.Build),
            Route(SchedulerShowcasePage.Href, SchedulerShowcasePage.Build),
            Route("/scheduler/demos", SchedulerDemosPage.Build),
            Route("/scheduler/demos/{id}", p => DemoCatalog.Find(p.Get("id")) is { } demo
                ? SchedulerDemoPage.Build(demo)
                : NotFoundPage.Build()),
            Route("/plot", PlotPage.Build),
            Route("/grid", GridPage.Build),
            Route("/components/{slug}", p => Catalog.Find(p.Get("slug")) is { } entry
                ? entry.Live is not null ? PawtracePage.Build(entry) : ComponentPage.Build(entry)
                : NotFoundPage.Build())),
        SiteFooter.Build(),
    ];
}
