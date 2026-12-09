using BlaizioNw;

namespace BlaizioNw.Tests;

/// <summary>Markdown as models and people write it, for the round-trip and truncation checks.</summary>
internal static class MarkdownCorpus
{
    public static readonly string[] All =
    [
        """
        Sure! Here's a quick summary of **what changed**:

        ## Overview

        The new `BzMarkdown` component renders *safe* Markdown. Key points:

        1. It never renders raw HTML.
        2. Links are checked against an allow-list.
        3. Tables scroll on their own:

           | Feature | Status |
           |:--------|:------:|
           | Tables  | ✅ |
           | Tasks   | ✅ |

        ### Example

        ```csharp
        var doc = Markdown.Parse(text);
        Console.WriteLine(Markdown.Write(doc));
        ```

        > **Note:** streaming text is safe at every length.

        - [x] Parser
        - [ ] Editor
          - [ ] Toolbar
          - [ ] Phones

        Learn more at https://example.com/docs or <mailto:team@example.com>.

        ---

        Hope that helps!
        """,
        "# Title\n\nPara with *em*, **strong**, ~~strike~~, `code`, [link](/x \"t\") and ![img](/i.png).\nSecond line  \nhard break.\n",
        "* a\n* b\n\n  continued\n\n1) one\n2) two\n10) ten\n",
        "- outer\n  1. inner\n  2. inner\n- outer\n\n> quote\n> > nested\n>\n> - list in quote\n",
        "Setext\n======\n\n    indented code\n\n~~~\nfenced ``` inside\n~~~\n",
        "<details>\n<summary>Raw</summary>\n</details>\n\n[ref]: https://example.com\n\nA [ref][] link and a <span>tag</span>.\n",
        "| a | b | c |\n|---|:-:|--:|\n| 1 | **2** | `3\\|4` |\n| x |\n",
        "Escapes: \\* \\_ \\` \\# \\[x\\] snake_case 2 * 3 a_b_ _a_b &amp; &copy; \\&amp;\n",
        "1. Step one\n\n   ```bash\n   npm install\n   ```\n\n2. Step two\n",
        "Text then\n# heading right after\n- list right after\n> quote right after\n",
        "**Bold with `code` and [link](https://x.com)** and *nested **strong** emphasis*\n",
        "Ends with an unclosed fence:\n\n```python\ndef f():\n    return 1\n",
    ];
}

public class MarkdownWriterTests
{
    [Theory]
    [InlineData("Title\n===", "# Title\n")]
    [InlineData("## Closed ##", "## Closed\n")]
    [InlineData("* a\n* b", "- a\n- b\n")]
    [InlineData("+ a", "- a\n")]
    [InlineData("1) a\n1) b", "1. a\n2. b\n")]
    [InlineData("3. a", "3. a\n")]
    [InlineData("_em_ __strong__", "*em* **strong**\n")]
    [InlineData("~strike~", "~~strike~~\n")]
    [InlineData("~~~js\nx\n~~~", "```js\nx\n```\n")]
    [InlineData("    code", "```\ncode\n```\n")]
    [InlineData("***", "---\n")]
    [InlineData("a  \nb", "a\\\nb\n")]
    [InlineData("|a|b|\n|-|:-:|\n|1|2|", "| a   | b   |\n| --- | :-: |\n| 1   | 2   |\n")]
    [InlineData("- [X] done", "- [x] done\n")]
    [InlineData("<https://x.com>", "<https://x.com>\n")]
    [InlineData("https://x.com", "<https://x.com>\n")]
    [InlineData("[a](<b c>)", "[a](<b c>)\n")]
    [InlineData("[a](/x 'single')", "[a](/x \"single\")\n")]
    [InlineData("\\* not a list", "\\* not a list\n")]
    [InlineData("\\# not a heading", "\\# not a heading\n")]
    [InlineData("1\\. not a list", "1\\. not a list\n")]
    [InlineData("a\n\n\n\nb", "a\n\nb\n")]
    [InlineData("> a\n> b", "> a\n> b\n")]
    [InlineData("- a\n\n- b", "- a\n\n- b\n")]
    [InlineData("- a\n* b", "- a\n\n* b\n")]
    [InlineData("``` a`b ```", "``a`b``\n")]
    [InlineData("", "")]
    public void Writes_the_canonical_form(string markdown, string expected) => Assert.Equal(expected, Markdown.Normalize(markdown));

    [Fact]
    public void Normalize_is_idempotent_over_the_corpus()
    {
        foreach (var source in MarkdownCorpus.All)
        {
            var once = Markdown.Normalize(source);
            Assert.Equal(once, Markdown.Normalize(once));
        }
    }

    [Fact]
    public void Writing_keeps_the_structure()
    {
        foreach (var source in MarkdownCorpus.All)
        {
            var doc = Markdown.Parse(source);
            var again = Markdown.Parse(Markdown.Write(doc));
            Assert.True(Markdown.StructurallyEqual(doc, again), source + "\n---\n" + Markdown.Write(doc) + "\n---\n" + MdJson.Write(doc) + "\n" + MdJson.Write(again));
        }
    }

    [Fact]
    public void Writing_keeps_the_structure_of_every_prefix()
    {
        foreach (var source in MarkdownCorpus.All)
        {
            for (var i = 0; i <= source.Length; i += 3)
            {
                var doc = Markdown.Parse(source[..i]);
                var written = Markdown.Write(doc);
                Assert.Equal(written, Markdown.Normalize(written));
            }
        }
    }

    [Fact]
    public void Text_that_would_mean_something_is_escaped()
    {
        // Nodes built by hand (as the editor's script sends them), not parsed.
        var doc = new MdDocument(
        [
            new MdParagraph([new MdText("# not heading\n- not list\n1. not list\n> not quote\n*stars* _under_ `tick` [br] <tag> &amp; a|b")]),
            new MdHeading(2, [new MdText("ends with #")]),
            new MdTable([MdAlign.None], [[new MdText("a|b")]], [[[new MdCode("x|y")]]]),
            new MdParagraph([new MdStrong([new MdText(" padded ")]), new MdText("next")]),
            new MdParagraph([new MdEmphasis([new MdText("em")]), new MdStrong([new MdEmphasis([new MdText("edge")])])]),
        ]);
        var written = Markdown.Write(doc);
        var back = Markdown.Parse(written);
        Assert.Equal("<p># not heading\n- not list\n1. not list\n> not quote\n*stars* _under_ `tick` [br] <tag> &amp; a|b</p>" +
            "<h2>ends with #</h2>" +
            "<table N><tr><th>a|b</th></tr><tr><td><code>x|y</code></td></tr></table>" +
            "<p><b>padded</b> next</p>" +
            "<p><i>em</i><b><i>edge</i></b></p>", MdView.Html(back));
    }

    [Fact]
    public void Lists_right_after_each_other_stay_apart()
    {
        var doc = new MdDocument(
        [
            new MdList(false, 1, true, [new MdListItem(null, [new MdParagraph([new MdText("a")])])]),
            new MdList(false, 1, true, [new MdListItem(null, [new MdParagraph([new MdText("b")])])]),
            new MdList(true, 1, true, [new MdListItem(null, [new MdParagraph([new MdText("c")])])]),
            new MdList(true, 1, true, [new MdListItem(null, [new MdParagraph([new MdText("d")])])]),
        ]);
        Assert.True(Markdown.StructurallyEqual(doc, Markdown.Parse(Markdown.Write(doc))));
    }
}
