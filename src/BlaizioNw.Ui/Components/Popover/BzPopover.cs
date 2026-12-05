// Port of Blaizio.Ui/Components/Popover. Left out: the OverlayLayer z-index lift for a popover
// inside a stacked dialog (BzDialogProvider is not ported; a popover portalled after a dialog
// already paints above it). Added: BzPopoverAnchor over BasePopoverAnchor.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled popover root. Same state API as <see cref="BasePopover"/>.</summary>
public sealed class BzPopover : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePopover
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>Toggles the popover: a <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzPopoverTrigger : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (variant, size, child) = (Variant, Size, ChildContent);
        return new BasePopoverTrigger
        {
            Attributes = [Attr("data-slot", "popover-trigger"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>Positions the content against this element instead of the trigger. Renders a <c>div</c>.</summary>
public sealed class BzPopoverAnchor : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePopoverAnchor
    {
        Attributes = [Attr("data-slot", "popover-anchor"), Splat(Attributes)],
        RenderAs = RenderAs,
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// The floating panel. Structure and animation classes live here; the look (background, border,
/// radius, padding, shadow, width) is the style's <c>.bz-popover-content</c>.
/// </summary>
public sealed class BzPopoverContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Center;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public bool Loop { get; set; } = true;

    public bool Inline { get; set; }

    public Action? OnExitComplete { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-popover-content group/popover fixed z-50 outline-none " +
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    protected override Node Build() => new BasePopoverContent
    {
        Side = Side,
        Align = Align,
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        Loop = Loop,
        Inline = Inline,
        OnExitComplete = OnExitComplete,
        Attributes = [Attr("data-slot", "popover-content"), Class(BaseClasses), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Stacks the title and description at the top of the panel.</summary>
public sealed class BzPopoverHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "popover-header"), Primitive.Splat(Attributes, "bz-popover-header flex flex-col gap-1.5"), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The panel's accessible name, an <c>h4</c>.</summary>
public sealed class BzPopoverTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePopoverTitle
    {
        Element = "h4",
        Attributes = [Attr("data-slot", "popover-title"), Class("bz-popover-title bz-font-heading text-sm leading-none font-medium"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Muted helper text under the title.</summary>
public sealed class BzPopoverDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePopoverDescription
    {
        Attributes = [Attr("data-slot", "popover-description"), Class("bz-popover-description text-muted-foreground text-sm"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Closes the popover: an outline <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzPopoverClose : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Outline;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (variant, size, child) = (Variant, Size, ChildContent);
        return new BasePopoverClose
        {
            Attributes = [Attr("data-slot", "popover-close"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>
/// An optional triangle pinned to the anchor's edge and turned to the resolved side. Filled with the
/// panel surface, with a hairline on its two outward faces. Put it inside a <see cref="BzPopoverContent"/>.
/// </summary>
public sealed class BzPopoverArrow : Component
{
    internal const string OuterClasses =
        "bz-popover-arrow absolute z-50 block size-3 " +
        "group-data-[side=bottom]/popover:-translate-y-px group-data-[side=top]/popover:translate-y-px " +
        "group-data-[side=left]/popover:translate-x-px group-data-[side=right]/popover:-translate-x-px " +
        "group-data-[side=top]/popover:drop-shadow-[0_3px_2px_rgb(0_0_0_/_0.17)]";

    internal const string InnerClasses =
        "block size-full " +
        "group-data-[side=bottom]/popover:rotate-180 group-data-[side=left]/popover:-rotate-90 " +
        "group-data-[side=right]/popover:rotate-90";

    protected override Node Build() => new BasePopoverArrow
    {
        Attributes = [Attr("data-slot", "popover-arrow"), Class(OuterClasses), Splat(Attributes)],
        ChildContent = new Slot(() => Span(Class(InnerClasses),
            SvgEl("svg", Attr("viewBox", "0 0 12 12"), Attr("class", "block size-full overflow-visible"),
                SvgEl("path", Attr("d", "M0 0H12L6 7Z"), Attr("class", "fill-popover")),
                SvgEl("path", Attr("d", "M0 0L6 7L12 0"), Attr("class", "fill-none stroke-foreground/10"),
                    Attr("stroke-width", "1"), Attr("stroke-linejoin", "round"), Attr("vector-effect", "non-scaling-stroke"))))),
    }.Render();
}
