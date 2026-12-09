using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BlaizioNw;

// The inline pass: code spans, backslash escapes, entities, autolinks (<...> and GFM's bare URLs),
// links and images with titles, hard and soft breaks, and emphasis, strong and strikethrough through a
// simplified version of CommonMark's delimiter stack (flanking rules, the rule of three, links that
// cannot hold links). Reference links stay literal. Raw inline HTML stays literal text.

internal sealed class MarkdownInlines
{
    // One item of the working list: a finished node, plain text, a run of delimiters, or a bracket.
    private sealed class Item
    {
        public MdInline? Node;
        public string? Text;
        public char Delim;
        public int Count;
        public int Original;
        public bool CanOpen;
        public bool CanClose;
        public Item? Prev;
        public Item? Next;
    }

    private sealed class Bracket(Item item, bool image, Bracket? previous)
    {
        public Item Item { get; } = item;

        public bool Image { get; } = image;

        public Bracket? Previous { get; } = previous;

        public bool Active { get; set; } = true;
    }

    private readonly string _s;
    private int _i;
    private Item? _head;
    private Item? _tail;
    private Bracket? _brackets;
    private readonly StringBuilder _pending = new();

    private MarkdownInlines(string s) => _s = s;

    public static IReadOnlyList<MdInline> Parse(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<MdInline>();
        }

        var p = new MarkdownInlines(text);
        p.Run();
        p.ProcessEmphasis(null);
        var list = Collect(p._head, null);
        return Autolinks(list);
    }

    // ---- the scan ---------------------------------------------------------------------------------

    private void Run()
    {
        var s = _s;
        while (_i < s.Length)
        {
            var c = s[_i];
            switch (c)
            {
                case '\n':
                    LineBreak(hard: false);
                    break;
                case '\\':
                    if (_i + 1 < s.Length && s[_i + 1] == '\n')
                    {
                        _i++;
                        LineBreak(hard: true);
                    }
                    else if (_i + 1 < s.Length && IsAsciiPunctuation(s[_i + 1]))
                    {
                        _pending.Append(s[_i + 1]);
                        _i += 2;
                    }
                    else
                    {
                        _pending.Append('\\');
                        _i++;
                    }

                    break;
                case '`':
                    CodeSpan();
                    break;
                case '*':
                case '_':
                case '~':
                    Delimiters(c);
                    break;
                case '[':
                    PushBracket(image: false);
                    break;
                case '!':
                    if (_i + 1 < s.Length && s[_i + 1] == '[')
                    {
                        PushBracket(image: true);
                    }
                    else
                    {
                        _pending.Append('!');
                        _i++;
                    }

                    break;
                case ']':
                    CloseBracket();
                    break;
                case '<':
                    if (!AngleAutolink())
                    {
                        _pending.Append('<');
                        _i++;
                    }

                    break;
                case '&':
                    if (Entity(s, _i, out var decoded, out var length))
                    {
                        _pending.Append(decoded);
                        _i += length;
                    }
                    else
                    {
                        _pending.Append('&');
                        _i++;
                    }

                    break;
                default:
                {
                    var start = _i;
                    while (_i < s.Length && !IsSpecial(s[_i]))
                    {
                        _i++;
                    }

                    _pending.Append(s, start, _i - start);
                    break;
                }
            }
        }

        Flush();
    }

    private static bool IsSpecial(char c) => c is '\n' or '\\' or '`' or '*' or '_' or '~' or '[' or '!' or ']' or '<' or '&';

    private void LineBreak(bool hard)
    {
        // _i is at the '\n'.
        var spaces = 0;
        while (spaces < _pending.Length && _pending[_pending.Length - 1 - spaces] == ' ')
        {
            spaces++;
        }

        _pending.Length -= spaces;
        if (hard || spaces >= 2)
        {
            Append(MdBreak.Instance);
        }
        else
        {
            _pending.Append('\n');
        }

        _i++;
        while (_i < _s.Length && _s[_i] is ' ' or '\t')
        {
            _i++;
        }
    }

    private void CodeSpan()
    {
        var s = _s;
        var start = _i;
        var run = 0;
        while (_i < s.Length && s[_i] == '`')
        {
            run++;
            _i++;
        }

        var search = _i;
        while (search < s.Length)
        {
            var open = s.IndexOf('`', search);
            if (open < 0)
            {
                break;
            }

            var close = open;
            while (close < s.Length && s[close] == '`')
            {
                close++;
            }

            if (close - open == run)
            {
                var content = s.Substring(_i, open - _i).Replace('\n', ' ');
                if (content.Length >= 2 && content[0] == ' ' && content[content.Length - 1] == ' ' && content.Trim(' ').Length > 0)
                {
                    content = content.Substring(1, content.Length - 2);
                }

                Append(new MdCode(content));
                _i = close;
                return;
            }

            search = close;
        }

        // No closing run: the backticks are text.
        _pending.Append(s, start, run);
    }

    private void Delimiters(char c)
    {
        var s = _s;
        var start = _i;
        while (_i < s.Length && s[_i] == c)
        {
            _i++;
        }

        var count = _i - start;
        if (c == '~' && count > 2)
        {
            _pending.Append(c, count);
            return;
        }

        var before = start > 0 ? s[start - 1] : '\n';
        var after = _i < s.Length ? s[_i] : '\n';
        var beforeSpace = char.IsWhiteSpace(before);
        var afterSpace = char.IsWhiteSpace(after);
        var beforePunct = IsPunctuation(before);
        var afterPunct = IsPunctuation(after);
        var left = !afterSpace && (!afterPunct || beforeSpace || beforePunct);
        var right = !beforeSpace && (!beforePunct || afterSpace || afterPunct);
        bool canOpen, canClose;
        if (c == '_')
        {
            canOpen = left && (!right || beforePunct);
            canClose = right && (!left || afterPunct);
        }
        else
        {
            canOpen = left;
            canClose = right;
        }

        Flush();
        Add(new Item { Delim = c, Count = count, Original = count, CanOpen = canOpen, CanClose = canClose, Text = null });
    }

    private void PushBracket(bool image)
    {
        Flush();
        var item = new Item { Text = image ? "![" : "[" };
        Add(item);
        _brackets = new Bracket(item, image, _brackets);
        _i += image ? 2 : 1;
    }

    private void CloseBracket()
    {
        var opener = _brackets;
        _i++;
        if (opener is null)
        {
            _pending.Append(']');
            return;
        }

        if (!opener.Active)
        {
            _brackets = opener.Previous;
            _pending.Append(']');
            return;
        }

        if (!InlineLinkTail(_i, out var href, out var title, out var end))
        {
            _brackets = opener.Previous;
            _pending.Append(']');
            return;
        }

        Flush();
        ProcessEmphasis(opener.Item);
        var children = Collect(opener.Item.Next, null);
        // Drop the opener and everything after it; the link takes their place.
        _tail = opener.Item.Prev;
        if (_tail is null)
        {
            _head = null;
        }
        else
        {
            _tail.Next = null;
        }

        _brackets = opener.Previous;
        if (opener.Image)
        {
            Append(new MdImage(href, title, PlainText(children)));
        }
        else
        {
            Append(new MdLink(href, title, children));
            // Links cannot hold links: the openers before this one can no longer make one.
            for (var b = _brackets; b is not null; b = b.Previous)
            {
                if (!b.Image)
                {
                    b.Active = false;
                }
            }
        }

        _i = end;
    }

    // (destination "title") right after a ']'.
    private bool InlineLinkTail(int p, out string href, out string? title, out int end)
    {
        var s = _s;
        href = "";
        title = null;
        end = p;
        if (p >= s.Length || s[p] != '(')
        {
            return false;
        }

        p = SkipLinkSpace(s, p + 1);
        if (p >= s.Length)
        {
            return false;
        }

        var dest = new StringBuilder();
        if (s[p] == '<')
        {
            p++;
            while (p < s.Length && s[p] != '>')
            {
                if (s[p] is '\n' or '<')
                {
                    return false;
                }

                if (s[p] == '\\' && p + 1 < s.Length && IsAsciiPunctuation(s[p + 1]))
                {
                    p++;
                }

                dest.Append(s[p]);
                p++;
            }

            if (p >= s.Length)
            {
                return false;
            }

            p++;
        }
        else
        {
            var depth = 0;
            while (p < s.Length)
            {
                var ch = s[p];
                if (ch == '\\' && p + 1 < s.Length && IsAsciiPunctuation(s[p + 1]))
                {
                    dest.Append(s[p + 1]);
                    p += 2;
                    continue;
                }

                if (char.IsWhiteSpace(ch) || char.IsControl(ch))
                {
                    break;
                }

                if (ch == '(')
                {
                    depth++;
                    if (depth > 32)
                    {
                        return false;
                    }
                }
                else if (ch == ')')
                {
                    if (depth == 0)
                    {
                        break;
                    }

                    depth--;
                }

                dest.Append(ch);
                p++;
            }

            if (depth != 0)
            {
                return false;
            }
        }

        var beforeTitle = p;
        p = SkipLinkSpace(s, p);
        if (p < s.Length && p > beforeTitle && s[p] is '"' or '\'' or '(')
        {
            var close = s[p] == '(' ? ')' : s[p];
            var t = new StringBuilder();
            p++;
            while (p < s.Length && s[p] != close)
            {
                if (s[p] == '\\' && p + 1 < s.Length && IsAsciiPunctuation(s[p + 1]))
                {
                    p++;
                }

                t.Append(s[p]);
                p++;
            }

            if (p >= s.Length)
            {
                return false;
            }

            p++;
            title = DecodeEntities(t.ToString());
            p = SkipLinkSpace(s, p);
        }

        if (p >= s.Length || s[p] != ')')
        {
            return false;
        }

        href = DecodeEntities(dest.ToString());
        end = p + 1;
        return true;
    }

    private static int SkipLinkSpace(string s, int p)
    {
        var newlines = 0;
        while (p < s.Length && s[p] is ' ' or '\t' or '\n')
        {
            if (s[p] == '\n' && ++newlines > 1)
            {
                break;
            }

            p++;
        }

        return p;
    }

    // <https://example.com> or <someone@example.com>.
    private bool AngleAutolink()
    {
        var s = _s;
        var close = s.IndexOf('>', _i + 1);
        if (close < 0)
        {
            return false;
        }

        var inner = s.Substring(_i + 1, close - _i - 1);
        if (inner.Length == 0 || inner.IndexOfAny([' ', '\t', '\n', '<']) >= 0)
        {
            return false;
        }

        string href;
        var colon = inner.IndexOf(':');
        if (colon >= 2 && colon <= 32 && IsScheme(inner.Substring(0, colon)))
        {
            href = inner;
        }
        else if (IsEmail(inner))
        {
            href = "mailto:" + inner;
        }
        else
        {
            return false;
        }

        Append(new MdLink(href, null, [new MdText(inner)]));
        _i = close + 1;
        return true;
    }

    private static bool IsScheme(string s)
    {
        if (s.Length < 2 || !IsAsciiLetter(s[0]))
        {
            return false;
        }

        foreach (var c in s)
        {
            if (!(IsAsciiLetter(c) || (c >= '0' && c <= '9') || c is '+' or '.' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsEmail(string s)
    {
        var at = s.IndexOf('@');
        if (at < 1 || at != s.LastIndexOf('@') || at == s.Length - 1)
        {
            return false;
        }

        var domain = s.Substring(at + 1);
        return domain.IndexOf('.') > 0 && !domain.EndsWith(".", StringComparison.Ordinal);
    }

    private static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

    // ---- the working list -------------------------------------------------------------------------

    private void Flush()
    {
        if (_pending.Length == 0)
        {
            return;
        }

        Add(new Item { Text = _pending.ToString() });
        _pending.Clear();
    }

    private void Append(MdInline node)
    {
        Flush();
        Add(new Item { Node = node });
    }

    private void Add(Item item)
    {
        item.Prev = _tail;
        if (_tail is null)
        {
            _head = item;
        }
        else
        {
            _tail.Next = item;
        }

        _tail = item;
    }

    private void Remove(Item item)
    {
        if (item.Prev is null)
        {
            _head = item.Next;
        }
        else
        {
            item.Prev.Next = item.Next;
        }

        if (item.Next is null)
        {
            _tail = item.Prev;
        }
        else
        {
            item.Next.Prev = item.Prev;
        }
    }

    // Matches delimiter runs after `bottom` (the whole list when null) into emphasis, strong and
    // strikethrough, innermost first.
    private void ProcessEmphasis(Item? bottom)
    {
        var openersBottom = new Item?[18];
        for (var k = 0; k < openersBottom.Length; k++)
        {
            openersBottom[k] = bottom;
        }

        var closer = bottom is null ? _head : bottom.Next;
        while (closer is not null)
        {
            if (closer.Delim == '\0' || !closer.CanClose)
            {
                closer = closer.Next;
                continue;
            }

            var key = (closer.Delim == '*' ? 0 : closer.Delim == '_' ? 1 : 2) * 6 + (closer.CanOpen ? 3 : 0) + closer.Original % 3;
            var opener = closer.Prev;
            var found = false;
            while (opener is not null && opener != bottom && opener != openersBottom[key])
            {
                if (opener.Delim == closer.Delim && opener.CanOpen)
                {
                    if (closer.Delim == '~')
                    {
                        found = opener.Count == closer.Count;
                    }
                    else
                    {
                        var odd = (closer.CanOpen || opener.CanClose) && (opener.Original + closer.Original) % 3 == 0
                            && !(opener.Original % 3 == 0 && closer.Original % 3 == 0);
                        found = !odd;
                    }

                    if (found)
                    {
                        break;
                    }
                }

                opener = opener.Prev;
            }

            if (!found || opener is null)
            {
                openersBottom[key] = closer.Prev;
                if (!closer.CanOpen)
                {
                    // Neither opens nor closes any more: plain text from here on.
                    closer.CanClose = false;
                }

                closer = closer.Next;
                continue;
            }

            var use = closer.Delim == '~' ? closer.Count : closer.Count >= 2 && opener.Count >= 2 ? 2 : 1;
            opener.Count -= use;
            closer.Count -= use;
            var inner = Collect(opener.Next, closer);
            MdInline node = closer.Delim == '~' ? new MdStrike(inner) : use == 2 ? new MdStrong(inner) : new MdEmphasis(inner);
            var wrapped = new Item { Node = node, Prev = opener, Next = closer };
            opener.Next = wrapped;
            closer.Prev = wrapped;
            if (opener.Count == 0)
            {
                Remove(opener);
            }

            if (closer.Count == 0)
            {
                var next = closer.Next;
                Remove(closer);
                closer = next;
            }
        }
    }

    // The nodes from `from` up to (not including) `to`, with leftover delimiters and brackets as text
    // and neighbouring text joined.
    private static List<MdInline> Collect(Item? from, Item? to)
    {
        var result = new List<MdInline>();
        var text = new StringBuilder();
        for (var item = from; item is not null && item != to; item = item.Next)
        {
            if (item.Node is not null)
            {
                if (item.Node is MdText t)
                {
                    text.Append(t.Text);
                    continue;
                }

                if (text.Length > 0)
                {
                    result.Add(new MdText(text.ToString()));
                    text.Clear();
                }

                result.Add(item.Node);
            }
            else if (item.Delim != '\0')
            {
                text.Append(item.Delim, item.Count);
            }
            else if (item.Text is not null)
            {
                text.Append(item.Text);
            }
        }

        if (text.Length > 0)
        {
            result.Add(new MdText(text.ToString()));
        }

        return result;
    }

    // ---- GFM bare URLs ----------------------------------------------------------------------------

    private static IReadOnlyList<MdInline> Autolinks(List<MdInline> inlines)
    {
        List<MdInline>? result = null;
        for (var i = 0; i < inlines.Count; i++)
        {
            var node = inlines[i];
            MdInline? replaced = node switch
            {
                MdStrong s => new MdStrong(Autolinks(new List<MdInline>(s.Inlines))),
                MdEmphasis e => new MdEmphasis(Autolinks(new List<MdInline>(e.Inlines))),
                MdStrike k => new MdStrike(Autolinks(new List<MdInline>(k.Inlines))),
                _ => null,
            };
            if (replaced is not null)
            {
                result ??= inlines.GetRange(0, i);
                result.Add(replaced);
                continue;
            }

            if (node is MdText text && HasUrlStart(text.Text))
            {
                result ??= inlines.GetRange(0, i);
                SplitUrls(text.Text, result);
                continue;
            }

            result?.Add(node);
        }

        return result ?? inlines;
    }

    private static bool HasUrlStart(string s) =>
        s.IndexOf("http://", StringComparison.OrdinalIgnoreCase) >= 0
        || s.IndexOf("https://", StringComparison.OrdinalIgnoreCase) >= 0
        || s.IndexOf("www.", StringComparison.OrdinalIgnoreCase) >= 0;

    private static void SplitUrls(string s, List<MdInline> into)
    {
        var last = 0;
        var i = 0;
        while (i < s.Length)
        {
            var boundary = i == 0 || char.IsWhiteSpace(s[i - 1]) || s[i - 1] is '(' or '*' or '_' or '~' or '"' or '\'';
            var prefix = !boundary ? 0
                : StartsWith(s, i, "https://") ? 8
                : StartsWith(s, i, "http://") ? 7
                : StartsWith(s, i, "www.") ? 4
                : 0;
            if (prefix == 0)
            {
                i++;
                continue;
            }

            var end = i;
            while (end < s.Length && !char.IsWhiteSpace(s[end]) && s[end] != '<')
            {
                end++;
            }

            // Trailing punctuation is not part of the URL, nor an unmatched closing parenthesis.
            while (end > i + prefix)
            {
                var ch = s[end - 1];
                if (ch is '?' or '!' or '.' or ',' or ':' or '*' or '_' or '~' or '\'' or '"' or ';')
                {
                    end--;
                    continue;
                }

                if (ch == ')')
                {
                    var open = 0;
                    var close = 0;
                    for (var k = i; k < end; k++)
                    {
                        if (s[k] == '(')
                        {
                            open++;
                        }
                        else if (s[k] == ')')
                        {
                            close++;
                        }
                    }

                    if (close > open)
                    {
                        end--;
                        continue;
                    }
                }

                break;
            }

            var url = s.Substring(i, end - i);
            var host = url.Substring(prefix);
            var slash = host.IndexOfAny(['/', '?', '#']);
            var domain = slash < 0 ? host : host.Substring(0, slash);
            if (domain.Length == 0 || (prefix == 4 && domain.IndexOf('.') < 0) || domain.IndexOf('_') >= 0)
            {
                i = end > i ? end : i + 1;
                continue;
            }

            if (i > last)
            {
                into.Add(new MdText(s.Substring(last, i - last)));
            }

            into.Add(new MdLink(prefix == 4 ? "http://" + url : url, null, [new MdText(url)]));
            last = end;
            i = end;
        }

        if (last < s.Length)
        {
            into.Add(new MdText(s.Substring(last)));
        }
    }

    private static bool StartsWith(string s, int i, string prefix) =>
        string.Compare(s, i, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) == 0 && s.Length - i > prefix.Length;

    // ---- characters -------------------------------------------------------------------------------

    internal static bool IsAsciiPunctuation(char c) =>
        (c >= '!' && c <= '/') || (c >= ':' && c <= '@') || (c >= '[' && c <= '`') || (c >= '{' && c <= '~');

    private static bool IsPunctuation(char c) => char.IsPunctuation(c) || char.IsSymbol(c);

    internal static string PlainText(IReadOnlyList<MdInline> inlines)
    {
        var sb = new StringBuilder();
        AppendPlain(inlines, sb);
        return sb.ToString();
    }

    internal static void AppendPlain(IReadOnlyList<MdInline> inlines, StringBuilder sb)
    {
        foreach (var node in inlines)
        {
            switch (node)
            {
                case MdText t: sb.Append(t.Text); break;
                case MdCode c: sb.Append(c.Text); break;
                case MdStrong s: AppendPlain(s.Inlines, sb); break;
                case MdEmphasis e: AppendPlain(e.Inlines, sb); break;
                case MdStrike k: AppendPlain(k.Inlines, sb); break;
                case MdLink l: AppendPlain(l.Inlines, sb); break;
                case MdImage i: sb.Append(i.Alt); break;
                case MdBreak: sb.Append('\n'); break;
            }
        }
    }

    // Backslash escapes and entities, for a fence's info string.
    internal static string Unescape(string s)
    {
        if (s.IndexOf('\\') < 0 && s.IndexOf('&') < 0)
        {
            return s;
        }

        var sb = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && i + 1 < s.Length && IsAsciiPunctuation(s[i + 1]))
            {
                sb.Append(s[++i]);
            }
            else if (s[i] == '&' && Entity(s, i, out var decoded, out var length))
            {
                sb.Append(decoded);
                i += length - 1;
            }
            else
            {
                sb.Append(s[i]);
            }
        }

        return sb.ToString();
    }

    private static string DecodeEntities(string s)
    {
        if (s.IndexOf('&') < 0)
        {
            return s;
        }

        var sb = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '&' && Entity(s, i, out var decoded, out var length))
            {
                sb.Append(decoded);
                i += length - 1;
            }
            else
            {
                sb.Append(s[i]);
            }
        }

        return sb.ToString();
    }

    private static readonly Dictionary<string, string> Named = new(StringComparer.Ordinal)
    {
        ["amp"] = "&", ["lt"] = "<", ["gt"] = ">", ["quot"] = "\"", ["apos"] = "'", ["nbsp"] = " ",
        ["copy"] = "©", ["reg"] = "®", ["trade"] = "™", ["hellip"] = "…", ["mdash"] = "—",
        ["ndash"] = "–", ["lsquo"] = "‘", ["rsquo"] = "’", ["ldquo"] = "“", ["rdquo"] = "”",
        ["laquo"] = "«", ["raquo"] = "»", ["times"] = "×", ["divide"] = "÷", ["deg"] = "°",
        ["plusmn"] = "±", ["middot"] = "·", ["bull"] = "•", ["euro"] = "€", ["pound"] = "£",
        ["yen"] = "¥", ["cent"] = "¢", ["sect"] = "§", ["para"] = "¶", ["larr"] = "←",
        ["rarr"] = "→", ["uarr"] = "↑", ["darr"] = "↓", ["check"] = "✓",
    };

    // An entity at s[i] ('&'): &name; (a common set), &#123; or &#x1F600;.
    internal static bool Entity(string s, int i, out string decoded, out int length)
    {
        decoded = "";
        length = 0;
        var semi = s.IndexOf(';', i + 1);
        if (semi < 0 || semi - i > 33 || semi == i + 1)
        {
            return false;
        }

        var body = s.Substring(i + 1, semi - i - 1);
        if (body[0] == '#')
        {
            var hex = body.Length > 1 && body[1] is 'x' or 'X';
            var digits = body.Substring(hex ? 2 : 1);
            if (digits.Length == 0 || digits.Length > (hex ? 6 : 7)
                || !int.TryParse(digits, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var code))
            {
                return false;
            }

            decoded = code == 0 || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF) ? "�" : char.ConvertFromUtf32(code);
            length = semi - i + 1;
            return true;
        }

        if (!Named.TryGetValue(body, out var named))
        {
            return false;
        }

        decoded = named;
        length = semi - i + 1;
        return true;
    }

    // Whether s[i] ('&') starts something that reads as an entity (so the writer escapes it).
    internal static bool LooksLikeEntity(string s, int i)
    {
        var j = i + 1;
        if (j < s.Length && s[j] == '#')
        {
            j++;
            if (j < s.Length && s[j] is 'x' or 'X')
            {
                j++;
            }
        }

        var start = j;
        while (j < s.Length && j - start < 32 && char.IsLetterOrDigit(s[j]))
        {
            j++;
        }

        return j > start && j < s.Length && s[j] == ';';
    }
}
