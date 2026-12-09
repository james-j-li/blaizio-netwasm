using System;
using System.Collections.Generic;
using System.Text;

namespace BlaizioNw;

// The block pass of the Markdown parser: CommonMark's line-by-line algorithm (a stack of open
// containers - quotes, lists, list items - each line first continues the open ones, then may open new
// ones, then lands in a leaf block), with GFM tables and task list items. Inlines are parsed once a
// leaf closes (MarkdownInlines.cs).
//
// Kept simple on purpose, and never throws:
// - raw HTML blocks and link reference definitions become MdRaw, shown literally;
// - reference links ([text][label]) stay text, since definitions are not resolved;
// - an unclosed fence runs to the end of the text, and unclosed emphasis stays literal, so a reply
//   still streaming in renders sensibly at every length.

internal sealed class MdLine
{
    public MdLine(string text) => Text = text;

    public string Text { get; private set; }

    public int Pos { get; private set; }

    // The column of Pos, with tabs advancing to the next multiple of 4.
    public int Col { get; private set; }

    public bool AtEnd => Pos >= Text.Length;

    // A block start took the whole line (a heading, a fence, a rule).
    public bool Consumed { get; private set; }

    public char Peek(int offset = 0) => Pos + offset < Text.Length ? Text[Pos + offset] : '\0';

    public string Rest => Pos >= Text.Length ? "" : Text.Substring(Pos);

    // Columns of whitespace from Pos.
    public int Indent
    {
        get
        {
            int c = Col, i = Pos;
            while (i < Text.Length)
            {
                if (Text[i] == ' ')
                {
                    c++;
                }
                else if (Text[i] == '\t')
                {
                    c += 4 - (c % 4);
                }
                else
                {
                    break;
                }

                i++;
            }

            return c - Col;
        }
    }

    public int NextNonSpace
    {
        get
        {
            var i = Pos;
            while (i < Text.Length && (Text[i] == ' ' || Text[i] == '\t'))
            {
                i++;
            }

            return i;
        }
    }

    public bool Blank => NextNonSpace >= Text.Length;

    public char NonSpaceChar => NextNonSpace < Text.Length ? Text[NextNonSpace] : '\0';

    // Moves by columns; a tab that would be passed only partly is split into spaces first.
    public void Advance(int columns)
    {
        while (columns > 0 && Pos < Text.Length)
        {
            var ch = Text[Pos];
            if (ch == '\t')
            {
                var width = 4 - (Col % 4);
                if (width > columns)
                {
                    Text = Text.Substring(0, Pos) + new string(' ', width) + Text.Substring(Pos + 1);
                    continue;
                }

                columns -= width;
                Col += width;
                Pos++;
            }
            else
            {
                columns--;
                Col++;
                Pos++;
            }
        }
    }

    // Moves past characters that are not whitespace (a marker).
    public void AdvanceChars(int count)
    {
        for (var k = 0; k < count && Pos < Text.Length; k++)
        {
            if (Text[Pos] == '\t')
            {
                Col += 4 - (Col % 4);
            }
            else
            {
                Col++;
            }

            Pos++;
        }
    }

    public void SkipSpaces()
    {
        while (Pos < Text.Length && (Text[Pos] == ' ' || Text[Pos] == '\t'))
        {
            AdvanceChars(1);
        }
    }

    public void SkipOptionalSpace()
    {
        if (Peek() is ' ' or '\t')
        {
            Advance(1);
        }
    }

    public void ToEnd()
    {
        Consumed = true;
        Col += Text.Length - Pos;
        Pos = Text.Length;
    }
}

/// <summary>The Markdown parser. Use <see cref="Markdown.Parse"/>.</summary>
internal sealed class MarkdownParser
{
    private enum K { Document, Quote, List, Item, Paragraph, Heading, Fence, Indented, Html, Rule, Table }

    private sealed class B(K kind)
    {
        public K Kind = kind;
        public B? Parent;
        public readonly List<B> Children = new();
        public bool Open = true;
        public bool LastLineBlank;
        public int StartLine;

        // Lists and items.
        public bool Ordered;
        public char Marker;
        public int Start;
        public bool Tight = true;
        public int ContentIndent;

        // Leaves.
        public readonly List<string> Lines = new();
        public int Level;
        public char FenceChar;
        public int FenceLength;
        public int FenceOffset;
        public string Info = "";

        // Tables.
        public List<MdAlign>? Aligns;
        public List<string>? HeaderCells;
        public readonly List<List<string>> Rows = new();

        public B? LastChild => Children.Count == 0 ? null : Children[Children.Count - 1];

        public bool IsContainer => Kind is K.Document or K.Quote or K.List or K.Item;
    }

    private readonly B _doc = new(K.Document);
    private B _tip;
    private B _oldTip;
    private B _lastMatched;
    private bool _allClosed;
    private int _lineNumber;

    private MarkdownParser() => _tip = _oldTip = _lastMatched = _doc;

    public static MdDocument Parse(string text)
    {
        var p = new MarkdownParser();
        var normalized = text.IndexOf('\r') >= 0 ? text.Replace("\r\n", "\n").Replace('\r', '\n') : text;
        if (normalized.IndexOf('\0') >= 0)
        {
            normalized = normalized.Replace('\0', '�');
        }

        var lines = normalized.Split('\n');
        var count = lines.Length;
        if (count > 0 && lines[count - 1].Length == 0)
        {
            count--;
        }

        for (var i = 0; i < count; i++)
        {
            p._lineNumber = i;
            p.Line(new MdLine(lines[i]));
        }

        while (p._tip != p._doc)
        {
            p.Finalize(p._tip);
        }

        p.Finalize(p._doc);
        return new MdDocument(Convert(p._doc.Children));
    }

    // ---- one line ---------------------------------------------------------------------------------

    private void Line(MdLine ln)
    {
        var container = _doc;
        _oldTip = _tip;
        _allClosed = true;

        // 1. Continue the open blocks.
        while (container.LastChild is { Open: true } child)
        {
            container = child;
            var r = Continue(container, ln);
            if (r == 1)
            {
                container = container.Parent!;
                break;
            }

            if (r == 2)
            {
                return;
            }
        }

        _allClosed = container == _oldTip;
        _lastMatched = container;

        // 2. Open new blocks.
        var matchedLeaf = container.Kind is K.Fence or K.Indented or K.Html or K.Table;
        var blank = ln.Blank;
        while (!matchedLeaf)
        {
            blank = ln.Blank;
            var indent = ln.Indent;
            var indented = indent >= 4;
            var c = ln.NonSpaceChar;
            if (indented)
            {
                if (_tip.Kind != K.Paragraph && !ln.Blank)
                {
                    ln.Advance(4);
                    CloseUnmatched();
                    container = AddChild(container, K.Indented);
                    matchedLeaf = true;
                    break;
                }

                ln.SkipSpaces();
                break;
            }

            var started = TryStart(ref container, ln, indent, c);
            if (started == 0)
            {
                ln.SkipSpaces();
                break;
            }

            if (started == 2)
            {
                matchedLeaf = true;
                break;
            }
        }

        // 3. The rest of the line.
        if (!_allClosed && !ln.Blank && _tip.Kind == K.Paragraph)
        {
            // A lazy continuation line.
            _tip.Lines.Add(ln.Rest);
            return;
        }

        CloseUnmatched();
        if (blank && container.LastChild is { } lastChild)
        {
            lastChild.LastLineBlank = true;
        }

        var lastLineBlank = blank && !(container.Kind == K.Quote || container.Kind == K.Fence ||
            (container.Kind == K.Item && container.Children.Count == 0 && container.StartLine == _lineNumber));
        for (var b = container; b is not null; b = b.Parent)
        {
            b.LastLineBlank = lastLineBlank;
        }

        if (ln.Consumed)
        {
            return;
        }

        switch (container.Kind)
        {
            case K.Fence:
                container.Lines.Add(ln.Rest);
                break;
            case K.Indented:
                container.Lines.Add(ln.Rest);
                break;
            case K.Html:
                container.Lines.Add(ln.Rest);
                break;
            case K.Paragraph:
                container.Lines.Add(ln.Rest);
                break;
            case K.Table:
                if (!ln.Blank)
                {
                    container.Rows.Add(SplitRow(ln.Rest.Trim()));
                }

                break;
            case K.Heading:
            case K.Rule:
                break;
            default:
                if (!blank)
                {
                    ln.SkipSpaces();
                    var p = AddChild(container, K.Paragraph);
                    p.Lines.Add(ln.Rest);
                }

                break;
        }
    }

    // 0 matched, 1 not matched, 2 the line is done (a closing fence).
    private int Continue(B b, MdLine ln)
    {
        switch (b.Kind)
        {
            case K.Quote:
                if (ln.Indent <= 3 && ln.NonSpaceChar == '>')
                {
                    ln.SkipSpaces();
                    ln.AdvanceChars(1);
                    ln.SkipOptionalSpace();
                    return 0;
                }

                return 1;
            case K.List:
                return 0;
            case K.Item:
                if (ln.Blank)
                {
                    if (b.Children.Count == 0)
                    {
                        return 1;
                    }

                    ln.SkipSpaces();
                    return 0;
                }

                if (ln.Indent >= b.ContentIndent)
                {
                    ln.Advance(b.ContentIndent);
                    return 0;
                }

                return 1;
            case K.Fence:
            {
                var indent = ln.Indent;
                if (indent <= 3 && ln.NonSpaceChar == b.FenceChar)
                {
                    var i = ln.NextNonSpace;
                    var run = 0;
                    while (i + run < ln.Text.Length && ln.Text[i + run] == b.FenceChar)
                    {
                        run++;
                    }

                    if (run >= b.FenceLength && ln.Text.Substring(i + run).Trim().Length == 0)
                    {
                        Finalize(b);
                        return 2;
                    }
                }

                for (var k = 0; k < b.FenceOffset && ln.Peek() is ' ' or '\t'; k++)
                {
                    ln.Advance(1);
                }

                return 0;
            }

            case K.Indented:
                if (ln.Indent >= 4)
                {
                    ln.Advance(4);
                    return 0;
                }

                if (ln.Blank)
                {
                    ln.SkipSpaces();
                    return 0;
                }

                return 1;
            case K.Html:
            case K.Paragraph:
            case K.Table:
                return ln.Blank ? 1 : 0;
            default:
                return 1;
        }
    }

    // 0 nothing started, 1 a container started (keep looking), 2 a leaf started.
    private int TryStart(ref B container, MdLine ln, int indent, char c)
    {
        switch (c)
        {
            case '>':
                ln.SkipSpaces();
                ln.AdvanceChars(1);
                ln.SkipOptionalSpace();
                CloseUnmatched();
                container = AddChild(container, K.Quote);
                return 1;
            case '#':
                if (AtxHeading(ref container, ln))
                {
                    return 2;
                }

                break;
            case '`':
            case '~':
                if (Fence(ref container, ln, indent, c))
                {
                    return 2;
                }

                break;
            case '<':
                if (container.Kind != K.Paragraph && HtmlStart(ln.Text, ln.NextNonSpace))
                {
                    CloseUnmatched();
                    container = AddChild(container, K.Html);
                    ln.SkipSpaces();
                    return 2;
                }

                break;
        }

        if (container.Kind == K.Paragraph && c is '=' or '-' && Setext(ln) is var level && level > 0)
        {
            CloseUnmatched();
            container.Kind = K.Heading;
            container.Level = level;
            Finalize(container);
            ln.ToEnd();
            return 2;
        }

        if (container.Kind == K.Paragraph && TableStart(ref container, ln))
        {
            return 2;
        }

        if (c is '*' or '-' or '_' && IsThematicBreak(ln.Text, ln.NextNonSpace))
        {
            CloseUnmatched();
            container = AddChild(container, K.Rule);
            ln.ToEnd();
            return 2;
        }

        if (ListItem(ref container, ln, indent))
        {
            return 1;
        }

        return 0;
    }

    private bool AtxHeading(ref B container, MdLine ln)
    {
        var s = ln.Text;
        var i = ln.NextNonSpace;
        var level = 0;
        while (i + level < s.Length && s[i + level] == '#')
        {
            level++;
        }

        if (level is < 1 or > 6 || (i + level < s.Length && s[i + level] != ' ' && s[i + level] != '\t'))
        {
            return false;
        }

        var content = s.Substring(i + level).Trim(' ', '\t');
        // A closing sequence of #s, after a space (or the whole content).
        var end = content.Length;
        while (end > 0 && content[end - 1] == '#')
        {
            end--;
        }

        if (end == 0)
        {
            content = "";
        }
        else if (end < content.Length && content[end - 1] is ' ' or '\t')
        {
            content = content.Substring(0, end).TrimEnd(' ', '\t');
        }

        CloseUnmatched();
        container = AddChild(container, K.Heading);
        container.Level = level;
        container.Lines.Add(content);
        ln.ToEnd();
        return true;
    }

    private bool Fence(ref B container, MdLine ln, int indent, char c)
    {
        var s = ln.Text;
        var i = ln.NextNonSpace;
        var run = 0;
        while (i + run < s.Length && s[i + run] == c)
        {
            run++;
        }

        if (run < 3)
        {
            return false;
        }

        var info = s.Substring(i + run).Trim(' ', '\t');
        if (c == '`' && info.IndexOf('`') >= 0)
        {
            return false;
        }

        CloseUnmatched();
        container = AddChild(container, K.Fence);
        container.FenceChar = c;
        container.FenceLength = run;
        container.FenceOffset = indent;
        container.Info = MarkdownInlines.Unescape(info);
        ln.ToEnd();
        return true;
    }

    private static int Setext(MdLine ln)
    {
        var s = ln.Text;
        var i = ln.NextNonSpace;
        if (ln.Indent > 3 || i >= s.Length)
        {
            return 0;
        }

        var ch = s[i];
        var j = i;
        while (j < s.Length && s[j] == ch)
        {
            j++;
        }

        while (j < s.Length && s[j] is ' ' or '\t')
        {
            j++;
        }

        return j == s.Length ? (ch == '=' ? 1 : 2) : 0;
    }

    internal static bool IsThematicBreak(string s, int i)
    {
        if (i >= s.Length)
        {
            return false;
        }

        var ch = s[i];
        if (ch is not ('*' or '-' or '_'))
        {
            return false;
        }

        var count = 0;
        for (var j = i; j < s.Length; j++)
        {
            if (s[j] == ch)
            {
                count++;
            }
            else if (s[j] is not (' ' or '\t'))
            {
                return false;
            }
        }

        return count >= 3;
    }

    private bool ListItem(ref B container, MdLine ln, int indent)
    {
        var s = ln.Text;
        var i = ln.NextNonSpace;
        if (i >= s.Length)
        {
            return false;
        }

        bool ordered;
        char marker;
        var start = 1;
        int markerLength;
        if (s[i] is '-' or '+' or '*')
        {
            ordered = false;
            marker = s[i];
            markerLength = 1;
        }
        else if (s[i] is >= '0' and <= '9')
        {
            var j = i;
            while (j < s.Length && j - i < 9 && s[j] is >= '0' and <= '9')
            {
                j++;
            }

            if (j >= s.Length || s[j] is not ('.' or ')'))
            {
                return false;
            }

            ordered = true;
            marker = s[j];
            start = int.Parse(s.Substring(i, j - i), System.Globalization.CultureInfo.InvariantCulture);
            markerLength = j - i + 1;
        }
        else
        {
            return false;
        }

        var after = i + markerLength;
        if (after < s.Length && s[after] is not (' ' or '\t'))
        {
            return false;
        }

        var blankItem = s.Substring(after).Trim(' ', '\t').Length == 0;
        if (container.Kind == K.Paragraph && (blankItem || (ordered && start != 1)))
        {
            return false;
        }

        ln.SkipSpaces();
        ln.AdvanceChars(markerLength);
        var spaces = ln.Indent;
        int padding;
        if (blankItem)
        {
            padding = markerLength + 1;
            ln.SkipSpaces();
        }
        else if (spaces >= 5)
        {
            // Indented code inside the item: only one space belongs to the marker.
            padding = markerLength + 1;
            ln.Advance(1);
        }
        else
        {
            padding = markerLength + spaces;
            ln.Advance(spaces);
        }

        CloseUnmatched();
        if (_tip.Kind != K.List || _tip.Ordered != ordered || _tip.Marker != marker)
        {
            container = AddChild(container, K.List);
            container.Ordered = ordered;
            container.Marker = marker;
            container.Start = start;
        }
        else
        {
            container = _tip;
        }

        container = AddChild(container, K.Item);
        container.ContentIndent = indent + padding;
        container.StartLine = _lineNumber;
        return true;
    }

    private bool TableStart(ref B container, MdLine ln)
    {
        var row = ln.Rest.Trim();
        if (row.IndexOf('|') < 0 && container.Lines[container.Lines.Count - 1].IndexOf('|') < 0)
        {
            return false;
        }

        var cells = SplitRow(row);
        var aligns = new List<MdAlign>(cells.Count);
        foreach (var cell in cells)
        {
            var t = cell.Trim();
            if (t.Length == 0)
            {
                return false;
            }

            var left = t[0] == ':';
            var right = t[t.Length - 1] == ':';
            var dashes = t.Substring(left ? 1 : 0, Math.Max(0, t.Length - (left ? 1 : 0) - (right ? 1 : 0)));
            if (dashes.Length == 0 || dashes.Trim('-').Length != 0)
            {
                return false;
            }

            aligns.Add(left && right ? MdAlign.Center : left ? MdAlign.Left : right ? MdAlign.Right : MdAlign.None);
        }

        var headerLine = container.Lines[container.Lines.Count - 1];
        var header = SplitRow(headerLine.Trim());
        if (header.Count != aligns.Count)
        {
            return false;
        }

        CloseUnmatched();
        container.Lines.RemoveAt(container.Lines.Count - 1);
        B table;
        if (container.Lines.Count == 0)
        {
            container.Kind = K.Table;
            table = container;
        }
        else
        {
            var parent = container.Parent!;
            Finalize(container);
            table = AddChild(parent, K.Table);
        }

        table.Aligns = aligns;
        table.HeaderCells = header;
        container = table;
        ln.ToEnd();
        return true;
    }

    // A table row's cells: split on pipes that are not escaped, without the outer pipes. "\|" becomes
    // "|" in the cell (GFM replaces it before parsing the cell's inlines).
    internal static List<string> SplitRow(string row)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        var i = 0;
        if (row.StartsWith("|", StringComparison.Ordinal))
        {
            i = 1;
        }

        var hadTrailing = false;
        for (; i < row.Length; i++)
        {
            var ch = row[i];
            if (ch == '\\' && i + 1 < row.Length && row[i + 1] == '|')
            {
                sb.Append('|');
                i++;
                continue;
            }

            if (ch == '\\' && i + 1 < row.Length)
            {
                sb.Append(ch).Append(row[i + 1]);
                i++;
                continue;
            }

            if (ch == '|')
            {
                cells.Add(sb.ToString().Trim());
                sb.Clear();
                hadTrailing = i == row.Length - 1;
                continue;
            }

            sb.Append(ch);
        }

        if (!hadTrailing || sb.Length > 0)
        {
            var last = sb.ToString().Trim();
            if (last.Length > 0 || cells.Count == 0 || !row.EndsWith("|", StringComparison.Ordinal))
            {
                cells.Add(last);
            }
        }

        return cells;
    }

    private static bool HtmlStart(string s, int i)
    {
        if (i + 1 >= s.Length || s[i] != '<')
        {
            return false;
        }

        var n = s[i + 1];
        if (!(char.IsLetter(n) || n is '/' or '!' or '?'))
        {
            return false;
        }

        // An autolink (<https://...>, <a@b.c>) is not HTML.
        var close = s.IndexOf('>', i);
        if (close > 0)
        {
            var inner = s.Substring(i + 1, close - i - 1);
            if (inner.IndexOf(':') > 0 && inner.IndexOf(' ') < 0 || inner.IndexOf('@') > 0 && inner.IndexOf(' ') < 0)
            {
                return false;
            }
        }

        return true;
    }

    // ---- the tree ---------------------------------------------------------------------------------

    private B AddChild(B container, K kind)
    {
        while (container.Parent is not null && !(kind == K.Item ? container.Kind == K.List : container.IsContainer && container.Kind != K.List))
        {
            Finalize(container);
            container = container.Parent;
        }

        var b = new B(kind) { Parent = container, StartLine = _lineNumber };
        container.Children.Add(b);
        _tip = b;
        return b;
    }

    private void CloseUnmatched()
    {
        if (_allClosed)
        {
            return;
        }

        while (_oldTip != _lastMatched && _oldTip.Parent is not null)
        {
            var parent = _oldTip.Parent;
            Finalize(_oldTip);
            _oldTip = parent;
        }

        _allClosed = true;
    }

    private void Finalize(B b)
    {
        if (!b.Open)
        {
            return;
        }

        b.Open = false;
        if (b.Kind == K.Indented)
        {
            while (b.Lines.Count > 0 && b.Lines[b.Lines.Count - 1].Trim().Length == 0)
            {
                b.Lines.RemoveAt(b.Lines.Count - 1);
            }
        }
        else if (b.Kind == K.List)
        {
            b.Tight = IsTight(b);
        }

        _tip = b.Parent ?? _doc;
    }

    private static bool EndsWithBlankLine(B? b)
    {
        while (b is not null)
        {
            if (b.LastLineBlank)
            {
                return true;
            }

            b = b.Kind is K.List or K.Item ? b.LastChild : null;
        }

        return false;
    }

    private static bool IsTight(B list)
    {
        for (var i = 0; i < list.Children.Count; i++)
        {
            var item = list.Children[i];
            var lastItem = i == list.Children.Count - 1;
            if (!lastItem && EndsWithBlankLine(item))
            {
                return false;
            }

            for (var j = 0; j < item.Children.Count; j++)
            {
                var lastSub = j == item.Children.Count - 1;
                if ((!lastItem || !lastSub) && EndsWithBlankLine(item.Children[j]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // ---- to the immutable tree --------------------------------------------------------------------

    private static List<MdBlock> Convert(List<B> blocks)
    {
        var result = new List<MdBlock>(blocks.Count);
        foreach (var b in blocks)
        {
            Convert(b, result);
        }

        return result;
    }

    private static void Convert(B b, List<MdBlock> into)
    {
        switch (b.Kind)
        {
            case K.Paragraph:
                Paragraph(b.Lines, into);
                break;
            case K.Heading:
                into.Add(new MdHeading(b.Level, MarkdownInlines.Parse(JoinTrimmed(b.Lines).Replace('\n', ' ').Trim())));
                break;
            case K.Fence:
            {
                var lang = b.Info.Trim();
                var space = lang.IndexOfAny([' ', '\t']);
                if (space >= 0)
                {
                    lang = lang.Substring(0, space);
                }

                into.Add(new MdCodeBlock(lang, string.Join("\n", b.Lines)));
                break;
            }

            case K.Indented:
                into.Add(new MdCodeBlock(null, string.Join("\n", b.Lines)));
                break;
            case K.Html:
                into.Add(new MdRaw(string.Join("\n", b.Lines).TrimEnd()));
                break;
            case K.Rule:
                into.Add(MdRule.Instance);
                break;
            case K.Quote:
                into.Add(new MdQuote(Convert(b.Children)));
                break;
            case K.List:
            {
                var items = new List<MdListItem>(b.Children.Count);
                foreach (var item in b.Children)
                {
                    items.Add(Item(item));
                }

                into.Add(new MdList(b.Ordered, b.Start, b.Tight, items));
                break;
            }

            case K.Table:
            {
                var aligns = b.Aligns ?? new List<MdAlign>();
                var header = new List<IReadOnlyList<MdInline>>(aligns.Count);
                foreach (var cell in b.HeaderCells ?? new List<string>())
                {
                    header.Add(MarkdownInlines.Parse(cell));
                }

                var rows = new List<IReadOnlyList<IReadOnlyList<MdInline>>>(b.Rows.Count);
                foreach (var row in b.Rows)
                {
                    var cells = new List<IReadOnlyList<MdInline>>(aligns.Count);
                    for (var i = 0; i < aligns.Count; i++)
                    {
                        cells.Add(i < row.Count ? MarkdownInlines.Parse(row[i]) : Array.Empty<MdInline>());
                    }

                    rows.Add(cells);
                }

                into.Add(new MdTable(aligns, header, rows));
                break;
            }
        }
    }

    private static MdListItem Item(B item)
    {
        bool? task = null;
        var blocks = item.Children;
        if (blocks.Count > 0 && blocks[0].Kind == K.Paragraph && blocks[0].Lines.Count > 0)
        {
            var first = blocks[0].Lines[0].TrimStart(' ', '\t');
            if (first.Length >= 3 && first[0] == '[' && first[2] == ']' && first[1] is ' ' or 'x' or 'X'
                && (first.Length == 3 || first[3] is ' ' or '\t'))
            {
                task = first[1] != ' ';
                var rest = first.Length > 3 ? first.Substring(4) : "";
                blocks[0].Lines[0] = rest;
                if (rest.Trim().Length == 0 && blocks[0].Lines.Count == 1)
                {
                    blocks = blocks.GetRange(1, blocks.Count - 1);
                }
                else if (rest.Trim().Length == 0)
                {
                    blocks[0].Lines.RemoveAt(0);
                }
            }
        }

        return new MdListItem(task, Convert(blocks));
    }

    private static void Paragraph(List<string> lines, List<MdBlock> into)
    {
        // Link reference definitions at the start stay as they were, shown literally.
        var refs = 0;
        while (refs < lines.Count && IsLinkDefinition(lines[refs]))
        {
            refs++;
        }

        if (refs > 0)
        {
            var raw = new StringBuilder();
            for (var i = 0; i < refs; i++)
            {
                if (i > 0)
                {
                    raw.Append('\n');
                }

                raw.Append(lines[i].Trim());
            }

            into.Add(new MdRaw(raw.ToString()));
        }

        if (refs == lines.Count)
        {
            return;
        }

        var text = JoinTrimmed(refs == 0 ? lines : lines.GetRange(refs, lines.Count - refs));
        if (text.Length > 0)
        {
            into.Add(new MdParagraph(MarkdownInlines.Parse(text)));
        }
    }

    private static bool IsLinkDefinition(string line)
    {
        var s = line.TrimStart(' ');
        if (s.Length < 4 || s[0] != '[')
        {
            return false;
        }

        var close = s.IndexOf("]:", StringComparison.Ordinal);
        if (close < 2 || s.IndexOf(']') < close)
        {
            return false;
        }

        var rest = s.Substring(close + 2).Trim();
        return rest.Length > 0;
    }

    // Lines of a paragraph: each without its leading whitespace, the last without trailing whitespace.
    private static string JoinTrimmed(List<string> lines)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                sb.Append('\n');
            }

            sb.Append(lines[i].TrimStart(' ', '\t'));
        }

        return sb.ToString().TrimEnd(' ', '\t', '\n');
    }
}
