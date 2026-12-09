using System.Text;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class RichTextEditorSection
{
    public const string Title = "Rich text editor";

    // The sample file: everything the editor round-trips (headings, marks, lists, tasks, a table,
    // code and a quote).
    internal const string SampleFile = """
        # Launch notes

        The **beta** opens on *Monday*. Read the [plan](https://example.com/plan) first, and keep `appsettings.json` handy.

        ## Before launch

        - [x] Freeze the API
        - [ ] Test on a real phone
        - [ ] Write the ~~press~~ blog post

        1. Back up the database
        2. Turn on the flag
        3. Watch the dashboard

        | Region | Owner | Ready |
        | :----- | :---- | ----: |
        | EU     | Ana   | Yes   |
        | US     | Raj   | No    |

        ```json
        { "Features": { "Beta": true } }
        ```

        > Roll back if errors pass 1%.

        ---

        Questions go to the team channel.
        """;

    private const string Draft = """
        Thanks for the quick turnaround on the launch plan. Here is what I suggest for next week.

        First, we test the beta on real phones before Monday, since most sign-ups come from mobile. Second, we keep the old flow behind a flag so we can switch back in minutes.

        If that works for you, I will send the checklist to the team today.
        """;

    // Layout through inline styles: the gallery's own classes are not in the library's stylesheet.
    private const string Column = "display:flex;flex-direction:column;gap:.75rem;width:100%;max-width:48rem;min-width:0";
    private const string Pre = "margin:0;max-height:12rem;overflow:auto;white-space:pre-wrap;word-break:break-word;border:1px solid var(--border);border-radius:.5rem;padding:.5rem .75rem;font-size:.75rem;background:var(--muted)";

    public static Node Build()
    {
        // Basic: uncontrolled, with the Markdown shown below as it changes.
        var basic = new Signal<string>("Write something. Try **bold**, `# ` for a heading or `- ` for a list.");

        // Files: load a .md, edit it, export it.
        var file = new Signal<string>("");
        var fileName = new Signal<string>("notes.md");

        // Read-only.
        var readOnly = new Signal<bool>(true);

        // AI draft: a scripted stream into the editor.
        var drafting = new Signal<bool>(false);
        BzRichTextEditor? aiEditor = null;
        CancellationTokenSource? run = null;

        async Task StreamDraft(CancellationToken ct)
        {
            drafting.Value = true;
            try
            {
                await Task.Delay(600, ct);
                for (var i = 0; i < Draft.Length; i += 5)
                {
                    aiEditor?.AppendText(Draft.Substring(i, Math.Min(5, Draft.Length - i)));
                    await Task.Delay(20, ct);
                }
            }
            catch (OperationCanceledException)
            {
            }

            aiEditor?.Flush();
            drafting.Value = false;
        }

        aiEditor = new BzRichTextEditor
        {
            AriaLabel = "Reply",
            Placeholder = "Write a reply, or let the assistant draft one…",
            MinHeight = "9rem",
            ModeSwitch = false,
            Tools = RichTextTools.Inline | RichTextTools.Lists | RichTextTools.History,
            Attributes = [Id("rte-ai")],
            ToolbarExtra = new Slot(() => new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Disabled = new Prop<bool>(() => drafting.Value),
                Attributes = [Id("rte-ai-draft"), Class("pointer-coarse:h-11")],
                OnClick = () =>
                {
                    run?.Cancel();
                    run = new CancellationTokenSource();
                    _ = StreamDraft(run.Token);
                },
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, "Draft" }),
            }),
        };

        return Div(Style("display:flex;flex-direction:column;gap:2rem;width:100%;max-width:48rem;min-width:0"),
            Div(Style(Column),
                new BzRichTextEditor
                {
                    Markdown = basic,
                    AriaLabel = "Notes",
                    Placeholder = "Start typing…",
                    Attributes = [Id("rte-basic")],
                },
                Div(Class("text-xs text-muted-foreground"), "Saved as Markdown:"),
                El("pre", Id("rte-basic-md"), Style(Pre), Text(() => basic.Value))),

            Div(Style(Column),
                Div(Style("display:flex;flex-wrap:wrap;gap:.5rem;align-items:center"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("rte-load"), Class("pointer-coarse:h-11")],
                        OnClick = () =>
                        {
                            fileName.Value = "launch-notes.md";
                            file.Value = SampleFile;
                        },
                        ChildContent = new Slot(() => "Load sample.md"),
                    },
                    new BzAttachmentDropzone
                    {
                        Multiple = false,
                        Accept = ".md,.markdown,text/markdown,text/plain",
                        AriaLabel = "Open a Markdown file",
                        Attributes = [Id("rte-open"), Style("padding:.5rem .75rem;min-height:2.75rem;display:flex;align-items:center;font-size:.875rem")],
                        OnFilesAccepted = files =>
                        {
                            if (files.Count == 0)
                            {
                                return;
                            }

                            var f = files[0];
                            _ = Load(f);
                        },
                        ChildContent = new Slot(() => "Open a .md file…"),
                    },
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        Attributes = [Class("pointer-coarse:h-11")],
                        RenderAs = new Slot<BzRenderProps>(p => A(
                            Id("rte-export"),
                            // Saved in the canonical form, whether or not it was edited.
                            Attr("href", () => "data:text/markdown;charset=utf-8," + Uri.EscapeDataString(BlaizioNw.Markdown.Normalize(file.Value))),
                            Attr("download", () => fileName.Value),
                            Spread(p.Attributes),
                            "Export .md")),
                    }),
                new BzRichTextEditor
                {
                    Markdown = file,
                    AriaLabel = "Document",
                    Placeholder = "Load sample.md or open a file.",
                    Tools = RichTextTools.All,
                    Attributes = [Id("rte-file")],
                },
                // The canonical form of the sample, for the end-to-end test to compare the export with.
                El("pre", Id("rte-sample-normalized"), Attr("hidden", ""), BlaizioNw.Markdown.Normalize(SampleFile))),

            Div(Style(Column),
                new BzRichTextEditor
                {
                    DefaultMarkdown = "## Split view\n\nEdit the **Markdown** on the left; the preview follows.\n\n- One\n- Two",
                    DefaultMode = RichTextMode.Split,
                    AriaLabel = "Split editor",
                    Attributes = [Id("rte-split")],
                }),

            Div(Style(Column),
                Label(Style("display:flex;gap:.5rem;align-items:center;font-size:.875rem"),
                    new BzSwitch { Checked = readOnly, AriaLabel = "Read only", Attributes = [Id("rte-readonly-toggle")] },
                    "Read only"),
                new BzRichTextEditor
                {
                    DefaultMarkdown = "### Terms\n\nThis text is **read only** until you flip the switch. Links still work: [example](https://example.com).",
                    ReadOnly = new Prop<bool>(() => readOnly.Value),
                    AriaLabel = "Terms",
                    MinHeight = "6rem",
                    Attributes = [Id("rte-readonly")],
                }),

            Div(Style(Column),
                aiEditor,
                Div(Id("rte-ai-status"), Style("min-height:1.5rem"),
                    When(() => drafting.Value, () => new BzThinking { Label = "Drafting a reply" }.Render()))));

        async Task Load(BzFile f)
        {
            var bytes = await f.ReadAllBytesAsync(1_000_000);
            fileName.Value = f.Name;
            file.Value = Encoding.UTF8.GetString(bytes);
        }
    }
}
