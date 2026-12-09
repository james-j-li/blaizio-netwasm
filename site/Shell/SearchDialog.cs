using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>Ctrl/Cmd+K: every component in a command palette, grouped by category; Enter opens its page.</summary>
public sealed class SearchDialog(Signal<bool> open) : Component
{
    protected override Node Build() =>
        new BzCommandDialog
        {
            Open = open,
            Title = "Search components",
            Description = "Find a component by name or what it does.",
            ChildContent = new Slot(() => new Content[]
            {
                new BzCommandInput { Placeholder = "Search components..." },
                new BzCommandList
                {
                    ChildContent = new Slot(() =>
                    {
                        var parts = new List<Content> { new BzCommandEmpty { ChildContent = new Slot(() => "No component found.") } };
                        foreach (var category in Catalog.Categories)
                        {
                            var entries = Array.FindAll(Catalog.All, e => e.Category == category);
                            parts.Add(new BzCommandGroup
                            {
                                Heading = category,
                                ChildContent = new Slot(() => entries.Select(e => (Content)new BzCommandItem
                                {
                                    Value = e.Label,
                                    Keywords = e.Kit is null ? [e.Slug, e.Category, e.Blurb] : [e.Slug, e.Category, e.Blurb, e.Kit],
                                    OnSelect = _ => Go(e),
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        Span(e.Label),
                                        Span(Class("ms-auto truncate text-xs text-muted-foreground"), e.Blurb),
                                    }),
                                }).ToArray()),
                            });
                        }

                        return parts.ToArray();
                    }),
                },
            }),
        }.Render();

    private void Go(Entry entry)
    {
        open.Value = false;
        Router.Current?.Navigate(entry.Href);
    }
}
