using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Ssr;

/// <summary>
/// The app, rendered on the server for each request and hydrated in the browser: a header with links and
/// the theme switch, then the routed page.
/// </summary>
public sealed class AppRoot : Component
{
    protected override Node Build()
    {
        // The theme is read on mount (in the browser), so the server and the first client render agree;
        // index.html's inline script applies the stored theme before first paint.
        ThemeService.Current.Follow();
        return Div(Class("mx-auto flex min-h-dvh max-w-5xl flex-col gap-6 p-6"),
            Header(Class("flex items-center gap-4 border-b pb-4"),
                Strong("BlaizioNw, server-rendered"),
                Nav(Class("flex gap-3 text-sm"), Attr("aria-label", "Main"),
                    Link("/", "Home"),
                    Link("/orders", "Orders"),
                    Link("/schedule", "Schedule")),
                Div(Class("ms-auto"), new BzThemeToggle())),
            Main(Routes(
                () => P("Not found."),
                Route("/", HomePage.Build),
                Route("/orders", OrdersPage.Build),
                Route("/schedule", SchedulePage.Build),
                Route("/schedule/csr", SchedulePage.Build))));
    }
}
