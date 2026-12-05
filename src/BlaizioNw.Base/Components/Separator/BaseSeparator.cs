using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// A visual or semantic divider. Decorative (the default) is <c>role="none"</c> with no
/// <c>aria-orientation</c>; semantic is <c>role="separator"</c>, announcing
/// <c>aria-orientation</c> only when vertical (horizontal is the ARIA default).
/// <c>data-orientation</c> is always there for the styles. No look of its own.
/// </summary>
public sealed class BaseSeparator : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Decorative { get; set; } = true;

    protected override Node Build() =>
        Div(
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("role", Decorative ? "none" : "separator"),
            !Decorative && Orientation == Orientation.Vertical ? Attr("aria-orientation", "vertical") : Spread(),
            Splat(Attributes));
}
