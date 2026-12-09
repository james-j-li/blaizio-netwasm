using System;
using System.Collections.Generic;

namespace BlaizioNw;

// The Markdown syntax tree: what Markdown.Parse returns, Markdown.Write writes, MdJson exchanges with
// the rich text editor's script and BzMarkdown renders. Nodes are immutable; lists are never null.
// Two trees are compared through MdJson.Write (Markdown.StructurallyEqual).

/// <summary>A block: a heading, paragraph, list, code block, quote, table, rule or raw text.</summary>
public abstract class MdBlock
{
    private protected MdBlock()
    {
    }
}

/// <summary>An inline: text, emphasis, code, a link, an image or a hard break.</summary>
public abstract class MdInline
{
    private protected MdInline()
    {
    }
}

/// <summary>How a table column aligns its cells.</summary>
public enum MdAlign { None, Left, Center, Right }

/// <summary>A whole document: its blocks in order.</summary>
public sealed class MdDocument(IReadOnlyList<MdBlock> blocks)
{
    public static readonly MdDocument Empty = new(Array.Empty<MdBlock>());

    public IReadOnlyList<MdBlock> Blocks { get; } = blocks ?? Array.Empty<MdBlock>();
}

/// <summary>A heading, level 1 to 6 (<c># Title</c>, or a setext underline).</summary>
public sealed class MdHeading(int level, IReadOnlyList<MdInline> inlines) : MdBlock
{
    public int Level { get; } = Math.Min(6, Math.Max(1, level));

    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>A paragraph. A soft line break is a <c>"\n"</c> inside its text.</summary>
public sealed class MdParagraph(IReadOnlyList<MdInline> inlines) : MdBlock
{
    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>
/// A bullet or ordered list. <see cref="Tight"/> lists have no blank lines between their items (their
/// paragraphs render without margins).
/// </summary>
public sealed class MdList(bool ordered, int start, bool tight, IReadOnlyList<MdListItem> items) : MdBlock
{
    public bool Ordered { get; } = ordered;

    /// <summary>The first number of an ordered list.</summary>
    public int Start { get; } = start;

    public bool Tight { get; } = tight;

    public IReadOnlyList<MdListItem> Items { get; } = items ?? Array.Empty<MdListItem>();
}

/// <summary>One list item. <see cref="Checked"/> is set for a task (<c>- [ ]</c>, <c>- [x]</c>).</summary>
public sealed class MdListItem(bool? @checked, IReadOnlyList<MdBlock> blocks)
{
    public bool? Checked { get; } = @checked;

    public IReadOnlyList<MdBlock> Blocks { get; } = blocks ?? Array.Empty<MdBlock>();
}

/// <summary>A fenced or indented code block. <see cref="Language"/> is the fence's first word.</summary>
public sealed class MdCodeBlock(string? language, string text) : MdBlock
{
    public string? Language { get; } = string.IsNullOrEmpty(language) ? null : language;

    /// <summary>The code, without a final line break.</summary>
    public string Text { get; } = text ?? "";
}

/// <summary>A block quote (<c>&gt; </c>).</summary>
public sealed class MdQuote(IReadOnlyList<MdBlock> blocks) : MdBlock
{
    public IReadOnlyList<MdBlock> Blocks { get; } = blocks ?? Array.Empty<MdBlock>();
}

/// <summary>A GFM table: a header row, the column alignments, and the body rows (cells of inlines).</summary>
public sealed class MdTable(
    IReadOnlyList<MdAlign> aligns,
    IReadOnlyList<IReadOnlyList<MdInline>> header,
    IReadOnlyList<IReadOnlyList<IReadOnlyList<MdInline>>> rows) : MdBlock
{
    public IReadOnlyList<MdAlign> Aligns { get; } = aligns ?? Array.Empty<MdAlign>();

    public IReadOnlyList<IReadOnlyList<MdInline>> Header { get; } = header ?? Array.Empty<IReadOnlyList<MdInline>>();

    public IReadOnlyList<IReadOnlyList<IReadOnlyList<MdInline>>> Rows { get; } = rows ?? Array.Empty<IReadOnlyList<IReadOnlyList<MdInline>>>();
}

/// <summary>A thematic break (<c>---</c>).</summary>
public sealed class MdRule : MdBlock
{
    public static readonly MdRule Instance = new();
}

/// <summary>
/// Source that is kept as it was and shown literally: raw HTML and link reference definitions. Never
/// rendered as HTML.
/// </summary>
public sealed class MdRaw(string text) : MdBlock
{
    public string Text { get; } = text ?? "";
}

/// <summary>Plain text. <c>"\n"</c> in it is a soft line break.</summary>
public sealed class MdText(string text) : MdInline
{
    public string Text { get; } = text ?? "";
}

/// <summary>Strong emphasis (<c>**bold**</c>).</summary>
public sealed class MdStrong(IReadOnlyList<MdInline> inlines) : MdInline
{
    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>Emphasis (<c>*italic*</c>).</summary>
public sealed class MdEmphasis(IReadOnlyList<MdInline> inlines) : MdInline
{
    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>Strikethrough (<c>~~gone~~</c>).</summary>
public sealed class MdStrike(IReadOnlyList<MdInline> inlines) : MdInline
{
    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>Inline code (<c>`code`</c>).</summary>
public sealed class MdCode(string text) : MdInline
{
    public string Text { get; } = text ?? "";
}

/// <summary>
/// A link. <see cref="Href"/> is as written: check it with <see cref="MdUrl.IsSafe"/> before following
/// it (BzMarkdown shows an unsafe link as text).
/// </summary>
public sealed class MdLink(string href, string? title, IReadOnlyList<MdInline> inlines) : MdInline
{
    public string Href { get; } = href ?? "";

    public string? Title { get; } = string.IsNullOrEmpty(title) ? null : title;

    public IReadOnlyList<MdInline> Inlines { get; } = inlines ?? Array.Empty<MdInline>();
}

/// <summary>An image. <see cref="Alt"/> is its description as plain text.</summary>
public sealed class MdImage(string src, string? title, string alt) : MdInline
{
    public string Src { get; } = src ?? "";

    public string? Title { get; } = string.IsNullOrEmpty(title) ? null : title;

    public string Alt { get; } = alt ?? "";
}

/// <summary>A hard line break (two trailing spaces, or a backslash, before a line break).</summary>
public sealed class MdBreak : MdInline
{
    public static readonly MdBreak Instance = new();
}
