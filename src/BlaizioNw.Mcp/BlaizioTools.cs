using System.ComponentModel;
using System.Text;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace BlaizioNw.Mcp;

/// <summary>
/// The tools a coding assistant calls. All are read-only and answer Markdown. Later, an app built with
/// BlaizioNw could expose its own components' actions as tools the same way (a separate server that runs
/// inside the app); this one only knows the library.
/// </summary>
[McpServerToolType]
internal sealed class BlaizioTools(DocStore docs)
{
    [McpServerTool(Name = "get_overview", Title = "BlaizioNw overview", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Start here. What BlaizioNw is (C# UI components for NetWasm.UI, compiled to WebAssembly, no Blazor or Razor), how its code is shaped, its packages, and the guides and component categories available.")]
    public string GetOverview()
    {
        var sb = new StringBuilder(docs.Overview).Append("\n\n## Guides (get_guide)\n\n");
        foreach (var g in docs.Guides)
        {
            sb.Append("- `").Append(g.Topic).Append("`: ").Append(g.Title).Append(g.Summary.Length > 0 ? ". " + g.Summary : "").Append('\n');
        }

        sb.Append("\n## Components (list_components, get_component)\n\n");
        foreach (var group in docs.Components.GroupBy(c => c.Category))
        {
            sb.Append("- ").Append(group.Key).Append(": ").Append(string.Join(", ", group.Select(c => c.Label))).Append('\n');
        }

        return sb.Append("\nOnly the parameters in the reference exist: read a component's page before using it.").ToString();
    }

    [McpServerTool(Name = "list_components", Title = "List BlaizioNw components", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Every BlaizioNw component page with its slug and a one-line description, by category. Pass a category (such as Forms, Overlays, AI) to narrow it.")]
    public string ListComponents(
        [Description("Optional category: Actions, Forms, Display, AI, Feedback, Layout, Navigation, Overlays, Utilities.")] string? category = null)
    {
        var pages = docs.Components.Where(c => string.IsNullOrWhiteSpace(category) || c.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (pages.Length == 0)
        {
            return $"No category \"{category}\". Categories: {string.Join(", ", docs.Components.Select(c => c.Category).Distinct())}.";
        }

        var sb = new StringBuilder();
        foreach (var group in pages.GroupBy(c => c.Category))
        {
            sb.Append("## ").Append(group.Key).Append("\n\n");
            foreach (var c in group)
            {
                sb.Append("- **").Append(c.Label).Append("** (`").Append(c.Slug).Append("`): ").Append(c.Blurb)
                    .Append(c.Types.Count > 0 ? " Types: " + string.Join(", ", c.Types.Take(8)) + (c.Types.Count > 8 ? ", ..." : "") : "").Append('\n');
            }

            sb.Append('\n');
        }

        return sb.Append("Read one with get_component.").ToString();
    }

    [McpServerTool(Name = "get_component", Title = "Get a BlaizioNw component", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("A component's full reference: every public type with its properties and defaults, and the complete source of its live demo, which compiles. Copy the composition from the demo. Accepts a slug (data-table), a label (Data Table) or a type name (BzDataTable, ChatSession).")]
    public string GetComponent(
        [Description("Slug, label or type name, such as \"dialog\", \"Prompt Input\" or \"BzSelect\".")] string name,
        [Description("\"all\" (default), \"api\" for the types only, or \"demo\" for the demo source only.")] string part = "all")
    {
        var page = docs.FindComponent(name);
        if (page is null)
        {
            var near = docs.Search(name, 5).Where(h => h.Kind == "component").Select(h => $"`{h.Id}`").ToArray();
            return $"No component \"{name}\"." + (near.Length > 0 ? " Closest: " + string.Join(", ", near) + "." : " Call list_components.");
        }

        var sections = page.Markdown.Split("\n## Demo source", 2);
        return part.Trim().ToLowerInvariant() switch
        {
            "api" => sections[0].TrimEnd(),
            "demo" => sections.Length > 1 ? "# " + page.Label + " demo source" + sections[1] : "This page has no demo.",
            _ => page.Markdown,
        };
    }

    [McpServerTool(Name = "search_docs", Title = "Search the BlaizioNw docs", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Searches the component reference and the guides by keywords (\"date range picker\", \"toast undo\", \"dark mode\", \"virtualized table\", \"stream model reply\"). Returns ranked pages with a matching line; open one with get_component or get_guide.")]
    public string SearchDocs(
        [Description("Words to look for.")] string query,
        [Description("Most results, 1 to 50. Defaults to 8.")] int limit = 8)
    {
        var hits = docs.Search(query, limit);
        if (hits.Count == 0)
        {
            return $"Nothing matches \"{query}\". Try fewer or other words, or call list_components.";
        }

        var sb = new StringBuilder();
        foreach (var h in hits)
        {
            sb.Append("- ").Append(h.Kind == "component" ? "component" : "guide").Append(" `").Append(h.Id).Append("` (").Append(h.Title).Append("): ").Append(h.Snippet).Append('\n');
        }

        return sb.ToString();
    }

    [McpServerTool(Name = "get_guide", Title = "Get a BlaizioNw guide", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("A how-to guide: app setup, the shape of component code, theming and dark mode, testing, the AI chat components, BzPlot and BzDataGrid, contributing. Call without a topic for the list.")]
    public string GetGuide(
        [Description("The guide's topic, such as \"app-setup\", \"components\", \"theming\", \"ai-components\". Empty for the list.")] string? topic = null)
    {
        var guide = string.IsNullOrWhiteSpace(topic) ? null : docs.FindGuide(topic);
        if (guide is not null)
        {
            return guide.Markdown;
        }

        var list = string.Join("\n", docs.Guides.Select(g => $"- `{g.Topic}`: {g.Title}"));
        return (string.IsNullOrWhiteSpace(topic) ? "" : $"No guide \"{topic}\".\n\n") + "Guides:\n\n" + list;
    }
}

/// <summary>The same content as resources, for clients that attach docs rather than call tools.</summary>
[McpServerResourceType]
internal sealed class BlaizioResources(DocStore docs)
{
    [McpServerResource(UriTemplate = "blaizio://overview", Name = "overview", Title = "BlaizioNw overview", MimeType = "text/markdown")]
    [Description("What BlaizioNw is, how its code is shaped, and its packages.")]
    public string Overview() => docs.Overview;

    [McpServerResource(UriTemplate = "blaizio://components/{slug}", Name = "component", Title = "BlaizioNw component page", MimeType = "text/markdown")]
    [Description("A component's API and live-demo source, by slug (list_components has them).")]
    public string Component(string slug) =>
        docs.FindComponent(slug)?.Markdown ?? throw new McpException($"No component \"{slug}\".");

    [McpServerResource(UriTemplate = "blaizio://guides/{topic}", Name = "guide", Title = "BlaizioNw guide", MimeType = "text/markdown")]
    [Description("A how-to guide by topic (get_guide lists them).")]
    public string Guide(string topic) =>
        docs.FindGuide(topic)?.Markdown ?? throw new McpException($"No guide \"{topic}\".");
}
