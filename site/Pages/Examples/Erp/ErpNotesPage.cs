using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>One note: its id and its Markdown, which the editor writes as you type.</summary>
internal sealed class ErpNote(string id, string markdown)
{
    public string Id { get; } = id;

    public Signal<string> Body { get; } = new(markdown);

    /// <summary>The first line of the note as plain text (tracked).</summary>
    public string Title()
    {
        var first = Body.Value.Split('\n').Select(l => l.Trim().TrimStart('#').Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
        return first.Length == 0 ? "Untitled" : Markdown.ToPlainText(first);
    }
}

/// <summary>
/// /examples/erp/notes and /notes/{id}: the finance team's notes, a list beside a <see cref="BzRichTextEditor"/>
/// whose value is Markdown. Edits are kept for the whole visit, so a note is as you left it after visiting
/// other pages; Export downloads it as a .md file. The toolbar's scripted assistant continues, shortens or
/// tabulates the note, with a thinking line while it writes.
/// </summary>
internal static class ErpNotesPage
{
    private static readonly Signal<IReadOnlyList<ErpNote>> Notes = new(
    [
        new("close-checklist",
            "# November close: open items\n\nThe close is due on **10 December**. Six of nine tasks are done; these are left.\n\n" +
            "- [ ] VAT reconciliation for September and October\n- [ ] Management reports for the board\n- [ ] Controller sign-off\n\n" +
            "Maja owns the VAT reconciliation. The reports wait for it, since the board pack shows VAT due."),
        new("board-pack",
            "# Board pack, December\n\nRevenue is ahead of last year and of budget. Gross margin holds at 42 percent. " +
            "The open question is overdue receivables, which grew by three days of sales in November.\n\n" +
            "## For the board\n\n- Approve the 2027 budget\n- Note the covenant headroom of NOK 4M\n- Agree the reminder policy for overdue accounts"),
        new("budget-meeting",
            "# Q1 budget meeting\n\nAttendees: Ingrid, Jonas, Maja, Kari.\n\nMarketing asks for an extra NOK 400k for the spring campaign. " +
            "Warehouse wants a second forklift. IT renews the ERP licence in February.\n\n- Marketing: decide by 15 January\n- Warehouse: get two quotes\n- IT: budget the licence at last year's price plus 4%"),
        new("supplier-terms",
            "# Supplier terms to renegotiate\n\nThree contracts run out on 31 December. Freight prices rise 3.5% from January. " +
            "Ask for 45-day terms instead of 30 in exchange for a volume commitment.\n\n- Arctic Freight: freight, NOK 2.1M a year\n- Nordic Packaging: boxes and pallets\n- Prime Energy: warehouse power"),
    ]);

    private static int _next = 1;

    /// <summary>Adds a note (the assistant's "Save to Notes") and returns its id.</summary>
    public static string Add(string markdown)
    {
        var id = "note-" + (_next++).ToString(System.Globalization.CultureInfo.InvariantCulture);
        Notes.Value = [new ErpNote(id, markdown), .. Notes.Peek()];
        return id;
    }

    public static Node Build() => Div(Class("contents"),
        Header("Notes",
            "The finance team's working notes: the close, the board pack, meetings and suppliers. Each note is Markdown, written in a rich " +
            "text editor: type # for a heading, - for a list or [ ] for a task, or switch to the Markdown source. Your edits stay while " +
            "you visit other pages, and Export saves the note as a .md file. The AI buttons in the toolbar are scripted: they write fixed " +
            "text to show how an assistant streams into the editor.",
            actions: new Slot(() => new BzButton
            {
                Size = ButtonSize.Sm,
                Attributes = [Id("erp-notes-new"), Class("pointer-coarse:h-11")],
                OnClick = () => BzNav.Go(ErpExample.P("notes/" + Add("# New note\n\n"))),
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, "New note" }),
            })),
        Routes(
            () => P(Class("m-0 text-sm text-muted-foreground"), "No such notes page."),
            Route("/", _ => Layout(null)),
            Route("/{id}", p => Layout(p.Get("id")))));

    // The list and the editor side by side; on a phone the list at /notes and the note at /notes/{id}.
    private static Node Layout(string? id)
    {
        var note = id is null ? Notes.Peek()[0] : Notes.Peek().FirstOrDefault(n => n.Id == id);
        if (note is null)
        {
            return Div(Class("flex flex-col gap-2"),
                P(Class("m-0 text-sm"), "There is no note " + id + "."),
                Link(ErpExample.P("notes"), Class("text-sm font-medium text-primary"), "All notes"));
        }

        return Div(Class("grid min-w-0 gap-4 lg:grid-cols-[18rem_minmax(0,1fr)]"),
            Div(Class(id is null ? "min-w-0" : "hidden min-w-0 lg:block"), List(id ?? note.Id)),
            Div(Class(id is null ? "hidden min-w-0 lg:block" : "min-w-0"), Editor(note, id is not null)));
    }

    private static Node List(string current) =>
        El("nav", Id("erp-notes-list"), Attr("aria-label", "Notes"), Class("flex min-w-0 flex-col gap-1 rounded-xl border border-border/70 bg-card p-2"),
            Each(() => Notes.Value, n => n.Id, n => Link(ErpExample.P("notes/" + n.Id),
                n.Id == current ? Attr("aria-current", "page") : Spread(),
                Attr("data-note", n.Id),
                Class(n.Id == current
                    ? "flex min-h-11 min-w-0 flex-col justify-center rounded-lg bg-muted px-3 py-2 text-sm font-medium"
                    : "flex min-h-11 min-w-0 flex-col justify-center rounded-lg px-3 py-2 text-sm hover:bg-muted/60"),
                Span(Class("truncate"), Text(n.Title)),
                Span(Class("truncate text-xs font-normal text-muted-foreground"), Text(() => Snippet(n.Body.Value))))));

    // The note's text after its title, for the list.
    private static string Snippet(string markdown)
    {
        var lines = markdown.Split('\n');
        var first = Array.FindIndex(lines, l => l.Trim().Length > 0);
        var plain = Markdown.ToPlainText(string.Join('\n', lines.Skip(first + 1))).Replace('\n', ' ').Trim();
        return plain.Length > 80 ? plain.Substring(0, 80) : plain;
    }

    private static Node Editor(ErpNote note, bool showBack)
    {
        var busy = new Signal<string?>(null);
        BzRichTextEditor? editor = null;
        CancellationTokenSource? run = null;
        OnCleanup(() => run?.Cancel());

        // Each action streams fixed text: appended to the note, or replacing it a line at a time.
        void Act(string label, Func<CancellationToken, Task> work)
        {
            run?.Cancel();
            var cts = run = new CancellationTokenSource();
            busy.Value = label;
            _ = ErpAi.Run(work, cts.Token, () =>
            {
                if (run == cts)
                {
                    busy.Value = null;
                }
            });
        }

        // Replaces the note as the text arrives, in pieces of a line or so.
        Task Replace(string text, CancellationToken ct)
        {
            var sofar = "";
            return ErpAi.Write(text, p => note.Body.Value = sofar += p, ct, size: 60);
        }

        Node Ai(string id, string label, string name, Icon icon, Action onClick) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            Disabled = new Prop<bool>(() => busy.Value is not null),
            Attributes = [Id(id), Attr("aria-label", name + " (scripted AI)"), Attr("title", name + " (scripted AI)"), Class("shrink-0 pointer-coarse:h-11")],
            OnClick = onClick,
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, label }),
        }.Render();

        editor = new BzRichTextEditor
        {
            Markdown = note.Body,
            AriaLabel = "Note",
            Placeholder = "Write the note…",
            Tools = RichTextTools.All,
            MinHeight = "20rem",
            Attributes = [Id("erp-note-editor")],
            ToolbarExtra = new Slot(() => Div(Class("flex items-center gap-1 border-s ps-1"),
                Ai("erp-note-continue", "Continue", "Continue writing", BzGlyphs.Sparkles, () => Act("Continuing the note", ct => ErpAi.Write(ErpAi.ContinueText, p => editor?.AppendText(p), ct))),
                Ai("erp-note-shorter", "Shorter", "Make it shorter", BzGlyphs.Minus, () => Act("Shortening the note", ct => Replace(ErpAi.Shorter(note.Body.Peek()), ct))),
                Ai("erp-note-table", "Table", "Turn into a table", BzGlyphs.TableIcon, () => Act("Making a table", ct => Replace(ErpAi.AsTable(note.Body.Peek()), ct))))),
        };

        return Div(Class("flex min-w-0 flex-col gap-3"),
            Div(Class("flex flex-wrap items-center gap-2"),
                showBack
                    ? Link(ErpExample.P("notes"), Id("erp-notes-back"), Class("inline-flex min-h-11 items-center gap-1 text-sm text-muted-foreground hover:text-foreground lg:hidden"),
                        new BzIcon { Icon = BzGlyphs.ArrowLeft }, "All notes")
                    : Spread(),
                H2(Class("m-0 min-w-0 flex-1 truncate text-base font-semibold"), Text(note.Title)),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Class("pointer-coarse:h-11")],
                    RenderAs = new Slot<BzRenderProps>(p => A(
                        Id("erp-note-export"),
                        Attr("href", () => "data:text/markdown;charset=utf-8," + Uri.EscapeDataString(Markdown.Normalize(note.Body.Value))),
                        Attr("download", note.Id + ".md"),
                        Spread(p.Attributes),
                        new BzIcon { Icon = BzGlyphs.File },
                        "Export .md")),
                }),
            Div(Class("min-h-6"), When(() => busy.Value is not null, () => new BzThinking { Label = new Prop<string>(() => (busy.Value ?? "") + " (scripted)"), Attributes = [Id("erp-note-thinking")] }.Render())),
            editor.Render(),
            Caption("The note is kept as Markdown, in the canonical form the editor writes, so an exported file diffs cleanly. " +
                "The AI buttons stream fixed text: Continue writing types at the caret or the end, the other two rewrite the note a line at a time."));
    }
}
