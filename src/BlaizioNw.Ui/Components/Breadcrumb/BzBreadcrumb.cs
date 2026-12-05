using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The navigation landmark around a trail of steps (<c>&lt;nav aria-label="breadcrumb"&gt;</c>).
/// Compose with <see cref="BzBreadcrumbList"/> and the item, link, page, separator and ellipsis
/// parts; the style sheet supplies the separator glyph.
/// </summary>
public sealed class BzBreadcrumb : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("nav", "breadcrumb", "bz-breadcrumb", Attributes, ChildContent, null, Attr("aria-label", "breadcrumb"));
}

/// <summary>The ordered list holding the trail.</summary>
public sealed class BzBreadcrumbList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("ol", "breadcrumb-list", "bz-breadcrumb-list", Attributes, ChildContent);
}

/// <summary>
/// One step. Holds a <see cref="BzBreadcrumbLink"/>, or with <see cref="Active"/> renders its
/// content as the current page (<c>aria-current="page"</c>, not a link).
/// </summary>
public sealed class BzBreadcrumbItem : Component
{
    public bool Active { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var child = ChildContent;
        return SimplePart.Render("li", "breadcrumb-item", "bz-breadcrumb-item", Attributes,
            Active ? new Slot(() => new BzBreadcrumbPage { ChildContent = child }) : child);
    }
}

/// <summary>
/// A navigable step: an <c>&lt;a href&gt;</c>; with <see cref="OnClick"/> and no
/// <see cref="Href"/>, a <c>&lt;button&gt;</c> so the keyboard reaches it; or your own routed
/// element through <see cref="RenderAs"/>.
/// </summary>
public sealed class BzBreadcrumbLink : Component
{
    public string? Href { get; set; }

    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        // A click handler and nowhere to go: an <a> without href is not focusable and ignores Enter.
        var asButton = RenderAs is null && Href is null && OnClick is not null;
        var onClick = OnClick;
        return SimplePart.Render(asButton ? "button" : "a", "breadcrumb-link", "bz-breadcrumb-link", Attributes, ChildContent, RenderAs,
            asButton ? Attr("type", "button") : RenderAs is null && Href is not null ? Attr("href", Href) : Spread(),
            onClick is null ? Spread() : Html.OnClick(onClick));
    }
}

/// <summary>The current page: the last, non-interactive step (<c>aria-current="page"</c>).</summary>
public sealed class BzBreadcrumbPage : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("span", "breadcrumb-page", "bz-breadcrumb-page", Attributes, ChildContent, null,
            Attr("role", "link"), Attr("aria-disabled", "true"), Attr("aria-current", "page"));
}

/// <summary>
/// The divider between steps, decorative. Empty, it shows the style's glyph (from CSS); give it
/// content (a <see cref="BzIcon"/>) to override it.
/// </summary>
public sealed class BzBreadcrumbSeparator : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("li", "breadcrumb-separator", "bz-breadcrumb-separator", Attributes, ChildContent, null,
            Attr("role", "presentation"), Attr("aria-hidden", "true"));
}

/// <summary>A collapsed stretch of the trail, with a screen-reader label.</summary>
public sealed class BzBreadcrumbEllipsis : Component
{
    public string AriaLabel { get; set; } = "More";

    protected override Node Build()
    {
        var label = AriaLabel;
        return SimplePart.Render("span", "breadcrumb-ellipsis", "bz-breadcrumb-ellipsis", Attributes, new Slot(() => new Content[]
        {
            new BzIcon { Icon = BzGlyphs.Dots },
            Span(Class("sr-only"), Text(label)),
        }));
    }
}
