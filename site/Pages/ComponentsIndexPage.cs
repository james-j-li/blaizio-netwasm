using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>/components: every component as a card, filtered by a search and a category.</summary>
public static class ComponentsIndexPage
{
    public static Node Build()
    {
        SiteJs.SetTitle("Components - BlaizioNw");
        var query = new Signal<string>("");
        var category = new Signal<string?>(null);

        IReadOnlyList<Entry> Visible()
        {
            var q = query.Value.Trim();
            var c = category.Value;
            return Array.FindAll(Catalog.All, e =>
                (c is null || e.Category == c) &&
                (q.Length == 0 ||
                 e.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 e.Blurb.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex flex-col gap-3"),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Components"),
                P(Class("m-0 max-w-2xl text-lg text-muted-foreground"),
                    $"{Catalog.ComponentCount} accessible components, each with live demos and the C# that renders them, " +
                    "and links to the live demos of Pawtrace, the family's AI agent UI kit.")),
            Div(Class("mb-6 flex flex-col gap-4"),
                Div(Class("max-w-sm"),
                    new BzInputText
                    {
                        Value = query,
                        Type = "search",
                        Placeholder = "Filter components...",
                        Attributes = [Id("components-filter"), Attr("aria-label", "Filter components")],
                    }),
                Div([Class("flex flex-wrap gap-2"), Attr("role", "group"), Attr("aria-label", "Category"),
                    Chip(category, null, "All"),
                    .. Catalog.Categories.Select(c => (Content)Chip(category, c, c))])),
            P(Class("mb-4 text-sm text-muted-foreground"), Attr("role", "status"),
                Text(() => { var n = Visible().Count; return n == 1 ? "1 component" : $"{n} components"; })),
            Div(Id("components-grid"), Class("grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4"),
                Each(Visible, e => e.Slug, Card)));
    }

    private static Node Chip(Signal<string?> selected, string? value, string label) =>
        Button(Type("button"),
            Attr("data-category", value ?? "all"),
            Attr("aria-pressed", () => selected.Value == value ? "true" : "false"),
            Class(() => "h-8 cursor-pointer rounded-full border px-3 text-sm font-medium transition-colors " +
                (selected.Value == value
                    ? "border-primary bg-primary text-primary-foreground"
                    : "border-border bg-transparent text-muted-foreground hover:bg-accent hover:text-foreground")),
            On("click", () => selected.Value = value),
            label);

    private static Node Card(Entry e) =>
        e.Live is { } live ? ExternalCard(e, live) :
        Link(e.Href,
            Attr("data-component", e.Slug),
            Class(CardClass),
            Div(Class("flex items-center justify-between gap-2"),
                Span(Class("font-medium"), e.Label),
                Span(Class("text-xs text-muted-foreground"), e.Category)),
            P(Class("m-0 text-sm text-muted-foreground"), e.Blurb));

    private const string CardClass =
        "group flex flex-col gap-2 rounded-xl border border-border bg-card p-4 text-card-foreground transition-colors hover:border-primary/40 hover:bg-accent/40";

    // A demo on Pawtrace's own site: the card opens it in a new tab and says so.
    private static Node ExternalCard(Entry e, string live) =>
        A(External.Attrs(live),
            Attr("data-component", e.Slug),
            Class(CardClass),
            Div(Class("flex items-center justify-between gap-2"),
                Span(Class("font-medium"), e.Label),
                Span(Class("text-xs text-muted-foreground"), e.Category + " · from " + e.Kit)),
            P(Class("m-0 text-sm text-muted-foreground"), e.Blurb),
            Span(Class("mt-auto inline-flex items-center gap-1.5 text-xs font-medium text-muted-foreground group-hover:text-foreground"),
                "Live demo on " + e.Kit + "'s site", External.Marker()));
}
