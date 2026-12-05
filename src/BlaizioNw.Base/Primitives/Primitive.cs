using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What <c>RenderAs</c> hands the caller: the attributes and handlers the component would have put
/// on its own element. Put them on yours with <c>@attributes="p.Attributes"</c>.
/// </summary>
public sealed class BzRenderProps(Content[] attributes)
{
    public Content[] Attributes { get; } = attributes;
}

/// <summary>
/// The port of <c>BasePrimitive</c>: renders an element with the component's attributes, or, when
/// the caller passed <c>RenderAs</c>, lets the caller render their own element with them (a trigger
/// that is the caller's own button, a link styled as a button).
/// </summary>
public static class Primitive
{
    public static Node Render(string tag, Content[] attributes, Content? child, Slot<BzRenderProps>? renderAs)
    {
        if (renderAs is not null)
        {
            // A component's root must be one node, and a slot is a fragment: the caller's element sits
            // in a box-less wrapper (display: contents), so layout and styles see it alone.
            return Span(Attr("data-bz-render-as", ""), Style("display:contents"), renderAs.With(new BzRenderProps(attributes)));
        }

        return child is null ? El(tag, attributes) : El(tag, Spread(attributes), child.Value);
    }

    /// <summary>
    /// The caller's attributes on top of the component's own classes: the classes are joined, any
    /// other attribute from the caller wins. (NetWasm.UI's <c>Splat(attrs, baseClass)</c> merges
    /// <c>baseClass</c> only when the caller passes a class too; this puts it on the element always.)
    /// </summary>
    public static Content Splat(Content[] attributes, string baseClass) =>
        Spread(Class(baseClass), Html.Splat(attributes, baseClass));

    /// <summary>The <c>data-state</c> of something that opens.</summary>
    public static string OpenState(bool open) => open ? "open" : "closed";

    /// <summary>The <c>data-state</c> of something that is selected.</summary>
    public static string ActiveState(bool active) => active ? "active" : "inactive";

    /// <summary>An ARIA boolean.</summary>
    public static string Aria(bool value) => value ? "true" : "false";
}

/// <summary>A root with no box of its own, for components that render only their children.</summary>
public static class Contents
{
    public static Element Of(Content[] attributes, Slot? children) =>
        Span(Style("display:contents"), Spread(attributes), children is null ? Spread() : children);
}
