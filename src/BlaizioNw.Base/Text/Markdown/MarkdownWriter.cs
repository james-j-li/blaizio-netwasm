using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BlaizioNw;

// Writes a syntax tree back as canonical Markdown: ATX headings, "-" bullets (then "*" for a list
// right after another), "1." numbers, ``` fences, ** and *, ~~, padded table pipes, "\" hard breaks
// and "<url>" autolinks. Text is escaped only where a character would otherwise mean something, so
// Parse(Write(doc)) has the same structure as doc and Normalize is idempotent.

internal static class MarkdownWriter
{
    public static string Write(MdDocument doc)
    {
        var lines = new List<string>();
        Blocks(doc.Blocks, lines, tight: false);
        return lines.Count == 0 ? "" : string.Join("\n", lines) + "\n";
    }

    // ---- blocks -----------------------------------------------------------------------------------

    private static void Blocks(IReadOnlyList<MdBlock> blocks, List<string> lines, bool tight)
    {
        MdBlock? previous = null;
        var bullet = 0;
        var ordinal = 0;
        foreach (var block in blocks)
        {
            if (block is MdParagraph { Inlines.Count: 0 })
            {
                continue;
            }

            if (previous is not null && (!tight || NeedsBlank(previous, block)))
            {
                lines.Add("");
            }

            // A list right after another of the same kind changes its marker, or the two would merge.
            if (block is MdList list)
            {
                if (previous is MdList { Ordered: var o } && o == list.Ordered)
                {
                    if (list.Ordered)
                    {
                        ordinal++;
                    }
                    else
                    {
                        bullet++;
                    }
                }
                else
                {
                    bullet = 0;
                    ordinal = 0;
                }

                List(list, lines, list.Ordered ? (ordinal % 2 == 0 ? '.' : ')') : (bullet % 2 == 0 ? '-' : '*'));
            }
            else
            {
                Block(block, lines);
            }

            previous = block;
        }
    }

    // In a tight list item, blocks follow each other without a blank line, unless the second would
    // then continue the first (or turn it into a setext heading).
    private static bool NeedsBlank(MdBlock previous, MdBlock next) =>
        (previous is MdParagraph && next is MdParagraph or MdRule or MdRaw or MdList { Ordered: true, Start: not 1 })
        || previous is MdTable or MdRaw or MdQuote
        || (previous is MdList && next is MdParagraph);

    private static void Block(MdBlock block, List<string> lines)
    {
        switch (block)
        {
            case MdHeading h:
            {
                var text = Inlines(h.Inlines, InlineContext.Heading).Replace("\n", " ").Trim();
                if (text.EndsWith("#", StringComparison.Ordinal) && !text.EndsWith("\\#", StringComparison.Ordinal))
                {
                    text = text.Substring(0, text.Length - 1) + "\\#";
                }

                lines.Add(new string('#', h.Level) + (text.Length > 0 ? " " + text : ""));
                break;
            }

            case MdParagraph p:
                Paragraph(p.Inlines, lines);
                break;
            case MdCodeBlock c:
                Code(c, lines);
                break;
            case MdQuote q:
            {
                var inner = new List<string>();
                Blocks(q.Blocks, inner, tight: false);
                if (inner.Count == 0)
                {
                    lines.Add(">");
                }

                foreach (var line in inner)
                {
                    lines.Add(line.Length == 0 ? ">" : "> " + line);
                }

                break;
            }

            case MdTable t:
                Table(t, lines);
                break;
            case MdRule:
                lines.Add("---");
                break;
            case MdRaw r:
                foreach (var line in r.Text.Replace("\r\n", "\n").Split('\n'))
                {
                    lines.Add(line);
                }

                break;
            case MdList l:
                List(l, lines, l.Ordered ? '.' : '-');
                break;
        }
    }

    private static void Paragraph(IReadOnlyList<MdInline> inlines, List<string> lines)
    {
        var text = Inlines(inlines, InlineContext.None).Trim(' ', '\t', '\n');
        if (text.Length == 0)
        {
            return;
        }

        foreach (var line in text.Split('\n'))
        {
            lines.Add(EscapeLineStart(line.TrimStart(' ', '\t')));
        }
    }

    // What would start a block at the beginning of a paragraph line gets a backslash.
    private static string EscapeLineStart(string line)
    {
        if (line.Length == 0)
        {
            return line;
        }

        var c = line[0];
        var next = line.Length > 1 ? line[1] : ' ';
        switch (c)
        {
            case '#':
            {
                var n = 0;
                while (n < line.Length && line[n] == '#')
                {
                    n++;
                }

                if (n <= 6 && (n == line.Length || line[n] is ' ' or '\t'))
                {
                    return "\\" + line;
                }

                break;
            }

            case '>':
                return "\\" + line;
            case '-':
            case '+':
            case '=':
                if (next is ' ' or '\t' || line.Trim(c, ' ', '\t').Length == 0 || IsDelimiterRowLike(line))
                {
                    return "\\" + line;
                }

                break;
            case ':':
            case '|':
                if (IsDelimiterRowLike(line))
                {
                    return "\\" + line;
                }

                break;
        }

        if (c is >= '0' and <= '9')
        {
            var n = 0;
            while (n < line.Length && n < 10 && line[n] is >= '0' and <= '9')
            {
                n++;
            }

            if (n <= 9 && n < line.Length && line[n] is '.' or ')' && (n + 1 == line.Length || line[n + 1] is ' ' or '\t'))
            {
                return line.Substring(0, n) + "\\" + line.Substring(n);
            }
        }

        return line;
    }

    private static bool IsDelimiterRowLike(string line)
    {
        var dash = false;
        foreach (var ch in line)
        {
            if (ch == '-')
            {
                dash = true;
            }
            else if (ch is not ('|' or ':' or ' ' or '\t'))
            {
                return false;
            }
        }

        return dash;
    }

    private static void Code(MdCodeBlock c, List<string> lines)
    {
        var longest = 0;
        var run = 0;
        foreach (var ch in c.Text)
        {
            run = ch == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var language = c.Language ?? "";
        var useTilde = language.IndexOf('`') >= 0;
        var fence = useTilde ? "~~~" : new string('`', Math.Max(3, longest + 1));
        if (useTilde)
        {
            var tildes = 0;
            var t = 0;
            foreach (var ch in c.Text)
            {
                t = ch == '~' ? t + 1 : 0;
                tildes = Math.Max(tildes, t);
            }

            fence = new string('~', Math.Max(3, tildes + 1));
        }

        lines.Add(fence + language);
        if (c.Text.Length > 0)
        {
            foreach (var line in c.Text.Replace("\r\n", "\n").Split('\n'))
            {
                lines.Add(line);
            }
        }

        lines.Add(fence);
    }

    private static void List(MdList list, List<string> lines, char marker)
    {
        var number = Math.Max(0, Math.Min(list.Start, 999_999_999 - list.Items.Count));
        for (var i = 0; i < list.Items.Count; i++)
        {
            var item = list.Items[i];
            if (i > 0 && !list.Tight)
            {
                lines.Add("");
            }

            var prefix = list.Ordered ? (number + i).ToString(CultureInfo.InvariantCulture) + marker : marker.ToString();
            var inner = new List<string>();
            Blocks(item.Blocks, inner, list.Tight);
            if (item.Checked is { } done)
            {
                var box = done ? "[x]" : "[ ]";
                if (item.Blocks.Count > 0 && item.Blocks[0] is MdParagraph && inner.Count > 0)
                {
                    inner[0] = box + " " + inner[0];
                }
                else
                {
                    if (inner.Count > 0 && !list.Tight)
                    {
                        inner.Insert(0, "");
                    }

                    inner.Insert(0, box);
                }
            }

            if (inner.Count == 0)
            {
                lines.Add(prefix);
                continue;
            }

            var indent = new string(' ', prefix.Length + 1);
            lines.Add(prefix + " " + inner[0]);
            for (var k = 1; k < inner.Count; k++)
            {
                lines.Add(inner[k].Length == 0 ? "" : indent + inner[k]);
            }
        }
    }

    private static void Table(MdTable t, List<string> lines)
    {
        var columns = Math.Max(t.Aligns.Count, t.Header.Count);
        if (columns == 0)
        {
            return;
        }

        string Cell(IReadOnlyList<MdInline>? inlines) =>
            inlines is null ? "" : Inlines(inlines, InlineContext.None).Replace("\n", " ").Trim().Replace("|", "\\|");

        var header = new string[columns];
        var widths = new int[columns];
        for (var c = 0; c < columns; c++)
        {
            header[c] = Cell(c < t.Header.Count ? t.Header[c] : null);
            widths[c] = Math.Max(3, header[c].Length);
        }

        var rows = new List<string[]>();
        foreach (var row in t.Rows)
        {
            var cells = new string[columns];
            for (var c = 0; c < columns; c++)
            {
                cells[c] = Cell(c < row.Count ? row[c] : null);
                widths[c] = Math.Max(widths[c], cells[c].Length);
            }

            rows.Add(cells);
        }

        string Row(string[] cells)
        {
            var sb = new StringBuilder("|");
            for (var c = 0; c < columns; c++)
            {
                sb.Append(' ').Append(cells[c].PadRight(widths[c])).Append(" |");
            }

            return sb.ToString();
        }

        lines.Add(Row(header));
        var delimiter = new string[columns];
        for (var c = 0; c < columns; c++)
        {
            var align = c < t.Aligns.Count ? t.Aligns[c] : MdAlign.None;
            var w = widths[c];
            delimiter[c] = align switch
            {
                MdAlign.Left => ":" + new string('-', w - 1),
                MdAlign.Right => new string('-', w - 1) + ":",
                MdAlign.Center => ":" + new string('-', w - 2) + ":",
                _ => new string('-', w),
            };
        }

        lines.Add(Row(delimiter));
        foreach (var row in rows)
        {
            lines.Add(Row(row));
        }
    }

    // ---- inlines ----------------------------------------------------------------------------------

    private enum InlineContext { None, Heading }

    private static string Inlines(IReadOnlyList<MdInline> inlines, InlineContext context) => Inlines(inlines, "", '\0');

    // `parents` are the delimiter characters of the emphasis the inlines sit in. A nested or
    // neighbouring emphasis picks another character (* or _), so runs never merge ("*a**b*" would
    // read as strong).
    // `edge` is the delimiter written just before and after them.
    private static string Inlines(IReadOnlyList<MdInline> inlines, string parents, char edge)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < inlines.Count; i++)
        {
            var prev = sb.Length > 0 ? sb[sb.Length - 1] : edge;
            var next = i + 1 < inlines.Count ? FirstChar(inlines[i + 1]) : edge;
            Inline(inlines[i], sb, parents, prev, next);
        }

        return sb.ToString();
    }

    // The first character a neighbour writes, as far as flanking cares: a letter or digit, or not.
    private static char FirstChar(MdInline node) => node switch
    {
        MdText t when t.Text.Length > 0 => char.IsLetterOrDigit(t.Text[0]) ? 'a' : t.Text[0] == ' ' ? ' ' : '.',
        _ => '.',
    };

    private static char Pick(string parents, char prev, char next)
    {
        foreach (var c in new[] { '*', '_' })
        {
            if (parents.IndexOf(c) >= 0 || c == prev || c == next)
            {
                continue;
            }

            if (c == '_' && (char.IsLetterOrDigit(prev) || char.IsLetterOrDigit(next)))
            {
                continue;
            }

            return c;
        }

        // Neither can open and close here (emphasis inside emphasis between letters): the inner one
        // is written without delimiters rather than as something that reads differently.
        return '\0';
    }

    private static void Inline(MdInline node, StringBuilder sb, string parents, char prev, char next)
    {
        switch (node)
        {
            case MdText t:
                Text(t.Text, sb);
                break;
            case MdBreak:
                TrimTrailingSpaces(sb);
                sb.Append("\\\n");
                break;
            case MdCode c:
                CodeSpan(c.Text, sb);
                break;
            case MdStrong s:
            {
                var c = Pick(parents, prev, next);
                Wrap(sb, c == '\0' ? "" : new string(c, 2), Inlines(s.Inlines, c == '\0' ? parents : parents + c, c == '\0' ? prev : c));
                break;
            }

            case MdEmphasis e:
            {
                var c = Pick(parents, prev, next);
                Wrap(sb, c == '\0' ? "" : c.ToString(), Inlines(e.Inlines, c == '\0' ? parents : parents + c, c == '\0' ? prev : c));
                break;
            }

            case MdStrike k:
                // Strikethrough inside strikethrough looks the same without its own delimiters.
                if (parents.IndexOf('~') >= 0)
                {
                    sb.Append(Inlines(k.Inlines, parents, prev));
                }
                else
                {
                    Wrap(sb, "~~", Inlines(k.Inlines, parents + "~", '~'));
                }

                break;
            case MdLink l:
                Link(l, sb);
                break;
            case MdImage img:
                sb.Append("![");
                Text(img.Alt.Replace('\n', ' '), sb);
                sb.Append("](").Append(Destination(img.Src)).Append(Title(img.Title)).Append(')');
                break;
        }
    }

    // Whitespace at the edges goes outside the delimiters, where it does not stop them from closing.
    private static void Wrap(StringBuilder sb, string delimiter, string inner)
    {
        var core = inner.Trim(' ', '\t', '\n');
        if (core.Length == 0)
        {
            sb.Append(inner);
            return;
        }

        var lead = inner.Substring(0, inner.IndexOf(core, StringComparison.Ordinal));
        var trail = inner.Substring(lead.Length + core.Length);
        sb.Append(lead).Append(delimiter).Append(core).Append(delimiter).Append(trail);
    }

    private static void Link(MdLink l, StringBuilder sb)
    {
        var plain = l.Inlines.Count == 1 && l.Inlines[0] is MdText only ? only.Text : null;
        if (plain is not null && plain.Length > 0 && plain.IndexOfAny([' ', '\t', '\n', '<', '>']) < 0
            && (plain == l.Href || "mailto:" + plain == l.Href) && l.Title is null && HasScheme(l.Href))
        {
            sb.Append('<').Append(plain).Append('>');
            return;
        }

        sb.Append('[').Append(Inlines(l.Inlines, "", '[')).Append("](")
            .Append(Destination(l.Href)).Append(Title(l.Title)).Append(')');
    }

    private static bool HasScheme(string href)
    {
        var colon = href.IndexOf(':');
        if (colon < 2)
        {
            return false;
        }

        for (var i = 0; i < colon; i++)
        {
            var c = href[i];
            if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (i > 0 && ((c >= '0' && c <= '9') || c is '+' or '.' or '-'))))
            {
                return false;
            }
        }

        return true;
    }

    private static string Destination(string href)
    {
        if (href.Length == 0)
        {
            return "<>";
        }

        var depth = 0;
        var balanced = true;
        var plain = true;
        foreach (var c in href)
        {
            if (c == '(')
            {
                depth++;
            }
            else if (c == ')' && --depth < 0)
            {
                balanced = false;
            }

            if (char.IsWhiteSpace(c) || char.IsControl(c) || c is '<' or '>')
            {
                plain = false;
            }
        }

        if (plain && balanced && depth == 0)
        {
            return href.Replace("\\", "\\\\");
        }

        var sb = new StringBuilder("<");
        foreach (var c in href)
        {
            if (c is '<' or '>' or '\\')
            {
                sb.Append('\\');
            }

            sb.Append(c is '\n' or '\r' ? ' ' : c);
        }

        return sb.Append('>').ToString();
    }

    private static string Title(string? title) =>
        title is null ? "" : " \"" + title.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace('\n', ' ') + "\"";

    private static void CodeSpan(string text, StringBuilder sb)
    {
        text = text.Replace('\n', ' ');
        if (text.Length == 0)
        {
            return;
        }

        var longest = 0;
        var run = 0;
        foreach (var ch in text)
        {
            run = ch == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        // The fence must differ from every run of backticks inside.
        var fenceLength = 1;
        while (ContainsRun(text, fenceLength))
        {
            fenceLength++;
        }

        var fence = new string('`', fenceLength);
        var pad = text[0] == '`' || text[text.Length - 1] == '`'
            || (text.Length >= 2 && text[0] == ' ' && text[text.Length - 1] == ' ' && text.Trim(' ').Length > 0);
        sb.Append(fence).Append(pad ? " " : "").Append(text).Append(pad ? " " : "").Append(fence);
    }

    private static bool ContainsRun(string text, int length)
    {
        var run = 0;
        for (var i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && text[i] == '`')
            {
                run++;
                continue;
            }

            if (run == length)
            {
                return true;
            }

            run = 0;
        }

        return false;
    }

    private static void Text(string text, StringBuilder sb)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            switch (c)
            {
                case '\\':
                case '`':
                case '*':
                case '[':
                case ']':
                case '~':
                    sb.Append('\\').Append(c);
                    break;
                case '_':
                {
                    var before = i > 0 ? text[i - 1] : ' ';
                    var after = i + 1 < text.Length ? text[i + 1] : ' ';
                    if (!char.IsLetterOrDigit(before) || !char.IsLetterOrDigit(after))
                    {
                        sb.Append('\\');
                    }

                    sb.Append(c);
                    break;
                }

                case '<':
                    if (i + 1 < text.Length && (char.IsLetter(text[i + 1]) || text[i + 1] is '/' or '!' or '?'))
                    {
                        sb.Append('\\');
                    }

                    sb.Append(c);
                    break;
                case '&':
                    if (MarkdownInlines.LooksLikeEntity(text, i))
                    {
                        sb.Append('\\');
                    }

                    sb.Append(c);
                    break;
                case '!':
                    sb.Append(c);
                    break;
                case '\n':
                    TrimTrailingSpaces(sb);
                    sb.Append('\n');
                    // Leading whitespace on the next line would be dropped by the parser anyway.
                    while (i + 1 < text.Length && text[i + 1] is ' ' or '\t')
                    {
                        i++;
                    }

                    break;
                case '\r':
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }
    }

    private static void TrimTrailingSpaces(StringBuilder sb)
    {
        while (sb.Length > 0 && sb[sb.Length - 1] is ' ' or '\t')
        {
            sb.Length--;
        }
    }
}
