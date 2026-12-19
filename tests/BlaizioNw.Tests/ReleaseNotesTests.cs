using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Tests;

public class ReleaseNotesTests
{
    private const string Sample = """
        # Changelog

        Intro text.

        ## [Unreleased]

        ### Added

        - Coming soon.

        ## [1.2.0] - 2026-12-01 - Faster search

        Search answers as you type.

        ### Added

        - Instant search.
        - Filters.

        ### Fixed

        - A crash.

        ```
        ### not a heading
        ```

        ## 1.1.0 (2026-11-02)

        ### Security

        - Escaped output.

        ### Since 1.0.0-rc.1

        - Odd heading.

        ## [1.0.0-rc.1] - 2026-10-01

        ### Removed

        - Old API.

        [Unreleased]: https://example.com/compare/v1.2.0...HEAD
        [1.2.0]: https://example.com/releases/v1.2.0
        """;

    [Fact]
    public void The_parser_reads_a_keep_a_changelog_file()
    {
        var entries = ReleaseNotesParser.Parse(Sample);

        Assert.Equal(["Unreleased", "1.2.0", "1.1.0", "1.0.0-rc.1"], entries.Select(e => e.Version));
        var unreleased = entries[0];
        Assert.True(unreleased.IsUnreleased);
        Assert.Null(unreleased.Date);
        Assert.Equal("https://example.com/compare/v1.2.0...HEAD", unreleased.Href);

        var e = entries[1];
        Assert.Equal(new DateTime(2026, 12, 1), e.Date);
        Assert.Equal("Faster search", e.Title);
        Assert.Equal("Search answers as you type.", e.Summary);
        Assert.Equal("https://example.com/releases/v1.2.0", e.Href);
        Assert.Equal([ChangeKind.Added, ChangeKind.Fixed], e.Sections.Select(s => s.Kind));
        Assert.Equal("- Instant search.\n- Filters.", e.Sections[0].Markdown);
        // A heading inside a code fence is text.
        Assert.Contains("### not a heading", e.Sections[1].Markdown);
        Assert.Equal("v1-2-0", e.Anchor);

        var older = entries[2];
        Assert.Equal(new DateTime(2026, 11, 2), older.Date);
        Assert.Null(older.Title);
        Assert.Null(older.Href);
        Assert.Equal(ChangeKind.Changed, older.Sections[1].Kind);
        Assert.Equal("Since 1.0.0-rc.1", older.Sections[1].Heading);

        Assert.True(entries[3].Prerelease);
        Assert.False(e.Prerelease);
    }

    [Fact]
    public void The_parser_reads_this_repository_s_changelog()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "../../../../../CHANGELOG.md");
        var entries = ReleaseNotesParser.Parse(File.ReadAllText(path));

        Assert.True(entries.Count >= 2);
        // [Unreleased] is empty right after a release (Publish moves its notes), so the sections are
        // looked for in any entry, not only the first.
        Assert.True(entries[0].IsUnreleased);
        Assert.Contains(entries, e => e.Sections.Any(s => s.Kind == ChangeKind.Added));
        var first = entries.Single(x => x.Version == "0.1.0");
        Assert.Equal(new DateTime(2026, 12, 8), first.Date);
        Assert.Equal("https://github.com/james-j-li/blaizio-netwasm/releases/tag/v0.1.0", first.Href);
        Assert.NotNull(first.Summary);
        Assert.All(entries, x => Assert.All(x.Sections, s => Assert.False(string.IsNullOrWhiteSpace(s.Markdown))));
    }

    [Fact]
    public void Parsing_never_throws()
    {
        Assert.Empty(ReleaseNotesParser.Parse(null));
        Assert.Empty(ReleaseNotesParser.Parse("## Not a version\n\n### Added\n- x"));
        Assert.Single(ReleaseNotesParser.Parse("## [1.0.0]\n### Added"));
        Assert.Single(ReleaseNotesParser.Parse("## v2.0.0 - 2026-13-45 - bad date"));
    }

    [Theory]
    [InlineData("1.10.0", "1.9.0", 1)]
    [InlineData("1.0.0", "1.0.0-rc.1", 1)]
    [InlineData("1.0.0-rc.2", "1.0.0-rc.10", -1)]
    [InlineData("1.0.0-alpha", "1.0.0-beta", -1)]
    [InlineData("v2.0.0", "2.0.0", 0)]
    [InlineData("Unreleased", "9.9.9", 1)]
    [InlineData("1.0", "1.0.0", 0)]
    public void Versions_compare_the_semver_way(string a, string b, int sign) =>
        Assert.Equal(sign, Math.Sign(ReleaseNotes.CompareVersions(a, b)));

    [Fact]
    public void Releases_after_the_last_seen_one_are_new()
    {
        var entries = ReleaseNotesParser.Parse(Sample);
        Assert.Equal(["1.2.0"], entries.Where(e => ReleaseNotes.IsNew(e, "1.1.0")).Select(e => e.Version));
        Assert.DoesNotContain(entries, e => ReleaseNotes.IsNew(e, null));
        Assert.Equal("1.2.0", ReleaseNotes.Latest(entries)!.Version);
    }

    [Fact]
    public void The_filter_keeps_entries_with_that_kind_and_the_search_matches_words()
    {
        var entries = ReleaseNotesParser.Parse(Sample);
        Assert.Equal(["1.2.0"], ReleaseNotes.Filter(entries, ChangeKind.Fixed, null).Select(e => e.Version));
        Assert.Equal(["Unreleased", "1.2.0"], ReleaseNotes.Filter(entries, ChangeKind.Added, null).Select(e => e.Version));
        Assert.Equal(["1.2.0"], ReleaseNotes.Filter(entries, null, "instant FILTERS").Select(e => e.Version));
        // A word only in a section of another kind does not match under a filter.
        Assert.Empty(ReleaseNotes.Filter(entries, ChangeKind.Fixed, "instant"));
        Assert.Equal(["1.2.0"], ReleaseNotes.Filter(entries, null, "faster").Select(e => e.Version));
        Assert.Equal(4, ReleaseNotes.Filter(entries, null, "  ").Count);
    }

    [Fact]
    public void The_component_filters_by_chip_marks_new_and_limits()
    {
        var filter = new Signal<ChangeKind?>(null);
        using var r = TestHost.Render(new BzReleaseNotes
        {
            Changelog = Sample,
            Filter = filter,
            LatestSeen = new Prop<string?>(() => "1.1.0"),
            Limit = 2,
        });

        Assert.Equal(["Unreleased", "1.2.0"], r.FindAll("[data-slot=release-note]").Select(a => a.GetAttribute("data-version")));
        Assert.Equal("true", r.Find("#v1-2-0").GetAttribute("data-new"));
        Assert.Null(r.Find("#unreleased").GetAttribute("data-new"));
        Assert.Single(r.FindAll("[data-slot=release-note-new]"));

        // Chips: All plus the kinds the releases use, in Keep a Changelog order.
        Assert.Equal(["all", "added", "changed", "fixed", "removed", "security"],
            r.FindAll("[data-slot=release-notes-chip]").Select(c => c.GetAttribute("data-kind")));
        Assert.Equal("true", r.Find("[data-slot=release-notes-chip][data-kind=all]").GetAttribute("aria-pressed"));

        r.Click(r.Find("[data-slot=release-notes-chip][data-kind=fixed]"));
        Assert.Equal(ChangeKind.Fixed, filter.Value);
        Assert.Equal(["1.2.0"], r.FindAll("[data-slot=release-note]").Select(a => a.GetAttribute("data-version")));
        Assert.Equal(["fixed"], r.FindAll("#v1-2-0 [data-slot=release-note-section]").Select(s => s.GetAttribute("data-kind")));
        Assert.Empty(r.FindAll("[data-slot=release-notes-more]"));

        filter.Value = null;
        Assert.Equal(2, r.FindAll("[data-slot=release-note]").Count);
        r.Click(r.Find("[data-slot=release-notes-more]"));
        Assert.Equal(4, r.FindAll("[data-slot=release-note]").Count);
    }

    [Fact]
    public void Whats_new_shows_a_dot_until_opened_and_reports_the_latest_version()
    {
        var seen = new Signal<string?>("1.1.0");
        var reported = new List<string>();
        using var r = TestHost.Render(new BzWhatsNew { Changelog = Sample, LatestSeen = seen, OnSeen = reported.Add });

        Assert.Single(r.FindAll("[data-slot=whats-new-dot]"));
        r.Click(r.Find("[data-slot=whats-new-trigger]"));

        Assert.Equal("1.2.0", seen.Value);
        Assert.Equal(["1.2.0"], reported);
        Assert.Empty(r.FindAll("[data-slot=whats-new-dot]"));
    }
}
