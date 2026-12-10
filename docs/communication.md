# Release notes, "What's new" and mail

Two ways an app talks with people: release notes in the app itself ([below](#the-changelog)), and
[mail](#mail), a mailbox people read and write in.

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

## Mail

A mailbox: folders, a list of conversations people can search, check and act on in bulk, a thread
read as Markdown, and a composer that writes Markdown. The state is a plain C# model, so an app
loads threads from its server, mirrors the actions back, and tests the logic without a browser.

| Piece | What it is |
| --- | --- |
| `MailAddress`, `MailLabel`, `MailAttachment`, `MailMessage`, `MailThread`, `MailDraft` | The records. A message's body is Markdown; a thread holds its messages oldest first, label ids, `Unread`, `Starred` and its `Folder`. `MailAddress.Parse` reads `a@b.no` and `Name <a@b.no>`; `MailDraft.ReplyTo(thread, kind, me)` starts a reply, reply all or forward. |
| `MailboxModel` | Signals `Threads`, `Folder`, `Label`, `Search`, `Selected`, `OpenThreadId`; computed `Visible` (the folder, label and search, newest first) and `OpenThread`; `UnreadCount(folder)`; `Open`, `MarkRead`, `ToggleStar`, `Archive`, `Delete` (to Trash, then for good), `MoveTo`, `ApplyLabel`, `Send(draft)`, `SaveDraft`. `Changed` reports each action. |
| `BzMailbox` | The layout: a folder rail, the list, and the open thread beside it, or in turns on a phone. |
| `BzMailList` | Search, a select-all box, a bulk bar (read, unread, archive, delete, label) while threads are checked, and the rows. |
| `BzMailThread`, `BzMailMessage` | The thread: actions, subject and labels, one collapsible card per message (Markdown body, attachments), Reply, Reply all, Forward and an `Actions` slot. |
| `BzMailComposer` | To, Cc and Bcc as chips, a subject, a `BzRichTextEditor` body, attachments, Send, Save draft and Discard. |

Live demo: the [Mail](https://james-j-li.github.io/blaizio-netwasm/components/mail) page; the ERP
example's Mail page uses it with an assistant.

```csharp
var me = new MailAddress("Ingrid Solberg", "ingrid@northwind.no");
var mail = new MailboxModel(threads, labels, me);
mail.Changed += (action, ids) => _ = server.SaveAsync(action, ids);

new BzMailbox
{
    Model = mail,
    OnCompose = () => Compose(new MailDraft()),
    OnReply = (kind, thread) => Compose(MailDraft.ReplyTo(thread, kind, me)),
    ThreadActions = new Slot<MailThread>(t => SummarizeButton(t)),   // your own buttons
    Attributes = [Class("h-[40rem]")],                              // it fills its box
};
```

### Layout

The widths are the mailbox's own (container queries), so it fits beside an app's sidebar:

- From 64rem the folders and labels are a rail on the left, with Compose; narrower, they are one row
  of chips above the list that swipes sideways inside itself.
- From 48rem the list (22rem, 26rem from 80rem) and the open thread sit side by side, and "Select a
  conversation" fills the reading pane until one is open.
- Narrower, the list and the thread take turns: opening a thread hides the list, and a 44px Back
  button brings it back. `OpenThreadId` decides which shows.

On a phone every control is a 44px target (row check boxes, stars, chips, the bulk bar, the
composer's buttons) and nothing scrolls sideways at 360px.

### Routes and the browser's Back

To make Back close a thread, put the thread in the URL: `OnOpenChange` navigates instead of opening,
and the route opens it.

```csharp
new BzMailbox { Model = mail, OnOpenChange = id => BzNav.Go(id is null ? "/mail" : "/mail/" + id) };

Routes(
    Route("/mail", _ => { mail.Open(null); return box; }),
    Route("/mail/{id}", p => { mail.Open(p.Get("id")); return box; }));
```

### The list

`BzMailList` is a `listbox`: Tab reaches it, ArrowUp/ArrowDown, Home and End move the active row
(`aria-activedescendant`), Enter opens it and Space checks it; the open thread is the selected option.
A row shows a check box, the sender's initials, the senders ("me" for the mailbox's owner, "To: ..."
for a thread only they wrote), the count of messages, a paperclip, the time, the subject, up to two
labels, a snippet (the newest message through `Markdown.ToPlainText`), an unread dot and a star. The
search matches every word against the subject, people, text, labels and file names. Past
`VirtualizeAbove` (300) visible threads it renders only the rows in view, with `BzVirtualizer`.

### Writing

`BzMailComposer` is inline: put it in a `BzDialog` on a wide screen and a full-height `BzSheet` on a
phone (`BrowserReadings.MatchMedia("(min-width: 768px)")` tells which). Type an address and press
Enter or a comma for a chip; one that is not an email is underlined in red, named under the editor,
and holds Send back. Text typed after the last chip counts when the message goes.

```csharp
var composer = new BzMailComposer
{
    Initial = MailDraft.ReplyTo(thread, MailReplyKind.Reply, me),
    OnSend = draft => mail.Send(draft),
    OnSaveDraft = draft => mail.SaveDraft(draft),
    OnDiscard = Close,
    ToolbarExtra = new Slot(() => DraftWithAiButton()),
};
// The draft is in signals: composer.To, Cc, Bcc, Subject, Body (Markdown), Attachments.
// An assistant streams into the body through the editor:
composer.Editor.AppendText(piece);
```

`Footer` puts your own content in the bar with Send. Attachments picked or dropped arrive as
`MailAttachment` with the `BzFile` in `File`, to upload.
