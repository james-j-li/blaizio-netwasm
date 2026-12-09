using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MarkdownSection
{
    public const string Title = "Markdown";

    // What a model typically answers with: headings, a table, a task list, code and a link.
    internal const string Reply = """
        ## Release checklist

        Here is where **v2.4** stands. Two items are left, and one needs a *decision* from you.

        | Area      | Owner | Status        |
        | :-------- | :---- | ------------: |
        | Billing   | Ana   | Done          |
        | Search    | Raj   | In review     |
        | Mobile UI | Mei   | Needs testing |

        ### Next steps

        - [x] Freeze the API
        - [x] Write the migration guide
        - [ ] Test the mobile layout on a real phone
        - [ ] Decide on the ~~beta~~ preview flag

        Turn the flag on in `appsettings.json`:

        ```json
        { "Features": { "Preview": true } }
        ```

        > Ship on Thursday if the phone test passes.

        The full plan is in the [release notes](https://github.com/james-j-li/blaizio-netwasm/blob/claude/charming-dirac-nf3ecn/CHANGELOG.md).
        A link to `javascript:` is shown as text: [do not click](javascript:alert(1)).
        """;

    private const string Streamed = """
        ### Why streaming stays cheap

        Each block is keyed by its content, so as text arrives **only the last block** renders again:

        1. The reply grows by a few words.
        2. The parser runs over the text (a few microseconds).
        3. Unchanged blocks keep their DOM; the newest one is rebuilt.

        ```csharp
        new BzMarkdown { Text = new Prop<string>(() => reply.Value), Streaming = streaming };
        ```

        An unclosed `**bold` or fence never breaks the page while it streams.
        """;

    public static Node Build()
    {
        var text = new Signal<string>("");
        var streaming = new Signal<bool>(false);
        CancellationTokenSource? run = null;

        async Task Stream(CancellationToken ct)
        {
            text.Value = "";
            streaming.Value = true;
            try
            {
                // A few characters at a time, as a model streams tokens.
                for (var i = 0; i < Streamed.Length; i += 6)
                {
                    await Task.Delay(25, ct);
                    text.Value = Streamed[..Math.Min(Streamed.Length, i + 6)];
                }
            }
            catch (OperationCanceledException)
            {
            }

            streaming.Value = false;
        }

        // Layout through inline styles: the gallery's own classes are not in the library's stylesheet.
        const string Card = "border:1px solid var(--border);border-radius:.75rem;padding:1rem;background:var(--card);min-width:0";
        return Div(Style("display:flex;flex-direction:column;gap:1.5rem;width:100%;max-width:42rem;min-width:0"),
            Div(Attr("id", "markdown-reply"), Style(Card),
                new BzMarkdown { Text = Reply }),
            Div(Style("display:flex;flex-direction:column;gap:.75rem;min-width:0"),
                Div(Class("row"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("markdown-stream")],
                        OnClick = () =>
                        {
                            run?.Cancel();
                            run = new CancellationTokenSource();
                            _ = Stream(run.Token);
                        },
                        ChildContent = new Slot(() => "Stream a reply"),
                    },
                    Span(Class("text-xs text-muted-foreground"), Text(() => streaming.Value ? "Streaming…" : text.Value.Length > 0 ? "Done" : ""))),
                Div(Attr("id", "markdown-streamed"), Style(Card + ";min-height:6rem"),
                    new BzMarkdown
                    {
                        Size = MarkdownSize.Sm,
                        Text = new Prop<string>(() => text.Value),
                        Streaming = new Prop<bool>(() => streaming.Value),
                    })));
    }
}
