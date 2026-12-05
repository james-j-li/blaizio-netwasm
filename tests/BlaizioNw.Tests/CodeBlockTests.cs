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

    [Fact]
    public void A_language_is_highlighted_line_by_line_and_a_changed_line_is_tokenized_again()
    {
        var code = new Signal<string?>("var x = 1;\n// note");
        using var r = TestRenderer.Render(new BzCodeBlockContent { Code = code, Language = "cs" });
        Assert.Contains("bz-code-block-syntax", r.Find("pre").GetAttribute("class"));
        Assert.Equal(["var"], r.FindAll("[data-token=keyword]").Select(e => e.Text));
        Assert.Equal(["1"], r.FindAll("[data-token=number]").Select(e => e.Text));
        Assert.Equal(["// note"], r.FindAll("[data-token=comment]").Select(e => e.Text));
        var first = r.FindAll("[data-slot=code-block-line]")[0];

        code.Value = "var x = 1;\nreturn \"s\";";
        var lines = r.FindAll("[data-slot=code-block-line]");
        Assert.Equal(first, lines[0]);
        Assert.Empty(r.FindAll("[data-token=comment]"));
        Assert.Equal(["\"s\""], r.FindAll("[data-token=string]").Select(e => e.Text));
        Assert.Equal("return \"s\";", lines[1].Text);
    }

    [Fact]
    public void A_diff_is_highlighted_after_its_markers()
    {
        using var r = TestRenderer.Render(new BzCodeBlockContent { Code = "-var a = 1;\n+var b = 2;", Diff = true, Language = "csharp" });
        Assert.Equal(["var", "var"], r.FindAll("[data-token=keyword]").Select(e => e.Text));
        Assert.Equal(["removed", "added"], r.FindAll("[data-slot=code-block-line]").Select(l => l.GetAttribute("data-variant")));
    }

    [Fact]
    public void Ansi_and_unknown_languages_are_not_highlighted()
    {
        using (var r = TestRenderer.Render(new BzCodeBlockContent { Code = "var x = 1;", Language = "klingon" }))
        {
            Assert.Empty(r.FindAll("[data-token]"));
            Assert.Equal("klingon", r.Find("pre").GetAttribute("data-language"));
            Assert.DoesNotContain("bz-code-block-syntax", r.Find("pre").GetAttribute("class"));
        }

        using var a = TestRenderer.Render(new BzCodeBlockContent { Code = "var", Language = "ansi" });
        Assert.Empty(a.FindAll("[data-token]"));
    }

    [Fact]
    public void The_buttons_are_tooltip_triggers_unless_turned_off()
    {
        var scripts = new FakeScripts();
        using var r = TestRenderer.Render(new BzCodeBlock
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzCodeBlockCopyButton { Attributes = [Id("c")] },
                new BzCodeBlockWrapButton { Attributes = [Id("w")] },
                new BzCodeBlockCopyButton { Attributes = [Id("plain")], Tooltip = false },
                new BzCodeBlockContent { Code = "x" },
            }),
        }, new Services().Add<IBzScripts>(scripts));
        // The copy attributes pass through the trigger and stay on the button itself.
        Assert.True(r.Find("#c").HasAttribute("data-bz-tooltip-anchor"));
        Assert.Equal("code-block-copy-button", r.Find("#c").GetAttribute("data-slot"));
        Assert.NotNull(r.Find("#c").GetAttribute("data-bz-copy-from"));
        Assert.True(r.Find("#w").HasAttribute("data-bz-tooltip-anchor"));
        Assert.Equal("Wrap lines", r.Find("#w").GetAttribute("aria-label"));
        Assert.False(r.Find("#plain").HasAttribute("data-bz-tooltip-anchor"));
    }
}
