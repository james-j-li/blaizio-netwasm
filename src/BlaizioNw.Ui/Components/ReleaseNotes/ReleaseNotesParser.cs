// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BlaizioNw.Ui;

/// <summary>
/// Reads a changelog in the <see href="https://keepachangelog.com">Keep a Changelog</see> shape into
/// <see cref="ReleaseEntry"/> values, newest first as written:
/// <code>
/// ## [Unreleased]
/// ### Added
/// - ...
/// ## [1.2.0] - 2026-12-08
/// ## 1.1.0 - 2026-11-02 - The search release
/// [1.2.0]: https://github.com/o/r/releases/tag/v1.2.0
/// </code>
/// Everything before the first version heading (the title and the introduction) is skipped. A
/// section heading other than the six kinds is kept as a <see cref="ChangeKind.Changed"/> section
/// with its <see cref="ReleaseSection.Heading"/>. Headings inside code fences are text. The link
/// definitions at the end become each entry's <see cref="ReleaseEntry.Href"/>. Never throws.
/// </summary>
public static class ReleaseNotesParser
{
    public static IReadOnlyList<ReleaseEntry> Parse(string? changelog)
    {
        var entries = new List<Builder>();
        var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Builder? current = null;
        string? fence = null;

        foreach (var raw in (changelog ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = raw.TrimEnd();
            var trimmed = line.TrimStart();

            if (fence is not null)
            {
                if (trimmed.StartsWith(fence, StringComparison.Ordinal) && trimmed.Trim('`', '~').Length == 0)
                {
                    fence = null;
                }

                current?.Add(raw);
                continue;
            }

            if (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
            {
                fence = trimmed[..3];
                current?.Add(raw);
                continue;
            }

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                if (VersionHeading(line[3..]) is var (version, date, title))
                {
                    current = new Builder(version, date, title);
                    entries.Add(current);
                    continue;
                }
            }

            if (line.StartsWith("### ", StringComparison.Ordinal) && current is not null)
            {
                current.Section(line[4..].Trim());
                continue;
            }

            if (LinkDefinition(trimmed) is var (label, url))
            {
                links[label] = url;
                continue;
            }

            current?.Add(raw);
        }

        var result = new List<ReleaseEntry>(entries.Count);
        foreach (var b in entries)
        {
            links.TryGetValue(b.Version, out var href);
            result.Add(b.Build(href));
        }

        return result;
    }

    // "[1.2.0] - 2026-12-08 - Title", "1.2.0 (2026-12-08)", "[Unreleased]", "v1.2.0 - 2026-12-08 [YANKED]".
    // Null when the heading does not start with a version.
    private static (string Version, DateTime? Date, string? Title)? VersionHeading(string text)
    {
        var t = text.Trim();
        if (t.EndsWith("[YANKED]", StringComparison.OrdinalIgnoreCase))
        {
            t = t[..^8].TrimEnd();
        }

        string version;
        string rest;
        if (t.StartsWith('['))
        {
            var close = t.IndexOf(']');
            if (close < 2)
            {
                return null;
            }

            version = t[1..close].Trim();
            rest = t[(close + 1)..];
        }
        else
        {
            var end = 0;
            while (end < t.Length && !char.IsWhiteSpace(t[end]) && t[end] != '(')
            {
                end++;
            }

            version = t[..end];
            rest = t[end..];
        }

        var unreleased = string.Equals(version, "Unreleased", StringComparison.OrdinalIgnoreCase);
        var digits = version.TrimStart('v', 'V');
        if (!unreleased && (digits.Length == 0 || !char.IsDigit(digits[0])))
        {
            return null;
        }

        // Separators: " - ", " – ", " — ", ": ", parentheses round the date.
        static string Skip(string s) => s.TrimStart(' ', '\t', '-', '\u2013', '\u2014', ':', '(', ')');
        rest = Skip(rest);
        DateTime? date = null;
        if (rest.Length >= 10 && DateTime.TryParseExact(rest.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            date = d;
            rest = Skip(rest[10..]);
        }

        rest = rest.Trim();
        return (version, date, rest.Length > 0 ? rest : null);
    }

    // "[1.2.0]: https://..." at the end of the file.
    private static (string Label, string Url)? LinkDefinition(string line)
    {
        if (!line.StartsWith('['))
        {
            return null;
        }

        var close = line.IndexOf("]:", StringComparison.Ordinal);
        if (close < 2)
        {
            return null;
        }

        var url = line[(close + 2)..].Trim();
        var space = url.IndexOf(' ');
        if (space >= 0)
        {
            url = url[..space];
        }

        return url.Length == 0 ? null : (line[1..close].Trim(), url);
    }

    /// <summary>The kind a section heading names ("Added", "fixed", "Security fixes"...), or null.</summary>
    public static ChangeKind? KindOf(string heading)
    {
        var h = heading.Trim().ToLowerInvariant();
        if (h.StartsWith("add", StringComparison.Ordinal) || h.StartsWith("new", StringComparison.Ordinal) || h.StartsWith("feature", StringComparison.Ordinal))
        {
            return ChangeKind.Added;
        }

        if (h.StartsWith("change", StringComparison.Ordinal) || h.StartsWith("improve", StringComparison.Ordinal))
        {
            return ChangeKind.Changed;
        }

        if (h.StartsWith("fix", StringComparison.Ordinal) || h.StartsWith("bug", StringComparison.Ordinal))
        {
            return ChangeKind.Fixed;
        }

        if (h.StartsWith("remove", StringComparison.Ordinal))
        {
            return ChangeKind.Removed;
        }

        if (h.StartsWith("deprecat", StringComparison.Ordinal))
        {
            return ChangeKind.Deprecated;
        }

        if (h.StartsWith("security", StringComparison.Ordinal))
        {
            return ChangeKind.Security;
        }

        return null;
    }

    private sealed class Builder(string version, DateTime? date, string? title)
    {
        private readonly StringBuilder _summary = new();
        private readonly List<(ChangeKind Kind, string? Heading, StringBuilder Body)> _sections = new();

        public string Version { get; } = version;

        public void Section(string heading)
        {
            var kind = KindOf(heading);
            _sections.Add((kind ?? ChangeKind.Changed, kind is null ? heading : null, new StringBuilder()));
        }

        public void Add(string line)
        {
            var sb = _sections.Count > 0 ? _sections[^1].Body : _summary;
            sb.Append(line).Append('\n');
        }

        public ReleaseEntry Build(string? href)
        {
            var sections = new List<ReleaseSection>();
            foreach (var (kind, heading, body) in _sections)
            {
                var md = body.ToString().Trim('\n', ' ');
                if (md.Length > 0)
                {
                    sections.Add(new ReleaseSection(kind, md) { Heading = heading });
                }
            }

            var summary = _summary.ToString().Trim('\n', ' ');
            var unreleased = string.Equals(Version, "Unreleased", StringComparison.OrdinalIgnoreCase);
            return new ReleaseEntry(Version, date, title, sections, !unreleased && Version.Contains('-'), href)
            {
                Summary = summary.Length > 0 ? summary : null,
            };
        }
    }
}
