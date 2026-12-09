using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ReleaseNotesSection
{
    public const string Title = "Release notes";

    // A changelog in Keep a Changelog form, parsed by ReleaseNotesParser.
    internal const string Changelog = """
        # Changelog

        All notable changes to Acme Notes are documented here.

        ## [Unreleased]

        ### Added

        - Offline mode for the mobile app.

        ## [2.4.0] - 2026-12-01 - Faster search

        Search now answers as you type, even in large workspaces.

        ### Added

        - **Instant search**: results appear after the first letter.
        - Filter results by `author:` and `tag:`.

        ### Changed

        - The sidebar remembers which folders were open.

        ### Fixed

        - Pasting a table from a spreadsheet keeps its columns.

        ## [2.3.1] - 2026-11-14

        ### Fixed

        - Notes with very long titles no longer push the toolbar off screen on phones.
        - Exported PDFs include images again.

        ### Security

        - Links in shared notes open with `rel="noopener"`.

        ## [2.3.0] - 2026-10-30

        ### Added

        - Dark mode follows the system setting.

        ### Deprecated

        - The old `/api/v1/notes` endpoint; use `/api/v2/notes`.

        ## [2.2.0] - 2026-09-18

        ### Added

        - Task lists with due dates.

        ### Removed

        - The legacy Markdown importer.

        ## [2.2.0-beta.1] - 2026-09-02

        ### Added

        - A preview of task lists, for feedback.

        [Unreleased]: https://example.com/acme-notes/compare/v2.4.0...HEAD
        [2.4.0]: https://example.com/acme-notes/releases/v2.4.0
        [2.3.1]: https://example.com/acme-notes/releases/v2.3.1
        """;

    public static Node Build()
    {
        var entries = ReleaseNotesParser.Parse(Changelog);
        var filter = new Signal<ChangeKind?>(null);
        var seen = new Signal<string?>("2.3.0");

        // Layout through inline styles: the gallery's own classes are not in the library's stylesheet.
        const string Column = "display:flex;flex-direction:column;gap:1rem;width:100%;max-width:48rem;min-width:0";
        return Div(Style("display:flex;flex-direction:column;gap:2.5rem;width:100%;max-width:48rem;min-width:0"),
            Div(Style("display:flex;flex-wrap:wrap;gap:.75rem;align-items:center"),
                new BzWhatsNew
                {
                    Entries = entries,
                    LatestSeen = seen,
                    Variant = ButtonVariant.Outline,
                    Attributes = [Id("whats-new")],
                },
                Span(Id("whats-new-seen"), Class("text-xs text-muted-foreground"),
                    Text(() => seen.Value is null ? "Nothing seen yet" : "Last seen: " + seen.Value)),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("whats-new-reset"), Class("pointer-coarse:h-11")],
                    OnClick = () => seen.Value = "2.3.0",
                    ChildContent = new Slot(() => "Reset to 2.3.0"),
                }),

            Div(Style(Column),
                new BzReleaseNotes
                {
                    Entries = entries,
                    Filter = filter,
                    LatestSeen = new Prop<string?>(() => "2.3.0"),
                    Limit = 4,
                    Attributes = [Id("release-notes")],
                },
                Span(Id("release-notes-filter-state"), Class("text-xs text-muted-foreground"),
                    Text(() => "Showing: " + (filter.Value?.ToString() ?? "all changes")))),

            Div(Style(Column),
                new BzReleaseNotes
                {
                    Entries = entries,
                    Layout = ReleaseNotesLayout.Cards,
                    ShowUnreleased = false,
                    ShowSearch = false,
                    Limit = 2,
                    HeadingLevel = 4,
                    Attributes = [Id("release-notes-cards")],
                }));
    }
}
