using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TableOfContentsSection
{
    public const string Title = "Table of contents";

    private static readonly string[] Sections = ["Overview", "Installation", "Configuration", "Usage", "Theming", "Accessibility"];

    // A scrollable "page" whose headings the tables list (gallery styles inline: not scanned for utilities).
    private static Node Doc() =>
        Div(
            Id("toc-doc"),
            Style("height:16rem;width:22rem;overflow-y:auto;border:1px solid var(--border);border-radius:.75rem;padding:0 1rem"),
            Spread(Sections.SelectMany((title, i) => new Content[]
            {
                H2(Style("font-size:1rem;font-weight:600;margin:1rem 0 .5rem"), title),
                i % 2 == 1 ? H3(Style("font-size:.875rem;font-weight:600;margin:.5rem 0"), title + " details") : Spread(),
                P(Style("font-size:.875rem;color:var(--muted-foreground);height:9rem"), "Section text for " + title.ToLowerInvariant() + "."),
            }).ToArray()));

    public static Node Build() =>
        Div(Style("display:flex;flex-wrap:wrap;gap:2.5rem;align-items:flex-start"),
            Doc(),
            new BzTableOfContents
            {
                ContentSelector = "#toc-doc",
                RootSelector = "#toc-doc",
                Variant = TocVariant.Rail,
                UpdateHash = false,
                Attributes = [Id("toc-rail")],
            },
            new BzTableOfContents
            {
                ContentSelector = "#toc-doc",
                RootSelector = "#toc-doc",
                Variant = TocVariant.Marks,
                UpdateHash = false,
                Attributes = [Id("toc-marks")],
            });
}
