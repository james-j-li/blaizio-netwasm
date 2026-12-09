// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How large <see cref="BzMarkdown"/> sets its text.</summary>
public enum MarkdownSize { Default, Sm }

/// <summary>
/// Renders Markdown (<see cref="Markdown.Parse"/>): headings, paragraphs, lists and task lists, quotes,
/// code blocks with syntax highlighting and a copy button, tables that scroll sideways on their own,
/// rules, links and images. Nothing is ever rendered as HTML: raw HTML shows as text, and a link
/// whose URL is not allowed (<see cref="MdUrl.IsSafe"/>) shows as its text. While
/// <see cref="Streaming"/>, a caret follows the text and <c>aria-busy</c> is set; each block is keyed
/// by its content, so as a reply streams in only the last block renders again.
/// </summary>
public sealed class BzMarkdown : Component
{
    /// <summary>The Markdown. Usually live (a reply that grows).</summary>
    public Prop<string> Text { get; set; } = "";

    /// <summary>More is coming: shows the caret and sets <c>aria-busy</c>. Usually live.</summary>
    public Prop<bool> Streaming { get; set; }

    /// <summary>Gives fenced code a copy button. On by default.</summary>
    public bool CodeCopy { get; set; } = true;

    /// <summary>
    /// Renders a link your way (an in-app route, a citation chip). Called only for links whose URL is
    /// allowed; return the whole element.
    /// </summary>
    public Func<MdLink, Content>? LinkContent { get; set; }

    public MarkdownSize Size { get; set; } = MarkdownSize.Default;

    internal const string BaseClasses =
        "bz-markdown min-w-0 break-words text-foreground [&>*+*]:mt-3 [&>h1:not(:first-child)]:mt-6 " +
        "[&>h2:not(:first-child)]:mt-5 [&>h3:not(:first-child)]:mt-4";

    internal const string SmClasses = "text-xs/relaxed [&>*+*]:!mt-2";

    internal const string DefaultClasses = "text-sm/relaxed";

    internal const string CaretClasses =
        "bz-streaming-caret ms-0.5 inline-block h-[1.1em] w-[0.45em] translate-y-[0.15em] rounded-[1px] bg-current opacity-60 " +
        "animate-pulse motion-reduce:animate-none";

    private sealed class Row(string key, MdBlock block, bool caret)
    {
        public string Key { get; } = key;

        public MdBlock Block { get; } = block;

        public bool Caret { get; } = caret;
    }

    protected override Node Build()
    {
        var (text, streaming) = (Text, Streaming);
        var r = new Renderer(CodeCopy, LinkContent, Size == MarkdownSize.Sm);
        var parsed = new Computed<MdDocument>(() => Markdown.Parse(text.Value));

        // A row is kept from one parse to the next while its key (position, caret and content) is the
        // same, so Each keeps its DOM.
        var previous = new Dictionary<string, Row>(StringComparer.Ordinal);
        IReadOnlyList<Row> Rows()
        {
            var doc = parsed.Value;
            var live = streaming.Value;
            var blocks = doc.Blocks;
            var rows = new Row[blocks.Count];
            var kept = new Dictionary<string, Row>(blocks.Count, StringComparer.Ordinal);
            for (var i = 0; i < blocks.Count; i++)
            {
                var caret = live && i == blocks.Count - 1 && blocks[i] is MdParagraph or MdHeading;
                var key = i.ToString(System.Globalization.CultureInfo.InvariantCulture) + (caret ? "|c|" : "|") + MdJson.Write(blocks[i]);
                rows[i] = previous.TryGetValue(key, out var row) ? row : new Row(key, blocks[i], caret);
                kept[key] = rows[i];
            }

            previous = kept;
            return rows;
        }

        // The caret after the text when the last block cannot hold it (a list, a table, code).
        bool CaretAfter()
        {
            if (!streaming.Value)
            {
                return false;
            }

            var blocks = parsed.Value.Blocks;
            return blocks.Count == 0 || blocks[blocks.Count - 1] is not (MdParagraph or MdHeading);
        }

        return Div(
            Attr("data-slot", "markdown"),
            Attr("data-size", Size == MarkdownSize.Sm ? "sm" : "default"),
            Attr("data-streaming", () => streaming.Value ? "true" : null),
            Attr("aria-busy", () => streaming.Value ? "true" : null),
            Primitive.Splat(Attributes, Tw.Merge(BaseClasses, Size == MarkdownSize.Sm ? SmClasses : DefaultClasses)),
            Each(Rows, row => row.Key, row => r.Block(row.Block, row.Caret)),
            When(CaretAfter, () => Div(Attr("data-slot", "markdown-caret"), Span(Attr("aria-hidden", "true"), Class(CaretClasses)))));
    }

    /// <summary>Builds the nodes for a syntax tree. Static: a tree never changes once parsed.</summary>
    internal sealed class Renderer(bool codeCopy, Func<MdLink, Content>? linkContent, bool small)
    {
        public Node Block(MdBlock block, bool caret = false)
        {
            switch (block)
            {
                case MdHeading h:
                    return El("h" + h.Level.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Attr("data-slot", "markdown-heading"),
                        Class(HeadingClasses(h.Level, small)),
                        Inlines(h.Inlines),
                        caret ? Caret() : Spread());
                case MdParagraph p:
                    return El("p", Attr("data-slot", "markdown-paragraph"), Class("m-0"), Inlines(p.Inlines), caret ? Caret() : Spread());
                case MdList l:
                    return List(l);
                case MdCodeBlock c:
                    return Code(c);
                case MdQuote q:
                    return El("blockquote",
                        Attr("data-slot", "markdown-quote"),
                        Class("m-0 border-s-2 border-border ps-3 text-muted-foreground [&>*+*]:mt-2"),
                        Blocks(q.Blocks));
                case MdTable t:
                    return Table(t);
                case MdRule:
                    return El("hr", Attr("data-slot", "markdown-rule"), Class("m-0 border-0 border-t border-border"));
                case MdRaw raw:
                    return El("p",
                        Attr("data-slot", "markdown-raw"),
                        Class("m-0 whitespace-pre-wrap font-mono text-[0.85em] text-muted-foreground"),
                        Html.Text(raw.Text));
                default:
                    return Div(Class("contents"));
            }
        }

        private Content Blocks(IReadOnlyList<MdBlock> blocks) => Spread(blocks.Select(b => (Content)Block(b)).ToArray());

        private static Node Caret() => Span(Attr("data-slot", "streaming-caret"), Attr("aria-hidden", "true"), Class(CaretClasses));

        private static string HeadingClasses(int level, bool small) => (level, small) switch
        {
            (1, false) => "m-0 scroll-m-20 text-xl font-semibold tracking-tight text-balance",
            (2, false) => "m-0 scroll-m-20 text-lg font-semibold tracking-tight text-balance",
            (3, false) => "m-0 scroll-m-20 text-base font-semibold",
            (_, false) => "m-0 scroll-m-20 text-sm font-semibold",
            (1, true) => "m-0 scroll-m-20 text-base font-semibold tracking-tight",
            (2, true) => "m-0 scroll-m-20 text-sm font-semibold",
            _ => "m-0 scroll-m-20 text-xs font-semibold",
        };

        private Node List(MdList l)
        {
            var tasks = l.Items.Any(i => i.Checked is not null);
            var itemClasses = l.Tight ? "ps-1 [&>*+*]:mt-1" : "ps-1 [&>*+*]:mt-2";
            var items = l.Items.Select(item => (Content)(item.Checked is { } done
                ? El("li",
                    Attr("data-slot", "markdown-task"),
                    Attr("data-checked", done ? "true" : "false"),
                    Class("flex list-none items-start gap-2"),
                    El("input",
                        Attr("type", "checkbox"),
                        Attr("disabled", ""),
                        done ? Attr("checked", "") : Spread(),
                        Attr("aria-label", done ? "Done" : "Not done"),
                        Class("mt-[0.3em] size-3.5 shrink-0 accent-primary")),
                    Div(Class("min-w-0 flex-1 [&>*+*]:mt-1"), Blocks(item.Blocks)))
                : El("li", Attr("data-slot", "markdown-list-item"), Class(itemClasses), Blocks(item.Blocks)))).ToArray();
            var listClasses = tasks
                ? (l.Tight ? "m-0 list-none p-0 [&>li+li]:mt-1" : "m-0 list-none p-0 [&>li+li]:mt-2")
                : l.Ordered
                    ? (l.Tight ? "m-0 list-decimal ps-6 marker:text-muted-foreground [&>li+li]:mt-1" : "m-0 list-decimal ps-6 marker:text-muted-foreground [&>li+li]:mt-2")
                    : (l.Tight ? "m-0 list-disc ps-6 marker:text-muted-foreground [&>li+li]:mt-1" : "m-0 list-disc ps-6 marker:text-muted-foreground [&>li+li]:mt-2");
            return El(l.Ordered ? "ol" : "ul",
                Attr("data-slot", "markdown-list"),
                l.Ordered && l.Start != 1 ? Attr("start", l.Start.ToString(System.Globalization.CultureInfo.InvariantCulture)) : Spread(),
                Class(listClasses),
                Spread(items));
        }

        private Node Code(MdCodeBlock c)
        {
            var language = c.Language;
            return new BzCodeBlock
            {
                Size = small ? CodeBlockSize.Sm : CodeBlockSize.Default,
                Attributes = [Attr("data-markdown", "code")],
                ChildContent = new Slot(() => new Content[]
                {
                    language is not null
                        ? new BzCodeBlockHeader
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzCodeBlockTitle { ChildContent = new Slot(() => language) },
                                codeCopy ? new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) } : Spread(),
                            }),
                        }
                        : codeCopy ? new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) } : Spread(),
                    new BzCodeBlockContent { Code = c.Text, Language = language },
                }),
            }.Render();
        }

        private Node Table(MdTable t)
        {
            string AlignClass(int column) => (column < t.Aligns.Count ? t.Aligns[column] : MdAlign.None) switch
            {
                MdAlign.Center => "text-center",
                MdAlign.Right => "text-end",
                _ => "text-start",
            };

            var header = t.Header.Select((cell, i) => (Content)El("th",
                Attr("scope", "col"),
                Class("border-b border-border bg-muted/50 px-3 py-2 font-medium " + AlignClass(i)),
                Inlines(cell))).ToArray();
            var rows = t.Rows.Select(row => (Content)El("tr",
                Class("border-b border-border last:border-b-0"),
                Spread(row.Select((cell, i) => (Content)El("td", Class("px-3 py-2 align-top " + AlignClass(i)), Inlines(cell))).ToArray()))).ToArray();
            return Div(
                Attr("data-slot", "markdown-table"),
                Class("w-full overflow-x-auto rounded-lg border border-border"),
                El("table",
                    Class("m-0 w-full border-collapse text-start"),
                    El("thead", El("tr", Spread(header))),
                    El("tbody", Spread(rows))));
        }

        public Content Inlines(IReadOnlyList<MdInline> inlines)
        {
            if (inlines.Count == 1 && inlines[0] is MdText only)
            {
                return Html.Text(only.Text);
            }

            return Spread(inlines.Select(Inline).ToArray());
        }

        private Content Inline(MdInline node)
        {
            switch (node)
            {
                case MdText t:
                    return Html.Text(t.Text);
                case MdStrong s:
                    return El("strong", Class("font-semibold"), Inlines(s.Inlines));
                case MdEmphasis e:
                    return El("em", Inlines(e.Inlines));
                case MdStrike k:
                    return El("del", Class("text-muted-foreground"), Inlines(k.Inlines));
                case MdCode c:
                    return El("code",
                        Attr("data-slot", "markdown-code"),
                        Class("rounded-md bg-muted px-[0.3em] py-[0.1em] font-mono text-[0.85em] break-words"),
                        Html.Text(c.Text));
                case MdBreak:
                    return El("br");
                case MdImage img:
                    return MdUrl.IsSafe(img.Src)
                        ? El("img",
                            Attr("src", img.Src),
                            Attr("alt", img.Alt),
                            img.Title is null ? Spread() : Attr("title", img.Title),
                            Attr("loading", "lazy"),
                            Class("inline-block h-auto max-w-full rounded-md"))
                        : Html.Text(img.Alt);
                case MdLink l:
                    if (!MdUrl.IsSafe(l.Href))
                    {
                        return Span(Attr("data-slot", "markdown-unsafe-link"), Inlines(l.Inlines));
                    }

                    if (linkContent is not null)
                    {
                        return linkContent(l);
                    }

                    var external = MdUrl.IsExternal(l.Href);
                    return A(
                        Attr("href", l.Href),
                        Attr("data-slot", "markdown-link"),
                        l.Title is null ? Spread() : Attr("title", l.Title),
                        external ? Attr("target", "_blank") : Spread(),
                        external ? Attr("rel", "noopener noreferrer") : Spread(),
                        Class("font-medium text-primary underline decoration-primary/40 underline-offset-4 hover:decoration-primary"),
                        Inlines(l.Inlines));
                default:
                    return Spread();
            }
        }
    }
}
