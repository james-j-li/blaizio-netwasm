// Port of Blaizio.Ui/Components/HoverCard. Left out: the OverlayLayer z-index lift inside stacked
// dialogs (BzDialogProvider is not ported).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled hover card root. Same API as <see cref="BaseHoverCard"/>.</summary>
public sealed class BzHoverCard : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public int OpenDelay { get; set; } = 100;

    public int CloseDelay { get; set; } = 200;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseHoverCard
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        OpenDelay = OpenDelay,
        CloseDelay = CloseDelay,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>The element the card previews. Usually <see cref="RenderAs"/> over your own link or button.</summary>
public sealed class BzHoverCardTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseHoverCardTrigger
    {
        Attributes = [Attr("data-slot", "hover-card-trigger"), Splat(Attributes)],
        RenderAs = RenderAs,
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>The floating card; its look is the style's <c>.bz-hover-card-content</c>.</summary>
public sealed class BzHoverCardContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Center;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-hover-card-content group/hovercard fixed z-50 outline-none " +
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    protected override Node Build() => new BaseHoverCardContent
    {
        Side = Side,
        Align = Align,
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        Inline = Inline,
        Attributes = [Attr("data-slot", "hover-card-content"), Class(BaseClasses), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>An optional triangle filled with the card surface, turned to the resolved side.</summary>
public sealed class BzHoverCardArrow : Component
{
    internal const string OuterClasses =
        "bz-hover-card-arrow absolute z-50 block size-3 " +
        "group-data-[side=bottom]/hovercard:-translate-y-px group-data-[side=top]/hovercard:translate-y-px " +
        "group-data-[side=left]/hovercard:translate-x-px group-data-[side=right]/hovercard:-translate-x-px " +
        "group-data-[side=top]/hovercard:drop-shadow-[0_3px_2px_rgb(0_0_0_/_0.17)]";

    internal const string InnerClasses =
        "block size-full " +
        "group-data-[side=bottom]/hovercard:rotate-180 group-data-[side=left]/hovercard:-rotate-90 " +
        "group-data-[side=right]/hovercard:rotate-90";

    protected override Node Build() => new BaseHoverCardArrow
    {
        Attributes = [Attr("data-slot", "hover-card-arrow"), Class(OuterClasses), Splat(Attributes)],
        ChildContent = new Slot(() => Span(Class(InnerClasses),
            SvgEl("svg", Attr("viewBox", "0 0 12 12"), Attr("class", "block size-full overflow-visible"),
                SvgEl("path", Attr("d", "M0 0H12L6 7Z"), Attr("class", "fill-popover")),
                SvgEl("path", Attr("d", "M0 0L6 7L12 0"), Attr("class", "fill-none stroke-foreground/10"),
                    Attr("stroke-width", "1"), Attr("stroke-linejoin", "round"), Attr("vector-effect", "non-scaling-stroke"))))),
    }.Render();
}
