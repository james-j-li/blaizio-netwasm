using System.Text;
using BlaizioNw;

namespace BlaizioNw.Tests;

/// <summary>A compact HTML-like view of a syntax tree, for readable expectations.</summary>
internal static class MdView
{
    public static string Html(string markdown) => Html(Markdown.Parse(markdown));

    public static string Html(MdDocument doc)
    {
        var sb = new StringBuilder();
        Blocks(doc.Blocks, sb);
        return sb.ToString();
    }

    private static void Blocks(IReadOnlyList<MdBlock> blocks, StringBuilder sb)
    {
        foreach (var b in blocks)
        {
            switch (b)
            {
                case MdHeading h: sb.Append("<h").Append(h.Level).Append('>'); Inlines(h.Inlines, sb); sb.Append("</h").Append(h.Level).Append('>'); break;
                case MdParagraph p: sb.Append("<p>"); Inlines(p.Inlines, sb); sb.Append("</p>"); break;
                case MdCodeBlock c: sb.Append(c.Language is null ? "<pre>" : "<pre lang=" + c.Language + ">").Append(c.Text).Append("</pre>"); break;
                case MdQuote q: sb.Append("<blockquote>"); Blocks(q.Blocks, sb); sb.Append("</blockquote>"); break;
                case MdRule: sb.Append("<hr>"); break;
                case MdRaw r: sb.Append("<raw>").Append(r.Text).Append("</raw>"); break;
                case MdList l:
                    sb.Append(l.Ordered ? "<ol" + (l.Start != 1 ? " start=" + l.Start : "") : "<ul").Append(l.Tight ? "" : " loose").Append('>');
                    foreach (var item in l.Items)
                    {
                        sb.Append(item.Checked switch { true => "<li x>", false => "<li o>", _ => "<li>" });
                        Blocks(item.Blocks, sb);
                        sb.Append("</li>");
                    }

                    sb.Append(l.Ordered ? "</ol>" : "</ul>");
                    break;
                case MdTable t:
                    sb.Append("<table ").Append(string.Join(",", t.Aligns.Select(a => a.ToString()[0]))).Append("><tr>");
                    foreach (var cell in t.Header) { sb.Append("<th>"); Inlines(cell, sb); sb.Append("</th>"); }
                    sb.Append("</tr>");
                    foreach (var row in t.Rows)
                    {
                        sb.Append("<tr>");
                        foreach (var cell in row) { sb.Append("<td>"); Inlines(cell, sb); sb.Append("</td>"); }
                        sb.Append("</tr>");
                    }

                    sb.Append("</table>");
                    break;
            }
        }
    }

    private static void Inlines(IReadOnlyList<MdInline> inlines, StringBuilder sb)
    {
        foreach (var n in inlines)
        {
            switch (n)
            {
                case MdText t: sb.Append(t.Text); break;
                case MdStrong s: sb.Append("<b>"); Inlines(s.Inlines, sb); sb.Append("</b>"); break;
                case MdEmphasis e: sb.Append("<i>"); Inlines(e.Inlines, sb); sb.Append("</i>"); break;
                case MdStrike k: sb.Append("<s>"); Inlines(k.Inlines, sb); sb.Append("</s>"); break;
                case MdCode c: sb.Append("<code>").Append(c.Text).Append("</code>"); break;
                case MdBreak: sb.Append("<br>"); break;
                case MdImage i: sb.Append("<img ").Append(i.Src).Append(i.Title is null ? "" : " \"" + i.Title + "\"").Append(" alt=").Append(i.Alt).Append('>'); break;
                case MdLink l:
                    sb.Append("<a ").Append(l.Href).Append(l.Title is null ? "" : " \"" + l.Title + "\"").Append('>');
                    Inlines(l.Inlines, sb);
                    sb.Append("</a>");
                    break;
            }
        }
    }
}

public class MarkdownParserTests
{
    [Theory]
    // Headings
    [InlineData("# One", "<h1>One</h1>")]
    [InlineData("###### Six", "<h6>Six</h6>")]
    [InlineData("####### Seven", "<p>####### Seven</p>")]
    [InlineData("#NoSpace", "<p>#NoSpace</p>")]
    [InlineData("## Closed ##", "<h2>Closed</h2>")]
    [InlineData("# C#", "<h1>C#</h1>")]
    [InlineData("#", "<h1></h1>")]
    [InlineData("Title\n=====", "<h1>Title</h1>")]
    [InlineData("Title\n---", "<h2>Title</h2>")]
    [InlineData("Two\nlines\n===", "<h1>Two lines</h1>")]
    // Paragraphs and breaks
    [InlineData("a\nb", "<p>a\nb</p>")]
    [InlineData("a  \nb", "<p>a<br>b</p>")]
    [InlineData("a\\\nb", "<p>a<br>b</p>")]
    [InlineData("a\n\nb", "<p>a</p><p>b</p>")]
    [InlineData("   indented three", "<p>indented three</p>")]
    [InlineData("trailing  ", "<p>trailing</p>")]
    // Emphasis
    [InlineData("*em* and _em_", "<p><i>em</i> and <i>em</i></p>")]
    [InlineData("**strong** and __strong__", "<p><b>strong</b> and <b>strong</b></p>")]
    [InlineData("***both***", "<p><i><b>both</b></i></p>")]
    [InlineData("*a **b** c*", "<p><i>a <b>b</b> c</i></p>")]
    [InlineData("snake_case_name", "<p>snake_case_name</p>")]
    [InlineData("in*tra*word", "<p>in<i>tra</i>word</p>")]
    [InlineData("* not em*", "<ul><li><p>not em*</p></li></ul>")]
    [InlineData("a * b * c", "<p>a * b * c</p>")]
    [InlineData("**unclosed", "<p>**unclosed</p>")]
    [InlineData("~~gone~~ ~one~", "<p><s>gone</s> <s>one</s></p>")]
    [InlineData("~~~not strike~~~", "<pre lang=not></pre>")]
    // Code spans
    [InlineData("`code`", "<p><code>code</code></p>")]
    [InlineData("`` a`b ``", "<p><code>a`b</code></p>")]
    [InlineData("` `` `", "<p><code>``</code></p>")]
    [InlineData("`unclosed", "<p>`unclosed</p>")]
    [InlineData("`*not em*`", "<p><code>*not em*</code></p>")]
    // Escapes and entities
    [InlineData("\\*literal\\*", "<p>*literal*</p>")]
    [InlineData("\\a", "<p>\\a</p>")]
    [InlineData("&amp; &lt; &#65; &#x42; &bogus;", "<p>& < A B &bogus;</p>")]
    // Links and images
    [InlineData("[a](https://x.com)", "<p><a https://x.com>a</a></p>")]
    [InlineData("[a](https://x.com \"Title\")", "<p><a https://x.com \"Title\">a</a></p>")]
    [InlineData("[a](</my path>)", "<p><a /my path>a</a></p>")]
    [InlineData("[a](https://en.wikipedia.org/wiki/C_(language))", "<p><a https://en.wikipedia.org/wiki/C_(language)>a</a></p>")]
    [InlineData("[a **b**](/x)", "<p><a /x>a <b>b</b></a></p>")]
    [InlineData("[outer [inner](/i)](/o)", "<p>[outer <a /i>inner</a>](/o)</p>")]
    [InlineData("[no link]", "<p>[no link]</p>")]
    [InlineData("[ref][label]", "<p>[ref][label]</p>")]
    [InlineData("![alt *text*](/a.png \"T\")", "<p><img /a.png \"T\" alt=alt text></p>")]
    [InlineData("<https://x.com/a>", "<p><a https://x.com/a>https://x.com/a</a></p>")]
    [InlineData("<me@example.com>", "<p><a mailto:me@example.com>me@example.com</a></p>")]
    [InlineData("See https://x.com/a.", "<p>See <a https://x.com/a>https://x.com/a</a>.</p>")]
    [InlineData("(www.example.com/x)", "<p>(<a http://www.example.com/x>www.example.com/x</a>)</p>")]
    [InlineData("**https://x.com**", "<p><b><a https://x.com>https://x.com</a></b></p>")]
    [InlineData("a <span>b</span>", "<p>a <span>b</span></p>")]
    // Code blocks
    [InlineData("```\ncode\n```", "<pre>code</pre>")]
    [InlineData("```cs title\nvar x;\n```", "<pre lang=cs>var x;</pre>")]
    [InlineData("~~~\n```\n~~~", "<pre>```</pre>")]
    [InlineData("````\n```\n````", "<pre>```</pre>")]
    [InlineData("```\nunclosed", "<pre>unclosed</pre>")]
    [InlineData("  ```\n  a\n b\n  ```", "<pre>a\nb</pre>")]
    [InlineData("    indented\n    code", "<pre>indented\ncode</pre>")]
    [InlineData("    a\n\n    b\n", "<pre>a\n\nb</pre>")]
    [InlineData("text\n    not code", "<p>text\nnot code</p>")]
    [InlineData("```\n\tgo tab\n```", "<pre>\tgo tab</pre>")]
    // Rules
    [InlineData("---", "<hr>")]
    [InlineData("* * *", "<hr>")]
    [InlineData("___", "<hr>")]
    [InlineData("a\n\n---\n\nb", "<p>a</p><hr><p>b</p>")]
    // Quotes
    [InlineData("> q", "<blockquote><p>q</p></blockquote>")]
    [InlineData("> a\nlazy", "<blockquote><p>a\nlazy</p></blockquote>")]
    [InlineData("> a\n>\n> b", "<blockquote><p>a</p><p>b</p></blockquote>")]
    [InlineData("> > nested", "<blockquote><blockquote><p>nested</p></blockquote></blockquote>")]
    [InlineData("> # h\n> - x", "<blockquote><h1>h</h1><ul><li><p>x</p></li></ul></blockquote>")]
    // Lists
    [InlineData("- a\n- b", "<ul><li><p>a</p></li><li><p>b</p></li></ul>")]
    [InlineData("- a\n\n- b", "<ul loose><li><p>a</p></li><li><p>b</p></li></ul>")]
    [InlineData("* a\n+ b", "<ul><li><p>a</p></li></ul><ul><li><p>b</p></li></ul>")]
    [InlineData("1. a\n2. b", "<ol><li><p>a</p></li><li><p>b</p></li></ol>")]
    [InlineData("3) a", "<ol start=3><li><p>a</p></li></ol>")]
    [InlineData("- a\n  - b\n    - c", "<ul><li><p>a</p><ul><li><p>b</p><ul><li><p>c</p></li></ul></li></ul></li></ul>")]
    [InlineData("- a\n\n  more", "<ul loose><li><p>a</p><p>more</p></li></ul>")]
    [InlineData("- a\nlazy", "<ul><li><p>a\nlazy</p></li></ul>")]
    [InlineData("-\n  a", "<ul><li><p>a</p></li></ul>")]
    [InlineData("- \n- b", "<ul><li></li><li><p>b</p></li></ul>")]
    [InlineData("para\n2. not a list", "<p>para\n2. not a list</p>")]
    [InlineData("para\n1. a list", "<p>para</p><ol><li><p>a list</p></li></ol>")]
    [InlineData("- a\n- ```\n  code\n  ```", "<ul><li><p>a</p></li><li><pre>code</pre></li></ul>")]
    [InlineData("- [ ] todo\n- [x] done\n- [X] Done\n- [y] no", "<ul><li o><p>todo</p></li><li x><p>done</p></li><li x><p>Done</p></li><li><p>[y] no</p></li></ul>")]
    [InlineData("- [ ]", "<ul><li o></li></ul>")]
    [InlineData("1. [x] numbered task", "<ol><li x><p>numbered task</p></li></ol>")]
    [InlineData("-\tTab", "<ul><li><p>Tab</p></li></ul>")]
    // Tables
    [InlineData("| a | b |\n| - | - |\n| 1 | 2 |", "<table N,N><tr><th>a</th><th>b</th></tr><tr><td>1</td><td>2</td></tr></table>")]
    [InlineData("a | b\n:- | -:\n1 | 2", "<table L,R><tr><th>a</th><th>b</th></tr><tr><td>1</td><td>2</td></tr></table>")]
    [InlineData("| a |\n|:-:|\n| `x\\|y` |", "<table C><tr><th>a</th></tr><tr><td><code>x|y</code></td></tr></table>")]
    [InlineData("| a | b |\n|---|---|\n| 1 |\n| 1 | 2 | 3 |", "<table N,N><tr><th>a</th><th>b</th></tr><tr><td>1</td><td></td></tr><tr><td>1</td><td>2</td></tr></table>")]
    [InlineData("| a | b |\n|---|\n", "<p>| a | b |\n|---|</p>")]
    [InlineData("intro\n| a |\n|---|\n| 1 |", "<p>intro</p><table N><tr><th>a</th></tr><tr><td>1</td></tr></table>")]
    [InlineData("| a |\n|---|\n| 1 |\n\nafter", "<table N><tr><th>a</th></tr><tr><td>1</td></tr></table><p>after</p>")]
    [InlineData("| **b** | [l](/x) |\n|---|---|", "<table N,N><tr><th><b>b</b></th><th><a /x>l</a></th></tr></table>")]
    // Raw HTML and definitions are kept, shown literally
    [InlineData("<div>\n*x*\n</div>", "<raw><div>\n*x*\n</div></raw>")]
    [InlineData("<!-- note -->", "<raw><!-- note --></raw>")]
    [InlineData("[id]: https://x.com \"T\"\ntext", "<raw>[id]: https://x.com \"T\"</raw><p>text</p>")]
    [InlineData("text\n<div>", "<p>text\n<div></p>")]
    // Line endings and odd input
    [InlineData("a\r\nb\r\n\r\nc", "<p>a\nb</p><p>c</p>")]
    [InlineData("", "")]
    [InlineData("\n\n\n", "")]
    public void Parses(string markdown, string html) => Assert.Equal(html, MdView.Html(markdown));

    [Fact]
    public void A_cut_off_document_parses_at_every_length()
    {
        foreach (var source in MarkdownCorpus.All)
        {
            for (var i = 0; i <= source.Length; i++)
            {
                var doc = Markdown.Parse(source[..i]);
                _ = Markdown.Write(doc);
                _ = MdJson.Write(doc);
            }
        }
    }

    [Fact]
    public void Garbage_never_throws()
    {
        var random = new Random(7);
        const string alphabet = "*_~`[]()<>!#-+=|:\\& \n\t1.)xyz>";
        for (var n = 0; n < 2000; n++)
        {
            var chars = new char[random.Next(0, 60)];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = alphabet[random.Next(alphabet.Length)];
            }

            var text = new string(chars);
            var doc = Markdown.Parse(text);
            var written = Markdown.Write(doc);
            Assert.Equal(written, Markdown.Normalize(written));
        }
    }

    [Fact]
    public void Deep_nesting_and_long_runs_stay_fast()
    {
        var deep = string.Concat(Enumerable.Repeat("> ", 200)) + "x";
        Assert.NotEmpty(Markdown.Parse(deep).Blocks);
        var stars = new string('*', 5000) + "a" + new string('_', 5000);
        Assert.NotEmpty(Markdown.Parse(stars).Blocks);
        var brackets = string.Concat(Enumerable.Repeat("[a](", 2000));
        Assert.NotEmpty(Markdown.Parse(brackets).Blocks);
    }

    [Fact]
    public void Plain_text_drops_the_markup()
    {
        Assert.Equal("Title\n\nSome bold and code.\n\na\nb", Markdown.ToPlainText("# Title\n\nSome **bold** and `code`.\n\n- a\n- b"));
    }

    [Theory]
    [InlineData("https://x.com", true)]
    [InlineData("HTTP://x.com", true)]
    [InlineData("mailto:a@b.c", true)]
    [InlineData("tel:+44123", true)]
    [InlineData("/relative/path", true)]
    [InlineData("page.html", true)]
    [InlineData("#anchor", true)]
    [InlineData("?q=1", true)]
    [InlineData("//cdn.example.com/x", true)]
    [InlineData("", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("JavaScript:alert(1)", false)]
    [InlineData("java\tscript:alert(1)", false)]
    [InlineData(" javascript:alert(1)", false)]
    [InlineData("data:text/html,<b>x</b>", false)]
    [InlineData("vbscript:x", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("ftp://x.com", false)]
    [InlineData(null, false)]
    public void Url_allow_list(string? url, bool safe) => Assert.Equal(safe, MdUrl.IsSafe(url));

    [Fact]
    public void Json_round_trips_every_node()
    {
        foreach (var source in MarkdownCorpus.All)
        {
            var doc = Markdown.Parse(source);
            var json = MdJson.Write(doc);
            var back = MdJson.Read(json);
            Assert.Equal(json, MdJson.Write(back));
            Assert.True(Markdown.StructurallyEqual(doc, back));
        }
    }

    [Fact]
    public void Json_reading_is_tolerant()
    {
        Assert.Empty(MdJson.Read("not json").Blocks);
        Assert.Empty(MdJson.Read("").Blocks);
        var doc = MdJson.Read("[{\"t\":\"mystery\"},{\"t\":\"p\",\"c\":[\"a\",{\"t\":\"unknown\"},{\"t\":\"b\",\"c\":[\"b\"]}]}]");
        Assert.Equal("<p>a<b>b</b></p>", MdView.Html(doc));
    }
}
