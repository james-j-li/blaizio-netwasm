using System;
using System.Collections.Generic;
using System.Text;

namespace BlaizioNw;

/// <summary>
/// Markdown in C#, with no dependency: CommonMark blocks and inlines plus GFM tables, task lists,
/// strikethrough and bare URLs. <see cref="Parse"/> never throws, and a document cut off at any point
/// (a reply still streaming in) parses to what has arrived. Raw HTML is never interpreted: it becomes
/// <see cref="MdRaw"/> and shows as text.
/// </summary>
public static class Markdown
{
    /// <summary>Parses Markdown into a syntax tree. Never throws.</summary>
    public static MdDocument Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return MdDocument.Empty;
        }

        try
        {
            return MarkdownParser.Parse(text!);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // A parser bug must never take the page down: show the text as it is.
            return new MdDocument([new MdParagraph([new MdText(text!)])]);
        }
    }

    /// <summary>Writes a syntax tree as canonical Markdown (ending with a line break, or empty).</summary>
    public static string Write(MdDocument document) => MarkdownWriter.Write(document ?? MdDocument.Empty);

    /// <summary>
    /// Rewrites Markdown in the canonical form <see cref="Write"/> produces: same structure, one
    /// spelling. Normalizing twice changes nothing.
    /// </summary>
    public static string Normalize(string? text) => Write(Parse(text));

    /// <summary>The text a reader sees, without the markup: blocks on their own lines.</summary>
    public static string ToPlainText(string? text) => ToPlainText(Parse(text));

    /// <inheritdoc cref="ToPlainText(string?)"/>
    public static string ToPlainText(MdDocument document)
    {
        var sb = new StringBuilder();
        Plain(document.Blocks, sb);
        return sb.ToString().TrimEnd('\n');
    }

    /// <summary>Whether two trees have the same structure and text.</summary>
    public static bool StructurallyEqual(MdDocument a, MdDocument b) => MdJson.Write(a) == MdJson.Write(b);

    private static void Plain(IReadOnlyList<MdBlock> blocks, StringBuilder sb)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case MdHeading h:
                    MarkdownInlines.AppendPlain(h.Inlines, sb);
                    sb.Append("\n\n");
                    break;
                case MdParagraph p:
                    MarkdownInlines.AppendPlain(p.Inlines, sb);
                    sb.Append("\n\n");
                    break;
                case MdCodeBlock c:
                    sb.Append(c.Text).Append("\n\n");
                    break;
                case MdRaw r:
                    sb.Append(r.Text).Append("\n\n");
                    break;
                case MdQuote q:
                    Plain(q.Blocks, sb);
                    break;
                case MdList l:
                    foreach (var item in l.Items)
                    {
                        var inner = new StringBuilder();
                        Plain(item.Blocks, inner);
                        sb.Append(inner.ToString().TrimEnd('\n').Replace("\n\n", "\n")).Append('\n');
                    }

                    sb.Append('\n');
                    break;
                case MdTable t:
                    sb.Append(Row(t.Header)).Append('\n');
                    foreach (var row in t.Rows)
                    {
                        sb.Append(Row(row)).Append('\n');
                    }

                    sb.Append('\n');
                    break;
            }
        }
    }

    private static string Row(IReadOnlyList<IReadOnlyList<MdInline>> cells)
    {
        var parts = new string[cells.Count];
        for (var i = 0; i < cells.Count; i++)
        {
            parts[i] = MarkdownInlines.PlainText(cells[i]);
        }

        return string.Join("\t", parts);
    }
}
