# Markdown and the rich text editor

BlaizioNw reads and writes Markdown in C#, with no JavaScript library and no dependency: one parser,
one writer and one renderer, used by the chat, the release notes and the rich text editor alike.

| Piece | What it is |
| --- | --- |
| `Markdown` (`BlaizioNw.Base`) | `Parse`, `Write`, `Normalize`, `ToPlainText`, `StructurallyEqual`. |
| `MdDocument` and the `Md*` nodes | The syntax tree: blocks (`MdHeading`, `MdParagraph`, `MdList`, `MdListItem`, `MdCodeBlock`, `MdQuote`, `MdTable`, `MdRule`, `MdRaw`) and inlines (`MdText`, `MdStrong`, `MdEmphasis`, `MdStrike`, `MdCode`, `MdLink`, `MdImage`, `MdBreak`). |
| `MdUrl` | The link allow-list: `IsSafe`, `IsExternal`. |
| `MdJson` | The tree as compact JSON, the form the editor's script exchanges with C#. |
| `BzMarkdown` (`BlaizioNw.Ui`) | Renders Markdown: typography that follows the theme, highlighted code with Copy, tables that scroll on their own, task lists, a streaming caret. |
| `BzRichTextEditor` (`BlaizioNw.Ui`) | A formatted-text editor whose value is Markdown, with a source and a split view ([below](#the-rich-text-editor)). |

Live demo: the [Markdown](https://james-j-li.github.io/blaizio-netwasm/components/markdown) page.

## Rendering

```csharp
new BzMarkdown { Text = reply };                       // a string or a live Prop<string>

new BzMarkdown
{
    Text = new Prop<string>(() => reply.Value),        // grows while a model streams
    Streaming = new Prop<bool>(() => streaming.Value), // a caret, and aria-busy until it ends
    Size = MarkdownSize.Sm,                            // smaller type, for side panels
    CodeCopy = true,                                   // the default: fenced code gets Copy
};
```

- **What it supports**: CommonMark blocks (ATX and setext headings, paragraphs, hard breaks,
  fenced and indented code, nested lists and quotes, rules) and inlines (emphasis, strong, code
  spans, links and images with titles, `<autolinks>`, backslash escapes, entities), plus GitHub's
  tables, task lists (`- [ ]`, `- [x]`), `~~strikethrough~~` and bare URLs (`https://...`,
  `www....`).
- **Safe by construction**: there is no raw HTML node in NetWasm.UI, and the renderer builds every
  element itself. Raw HTML in the Markdown (`<script>`, `<div>`) shows as text. Link reference
  definitions (`[id]: https://...`) also show as text, and reference links stay literal.
- **Links**: `MdUrl.IsSafe` allows `http`, `https`, `mailto`, `tel`, relative URLs and `#anchors`;
  anything else (`javascript:`, `data:`, `vbscript:`, `file:`) renders as plain text. External links
  open in a new tab with `rel="noopener noreferrer"`. `LinkContent = link => ...` renders allowed
  links your way (an in-app route, a citation chip).
- **Code**: a fence's language goes to `BzCodeBlockContent.Language`, so the built-in languages (and
  any added with `AddBlaizioSyntax`) are highlighted; an unknown language renders as plain text.
- **Tables** sit in a box that scrolls sideways, so a wide table never widens the page on a phone.
- **Streaming**: `Parse` never throws, and a document cut off anywhere (an unclosed fence, `**bold`
  without its end) parses to what has arrived. Each block is keyed by its content, so as a reply
  grows only the last block renders again.

## In a chat

`BzChat` shows replies as plain text by default (so a reply that contains `*` or `_` reads as it was
written). Render them as Markdown with `ReplyContent`:

```csharp
new BzChat
{
    Session = session,
    ReplyContent = new Slot<ChatMessage>(m => new BzMarkdown
    {
        Text = new Prop<string>(() => m.Text.Value),
        Streaming = new Prop<bool>(() => m.TextStreaming),
    }),
};
```

`ChatMessage.TextStreaming` is true while that text is still being written: in a reply with tool
calls, an earlier text part is finished while the reply goes on. The Chat page's demos do this.

## Reading and writing Markdown in C#

```csharp
MdDocument doc = Markdown.Parse(text);
string canonical = Markdown.Write(doc);       // ATX headings, "-" bullets, ``` fences, ** and *, padded tables
string same = Markdown.Normalize(text);       // Write(Parse(text)); normalizing twice changes nothing
string plain = Markdown.ToPlainText(text);    // for a preview, a search index or a notification
```

`Write` escapes only what would otherwise mean something, so `Parse(Write(doc))` has the same
structure as `doc` (`Markdown.StructurallyEqual`). A few spellings change on the way through: `*`
and `+` bullets become `-` (a list right after another uses `*`, so the two stay apart), setext
headings become ATX, indented code becomes fenced, bare URLs become `<https://...>`, and two trailing
spaces become a backslash break.

## The rich text editor

`BzRichTextEditor` lets people write formatted text while the app keeps Markdown. Its value is a
Markdown string; what it hands back is always canonical (`Markdown.Normalize`'s form), so a document
saved from the editor diffs cleanly.

```csharp
var notes = new Signal<string>(loaded);

new BzRichTextEditor
{
    Markdown = notes,                       // controlled; or DefaultMarkdown for uncontrolled
    OnChange = md => Save(md),              // after each edit, 150 ms after typing stops
    Placeholder = "Write something…",
    AriaLabel = "Notes",
    Tools = RichTextTools.Default,          // or All (adds tables), Inline, Lists, None...
};
```

| Member | What it does |
| --- | --- |
| `Markdown`, `DefaultMarkdown`, `OnChange` | The value, as Markdown. A new value from the app replaces the document; the editor's own edits are not sent back to it. |
| `Mode`, `DefaultMode`, `OnModeChange`, `ModeSwitch` | `Rich`, `Source` (the Markdown in a monospace text area) or `Split` (source beside a live preview, from the `md` breakpoint up; phones get Rich and Markdown only). |
| `ReadOnly` | Tracked; the toolbar dims and the text cannot change. |
| `Tools`, `ToolbarExtra` | Which controls the toolbar shows, and your own at its end. |
| `MinHeight`, `Placeholder`, `AriaLabel` | The writing area. |
| `State` | Where the caret is (tracked): `Bold`, `Italic`, `Strike`, `Code`, `Block`, `Link`, `CanUndo`, `CanRedo`, for a toolbar of your own. |
| `Focus()`, `Exec(command, arg)` | Puts the caret back; runs a `RichTextCommand` as a toolbar button does. |
| `InsertMarkdown(md)` | Inserts formatted content at the caret, as one undo step. |
| `AppendText(piece)` | Types plain text: an AI draft streaming in. A blank line starts a paragraph. Each piece is an ordinary edit, so undo takes it back. `Flush()` sends the result at once. |

How it works: the editing surface is a `contenteditable` owned by a small script (`richText.js`,
about 7 KB gzipped, loaded on first use). C# is the only Markdown implementation: the document goes
to the script as `MdJson`, and the script reads its DOM back into `MdJson` that C# writes as
Markdown. Undo, redo, spell checking and IME composition are the browser's own.

Writing:

- **Markdown as you type**: `# `, `## `, `### ` at the start of a line make a heading; `- `, `* `,
  `1. ` a list; `[ ] ` a task; `> ` a quote; ` ``` ` a code block; `---` a divider. `**bold**`,
  `*italic*`, `~~strike~~` and `` `code` `` turn into formatting as the closing mark is typed.
- **Shortcuts** (Cmd on a Mac, Ctrl elsewhere): B, I, E (code), Shift+X (strike), K (link),
  Alt+1 to 3 (headings), Alt+0 (paragraph), Shift+7 / 8 / 9 (numbered, bulleted, task list), Tab and
  Shift+Tab in a list (indent). Enter on an empty list item leaves the list; Enter on an empty last
  line of a code block leaves it.
- **Paste**: HTML (from a web page, Google Docs, Word) keeps its structure and loses styles, scripts
  and unsafe links; plain text that looks like Markdown goes in formatted; other text goes in as is.
- **Tasks**: a press on a task's box checks it.

Streaming an AI draft into the editor:

```csharp
var editor = new BzRichTextEditor { AriaLabel = "Reply" };
await foreach (var piece in model.StreamAsync(prompt))
    editor.AppendText(piece);
editor.Flush();
```

The gallery's Rich text editor section (and the
[Rich Text Editor](https://james-j-li.github.io/blaizio-netwasm/components/rich-text-editor) page)
shows basic use, loading and exporting a `.md` file, split view, read only, and a scripted AI draft.

### Phones

The editor is built for touch: the toolbar is one row that swipes sideways and sticks to the top of
the screen while you write; every control is 44px on a touch screen; a toolbar tap never takes focus
from the text, so the keyboard stays up; the text is 16px, so iOS does not zoom in; sentences start
with a capital. `tests/e2e/editor.mjs` checks typing, the toolbar, 44px targets and no sideways
scroll at 360 and 390 wide with real touch on emulated phones.

Emulation cannot drive a real on-screen keyboard, so check these by hand on an iPhone (Safari) and
an Android phone (Chrome) before a release:

- [ ] A tap in the text brings up the keyboard; the toolbar stays visible above it while typing.
- [ ] Tapping Bold, a list or a heading formats without the keyboard closing.
- [ ] Autocorrect and the suggestion bar replace words correctly (no doubled or lost letters).
- [ ] Voice dictation inserts text, and the Markdown updates once it stops.
- [ ] A Japanese or Chinese IME composes without the input rules firing mid-word.
- [ ] Long-press selection handles work; Cut, Copy and Paste from the system menu work.
- [ ] Pasting from Notes or Google Docs keeps headings and lists.
- [ ] The page does not zoom when the editor is focused; nothing scrolls sideways.
- [ ] Undo by shaking (iOS) or the keyboard's undo (Android) takes back the last edit.
- [ ] Rotating the phone keeps the caret and the text.
