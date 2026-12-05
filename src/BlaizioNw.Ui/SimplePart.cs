using System;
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

    /// <summary>
    /// A <c>div</c> that acts on a press is a button in everything but name: <c>role="button"</c>,
    /// reachable with Tab, and Enter and Space click it (the delegated guard in ts/core.ts, which
    /// installs itself when loaded). Call while building; returns the attributes and the handler.
    /// Before the caller's attributes, so their own role or tabindex wins.
    /// </summary>
    public static Content Pressable(Action onClick)
    {
        var scripts = BzScripts.Current;
        OnMount(() => scripts.Call("core", "installGuards", new BzArgs()));
        return Spread(
            Html.OnClick(onClick),
            Attr("role", "button"),
            Attr("tabindex", "0"),
            Attr("data-bz-key-click", ""));
    }
}
