using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

/// <summary>
/// Tabs that are links. With Selected (as here) they switch locally; without it each Href is a route
/// and the tab of the open page is marked.
/// </summary>
internal static class NavTabsSection
{
    public const string Title = "Nav Tabs";

    public static Node Build()
    {
        var underline = new Signal<string>("overview");
        var pill = new Signal<string>("all");
        return Div(Class("flex flex-col gap-6"),
            Div(Class("border-b border-border/70"),
                new BzNavTabs
                {
                    Selected = underline,
                    Attributes = [Id("navtabs-underline")],
                    Items = [new("Overview", "overview"), new("Deployments", "deployments", Count: "12"), new("Analytics", "analytics"), new("Settings", "settings")],
                }),
            new BzNavTabs
            {
                Variant = NavTabsVariant.Pill,
                Selected = pill,
                Attributes = [Id("navtabs-pill")],
                Items = [new("All issues", "all"), new("Active", "active"), new("Backlog", "backlog")],
            },
            new BzBreadcrumbTrail { Steps = [new("Acme"), new("Projects"), new("Atlas")] },
            P(Class("m-0 text-sm text-muted-foreground"), Text(() => $"{underline.Value} · {pill.Value}")));
    }
}
