// Port of Blaizio.Base/Components/TableOfContents (BaseTableOfContents, TocHeading). The headings come
// back from the scan through a callback (ts/tocScan.ts, a BlaizioNw addition: the bridge has no return
// values); toc.ts itself is unchanged. NavigationManager.LocationChanged becomes the NetWasm.UI
// Router's Path signal, and Rescan() is public for content that changes without a navigation.
// ItemContent is a Func returning the link element (not a Slot) so each heading stays one <a> in the
// nav, with no wrapper. HeaderContent is rendered while there are no headings too (the nav is
// hidden then). Left out: the trimming DynamicDependency (no reflection here).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>One entry of a <see cref="BaseTableOfContents"/>: a heading discovered in the page content.</summary>
/// <param name="Id">The heading element's id (assigned from the text when it had none).</param>
/// <param name="Text">The heading's text content.</param>
/// <param name="Level">The heading level (2 for h2, 3 for h3, ...) - drives indentation.</param>
public sealed record TocHeading(string Id, string Text, int Level);

/// <summary>
/// A "what's on this page" nav: ts/toc.ts scans the page content for headings (assigning ids where
/// missing), this component renders one link per heading, and the module's scrollspy highlights the
/// link of the section in view by toggling data-active on it. Link clicks smooth-scroll to the heading
/// and, with <see cref="UpdateHash"/>, write <c>/page#section</c> to the URL. The nav carries
/// <c>hidden</c> while there is nothing to show. Links rendered by <see cref="ItemContent"/> MUST keep
/// <c>href="#id"</c> and <c>data-toc-id="id"</c>.
/// </summary>
public sealed class BaseTableOfContents : Component
{
    private readonly Signal<IReadOnlyList<TocHeading>> _headings = new(Array.Empty<TocHeading>());
    private IBzScriptHandle? _scan;

    /// <summary>Selector of the element whose headings are listed. Defaults to <c>main</c>.</summary>
    public string ContentSelector { get; set; } = "main";

    /// <summary>Selector for the headings to list, scoped to the content. Defaults to <c>h2, h3</c>.</summary>
    public string HeadingSelector { get; set; } = "h2, h3";

    /// <summary>Pixels between the viewport top and the "active" line (e.g. a sticky header's height).</summary>
    public int TopOffset { get; set; }

    /// <summary>Selector of a scrollable container to track instead of the window.</summary>
    public string? RootSelector { get; set; }

    /// <summary>Clicking a link writes the section to the URL as <c>/page#section</c>. Defaults to true.</summary>
    public bool UpdateHash { get; set; } = true;

    /// <summary>Rendered before the links, only when there are headings.</summary>
    public Slot? HeaderContent { get; set; }

    /// <summary>Renders each link. Keep <c>href</c> and <c>data-toc-id</c> on the anchor.</summary>
    public Func<TocHeading, Node>? ItemContent { get; set; }

    /// <summary>The headings found by the last scan.</summary>
    public IReadOnlySignal<IReadOnlyList<TocHeading>> Headings => _headings;

    /// <summary>Scans the content again (the router's navigations do this by themselves).</summary>
    public void Rescan() => _scan?.Invoke("rescan");

    protected override Node Build()
    {
        var item = ItemContent ?? DefaultLink;
        var header = HeaderContent;
        var nav = Nav(
            Attr("hidden", () => _headings.Value.Count == 0 ? "" : null),
            Splat(Attributes),
            // The header stays in the DOM while the list is empty: the nav is hidden then anyway.
            header is null ? Spread() : header,
            Each(() => _headings.Value, h => h.Id, item));

        var scripts = BzScripts.Current;
        IBzScriptHandle? spy = null;
        OnMount(() => _scan = scripts.Create("tocScan", "createScan", new BzArgs()
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method != "OnHeadings")
                {
                    return;
                }

                var list = new List<TocHeading>();
                foreach (var h in args[0].Items)
                {
                    list.Add(new TocHeading(h["id"].AsString() ?? "", h["text"].AsString() ?? "", h["level"].AsInt(2)));
                }

                _headings.Value = list;
                // The links render first; the spy attaches once they exist.
                OnMount(() =>
                {
                    spy?.Dispose();
                    spy = list.Count == 0 ? null : scripts.Create("toc", "createSpy", new BzArgs()
                        .Element(nav)
                        .String(ContentSelector)
                        .String(HeadingSelector)
                        .Number(TopOffset)
                        .String(RootSelector)
                        .Bool(UpdateHash));
                });
            }))
            .String(ContentSelector)
            .String(HeadingSelector)));

        // Rescan whenever navigation lands on a new page.
        if (Router.Current is { } router)
        {
            var first = true;
            _ = new Effect(() =>
            {
                _ = router.Path.Value;
                if (!first)
                {
                    Rescan();
                }

                first = false;
            });
        }

        OnCleanup(() =>
        {
            spy?.Dispose();
            _scan?.Dispose();
        });
        return nav;
    }

    private static Node DefaultLink(TocHeading heading) =>
        A(Attr("href", "#" + heading.Id), Attr("data-toc-id", heading.Id), Text(heading.Text));
}
