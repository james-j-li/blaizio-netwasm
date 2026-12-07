using BlaizioNw;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>The site: a header on every page, then the routed page.</summary>
public sealed class App : Component
{
    protected override Node Build()
    {
        ThemeService.Current.Follow();
        return Div(Class("flex min-h-dvh flex-col"),
            new SiteHeader(),
            Routes(
                NotFoundPage.Build,
                Route("/", LandingPage.Build),
                Route("/components", ComponentsIndexPage.Build),
                Route("/scheduler", SchedulerPage.Build),
                Route("/plot", PlotPage.Build),
                Route("/plot/bench/{n}", p => PlotBenchPage.Build(int.TryParse(p.Get("n"), out var n) ? n : 1_000_000)),
                Route("/components/{slug}", p => Catalog.Find(p.Get("slug")) is { } entry
                    ? ComponentPage.Build(entry)
                    : NotFoundPage.Build())),
            SiteFooter.Build());
    }
}
