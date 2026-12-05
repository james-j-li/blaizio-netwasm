using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The navigation landmark for stepping through pages. Compose with
/// <see cref="BzPaginationContent"/> and the item, link, previous, next and ellipsis parts; you own
/// the page state.
/// </summary>
public sealed class BzPagination : Component
{
    public string AriaLabel { get; set; } = "pagination";

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("nav", "pagination", "bz-pagination", Attributes, ChildContent, null,
            Attr("role", "navigation"), Attr("aria-label", AriaLabel));
}

/// <summary>The list holding the pager.</summary>
public sealed class BzPaginationContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("ul", "pagination-content", "bz-pagination-content", Attributes, ChildContent);
}

/// <summary>One slot: a link, the previous or next control, or an ellipsis.</summary>
public sealed class BzPaginationItem : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("li", "pagination-item", "bz-pagination-item", Attributes, ChildContent);
}

/// <summary>
/// A page control: with <see cref="Href"/> an <c>&lt;a&gt;</c> that navigates, otherwise a
/// <c>&lt;button&gt;</c> for <see cref="OnClick"/>. <see cref="Active"/> marks the current page
/// (<c>aria-current="page"</c>). A disabled link loses its <c>href</c> and leaves the tab order.
/// </summary>
public sealed class BzPaginationLink : Component
{
    public string? Href { get; set; }

    public Prop<bool> Active { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    public string? AriaLabel { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (href, active, disabled, onClick) = (Href, Active, Disabled, OnClick);
        Content mode;
        if (RenderAs is not null)
        {
            mode = Spread(
                Attr("aria-disabled", () => disabled.Value ? "true" : null),
                Attr("data-disabled", () => disabled.Value ? "" : null));
        }
        else if (href is not null)
        {
            mode = Spread(
                Attr("href", () => disabled.Value ? null : href),
                Attr("aria-disabled", () => disabled.Value ? "true" : null),
                Attr("data-disabled", () => disabled.Value ? "" : null),
                Attr("tabindex", () => disabled.Value ? "-1" : null));
        }
        else
        {
            mode = Spread(Attr("type", "button"), Attr("disabled", () => disabled.Value ? "" : null));
        }

        return SimplePart.Render(href is not null ? "a" : "button", "pagination-link", "bz-pagination-link", Attributes, ChildContent, RenderAs,
            Attr("data-active", () => active.Value ? "true" : null),
            Attr("aria-current", () => active.Value ? "page" : null),
            string.IsNullOrEmpty(AriaLabel) ? Spread() : Attr("aria-label", AriaLabel!),
            mode,
            onClick is null || RenderAs is not null ? Spread() : Html.OnClick(() =>
            {
                if (!disabled.Value)
                {
                    onClick();
                }
            }));
    }

    /// <summary>A link with an icon and a label, for first / previous / next / last.</summary>
    internal static Node Step(string cls, string? href, Prop<bool> disabled, Action? onClick, string ariaLabel, string label, Icon icon, bool iconFirst, Content[] attributes) =>
        new BzPaginationLink
        {
            Href = href,
            Disabled = disabled,
            OnClick = onClick,
            AriaLabel = ariaLabel,
            Attributes = [Class(cls), Splat(attributes)],
            ChildContent = new Slot(() => iconFirst
                ? new Content[] { new BzIcon { Icon = icon }, Span(Class("bz-pagination-label"), Text(label)) }
                : new Content[] { Span(Class("bz-pagination-label"), Text(label)), new BzIcon { Icon = icon } }),
        }.Render();
}

/// <summary>"Previous": a leading chevron and a label; the chevron mirrors under RTL.</summary>
public sealed class BzPaginationPrevious : Component
{
    public string? Href { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    public string Label { get; set; } = "Previous";

    public string AriaLabel { get; set; } = "Go to previous page";

    protected override Node Build() =>
        BzPaginationLink.Step("bz-pagination-prev", Href, Disabled, OnClick, AriaLabel, Label, BzGlyphs.ChevronLeft, true, Attributes);
}

/// <summary>"Next": a label and a trailing chevron.</summary>
public sealed class BzPaginationNext : Component
{
    public string? Href { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    public string Label { get; set; } = "Next";

    public string AriaLabel { get; set; } = "Go to next page";

    protected override Node Build() =>
        BzPaginationLink.Step("bz-pagination-next", Href, Disabled, OnClick, AriaLabel, Label, BzGlyphs.ChevronRight, false, Attributes);
}

/// <summary>"First": a leading double chevron and a label.</summary>
public sealed class BzPaginationFirst : Component
{
    public string? Href { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    public string Label { get; set; } = "First";

    public string AriaLabel { get; set; } = "Go to first page";

    protected override Node Build() =>
        BzPaginationLink.Step("bz-pagination-first", Href, Disabled, OnClick, AriaLabel, Label, BzGlyphs.ChevronsLeft, true, Attributes);
}

/// <summary>"Last": a label and a trailing double chevron.</summary>
public sealed class BzPaginationLast : Component
{
    public string? Href { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    public string Label { get; set; } = "Last";

    public string AriaLabel { get; set; } = "Go to last page";

    protected override Node Build() =>
        BzPaginationLink.Step("bz-pagination-last", Href, Disabled, OnClick, AriaLabel, Label, BzGlyphs.ChevronsRight, false, Attributes);
}

/// <summary>Stands in for skipped pages, announced through its screen-reader label.</summary>
public sealed class BzPaginationEllipsis : Component
{
    public string AriaLabel { get; set; } = "More pages";

    protected override Node Build()
    {
        var label = AriaLabel;
        return SimplePart.Render("span", "pagination-ellipsis", "bz-pagination-ellipsis", Attributes, new Slot(() => new Content[]
        {
            new BzIcon { Icon = BzGlyphs.Dots },
            Span(Class("sr-only"), Text(label)),
        }));
    }
}
