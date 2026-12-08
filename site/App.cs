using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The site: a header on every page, then the routed page. The examples are whole apps with their
/// own shell, so they take the page without the site's header and footer; so does the grid benchmark.
/// </summary>
public sealed class App : Component
{
    protected override Node Build()
    {
        ThemeService.Current.Follow();
        return Div(Class("flex min-h-dvh flex-col"),
            When(
                () => Router.Current?.PathName.StartsWith(DashboardExample.Base, StringComparison.OrdinalIgnoreCase) == true,
                () => Div(Class("contents"), Routes(
                    NotFoundPage.Build,
                    Route(DashboardExample.Base + "/*", _ => DashboardExample.Build()))),
                () => Div(Class("contents"), When(
                    // The grid benchmark's page is bare, so its element count is the grid's own.
                    () => Router.Current?.PathName.StartsWith("/grid/bench/", StringComparison.OrdinalIgnoreCase) == true,
                    () => Div(Class("contents"), Routes(
                        NotFoundPage.Build,
                        Route("/grid/bench/{n}", p => GridBenchPage.Build(int.TryParse(p.Get("n"), out var n) ? n : 100_000)))),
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
            Route("/plot", PlotPage.Build),
            Route("/plot/bench/{n}", p => PlotBenchPage.Build(int.TryParse(p.Get("n"), out var n) ? n : 1_000_000)),
            Route("/grid", GridPage.Build),
            Route("/components/{slug}", p => Catalog.Find(p.Get("slug")) is { } entry
                ? ComponentPage.Build(entry)
                : NotFoundPage.Build())),
        SiteFooter.Build(),
    ];
}
