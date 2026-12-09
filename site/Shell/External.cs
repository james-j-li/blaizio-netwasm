using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// A link to another site that opens in a new tab (Pawtrace's live demos): the attributes of a real
/// <c>&lt;a target="_blank" rel="noopener"&gt;</c>, the external-link glyph, and the words a screen reader
/// says instead of the glyph.
/// </summary>
internal static class External
{
    public const string NewTab = "opens in a new tab";

    /// <summary>href, target and rel.</summary>
    public static Content Attrs(string href) =>
        Spread(Href(href), Attr("target", "_blank"), Attr("rel", "noopener"), Attr("data-external", ""));

    /// <summary>The glyph (hidden from screen readers) and " (opens in a new tab)" for them.</summary>
    public static Content Marker(string iconClass = "size-3.5") =>
        Spread(
            new BzIcon { Icon = SiteIcons.ExternalLink, Attributes = [Class("shrink-0 " + iconClass), Attr("data-external-icon", "")] },
            Span(Class("sr-only"), " (" + NewTab + ")"));
}
