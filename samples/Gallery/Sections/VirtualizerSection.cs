using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class VirtualizerSection
{
    public const string Title = "Virtualizer";

    // Gallery styles inline: its own markup is not scanned for utilities. border-box keeps a fixed row at ItemSize.
    private const string RowStyle = "display:flex;align-items:center;gap:.5rem;padding:0 .75rem;border-bottom:1px solid var(--border);box-sizing:border-box;font-size:.875rem";

    private static readonly int[] Many = Enumerable.Range(0, 10_000).ToArray();

    private static readonly string[] Words = "lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor".Split(' ');

    private static string Sentence(int i) => string.Join(" ", Enumerable.Range(0, 4 + (i * 7 % 23)).Select(n => Words[(i + n) % Words.Length]));

    public static Node Build() =>
        Div(Style("display:flex;flex-wrap:wrap;gap:2rem;align-items:flex-start"),
            Div(Style("width:16rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
                new BzVirtualizer<int>
                {
                    Items = Many,
                    MaxHeight = "16rem",
                    Attributes = [Id("virtualizer-fixed")],
                    ChildContent = ctx => Div(Splat(ctx.Attributes, null, RowStyle), Span(Style("color:var(--muted-foreground);width:3rem"), "#" + ctx.Index), Span("Row " + ctx.Item)),
                }),
            Div(Style("width:20rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
                new BzVirtualizer<int>
                {
                    Items = Enumerable.Range(0, 1000).ToArray(),
                    Dynamic = true,
                    ItemSize = 56,
                    MaxHeight = "16rem",
                    Attributes = [Id("virtualizer-dynamic")],
                    ChildContent = ctx => Div(Spread(ctx.Attributes), Style("padding:.5rem .75rem;border-bottom:1px solid var(--border);font-size:.875rem"),
                        Strong("Message " + ctx.Item), P(Style("margin:.25rem 0 0;color:var(--muted-foreground)"), Sentence(ctx.Item))),
                }),
            Div(Style("width:16rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
                new BzVirtualizer<int>
                {
                    ItemsProvider = request => new ValueTask<VirtualizerResult<int>>(new VirtualizerResult<int>(
                        Enumerable.Range(request.StartIndex, Math.Max(0, Math.Min(request.Count, 100_000 - request.StartIndex))).ToArray(), 100_000)),
                    MaxHeight = "16rem",
                    Attributes = [Id("virtualizer-provider")],
                    ChildContent = ctx => Div(Splat(ctx.Attributes, null, RowStyle), Span("Record " + ctx.Item)),
                }));
}
