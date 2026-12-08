using BlaizioNw.Mcp;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace BlaizioNw.Tests;

public class McpServerTests
{
    private static readonly DocStore Docs = DocStore.Load(typeof(DocStore).Assembly);

    [Fact]
    public void Every_component_page_is_embedded()
    {
        var index = File.ReadAllText(Path.Combine(RepoRoot(), "plugins/blaizio/skills/blaizio-components/references/index.md"));
        var pages = System.Text.RegularExpressions.Regex.Matches(index, @"^- \*\*", System.Text.RegularExpressions.RegexOptions.Multiline).Count;
        Assert.Equal(pages, Docs.Components.Count);
        Assert.Contains(Docs.Components, c => c.Slug == "chat" && c.Category == "AI");
        Assert.Contains("BzChat", Docs.FindComponent("chat")!.Types);
    }

    [Theory]
    [InlineData("table", "table")]
    [InlineData("BzDataTable", "table")]
    [InlineData("Prompt Input", "prompt-input")]
    [InlineData("BzPromptInput", "prompt-input")]
    [InlineData("ChatSession", "chat")]
    [InlineData("BzDialog", "dialog")]
    public void Components_are_found_by_slug_label_or_type(string name, string slug) =>
        Assert.Equal(slug, Docs.FindComponent(name)?.Slug);

    [Fact]
    public void Guides_come_from_the_skills_and_docs()
    {
        Assert.NotNull(Docs.FindGuide("app-setup"));
        Assert.NotNull(Docs.FindGuide("theming"));
        Assert.NotNull(Docs.FindGuide("ai-components"));
        Assert.DoesNotContain("---", Docs.FindGuide("components")!.Markdown[..3]);
        Assert.StartsWith("# BlaizioNw", Docs.Overview);
    }

    [Fact]
    public void Search_ranks_the_named_component_first()
    {
        Assert.Contains(Docs.Search("date picker")[0].Id, new[] { "input-date", "calendar" });
        Assert.Equal("toast", Docs.Search("toast")[0].Id);
        Assert.Equal("prompt-input", Docs.Search("prompt input attachments")[0].Id);
        Assert.Empty(Docs.Search("  "));
    }

    // The real server over stdio, as a coding assistant runs it.
    [Fact]
    public async Task The_server_answers_over_stdio()
    {
        var dll = Path.Combine(AppContext.BaseDirectory, "BlaizioNw.Mcp.dll");
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "blaizio",
            Command = "dotnet",
            Arguments = [dll],
        });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);

        var tools = await client.ListToolsAsync(cancellationToken: timeout.Token);
        Assert.Equal(["get_component", "get_guide", "get_overview", "list_components", "search_docs"], tools.Select(t => t.Name).Order());

        var result = await client.CallToolAsync("get_component", new Dictionary<string, object?> { ["name"] = "BzChat", ["part"] = "api" }, cancellationToken: timeout.Token);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        Assert.Contains("### BzChat", text);
        Assert.DoesNotContain("## Demo source", text);

        var page = await client.ReadResourceAsync("blaizio://components/prompt-input", cancellationToken: timeout.Token);
        Assert.Contains("BzPromptInput", Assert.IsType<TextResourceContents>(Assert.Single(page.Contents)).Text);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BlaizioNw.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
