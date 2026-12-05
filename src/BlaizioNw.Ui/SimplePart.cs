using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The shape of most presentational parts upstream: one element with a <c>data-slot</c>, a few
/// fixed attributes, the component's classes and the caller's attributes on top
/// (<c>BasePrimitive</c> + <c>PropBuilder().Data("slot", ...).Merge(Attributes, Tw.Merge(...))</c>).
/// </summary>
internal static class SimplePart
{
    public static Node Render(string tag, string slot, string classes, Content[] attributes, Slot? child, Slot<BzRenderProps>? renderAs = null, params Content[] extra) =>
        Primitive.Render(
            tag,
            [Attr("data-slot", slot), Spread(extra), Primitive.Splat(attributes, classes)],
            child is null ? (Content?)null : child,
            renderAs);
}
