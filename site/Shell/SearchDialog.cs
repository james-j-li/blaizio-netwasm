using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>Ctrl/Cmd+K: every component in a command palette, grouped by category; Enter opens its page (or, for Pawtrace's demos, the live demo in a new tab).</summary>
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
                                    ChildContent = new Slot(() => e.Live is { } live
                                        ? new Content[]
                                        {
                                            // A real link over the whole row: a click or a tap opens the live
                                            // demo in a new tab; Enter comes through OnSelect (Go).
                                            A(External.Attrs(live), Attr("data-component", e.Slug),
                                                Class("shrink-0 outline-none after:absolute after:inset-0 after:content-['']"),
                                                e.Label, Span(Class("sr-only"), " (" + External.NewTab + ")")),
                                            Span(Attr("data-kit", e.Kit ?? ""), Class("shrink-0 rounded border border-border px-1 py-px text-[0.625rem] font-medium tracking-wide text-muted-foreground"), e.Kit ?? ""),
                                            Span(Class("ms-auto truncate text-xs text-muted-foreground"), e.Blurb),
                                            new BzIcon { Icon = SiteIcons.ExternalLink, Attributes = [Class("size-3.5 text-muted-foreground"), Attr("data-external-icon", "")] },
                                        }
                                        : new Content[]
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
        if (entry.Live is { } live)
        {
            // A link out (Pawtrace's demos). A click on the row's link has opened the tab already; Enter has
            // not, so it opens here. The dialog closes after the click, so the link is still in the page
            // when the browser follows it.
            SiteJs.OpenExternal(live);
            _ = CloseSoon();
            return;
        }

        open.Value = false;
        Router.Current?.Navigate(entry.Href);
    }

    private async Task CloseSoon()
    {
        await Task.Delay(50);
        open.Value = false;
    }
}
