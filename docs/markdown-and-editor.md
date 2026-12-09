# Markdown

BlaizioNw reads and writes Markdown in C#, with no JavaScript library and no dependency: one parser,
one writer and one renderer, used by the chat, the release notes and the rich text editor alike.

| Piece | What it is |
| --- | --- |
| `Markdown` (`BlaizioNw.Base`) | `Parse`, `Write`, `Normalize`, `ToPlainText`, `StructurallyEqual`. |
| `MdDocument` and the `Md*` nodes | The syntax tree: blocks (`MdHeading`, `MdParagraph`, `MdList`, `MdListItem`, `MdCodeBlock`, `MdQuote`, `MdTable`, `MdRule`, `MdRaw`) and inlines (`MdText`, `MdStrong`, `MdEmphasis`, `MdStrike`, `MdCode`, `MdLink`, `MdImage`, `MdBreak`). |
| `MdUrl` | The link allow-list: `IsSafe`, `IsExternal`. |
| `MdJson` | The tree as compact JSON, the form the editor's script exchanges with C#. |
| `BzMarkdown` (`BlaizioNw.Ui`) | Renders Markdown: typography that follows the theme, highlighted code with Copy, tables that scroll on their own, task lists, a streaming caret. |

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
