// Port of Blaizio.Ui's BzResizablePanelGroup, BzResizablePanel, BzResizableHandle and
// ResizableHandleVariant. Left out: BzCursor.From (no icon-to-cursor helper here; Cursor takes any
// CSS cursor value).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The grip drawn on a <see cref="BzResizableHandle"/>. Every variant keeps the thin draggable
/// hairline; all but <see cref="None"/> also highlight a centered line on hover and while dragging.
/// </summary>
public enum ResizableHandleVariant
{
    /// <summary>Just the line, no hover feedback.</summary>
    None,

    /// <summary>No grip; the line highlight on hover and while dragging.</summary>
    Line,

    /// <summary>A bordered box with a grip-dots icon.</summary>
    Grip,

    /// <summary>Just the grip-dots icon.</summary>
    Dots,

    /// <summary>A raised round knob with a grip-dots icon.</summary>
    Knob,

    /// <summary>A small rounded pill bar.</summary>
    Pill,
}

/// <summary>Styled panel group: a flex row (or column when vertical) of panels and handles.</summary>
public sealed class BzResizablePanelGroup : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public double KeyboardStep { get; set; } = 10;

    public Action<IReadOnlyList<double>>? OnLayout { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePanelGroup
    {
        Orientation = Orientation,
        KeyboardStep = KeyboardStep,
        OnLayout = OnLayout,
        Attributes = [Class("bz-resizable-panel-group flex h-full w-full data-[direction=vertical]:flex-col"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Styled panel: a pass-through over <see cref="BasePanel"/>.</summary>
public sealed class BzResizablePanel : Component
{
    public string? Id { get; set; }

    public double? DefaultSize { get; set; }

    public double MinSize { get; set; } = 10;

    public double MaxSize { get; set; } = 100;

    public bool Collapsible { get; set; }

    public double CollapsedSize { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BasePanel
    {
        Id = Id,
        DefaultSize = DefaultSize,
        MinSize = MinSize,
        MaxSize = MaxSize,
        Collapsible = Collapsible,
        CollapsedSize = CollapsedSize,
        Attributes = [Class("bz-resizable-panel"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// Styled resize handle: a thin bar between two panels that flips with its aria-orientation. Pick a
/// grip with <see cref="Handle"/>, or pass <see cref="ChildContent"/> to draw your own.
/// </summary>
public sealed class BzResizableHandle : Component
{
    public ResizableHandleVariant Handle { get; set; } = ResizableHandleVariant.None;

    /// <summary>Hide the grip until the handle is hovered, focused or dragged.</summary>
    public bool RevealOnHover { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public string? AriaControls { get; set; }

    /// <summary>The resting cursor (any CSS cursor value). Defaults to the OS resize arrows.</summary>
    public string? Cursor { get; set; }

    /// <summary>The cursor while dragging. Defaults to the OS resize arrows.</summary>
    public string? DragCursor { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-resizable-handle relative flex w-px items-center justify-center bg-border cursor-ew-resize touch-none transition-colors " +
        "after:absolute after:inset-y-0 after:start-1/2 after:w-1 after:-translate-x-1/2 " +
        "rtl:aria-[orientation=vertical]:after:translate-x-1/2 " +
        "focus-visible:ring-1 focus-visible:ring-ring focus-visible:ring-offset-1 focus-visible:outline-hidden " +
        "data-[disabled]:pointer-events-none data-[disabled]:cursor-default " +
        "aria-[orientation=horizontal]:h-px aria-[orientation=horizontal]:w-full aria-[orientation=horizontal]:cursor-ns-resize " +
        "aria-[orientation=horizontal]:after:start-0 aria-[orientation=horizontal]:after:h-1 aria-[orientation=horizontal]:after:w-full " +
        "aria-[orientation=horizontal]:after:translate-x-0 aria-[orientation=horizontal]:after:-translate-y-1/2 " +
        "[&[aria-orientation=horizontal]>div]:rotate-90";

    private const string HoverLineClasses =
        "after:rounded-full after:transition-colors hover:after:bg-border data-[resize-handle-active]:after:bg-border";

    private const string RevealClasses =
        "[&>div]:opacity-0 [&>div]:transition-opacity hover:[&>div]:opacity-100 " +
        "focus-visible:[&>div]:opacity-100 data-[resize-handle-active]:[&>div]:opacity-100";

    protected override Node Build()
    {
        var child = ChildContent;
        Content Grip() => Handle switch
        {
            ResizableHandleVariant.Grip => Div(
                Class("bg-border z-10 flex h-4 w-3 items-center justify-center rounded-xs border"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-2.5")] }),
            ResizableHandleVariant.Dots => Div(
                Class("text-muted-foreground/70 z-10 flex items-center justify-center"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-4")] }),
            ResizableHandleVariant.Knob => Div(
                Class("bg-background text-muted-foreground z-10 flex size-5 items-center justify-center rounded-full border shadow-sm"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-3")] }),
            // shrink-0: the handle is 1px wide, so this empty bar would otherwise shrink to a hairline.
            ResizableHandleVariant.Pill => Div(Class("bg-muted-foreground/40 z-10 h-8 w-1.5 shrink-0 rounded-full")),
            _ => Spread(),
        };

        return new BaseResizeHandle
        {
            Disabled = Disabled,
            AriaLabel = AriaLabel,
            AriaLabelledBy = AriaLabelledBy,
            AriaControls = AriaControls,
            DragCursor = DragCursor,
            Attributes =
            [
                Class(Tw.Merge(
                    BaseClasses,
                    Handle == ResizableHandleVariant.None && child is null ? null : HoverLineClasses,
                    RevealOnHover ? RevealClasses : null)),
                Cursor is null ? Spread() : Style("cursor:" + Cursor),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => new Content[] { Grip(), child is null ? Spread() : child }),
        }.Render();
    }
}
