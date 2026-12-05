using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CodeBlockSection
{
    public const string Title = "CodeBlock";

    private const string Program = "using NetWasm.UI;\n\nBrowserApp.Start(new App(), \"#app\");\n";

    private const string Diff = " var total = 0;\n-total += price;\n+total += price * quantity;\n return total;\n";

    private const string Json = "{\n  \"name\": \"gallery\",\n  \"private\": true,\n  \"port\": 5173,\n  \"tags\": [\"ui\", null]\n}\n";

    private const string Ansi = "\u001b[1;32mPASS\u001b[0m  tests/Button.test.cs\n\u001b[31mFAIL\u001b[0m  tests/Dialog.test.cs\n\u001b[7;33m WARN \u001b[0m 2 skipped";

    public static Node Build()
    {
        var log = new Signal<string?>("Restoring packages...\n");
        var n = 0;
        return Div(Style("display:grid;gap:1rem;max-width:40rem"),
            new BzCodeBlock
            {
                Attributes = [Id("code-program")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "Program.cs") },
                            new BzCodeBlockActions
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzCodeBlockWrapButton { Attributes = [Id("code-wrap")] },
                                    new BzCodeBlockCopyButton { Attributes = [Id("code-copy")] },
                                }),
                            },
                        }),
                    },
                    new BzCodeBlockContent { Code = Program, LineNumbers = true, HighlightedLines = [3], Language = "csharp" },
                }),
            },
            new BzCodeBlock
            {
                Size = CodeBlockSize.Sm,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton { Attributes = [Id("code-copy-diff")] }) },
                    new BzCodeBlockContent { Code = Diff, Diff = true, Attributes = [Id("code-diff")] },
                }),
            },
            new BzCodeBlock
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader { ChildContent = new Slot(() => new BzCodeBlockTitle { ChildContent = new Slot(() => "package.json") }) },
                    new BzCodeBlockContent { Code = Json, Language = "json", Attributes = [Id("code-json")] },
                }),
            },
            new BzCodeBlock
            {
                Variant = CodeBlockVariant.Destructive,
                ChildContent = new Slot(() => new BzCodeBlockContent { Code = Ansi, Language = "ansi", Attributes = [Id("code-ansi")] }),
            },
            new BzCodeBlock
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockContent { Code = log, LineNumbers = true, Attributes = [Id("code-log"), Style("max-height:8rem")] },
                    new BzCodeBlockFooter
                    {
                        ChildContent = new Slot(() => new BzButton
                        {
                            Size = ButtonSize.Xs,
                            Variant = ButtonVariant.Ghost,
                            Attributes = [Id("code-append")],
                            OnClick = () => log.Value += "Built step " + (++n) + "\n",
                            ChildContent = new Slot(() => "Append a line"),
                        }),
                    },
                }),
            });
    }
}
