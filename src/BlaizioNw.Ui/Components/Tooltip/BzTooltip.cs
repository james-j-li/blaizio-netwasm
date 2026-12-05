// Port of Blaizio.Ui/Components/Tooltip. Left out: the OverlayLayer z-index lift inside stacked
// dialogs (BzDialogProvider is not ported).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum TooltipVariant { Default, Primary, Accent, Secondary, Destructive, Success, Warning, Info }

/// <summary>Groups tooltips so they share a delay, and the next opens at once while one has just shown.</summary>
public sealed class BzTooltipProvider : Component
{
    public int DelayDuration { get; set; } = 400;

    public int SkipDelayDuration { get; set; } = 300;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseTooltipProvider
    {
        DelayDuration = DelayDuration,
        SkipDelayDuration = SkipDelayDuration,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>Styled tooltip root. Same API as <see cref="BaseTooltip"/>.</summary>
public sealed class BzTooltip : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public int? DelayDuration { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseTooltip
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        DelayDuration = DelayDuration,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>The element the tooltip describes. Usually <see cref="RenderAs"/> over your own control (a <see cref="BzButton"/>).</summary>
public sealed class BzTooltipTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseTooltipTrigger
    {
        Attributes = [Attr("data-slot", "tooltip-trigger"), Splat(Attributes)],
        RenderAs = RenderAs,
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// The bubble. Its colour comes from <see cref="Variant"/> (<c>bz-tooltip-variant-*</c>, which also
/// sets the <c>--bz-tooltip-fill</c> an arrow paints with); radius, padding and size are the style's.
/// </summary>
public sealed class BzTooltipContent : Component
{
    public TooltipVariant Variant { get; set; } = TooltipVariant.Default;

    public Side Side { get; set; } = Side.Top;

    public Align Align { get; set; } = Align.Center;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-tooltip-content group/tip pointer-events-none fixed z-50 w-fit outline-none " +
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    internal static string VariantClasses(TooltipVariant variant) => variant switch
    {
        TooltipVariant.Primary => "bz-tooltip-variant-primary",
        TooltipVariant.Accent => "bz-tooltip-variant-accent",
        TooltipVariant.Secondary => "bz-tooltip-variant-secondary",
        TooltipVariant.Destructive => "bz-tooltip-variant-destructive",
        TooltipVariant.Success => "bz-tooltip-variant-success",
        TooltipVariant.Warning => "bz-tooltip-variant-warning",
        TooltipVariant.Info => "bz-tooltip-variant-info",
        _ => "bz-tooltip-variant-default",
    };

    protected override Node Build() => new BaseTooltipContent
    {
        Side = Side,
        Align = Align,
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        Inline = Inline,
        Attributes =
        [
            Attr("data-slot", "tooltip-content"),
            Attr("data-variant", BzButton.Kebab(Variant)),
            Class(Tw.Merge(BaseClasses, VariantClasses(Variant))),
            Splat(Attributes),
        ],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>An optional triangle, filled with the bubble's colour and turned to the resolved side.</summary>
public sealed class BzTooltipArrow : Component
{
    internal const string BaseClasses =
        "bz-tooltip-arrow absolute z-50 block size-3 " +
        "group-data-[side=bottom]/tip:rotate-180 group-data-[side=left]/tip:-rotate-90 " +
        "group-data-[side=right]/tip:rotate-90";

    protected override Node Build() => new BaseTooltipArrow
    {
        Attributes = [Attr("data-slot", "tooltip-arrow"), Class(BaseClasses), Splat(Attributes)],
        ChildContent = new Slot(() => SvgEl("svg", Attr("viewBox", "0 0 12 12"), Attr("class", "block size-full fill-[var(--bz-tooltip-fill,var(--foreground))]"),
            SvgEl("path", Attr("d", "M0 0H12L6 7Z")))),
    }.Render();
}
