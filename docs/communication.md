# Release notes and "What's new"

Tell people what changed, in the app itself. BlaizioNw reads a changelog written the
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) way and shows it as release notes people
can filter and search, with "New" on the releases they have not seen and a "What's new" button with
a dot for the header. The bodies are Markdown, rendered by `BzMarkdown`
([docs/markdown-and-editor.md](markdown-and-editor.md)); no JavaScript is involved.

| Piece | What it is |
| --- | --- |
| `ReleaseNotesParser.Parse(text)` | A changelog file to `ReleaseEntry` values, newest first. Never throws. |
| `ReleaseEntry`, `ReleaseSection`, `ChangeKind` | One release (version, date, title, summary, sections, prerelease, link) and its groups of changes: `Added`, `Changed`, `Fixed`, `Removed`, `Deprecated`, `Security`. |
| `ReleaseNotes` | `CompareVersions` (semantic versioning), `IsNew`, `Latest`, `Filter`. |
| `BzReleaseNotes` | The list: a timeline or cards, filter chips, search, "New" marks, a limit with "Show older". |
| `BzReleaseNote` | One release, with an anchor (`#v1-2-0`) others can link to. |
| `BzChangeTag` | The coloured label of a kind of change. |
| `BzWhatsNew` | A header button with a dot that opens the notes in a sheet. |

Live demo: the [Release Notes](https://james-j-li.github.io/blaizio-netwasm/components/release-notes) page.

## The changelog

```markdown
## [Unreleased]
### Added
- Offline mode.

## [2.4.0] - 2026-12-01 - Faster search
Search now answers as you type.
### Added
- **Instant search**: results after the first letter.
### Fixed
- Pasting a table keeps its columns.

[2.4.0]: https://example.com/releases/v2.4.0
```

- A version heading is `## [version] - yyyy-mm-dd`, optionally followed by ` - Title`; `## 2.4.0 (2026-12-01)`,
  `## v2.4.0` and `[YANKED]` are read too. A version with a `-` (`2.0.0-beta.1`) is a prerelease.
- Prose under the version heading, before the first section, is the entry's `Summary`.
- `### Added` and the other five kinds become sections; any other heading (`### Since 1.0.0-rc.1`) is
  kept with its own text and counts as `Changed`. Headings inside code fences are text.
- The link definitions at the end give each entry its `Href` ("View release").
- Everything above the first version heading (the title and introduction) is skipped.

## Showing it

```csharp
new BzReleaseNotes
{
    Changelog = changelogText,                    // or Entries = ReleaseNotesParser.Parse(...)
    Layout = ReleaseNotesLayout.Timeline,         // or Cards
    LatestSeen = new Prop<string?>(() => seen.Value),
    Limit = 5,                                    // then "Show N older releases"
};
```

`Filter` (a `Signal<ChangeKind?>`) and `Search` (a `Signal<string>`) are the chips' and the search
box's state, if the app wants them (in the URL, say). A filter shows only releases with a section of
that kind, and only those sections; the search matches every word against the version, title,
summary and sections. `ShowFilter`, `ShowSearch`, `ShowUnreleased` and `HeadingLevel` trim it for
small places.

On a phone the chips are one row that swipes sideways inside itself, every control is a 44px target,
and each release stacks its version and date above its changes. On wide screens the timeline puts the
version and date in a column of their own.

## What's new

```csharp
var seen = new Signal<string?>(Storage.Get("seen-version"));
new BzWhatsNew
{
    Changelog = changelogText,
    LatestSeen = seen,
    OnSeen = v => Storage.Set("seen-version", v),
};
```

The dot shows while the newest release is newer than `LatestSeen`. Opening the sheet marks it seen
(`OnSeen` gets the version to store); inside, the releases since the last visit keep their "New" mark
until the sheet closes. A person who has seen nothing (`null`) gets the dot but no "New" marks.

## On the website

The site's demo parses a sample changelog inline. To show your own, ship the file with the app
(fetch it, or embed it as a string) and pass its text as `Changelog`.
