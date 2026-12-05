using System.Globalization;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// Constrains content to a width:height ratio: a relative wrapper whose padding-bottom encodes the
/// ratio (the intrinsic-ratio trick, working before the content loads), with the content absolutely
/// filling it. The component's attributes go on the inner element, as upstream.
/// </summary>
public sealed class BaseAspectRatio : Component
{
    /// <summary>Width divided by height (16/9.0). Non-positive values count as 1.</summary>
    public double Ratio { get; set; } = 1;

    public Slot? ChildContent { get; set; }

    internal static string PaddingBottom(double ratio) =>
        (100 / (ratio > 0 ? ratio : 1)).ToString("0.####", CultureInfo.InvariantCulture);

    protected override Node Build() =>
        Div(
            Attr("data-bz-aspect-ratio-wrapper", ""),
            Style("position:relative;width:100%;padding-bottom:" + PaddingBottom(Ratio) + "%"),
            Div(Style("position:absolute;inset:0"), Splat(Attributes, baseStyle: "position:absolute;inset:0"), ChildContent is null ? Spread() : ChildContent));
}
