using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>
/// /examples/erp/whats-new: the release notes of "Northwind ERP", a made-up product, read from a changelog
/// in Keep a Changelog form with <see cref="BzReleaseNotes"/>; the top bar's gift button
/// (<see cref="BzWhatsNew"/>) shows the same notes in a sheet. Below, a scripted assistant drafts the next
/// release in an editor and <see cref="BzReleaseNote"/> previews it as it will look.
/// </summary>
internal static class ErpWhatsNewPage
{
    /// <summary>The newest release the person has seen this visit: older than the latest, so the dot shows.</summary>
    public static readonly Signal<string?> Seen = new("3.3.0");

    public const string Changelog = """
        # Northwind ERP changelog

        ## [Unreleased]

        ### Added

        - Consolidation across the three companies.

        ## [3.4.0] - 2026-12-01 - An assistant for the books

        A scripted assistant explains variances, drafts reminders and summarizes the close. Every action it takes asks first.

        ### Added

        - **Ask AI** in the top bar, and buttons on the P&L, Budget, Cash flow and Statistics pages that ask about what they show.
        - **Mail**: the finance inbox, with summaries and drafted replies.
        - **Notes** in Markdown, with export to a .md file.

        ### Changed

        - The month-end checklist shows who owns each task.

        ## [3.3.0] - 2026-11-03 - A million postings

        ### Added

        - The Statistics page analyses up to a million postings as you filter.
        - Charts beside the general ledger follow the rows in view.

        ### Fixed

        - Grouping the ledger by account keeps the sort.

        ## [3.2.1] - 2026-10-14

        ### Fixed

        - VAT on freight is 25% again on credit notes.
        - Phones no longer scroll sideways on the invoice page.

        ### Security

        - Sessions end after 12 hours without activity.

        ## [3.2.0] - 2026-09-22 - Budgets you can edit

        ### Added

        - Edit the budget in the grid; the variance and the chart follow.

        ### Deprecated

        - The CSV budget import; edit in the grid or paste instead.

        ## [3.1.0] - 2026-08-18

        ### Added

        - The 13-week cash forecast.

        ### Removed

        - The old PDF report designer.

        ## [3.0.0] - 2026-06-09 - A new look

        Northwind ERP is rebuilt on BlaizioNw: one shell, a sidebar on a computer and a bottom bar on a phone.

        ### Changed

        - Every page works on a 360 px phone.
        """;

    private const string DraftHeading = "## [3.5.0] - 2026-12-15 - Year-end\n\n";

    public static Node Build()
    {
        var draft = new Signal<string>("");
        var busy = new Signal<bool>(false);
        CancellationTokenSource? run = null;
        OnCleanup(() => run?.Cancel());

        void Draft()
        {
            run?.Cancel();
            var cts = run = new CancellationTokenSource();
            busy.Value = true;
            draft.Value = "";
            var text = "";
            // Into the editor's value, so the headings and lists arrive formatted (AppendText types plain text).
            _ = ErpAi.Run(ct => ErpAi.Write(ErpAi.ReleaseDraft, p => draft.Value = text += p, ct, firstDelay: 600), cts.Token, () =>
            {
                if (run == cts)
                {
                    busy.Value = false;
                }
            });
        }

        var editor = new BzRichTextEditor
        {
            Markdown = draft,
            AriaLabel = "Release notes draft",
            Placeholder = "Press Draft release notes, or write the release yourself: a sentence, then ### Added, ### Fixed…",
            MinHeight = "14rem",
            Attributes = [Id("erp-release-editor")],
            ToolbarExtra = new Slot(() => new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Disabled = new Prop<bool>(() => busy.Value),
                Attributes = [Id("erp-release-draft"), Class("shrink-0 pointer-coarse:h-11")],
                OnClick = Draft,
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, "Draft release notes" }),
            }),
        };

        return Div(Class("contents"),
            Header("What's new",
                "What changed in Northwind ERP, newest first, read from a changelog file written the Keep a Changelog way. Filter by kind of " +
                "change or search; the releases since your last visit carry a New mark. The gift in the top bar opens the same notes in a sheet, " +
                "with a dot while there is a release you have not seen. Northwind ERP is made up for this example."),
            Div(Class("grid min-w-0 gap-6 xl:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]"),
                Div(Id("erp-release-notes"), Class("min-w-0"),
                    new BzReleaseNotes
                    {
                        Changelog = Changelog,
                        LatestSeen = new Prop<string?>(() => Seen.Value),
                        Limit = 5,
                        HeadingLevel = 2,
                    }.Render()),
                Div(Class("flex min-w-0 flex-col gap-3"),
                    Intro("Draft the next release",
                        "A scripted assistant (no model) writes the body of 3.5.0 into the editor as a model would stream it. The preview " +
                        "under it parses the draft the way the notes above are parsed, so headings like ### Added become coloured sections."),
                    Div(Class("min-h-6"), When(() => busy.Value, () => new BzThinking { Label = "Drafting the release notes (scripted)", Attributes = [Id("erp-release-thinking")] }.Render())),
                    editor.Render(),
                    Div(Id("erp-release-preview"), Class("min-w-0 rounded-xl border border-border/70 bg-card p-4"),
                        Live(() => draft.Value, text => text.Trim().Length == 0
                            ? P(Class("m-0 text-sm text-muted-foreground"), "The preview of 3.5.0 appears here as the draft is written.")
                            : ReleaseNotesParser.Parse(DraftHeading + text).FirstOrDefault() is { } entry
                                ? new BzReleaseNote { Entry = entry, Layout = ReleaseNotesLayout.Cards, HeadingLevel = 3 }.Render()
                                : P(Class("m-0 text-sm text-muted-foreground"), "The draft could not be read as a release."))),
                    Caption("The version heading (3.5.0, 15 December, \"Year-end\") is added for the preview; the editor holds only the body, as " +
                        "Markdown. Edit it by hand and the preview follows a moment after you stop typing."))));
    }
}
