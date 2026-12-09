using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class MarkdownTests
{
    [Fact]
    public void Blocks_and_inlines_become_their_elements()
    {
        using var r = TestHost.Render(new BzMarkdown
        {
            Text = "# Title\n\nSome **bold**, *em*, ~~old~~, `code` and a [link](/docs).\n\n- one\n- two\n\n3. three\n\n> quoted\n\n---\n\n![Logo](/logo.png \"The logo\")",
        });
        Assert.Equal("Title", r.Find("h1").Text);
        Assert.Equal("bold", r.Find("p strong").Text);
        Assert.Equal("em", r.Find("p em").Text);
        Assert.Equal("old", r.Find("p del").Text);
        Assert.Equal("code", r.Find("p code").Text);
        Assert.Equal("/docs", r.Find("p a").GetAttribute("href"));
        Assert.Null(r.Find("p a").GetAttribute("target"));
        Assert.Equal(2, r.FindAll("ul li").Count);
        Assert.Equal("3", r.Find("ol").GetAttribute("start"));
        Assert.Equal("quoted", r.Find("blockquote p").Text);
        Assert.NotNull(r.Find("hr"));
        var img = r.Find("img");
        Assert.Equal("/logo.png", img.GetAttribute("src"));
        Assert.Equal("Logo", img.GetAttribute("alt"));
        Assert.Equal("The logo", img.GetAttribute("title"));
    }

    [Fact]
    public void A_table_scrolls_in_its_own_wrapper()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "| a | b |\n|:-|-:|\n| 1 | 2 |" });
        var wrapper = r.Find("[data-slot=markdown-table]");
        Assert.Contains("overflow-x-auto", wrapper.GetAttribute("class"));
        Assert.Equal("col", wrapper.Find("th").GetAttribute("scope"));
        var cells = wrapper.FindAll("td");
        Assert.Contains("text-start", cells[0].GetAttribute("class"));
        Assert.Contains("text-end", cells[1].GetAttribute("class"));
    }

    [Fact]
    public void Fenced_code_is_highlighted_with_its_language_and_a_copy_button()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "```csharp\nvar x = 1;\n```" });
        Assert.Equal("csharp", r.Find("[data-slot=code-block-title]").Text);
        Assert.Equal("csharp", r.Find("pre").GetAttribute("data-language"));
        Assert.NotNull(r.Find("pre [data-token=keyword]"));
        Assert.NotNull(r.Find("[data-slot=code-block-copy-button]"));
    }

    [Fact]
    public void Code_copy_can_be_turned_off()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "```\nplain\n```", CodeCopy = false });
        Assert.Empty(r.FindAll("[data-slot=code-block-copy-button]"));
        Assert.Equal("plain", r.Find("pre code").Text);
    }

    [Fact]
    public void Task_items_have_disabled_checkboxes()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "- [x] done\n- [ ] todo" });
        var boxes = r.FindAll("li input[type=checkbox]");
        Assert.Equal(2, boxes.Count);
        Assert.All(boxes, b => Assert.True(b.HasAttribute("disabled")));
        Assert.True(boxes[0].HasAttribute("checked"));
        Assert.False(boxes[1].HasAttribute("checked"));
    }

    [Fact]
    public void An_external_link_opens_in_a_new_tab_without_the_opener()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "[site](https://example.com)" });
        var a = r.Find("a");
        Assert.Equal("_blank", a.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", a.GetAttribute("rel"));
    }

    [Fact]
    public void An_unsafe_link_and_raw_html_show_as_text()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "[click](javascript:alert(1)) ![x](data:image/png;base64,AAA)\n\n<script>alert(1)</script>" });
        Assert.Empty(r.FindAll("a"));
        Assert.Empty(r.FindAll("img"));
        Assert.Empty(r.FindAll("script"));
        Assert.Equal("click", r.Find("[data-slot=markdown-unsafe-link]").Text);
        Assert.Equal("<script>alert(1)</script>", r.Find("[data-slot=markdown-raw]").Text);
    }

    [Fact]
    public void Link_content_renders_links_your_way()
    {
        using var r = TestHost.Render(new BzMarkdown
        {
            Text = "[Docs](/docs) [bad](javascript:x)",
            LinkContent = l => Html.Span(Html.Attr("data-route", l.Href), Html.Text(l.Href)),
        });
        Assert.Equal("/docs", r.Find("[data-route]").GetAttribute("data-route"));
        Assert.Single(r.FindAll("[data-route]"));
    }

    [Fact]
    public void While_streaming_it_is_busy_with_a_caret_and_only_the_last_block_renders_again()
    {
        var text = new Signal<string>("# Plan\n\nFirst para");
        var streaming = new Signal<bool>(true);
        using var r = TestHost.Render(new BzMarkdown { Text = text, Streaming = streaming });
        var root = r.Find("[data-slot=markdown]");
        Assert.Equal("true", root.GetAttribute("aria-busy"));
        Assert.NotNull(r.Find("p [data-slot=streaming-caret]"));
        var heading = r.Find("h1");

        text.Value = "# Plan\n\nFirst paragraph grows";
        Assert.Equal(heading, r.Find("h1"));
        Assert.Equal("First paragraph grows", r.Find("p").Text);

        text.Value += "\n\n- a list";
        Assert.Empty(r.FindAll("p [data-slot=streaming-caret]"));
        Assert.NotNull(r.Find("[data-slot=markdown-caret]"));

        streaming.Value = false;
        Assert.Null(r.Find("[data-slot=markdown]").GetAttribute("aria-busy"));
        Assert.Empty(r.FindAll("[data-slot=streaming-caret]"));
        Assert.Empty(r.FindAll("[data-slot=markdown-caret]"));
        Assert.Equal(heading, r.Find("h1"));
    }

    [Fact]
    public void An_unclosed_fence_while_streaming_shows_as_code()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "```js\nconst a", Streaming = true });
        Assert.Equal("js", r.Find("pre").GetAttribute("data-language"));
    }

    [Fact]
    public void The_small_size_is_published()
    {
        using var r = TestHost.Render(new BzMarkdown { Text = "x", Size = MarkdownSize.Sm });
        Assert.Equal("sm", r.Find("[data-slot=markdown]").GetAttribute("data-size"));
    }
}
