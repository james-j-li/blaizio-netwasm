using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class CodeBlockTests
{
    [Fact]
    public void A_diff_marks_lines_and_removed_lines_are_left_out_of_the_copy()
    {
        using var r = TestRenderer.Render(new BzCodeBlockContent { Code = " a\n-b\n+c\n", Diff = true });
        var lines = r.FindAll("[data-slot=code-block-line]");
        Assert.Equal(["default", "removed", "added"], lines.Select(l => l.GetAttribute("data-variant")));
        Assert.Equal(["a", "b", "c"], lines.Select(l => l.Text));
        Assert.True(lines[1].Find("[data-slot=code-block-line-content]").HasAttribute("data-bz-copy-skip"));
        Assert.True(lines[2].Find("[data-slot=code-block-line-content]").HasAttribute("data-bz-copy-line"));
    }

    [Fact]
    public void Growing_code_keeps_the_lines_that_did_not_change()
    {
        var code = new Signal<string?>("one\ntwo");
        using var r = TestRenderer.Render(new BzCodeBlockContent { Code = code, LineNumbers = true, StartLine = 5 });
        Assert.Equal("counter-reset: line 4", r.Find("pre").GetAttribute("style"));
        var first = r.FindAll("[data-slot=code-block-line]")[0];
        code.Value = "one\ntwo\nthree";
        var lines = r.FindAll("[data-slot=code-block-line]");
        Assert.Equal(3, lines.Count);
        Assert.Equal(first, lines[0]);
    }

    [Fact]
    public void Plain_code_is_one_text_node_and_an_empty_line_keeps_its_newline()
    {
        using (var r = TestRenderer.Render(new BzCodeBlockContent { Code = "a\nb" }))
            Assert.Equal("a\nb", r.Find("code").Text);
        using var r2 = TestRenderer.Render(new BzCodeBlockContent { Code = "a\n\nb", LineNumbers = true });
        Assert.Equal("\n", r2.FindAll("[data-slot=code-block-line]")[1].Text);
    }

    [Fact]
    public void Ansi_colours_become_theme_classes()
    {
        using var r = TestRenderer.Render(new BzCodeBlockContent { Code = "\u001b[1;31mFAIL\u001b[0m ok", Language = "ansi" });
        var span = r.Find("[data-slot=code-block-line-content] span");
        Assert.Equal("FAIL", span.Text);
        Assert.Contains("text-destructive", span.GetAttribute("class"));
        Assert.Contains("font-bold", span.GetAttribute("class"));
        Assert.Equal("FAIL ok", r.Find("[data-slot=code-block-line]").Text);
    }

    [Fact]
    public void The_wrap_button_toggles_the_blocks_wrapping_and_is_pressed_while_it_wraps()
    {
        var wrap = new Signal<bool>(false);
        using var r = TestRenderer.Render(new BzCodeBlock
        {
            Wrap = wrap,
            ChildContent = new Slot(() => new Content[]
            {
                new BzCodeBlockWrapButton { Attributes = [Id("w")] },
                new BzCodeBlockContent { Code = "x" },
            }),
        });
        Assert.Equal("false", r.Find("#w").GetAttribute("aria-pressed"));
        Assert.False(r.Find("pre").HasAttribute("data-wrap"));
        r.Click(r.Find("#w"));
        Assert.True(wrap.Value);
        Assert.Equal("true", r.Find("#w").GetAttribute("aria-pressed"));
        Assert.True(r.Find("pre").HasAttribute("data-wrap"));
    }

    [Fact]
    public void The_copy_button_copies_from_its_block_and_shows_and_announces_the_outcome()
    {
        var scripts = new FakeScripts();
        using var r = TestRenderer.Render(new BzCodeBlock
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzCodeBlockCopyButton { Attributes = [Id("c")] },
                new BzCodeBlockContent { Code = "x" },
            }),
        }, new Services().Add<IBzScripts>(scripts));
        var button = r.Find("#c");
        var source = r.Find("code").GetAttribute("data-bz-copy-source");
        Assert.Equal("[data-bz-copy-source=\"" + source + "\"]", button.GetAttribute("data-bz-copy-from"));
        Assert.Equal("Copy", button.GetAttribute("aria-label"));

        scripts.Find("clipboard.register").Callback("OnCopyResult", "[true]");
        Assert.Equal("copied", r.Find("#c").GetAttribute("data-copy-state"));
        Assert.Equal("Copied", r.Find("[role=status]").Text);
        Assert.Contains("M5 12l5 5l10 -10", r.Find("#c svg").Html); // the check glyph replaces the copy glyph
    }
}
