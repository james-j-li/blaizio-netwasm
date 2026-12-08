using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace BlaizioNw.Mcp;

/// <summary>One component page: its API and live-demo source, as Markdown.</summary>
internal sealed record ComponentPage(string Slug, string Label, string Blurb, string Category, string Markdown)
{
    /// <summary>The public types the page documents (the <c>### BzX</c> headings of its API section).</summary>
    public IReadOnlyList<string> Types { get; } = TypesOf(Markdown);

    private static string[] TypesOf(string markdown)
    {
        var api = markdown.Split("\n## Demo source", 2)[0];
        return Regex.Matches(api, @"^### (\w+)", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToArray();
    }
}

/// <summary>A guide: how-to text for apps (theming, app setup, testing, the AI components ...).</summary>
internal sealed record Guide(string Topic, string Title, string Summary, string Markdown);

/// <summary>A search result.</summary>
internal sealed record Hit(string Kind, string Id, string Title, string Snippet, double Score);

/// <summary>
/// The documentation this server serves, read from the assembly's embedded resources (the generated
/// component reference, the plugin's skills, docs/ and llms.txt; see the csproj).
/// </summary>
internal sealed class DocStore
{
    private DocStore(IReadOnlyList<ComponentPage> components, IReadOnlyList<Guide> guides, string overview)
    {
        Components = components;
        Guides = guides;
        Overview = overview;
    }

    public IReadOnlyList<ComponentPage> Components { get; }

    public IReadOnlyList<Guide> Guides { get; }

    /// <summary>What BlaizioNw is and the rules that matter (the site's llms.txt, without its link lists).</summary>
    public string Overview { get; }

    public static DocStore Load(Assembly? assembly = null)
    {
        assembly ??= typeof(DocStore).Assembly;
        string Read(string name)
        {
            using var stream = assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException("Missing resource " + name);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd().Replace("\r\n", "\n");
        }

        var names = assembly.GetManifestResourceNames();

        // index.md: "## Category" headings, then "- **Label** (`slug`): blurb" lines.
        var components = new List<ComponentPage>();
        var category = "";
        foreach (var line in Read("components/index.md").Split('\n'))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                category = line[3..].Trim();
                continue;
            }

            var m = Regex.Match(line, @"^- \*\*(.+?)\*\* \(`([^`]+)`\): (.*)$");
            var resource = m.Success ? "components/components/" + m.Groups[2].Value + ".md" : null;
            if (resource is not null && names.Contains(resource))
            {
                components.Add(new ComponentPage(m.Groups[2].Value, m.Groups[1].Value, m.Groups[3].Value.Trim(), category, Read(resource)));
            }
        }

        var guides = new List<Guide>();
        foreach (var name in names.Where(n => n.StartsWith("skills/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            // skills/blaizio-theming/SKILL.md: front matter (name, description), then the body.
            var text = Read(name);
            var topic = name.Split('/')[1].Replace("blaizio-", "", StringComparison.Ordinal);
            var description = Regex.Match(text, @"^description: (.+)$", RegexOptions.Multiline).Groups[1].Value.Trim();
            var body = Regex.Replace(text, @"\A---\n.*?\n---\n", "", RegexOptions.Singleline).TrimStart();
            guides.Add(new Guide(topic, Title(body, topic), description, body));
        }

        foreach (var name in names.Where(n => n.StartsWith("docs/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            var text = Read(name);
            var topic = Path.GetFileNameWithoutExtension(name);
            guides.Add(new Guide(topic, Title(text, topic), FirstParagraph(text), text));
        }

        var llms = Read("llms.txt");
        var overview = llms.Split("\n## Pages", 2)[0].TrimEnd();
        return new DocStore(components, guides, overview);
    }

    /// <summary>A component by slug, label or a type it documents (<c>chat</c>, <c>Chat</c>, <c>BzChat</c>, <c>ChatSession</c>).</summary>
    public ComponentPage? FindComponent(string name)
    {
        var key = name.Trim();
        return Components.FirstOrDefault(c => c.Slug.Equals(key, StringComparison.OrdinalIgnoreCase))
            ?? Components.FirstOrDefault(c => c.Label.Equals(key, StringComparison.OrdinalIgnoreCase))
            ?? Components.FirstOrDefault(c => c.Types.Contains(key, StringComparer.OrdinalIgnoreCase))
            ?? Components.FirstOrDefault(c => Slugify(c.Label) == Slugify(key.StartsWith("Bz", StringComparison.Ordinal) ? key[2..] : key));
    }

    public Guide? FindGuide(string topic) =>
        Guides.FirstOrDefault(g => g.Topic.Equals(topic.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Ranks components and guides by the query's words: names and headings weigh most, then the text.</summary>
    public IReadOnlyList<Hit> Search(string query, int limit = 8)
    {
        var terms = Regex.Matches(query.ToLowerInvariant(), @"[a-z0-9]+").Select(m => m.Value).Where(t => t.Length > 1).Distinct().ToArray();
        if (terms.Length == 0)
        {
            return [];
        }

        var hits = new List<Hit>();
        foreach (var c in Components)
        {
            var head = (c.Slug + " " + c.Label + " " + string.Join(' ', c.Types) + " " + c.Blurb).ToLowerInvariant();
            var score = Score(terms, head, c.Markdown);
            if (score > 0)
            {
                hits.Add(new Hit("component", c.Slug, c.Label, Snippet(c.Markdown, terms) ?? c.Blurb, score));
            }
        }

        foreach (var g in Guides)
        {
            var head = (g.Topic + " " + g.Title + " " + g.Summary).ToLowerInvariant();
            var score = Score(terms, head, g.Markdown) * 0.8;
            if (score > 0)
            {
                hits.Add(new Hit("guide", g.Topic, g.Title, Snippet(g.Markdown, terms) ?? g.Summary, score));
            }
        }

        return hits.OrderByDescending(h => h.Score).ThenBy(h => h.Id, StringComparer.Ordinal).Take(Math.Clamp(limit, 1, 50)).ToArray();
    }

    private static double Score(string[] terms, string head, string body)
    {
        var lower = body.ToLowerInvariant();
        double score = 0;
        var matched = 0;
        foreach (var t in terms)
        {
            var inHead = head.Contains(t, StringComparison.Ordinal);
            var count = Count(lower, t);
            if (inHead || count > 0)
            {
                matched++;
            }

            score += (inHead ? 10 : 0) + Math.Min(count, 20) * 0.5;
        }

        // Pages that match every word beat pages that match one word many times.
        return matched == 0 ? 0 : score * matched / terms.Length;
    }

    private static int Count(string text, string term)
    {
        var n = 0;
        for (var i = text.IndexOf(term, StringComparison.Ordinal); i >= 0; i = text.IndexOf(term, i + term.Length, StringComparison.Ordinal))
        {
            n++;
        }

        return n;
    }

    private static string? Snippet(string markdown, string[] terms)
    {
        var line = markdown.Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#') && !l.StartsWith("```", StringComparison.Ordinal))
            .Select(l => (Line: l, Hits: terms.Count(t => l.Contains(t, StringComparison.OrdinalIgnoreCase))))
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .Select(x => x.Line)
            .FirstOrDefault();
        return line is null ? null : line.Length > 220 ? line[..217] + "..." : line;
    }

    private static string Title(string markdown, string fallback) =>
        Regex.Match(markdown, @"^# (.+)$", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value.Trim() : fallback;

    private static string FirstParagraph(string markdown)
    {
        var para = markdown.Split("\n\n").Select(p => p.Trim()).FirstOrDefault(p => p.Length > 0 && !p.StartsWith('#') && !p.StartsWith('!') && !p.StartsWith('<')) ?? "";
        para = Regex.Replace(para, @"\s+", " ");
        return para.Length > 200 ? para[..197] + "..." : para;
    }

    private static string Slugify(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", "");
}
