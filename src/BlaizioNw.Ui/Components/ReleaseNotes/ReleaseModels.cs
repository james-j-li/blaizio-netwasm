// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace BlaizioNw.Ui;

/// <summary>The kinds of change Keep a Changelog names.</summary>
public enum ChangeKind { Added, Changed, Fixed, Removed, Deprecated, Security }

/// <summary>
/// One group of changes in a release: its kind and its body as Markdown (usually a bullet list).
/// <see cref="Heading"/> is the heading as written when it is not one of the six kinds
/// ("Since 0.1.0-preview.1"); such a section counts as <see cref="ChangeKind.Changed"/>.
/// </summary>
public sealed record ReleaseSection(ChangeKind Kind, string Markdown)
{
    public string? Heading { get; init; }

    // Cached outside the record, so equality stays the record's own.
    private static readonly ConditionalWeakTable<ReleaseSection, string> PlainCache = new();

    /// <summary>The body as plain text, for search.</summary>
    internal string Plain => PlainCache.GetValue(this, s => BlaizioNw.Markdown.ToPlainText(s.Markdown));
}

/// <summary>
/// One release: its version (or "Unreleased"), date, an optional title, its sections, whether it is a
/// prerelease, and a link to it (a tag or a compare view).
/// </summary>
public sealed record ReleaseEntry(
    string Version,
    DateTime? Date,
    string? Title,
    IReadOnlyList<ReleaseSection> Sections,
    bool Prerelease = false,
    string? Href = null)
{
    /// <summary>Prose under the version heading, before the first section (Markdown).</summary>
    public string? Summary { get; init; }

    /// <summary>Whether this is the "Unreleased" entry at the top of a changelog.</summary>
    public bool IsUnreleased => string.Equals(Version, "Unreleased", StringComparison.OrdinalIgnoreCase);

    /// <summary>The anchor id of the entry: <c>v1-2-0</c>, <c>unreleased</c>.</summary>
    public string Anchor
    {
        get
        {
            if (IsUnreleased)
            {
                return "unreleased";
            }

            var sb = new StringBuilder("v");
            foreach (var c in Version.ToLowerInvariant())
            {
                sb.Append(char.IsLetterOrDigit(c) ? c : '-');
            }

            return sb.ToString();
        }
    }

    private static readonly ConditionalWeakTable<ReleaseEntry, string> PlainCache = new();

    internal string Plain => PlainCache.GetValue(this, e => e.Version + " " + e.Title + " " + BlaizioNw.Markdown.ToPlainText(e.Summary ?? ""));
}

/// <summary>Helpers for lists of releases: version order and "what is new since".</summary>
public static class ReleaseNotes
{
    /// <summary>
    /// Compares two versions the semantic-versioning way (1.10.0 after 1.9.0; 1.0.0-beta before
    /// 1.0.0; prerelease labels compared piece by piece). "Unreleased" comes after every version. A
    /// leading "v" is ignored.
    /// </summary>
    public static int CompareVersions(string? a, string? b)
    {
        static bool Unreleased(string? v) => string.Equals(v?.Trim(), "Unreleased", StringComparison.OrdinalIgnoreCase);

        if (Unreleased(a) || Unreleased(b))
        {
            return Unreleased(a).CompareTo(Unreleased(b));
        }

        var (coreA, preA) = Split(a);
        var (coreB, preB) = Split(b);
        for (var i = 0; i < Math.Max(coreA.Length, coreB.Length); i++)
        {
            var x = i < coreA.Length ? coreA[i] : 0;
            var y = i < coreB.Length ? coreB[i] : 0;
            if (x != y)
            {
                return x.CompareTo(y);
            }
        }

        // A prerelease comes before its release.
        if (preA is null || preB is null)
        {
            return (preA is null).CompareTo(preB is null);
        }

        var pa = preA.Split('.');
        var pb = preB.Split('.');
        for (var i = 0; i < Math.Min(pa.Length, pb.Length); i++)
        {
            var na = int.TryParse(pa[i], NumberStyles.None, CultureInfo.InvariantCulture, out var ia);
            var nb = int.TryParse(pb[i], NumberStyles.None, CultureInfo.InvariantCulture, out var ib);
            var c = na && nb ? ia.CompareTo(ib) : na ? -1 : nb ? 1 : string.CompareOrdinal(pa[i], pb[i]);
            if (c != 0)
            {
                return c;
            }
        }

        return pa.Length.CompareTo(pb.Length);
    }

    /// <summary>
    /// Whether <paramref name="entry"/> is newer than the version a person last saw. Nothing is new
    /// when <paramref name="latestSeen"/> is null (they have not seen any, so nothing is singled out);
    /// the Unreleased entry is never "new" (it is not out yet).
    /// </summary>
    public static bool IsNew(ReleaseEntry entry, string? latestSeen) =>
        latestSeen is not null && !entry.IsUnreleased && CompareVersions(entry.Version, latestSeen) > 0;

    /// <summary>The newest released entry (skipping Unreleased), or null.</summary>
    public static ReleaseEntry? Latest(IEnumerable<ReleaseEntry> entries)
    {
        ReleaseEntry? best = null;
        foreach (var e in entries)
        {
            if (!e.IsUnreleased && (best is null || CompareVersions(e.Version, best.Version) > 0))
            {
                best = e;
            }
        }

        return best;
    }

    /// <summary>
    /// The entries a filter and a search leave: with <paramref name="kind"/>, only entries with a
    /// section of that kind; with <paramref name="query"/>, only entries whose version, title, summary
    /// or a (kind-matching) section contains every word of it, ignoring case.
    /// </summary>
    public static IReadOnlyList<ReleaseEntry> Filter(IEnumerable<ReleaseEntry> entries, ChangeKind? kind, string? query)
    {
        var words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = new List<ReleaseEntry>();
        foreach (var e in entries)
        {
            var sections = new List<ReleaseSection>();
            foreach (var s in e.Sections)
            {
                if (kind is null || s.Kind == kind)
                {
                    sections.Add(s);
                }
            }

            if (kind is not null && sections.Count == 0)
            {
                continue;
            }

            if (words.Length > 0)
            {
                var all = true;
                foreach (var w in words)
                {
                    var found = e.Plain.Contains(w, StringComparison.OrdinalIgnoreCase);
                    foreach (var s in sections)
                    {
                        found = found || s.Plain.Contains(w, StringComparison.OrdinalIgnoreCase) || (s.Heading?.Contains(w, StringComparison.OrdinalIgnoreCase) ?? false);
                    }

                    if (!found)
                    {
                        all = false;
                        break;
                    }
                }

                if (!all)
                {
                    continue;
                }
            }

            list.Add(e);
        }

        return list;
    }

    private static (int[] Core, string? Pre) Split(string? version)
    {
        var v = (version ?? "").Trim();
        if (v.StartsWith('v') || v.StartsWith('V'))
        {
            v = v[1..];
        }

        var plus = v.IndexOf('+');
        if (plus >= 0)
        {
            v = v[..plus];
        }

        string? pre = null;
        var dash = v.IndexOf('-');
        if (dash >= 0)
        {
            pre = v[(dash + 1)..];
            v = v[..dash];
        }

        var parts = v.Split('.');
        var core = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out core[i]);
        }

        return (core, pre);
    }
}
