// Port of Blaizio.Ui's Toolbar (BzToolbar, BzToolbarButton, BzToolbarGroup, BzToolbarInput,
// BzToolbarLink, BzToolbarSeparator). The separator and the input are built here on the base
// elements with the classes upstream's BzSeparator / BzInputText would merge in (those families
// belong to other ports). Left out: the input's DebounceDelay.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>What a width-constrained horizontal toolbar does with controls it cannot fit.</summary>
public enum ToolbarOverflow
{
    /// <summary>Flow them onto further rows (the default).</summary>
    Wrap,

    /// <summary>Keep one row and page it with chevron buttons.</summary>
    Scroll,

    /// <summary>Keep one clipped row plus a toggle that reveals the rest.</summary>
    Expand,
}

/// <summary>Where a <see cref="ToolbarOverflow.Scroll"/> bar puts its chevrons.</summary>
public enum ToolbarScrollButtons
{
    /// <summary>One on each edge (the default).</summary>
    Split,

    /// <summary>Both at the end.</summary>
    End,
}

/// <summary>Where a toolbar sits: in the layout flow, or floating against a viewport edge.</summary>
public enum ToolbarPosition
{
    Inline,
    TopStart,
    TopCenter,
    TopEnd,
    BottomStart,
    BottomCenter,
    BottomEnd,
    StartCenter,
    EndCenter,
}

/// <summary>What a control on a clipped row of an <see cref="ToolbarOverflow.Expand"/> bar does.</summary>
public enum ToolbarReveal
{
    /// <summary>Clips like any other control (the default).</summary>
    None,

    /// <summary>Ordered first, so it lands on the visible row.</summary>
    Pin,

    /// <summary>Holds the bar open while it sits on a clipped row.</summary>
    Expand,
}

internal static class ToolbarStyles
{
    public static string PositionName(ToolbarPosition position) => position switch
    {
        ToolbarPosition.TopStart => "top-start",
        ToolbarPosition.TopCenter => "top-center",
        ToolbarPosition.TopEnd => "top-end",
        ToolbarPosition.BottomStart => "bottom-start",
        ToolbarPosition.BottomCenter => "bottom-center",
        ToolbarPosition.BottomEnd => "bottom-end",
        ToolbarPosition.StartCenter => "start-center",
        ToolbarPosition.EndCenter => "end-center",
        _ => "inline",
    };

    public static string PositionClasses(ToolbarPosition position) => position switch
    {
        ToolbarPosition.Inline => "",
        ToolbarPosition.TopStart => "fixed z-40 top-4 start-4",
        ToolbarPosition.TopCenter => "fixed z-40 top-4 inset-x-4 mx-auto",
        ToolbarPosition.TopEnd => "fixed z-40 top-4 end-4",
        ToolbarPosition.BottomStart => "fixed z-40 bottom-4 start-4",
        ToolbarPosition.BottomCenter => "fixed z-40 bottom-4 inset-x-4 mx-auto",
        ToolbarPosition.BottomEnd => "fixed z-40 bottom-4 end-4",
        ToolbarPosition.StartCenter => "fixed z-40 start-4 inset-y-4 my-auto h-fit",
        _ => "fixed z-40 end-4 inset-y-4 my-auto h-fit",
    };

    /// <summary>The <c>data-reveal</c> value, or <see langword="null"/> for none.</summary>
    public static string? RevealName(ToolbarReveal reveal) => reveal switch
    {
        ToolbarReveal.Pin => "pin",
        ToolbarReveal.Expand => "expand",
        _ => null,
    };

    // Pin is pure CSS: order-first lands the control on the visible row of a wrapped bar.
    public static string? RevealClasses(ToolbarReveal reveal) => reveal == ToolbarReveal.Pin ? "order-first" : null;
}

/// <summary>
/// Styled toolbar: one tab stop, arrow keys travel the controls. <see cref="Overflow"/> decides what
/// a width-constrained horizontal bar does with controls it cannot fit; the chevrons and the expand
/// toggle appear only once the controls actually overflow (ts/toolbar.ts publishes
/// <c>data-overflowing</c>). Give it a name with <c>aria-label</c>.
/// </summary>
public sealed class BzToolbar : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Loop { get; set; } = true;

    public Prop<bool> Disabled { get; set; }

    public ToolbarPosition Position { get; set; } = ToolbarPosition.Inline;

    public ToolbarOverflow Overflow { get; set; } = ToolbarOverflow.Wrap;

    /// <summary>Whether an Expand bar shows every row (controlled). Leave unset for uncontrolled.</summary>
    public Signal<bool>? Expanded { get; set; }

    public bool DefaultExpanded { get; set; }

    public Action<bool>? OnExpandedChange { get; set; }

    public ToolbarScrollButtons ScrollButtons { get; set; } = ToolbarScrollButtons.Split;

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-toolbar group/toolbar flex w-fit items-center gap-1 rounded-lg border bg-background p-1 shadow-2xs " +
        "data-vertical:flex-col data-vertical:items-stretch";

    private const string ScrollViewportClasses =
        "flex min-w-0 flex-1 items-center gap-1 overflow-x-auto [scrollbar-width:none]";

    private const string ExpandViewportClasses =
        "flex min-w-0 flex-1 flex-wrap items-center gap-1 -m-0.5 overflow-hidden p-0.5 " +
        "[interpolate-size:allow-keywords] transition-[max-height] duration-150 ease-out " +
        "motion-reduce:transition-none";

    private const string ChevronClasses = "bz-toolbar-chevron shrink-0";

    private const string HiddenUntilOverflowClasses = "group-not-data-[overflowing=true]/toolbar:hidden";

    private static string DimClasses(string direction) => direction == "prev"
        ? "group-data-[can-scroll-prev=false]/toolbar:pointer-events-none group-data-[can-scroll-prev=false]/toolbar:opacity-30"
        : "group-data-[can-scroll-next=false]/toolbar:pointer-events-none group-data-[can-scroll-next=false]/toolbar:opacity-30";

    protected override Node Build()
    {
        var horizontal = Orientation != Orientation.Vertical;
        var scrolls = horizontal && Overflow == ToolbarOverflow.Scroll;
        var expands = horizontal && Overflow == ToolbarOverflow.Expand;
        var child = ChildContent;
        var expanded = new Controllable<bool>(Expanded, DefaultExpanded, OnExpandedChange);
        var scripts = BzScripts.Current;
        if (scrolls || expands)
        {
            BzScripts.Preload(["toolbar"]);
        }

        var overflowRoot = !horizontal ? null : Overflow switch
        {
            ToolbarOverflow.Wrap => "flex-wrap",
            ToolbarOverflow.Expand => "items-start [--bz-toolbar-row:2.25rem]",
            _ => null,
        };
        var floating = Position != ToolbarPosition.Inline;
        var positionClasses = floating
            ? Tw.Merge("bg-popover text-popover-foreground shadow-md", ToolbarStyles.PositionClasses(Position))
            : null;

        IBzScriptHandle? scroller = null;

        // Built inside the toolbar, so the controls find its context (a toggle group then leaves
        // the arrow keys to the bar).
        Content Body()
        {
            Element? viewport = null;
            Content body;
            if (scrolls)
            {
                viewport = Div(Attr("data-slot", "toolbar-viewport"), Class(ScrollViewportClasses), child is null ? Spread() : child);
                body = Spread(
                    ScrollButtons == ToolbarScrollButtons.Split ? Chevron("prev") : Spread(),
                    viewport,
                    ScrollButtons == ToolbarScrollButtons.End ? Chevron("prev") : Spread(),
                    Chevron("next"));
            }
            else if (expands)
            {
                viewport = Div(
                    Attr("data-slot", "toolbar-viewport"),
                    Class(() => Tw.Merge(
                        ExpandViewportClasses,
                        expanded.Value
                            ? "max-h-max"
                            : "max-h-(--bz-toolbar-row) has-[:focus-visible]:max-h-max group-data-[reveal-open=true]/toolbar:max-h-max")),
                    child is null ? Spread() : child);
                body = Spread(
                    viewport,
                    new BaseToolbarButton
                    {
                        OnClick = () => expanded.Set(!expanded.Signal.Peek()),
                        Attributes =
                        [
                            Attr("aria-label", () => expanded.Value ? "Show fewer controls" : "Show all controls"),
                            Attr("aria-expanded", () => Primitive.Aria(expanded.Value)),
                            Class(Tw.Merge(ChevronClasses, HiddenUntilOverflowClasses, BzToggle.BaseClasses, BzToggle.VariantClasses(ToggleVariant.Default), BzToggle.SizeClasses(ToggleSize.Sm))),
                        ],
                        ChildContent = new Slot(() => new BzIcon
                        {
                            Icon = BzGlyphs.ChevronDown,
                            Attributes = [Class(() => expanded.Value ? "rotate-180" : null)],
                        }),
                    });
            }
            else
            {
                body = child is null ? Spread() : child;
            }

            if (viewport is not null)
            {
                var vp = viewport;
                var mode = scrolls ? "scroll" : "expand";
                OnMount(() => scroller = scripts.Create("toolbar", "createScrollerFromViewport", new BzArgs().Element(vp).String(mode)));
                OnCleanup(() => scroller?.Dispose());
            }

            return body;
        }

        return new BaseToolbar
        {
            Orientation = Orientation,
            Loop = Loop,
            Disabled = Disabled,
            ChildContent = new Slot(Body),
            Attributes =
            [
                Attr("data-slot", "toolbar"),
                Attr("data-position", ToolbarStyles.PositionName(Position)),
                Attr("data-overflow", !horizontal ? "wrap" : Overflow switch
                {
                    ToolbarOverflow.Scroll => "scroll",
                    ToolbarOverflow.Expand => "expand",
                    _ => "wrap",
                }),
                Class(Tw.Merge(BaseClasses, overflowRoot, positionClasses)),
                Splat(Attributes),
            ],
        }.Render();

        BaseToolbarButton Chevron(string direction) => new()
        {
            OnClick = () => scroller?.Invoke("scroll", new BzArgs().String(direction)),
            Attributes =
            [
                Attr("aria-label", direction == "prev" ? "Scroll backward" : "Scroll forward"),
                Class(Tw.Merge(ChevronClasses, HiddenUntilOverflowClasses, DimClasses(direction), BzToggle.BaseClasses, BzToggle.VariantClasses(ToggleVariant.Default), BzToggle.SizeClasses(ToggleSize.Sm))),
            ],
            ChildContent = new Slot(() => new BzIcon
            {
                Icon = direction == "prev" ? BzGlyphs.ChevronLeft : BzGlyphs.ChevronRight,
                Attributes = [Class("rtl:-scale-x-100")],
            }),
        };
    }
}

/// <summary>
/// An action button in a toolbar, dressed as a toggle. A focusable disabled button
/// (<see cref="FocusableWhenDisabled"/>) dims and ignores the pointer like a disabled one.
/// </summary>
public sealed class BzToolbarButton : Component
{
    public Prop<bool> Disabled { get; set; }

    public bool FocusableWhenDisabled { get; set; }

    public Action? OnClick { get; set; }

    public ToggleVariant Variant { get; set; } = ToggleVariant.Default;

    public ToggleSize Size { get; set; } = ToggleSize.Default;

    public ToolbarReveal Reveal { get; set; } = ToolbarReveal.None;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    private const string ButtonClasses =
        "bz-toolbar-button shrink-0 aria-disabled:pointer-events-none aria-disabled:opacity-50";

    protected override Node Build() => new BaseToolbarButton
    {
        Disabled = Disabled,
        FocusableWhenDisabled = FocusableWhenDisabled,
        OnClick = OnClick,
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes =
        [
            ToolbarStyles.RevealName(Reveal) is { } reveal ? Attr("data-reveal", reveal) : Spread(),
            Attr("data-slot", "toolbar-button"),
            Class(Tw.Merge(ButtonClasses, ToolbarStyles.RevealClasses(Reveal), BzToggle.BaseClasses, BzToggle.VariantClasses(Variant), BzToggle.SizeClasses(Size))),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A labelled group of related controls in a toolbar.</summary>
public sealed class BzToolbarGroup : Component
{
    public Prop<bool> Disabled { get; set; }

    public ToolbarReveal Reveal { get; set; } = ToolbarReveal.None;

    public Slot? ChildContent { get; set; }

    private const string GroupClasses =
        "bz-toolbar-group flex items-center gap-1 " +
        "data-vertical:flex-col data-vertical:items-stretch";

    protected override Node Build() => new BaseToolbarGroup
    {
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes =
        [
            ToolbarStyles.RevealName(Reveal) is { } reveal ? Attr("data-reveal", reveal) : Spread(),
            Attr("data-slot", "toolbar-group"),
            Class(Tw.Merge(GroupClasses, ToolbarStyles.RevealClasses(Reveal))),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A text input in a toolbar: the caret and the bar share the arrow keys.</summary>
public sealed class BzToolbarInput : Component
{
    public Signal<string>? Value { get; set; }

    public Action<string>? OnValueChange { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>The input's <c>type</c>; <c>text</c> unless set.</summary>
    public string? Type { get; set; }

    public Prop<bool> Disabled { get; set; }

    public bool FocusableWhenDisabled { get; set; }

    public ToolbarReveal Reveal { get; set; } = ToolbarReveal.None;

    // BzInputText's classes with the toolbar's merged over them (its w-full gives way to w-40).
    private const string InputClasses =
        "bz-input min-w-0 outline-none file:inline-flex file:border-0 file:bg-transparent " +
        "file:text-foreground placeholder:text-muted-foreground disabled:pointer-events-none " +
        "disabled:cursor-not-allowed disabled:opacity-50 " +
        "bz-toolbar-input h-8 w-40 shrink-0 aria-disabled:opacity-50";

    protected override Node Build() => new BaseToolbarInput
    {
        Value = Value,
        OnValueChange = OnValueChange,
        Disabled = Disabled,
        FocusableWhenDisabled = FocusableWhenDisabled,
        Attributes =
        [
            Attr("type", Type ?? "text"),
            Placeholder is null ? Spread() : Attr("placeholder", Placeholder),
            ToolbarStyles.RevealName(Reveal) is { } reveal ? Attr("data-reveal", reveal) : Spread(),
            Attr("data-slot", "toolbar-input"),
            Class(Tw.Merge(InputClasses, ToolbarStyles.RevealClasses(Reveal))),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A link in a toolbar, dressed as a toggle.</summary>
public sealed class BzToolbarLink : Component
{
    public string? Href { get; set; }

    public ToggleVariant Variant { get; set; } = ToggleVariant.Default;

    public ToggleSize Size { get; set; } = ToggleSize.Default;

    public ToolbarReveal Reveal { get; set; } = ToolbarReveal.None;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    private const string LinkClasses =
        "bz-toolbar-link shrink-0 no-underline aria-disabled:opacity-50 aria-disabled:cursor-default";

    protected override Node Build() => new BaseToolbarLink
    {
        Href = Href,
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes =
        [
            ToolbarStyles.RevealName(Reveal) is { } reveal ? Attr("data-reveal", reveal) : Spread(),
            Attr("data-slot", "toolbar-link"),
            Class(Tw.Merge(LinkClasses, ToolbarStyles.RevealClasses(Reveal), BzToggle.BaseClasses, BzToggle.VariantClasses(Variant), BzToggle.SizeClasses(Size))),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>
/// A short rule between toolbar controls, running across the bar's axis (a vertical rule in a
/// horizontal bar). Decorative: <c>role="none"</c>.
/// </summary>
public sealed class BzToolbarSeparator : Component
{
    /// <summary>The rule's own orientation; across the toolbar's axis unless set.</summary>
    public Orientation? Orientation { get; set; }

    // BzSeparator's classes with the toolbar's merged over them (self-center and the short
    // lengths replace its self-stretch and full length).
    private const string SeparatorClasses =
        "shrink-0 bg-border data-horizontal:h-px data-vertical:w-px " +
        "bz-toolbar-separator " +
        "data-vertical:mx-1 data-vertical:h-4 data-vertical:self-center " +
        "data-horizontal:my-1 data-horizontal:w-4 data-horizontal:self-center";

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        var orientation = Orientation
            ?? (toolbar?.Orientation == BlaizioNw.Orientation.Vertical ? BlaizioNw.Orientation.Horizontal : BlaizioNw.Orientation.Vertical);
        return Div(
            Attr("data-orientation", orientation.ToAttribute()),
            Attr("role", "none"),
            Attr("data-slot", "toolbar-separator"),
            Primitive.Splat(Attributes, SeparatorClasses));
    }
}
