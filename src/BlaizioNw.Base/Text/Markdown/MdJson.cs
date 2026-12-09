using System;
using System.Collections.Generic;

namespace BlaizioNw;

/// <summary>
/// The syntax tree as compact JSON, the form the rich text editor's script reads and writes. A block
/// or inline is an object with a type <c>t</c>; plain text is a bare string.
/// </summary>
/// <remarks>
/// Blocks: <c>{"t":"h","l":2,"c":[...]}</c>, <c>{"t":"p","c":[...]}</c>,
/// <c>{"t":"ul"|"ol","s":1,"tight":true,"i":[{"k":true|false|null,"b":[...]}]}</c>,
/// <c>{"t":"code","lang":"cs","x":"..."}</c>, <c>{"t":"quote","b":[...]}</c>,
/// <c>{"t":"table","a":["","l","c","r"],"h":[[...]],"r":[[[...]]]}</c>, <c>{"t":"hr"}</c>,
/// <c>{"t":"raw","x":"..."}</c>. Inlines: <c>"text"</c>, <c>{"t":"b"|"i"|"s","c":[...]}</c>,
/// <c>{"t":"code","x":"..."}</c>, <c>{"t":"a","href":"...","title":"...","c":[...]}</c>,
/// <c>{"t":"img","src":"...","alt":"...","title":"..."}</c>, <c>{"t":"br"}</c>.
/// <see cref="Read"/> skips what it does not know and never throws.
/// </remarks>
public static class MdJson
{
    public static string Write(MdDocument doc)
    {
        var w = new BzJsonWriter();
        Blocks(w, doc.Blocks);
        return w.ToString();
    }

    /// <summary>One block as JSON: a fingerprint of its structure and text.</summary>
    public static string Write(MdBlock block)
    {
        var w = new BzJsonWriter();
        Block(w, block);
        return w.ToString();
    }

    /// <summary>Reads a document; an empty one for input that is not JSON.</summary>
    public static MdDocument Read(string? json)
    {
        try
        {
            return Read(BzJsonValue.Parse(json));
        }
        catch (Exception e) when (e is FormatException or ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            return MdDocument.Empty;
        }
    }

    /// <summary>Reads a document from a parsed array of blocks (or an object with a <c>blocks</c> array).</summary>
    public static MdDocument Read(BzJsonValue value) =>
        new(ReadBlocks(value.Kind == BzJsonKind.Object ? value["blocks"] : value));

    // ---- writing ----------------------------------------------------------------------------------

    private static void Blocks(BzJsonWriter w, IReadOnlyList<MdBlock> blocks)
    {
        w.BeginArray();
        foreach (var b in blocks)
        {
            Block(w, b);
        }

        w.EndArray();
    }

    private static void Block(BzJsonWriter w, MdBlock b)
    {
        w.BeginObject();
        switch (b)
        {
            case MdHeading h:
                w.Name("t").String("h").Name("l").Number(h.Level).Name("c");
                Inlines(w, h.Inlines);
                break;
            case MdParagraph p:
                w.Name("t").String("p").Name("c");
                Inlines(w, p.Inlines);
                break;
            case MdList l:
                w.Name("t").String(l.Ordered ? "ol" : "ul").Name("s").Number(l.Start).Name("tight").Bool(l.Tight).Name("i").BeginArray();
                foreach (var item in l.Items)
                {
                    w.BeginObject().Name("k");
                    if (item.Checked is { } c)
                    {
                        w.Bool(c);
                    }
                    else
                    {
                        w.NullValue();
                    }

                    w.Name("b");
                    Blocks(w, item.Blocks);
                    w.EndObject();
                }

                w.EndArray();
                break;
            case MdCodeBlock c:
                w.Name("t").String("code").Name("lang").String(c.Language).Name("x").String(c.Text);
                break;
            case MdQuote q:
                w.Name("t").String("quote").Name("b");
                Blocks(w, q.Blocks);
                break;
            case MdTable t:
                w.Name("t").String("table").Name("a").BeginArray();
                foreach (var a in t.Aligns)
                {
                    w.String(a switch { MdAlign.Left => "l", MdAlign.Center => "c", MdAlign.Right => "r", _ => "" });
                }

                w.EndArray().Name("h").BeginArray();
                foreach (var cell in t.Header)
                {
                    Inlines(w, cell);
                }

                w.EndArray().Name("r").BeginArray();
                foreach (var row in t.Rows)
                {
                    w.BeginArray();
                    foreach (var cell in row)
                    {
                        Inlines(w, cell);
                    }

                    w.EndArray();
                }

                w.EndArray();
                break;
            case MdRule:
                w.Name("t").String("hr");
                break;
            case MdRaw r:
                w.Name("t").String("raw").Name("x").String(r.Text);
                break;
        }

        w.EndObject();
    }

    private static void Inlines(BzJsonWriter w, IReadOnlyList<MdInline> inlines)
    {
        w.BeginArray();
        foreach (var node in inlines)
        {
            switch (node)
            {
                case MdText t:
                    w.String(t.Text);
                    break;
                case MdStrong s:
                    w.BeginObject().Name("t").String("b").Name("c");
                    Inlines(w, s.Inlines);
                    w.EndObject();
                    break;
                case MdEmphasis e:
                    w.BeginObject().Name("t").String("i").Name("c");
                    Inlines(w, e.Inlines);
                    w.EndObject();
                    break;
                case MdStrike k:
                    w.BeginObject().Name("t").String("s").Name("c");
                    Inlines(w, k.Inlines);
                    w.EndObject();
                    break;
                case MdCode c:
                    w.BeginObject().Name("t").String("code").Name("x").String(c.Text).EndObject();
                    break;
                case MdLink l:
                    w.BeginObject().Name("t").String("a").Name("href").String(l.Href);
                    if (l.Title is not null)
                    {
                        w.Name("title").String(l.Title);
                    }

                    w.Name("c");
                    Inlines(w, l.Inlines);
                    w.EndObject();
                    break;
                case MdImage i:
                    w.BeginObject().Name("t").String("img").Name("src").String(i.Src).Name("alt").String(i.Alt);
                    if (i.Title is not null)
                    {
                        w.Name("title").String(i.Title);
                    }

                    w.EndObject();
                    break;
                case MdBreak:
                    w.BeginObject().Name("t").String("br").EndObject();
                    break;
            }
        }

        w.EndArray();
    }

    // ---- reading ----------------------------------------------------------------------------------

    private static List<MdBlock> ReadBlocks(BzJsonValue array)
    {
        var blocks = new List<MdBlock>();
        foreach (var v in array.Items)
        {
            if (ReadBlock(v) is { } b)
            {
                blocks.Add(b);
            }
        }

        return blocks;
    }

    private static MdBlock? ReadBlock(BzJsonValue v)
    {
        switch (v["t"].AsString())
        {
            case "h":
                return new MdHeading(v["l"].AsInt(1), ReadInlines(v["c"]));
            case "p":
                return new MdParagraph(ReadInlines(v["c"]));
            case "ul":
            case "ol":
            {
                var items = new List<MdListItem>();
                foreach (var item in v["i"].Items)
                {
                    var k = item["k"];
                    items.Add(new MdListItem(k.Kind == BzJsonKind.Bool ? k.AsBool() : null, ReadBlocks(item["b"])));
                }

                return new MdList(v["t"].AsString() == "ol", v["s"].AsInt(1), v["tight"].AsBool(true), items);
            }

            case "code":
                return new MdCodeBlock(v["lang"].AsString(), v["x"].AsString() ?? "");
            case "quote":
                return new MdQuote(ReadBlocks(v["b"]));
            case "table":
            {
                var aligns = new List<MdAlign>();
                foreach (var a in v["a"].Items)
                {
                    aligns.Add(a.AsString() switch { "l" => MdAlign.Left, "c" => MdAlign.Center, "r" => MdAlign.Right, _ => MdAlign.None });
                }

                var header = new List<IReadOnlyList<MdInline>>();
                foreach (var cell in v["h"].Items)
                {
                    header.Add(ReadInlines(cell));
                }

                while (aligns.Count < header.Count)
                {
                    aligns.Add(MdAlign.None);
                }

                var rows = new List<IReadOnlyList<IReadOnlyList<MdInline>>>();
                foreach (var row in v["r"].Items)
                {
                    var cells = new List<IReadOnlyList<MdInline>>();
                    foreach (var cell in row.Items)
                    {
                        cells.Add(ReadInlines(cell));
                    }

                    rows.Add(cells);
                }

                return new MdTable(aligns, header, rows);
            }

            case "hr":
                return MdRule.Instance;
            case "raw":
                return new MdRaw(v["x"].AsString() ?? "");
            default:
                return null;
        }
    }

    private static List<MdInline> ReadInlines(BzJsonValue array)
    {
        var inlines = new List<MdInline>();
        foreach (var v in array.Items)
        {
            if (v.Kind == BzJsonKind.String)
            {
                var text = v.AsString()!;
                if (text.Length > 0)
                {
                    inlines.Add(new MdText(text));
                }

                continue;
            }

            switch (v["t"].AsString())
            {
                case "b":
                    inlines.Add(new MdStrong(ReadInlines(v["c"])));
                    break;
                case "i":
                    inlines.Add(new MdEmphasis(ReadInlines(v["c"])));
                    break;
                case "s":
                    inlines.Add(new MdStrike(ReadInlines(v["c"])));
                    break;
                case "code":
                    inlines.Add(new MdCode(v["x"].AsString() ?? ""));
                    break;
                case "a":
                    inlines.Add(new MdLink(v["href"].AsString() ?? "", v["title"].AsString(), ReadInlines(v["c"])));
                    break;
                case "img":
                    inlines.Add(new MdImage(v["src"].AsString() ?? "", v["title"].AsString(), v["alt"].AsString() ?? ""));
                    break;
                case "br":
                    inlines.Add(MdBreak.Instance);
                    break;
            }
        }

        return inlines;
    }
}
