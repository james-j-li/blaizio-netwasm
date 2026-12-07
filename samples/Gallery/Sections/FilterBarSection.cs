using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class FilterBarSection
{
    public const string Title = "Filter Bar";

    private sealed record Issue(string Key, string Title, string Status, string Owner);

    private static readonly Issue[] Issues =
    [
        new("ATL-101", "Sign-in fails on Safari", "Todo", "Ada"),
        new("ATL-102", "Dark mode for charts", "In progress", "Grace"),
        new("ATL-103", "Export to CSV", "Done", "Ada"),
        new("ATL-104", "Keyboard shortcuts sheet", "In progress", "Linus"),
    ];

    public static Node Build()
    {
        var filters = new Signal<IReadOnlyList<AppliedFilter>>(new[] { new AppliedFilter("status", "In progress") });
        var search = new Signal<string>("");

        bool Visible(Issue i)
        {
            var f = filters.Value;
            bool Pass(string field, string value) => !f.Any(x => x.Field == field) || f.Any(x => x.Field == field && x.Value == value);
            return Pass("status", i.Status) && Pass("owner", i.Owner) &&
                (search.Value.Length == 0 || i.Title.Contains(search.Value, StringComparison.OrdinalIgnoreCase));
        }

        return Div(Class("flex flex-col gap-3"),
            new BzFilterBar
            {
                Filters = filters,
                Search = search,
                SearchPlaceholder = "Search issues",
                Attributes = [Id("filter-bar")],
                Fields =
                [
                    new("status", "Status", ["Todo", "In progress", "Done"]),
                    new("owner", "Owner", ["Ada", "Grace", "Linus"]),
                ],
            },
            Ul(Id("filter-results"), Class("m-0 flex list-none flex-col divide-y divide-border/60 rounded-lg border border-border/70 p-0"),
                Each(() => Issues.Where(Visible).ToList(), i => i.Key, i => Li(Class("flex items-center gap-3 px-3 py-2 text-sm"),
                    Span(Class("w-16 font-mono text-xs text-muted-foreground"), i.Key),
                    Span(Class("flex-1"), i.Title),
                    Span(Class("text-xs text-muted-foreground"), i.Owner)))));
    }
}
