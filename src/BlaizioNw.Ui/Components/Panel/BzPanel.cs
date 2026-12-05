using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum PanelVariant { Attached, Floating }

public enum PanelHandleVariant { None, Line, Grip, Dots, Knob, Pill }

/// <summary>What a panel shares with its parts: its open state and a way for them to close it.</summary>
public sealed class PanelContext
{
    internal PanelContext(Controllable<bool> open) => State = open;

    internal Controllable<bool> State { get; }

    /// <summary>Whether the panel is open (tracked).</summary>
    public bool Open => State.Value;

    /// <summary>Opens or closes the panel, as a user action.</summary>
    public void SetOpen(bool open) => State.Set(open);

    internal static readonly Context<PanelContext?> Context = new("BlaizioNw.Ui.Panel", null);

    /// <summary>The panel above, or <see langword="null"/>. Call while building.</summary>
    public static PanelContext? Current => Use(Context);
}

/// <summary>
/// An in-flow side panel that pushes its siblings instead of overlaying them: no portal, no
/// backdrop, no focus trap. Place it as a flex sibling of the main content. Opening and closing
/// animate its size between 0 and <see cref="Size"/>; closed, it is <c>inert</c>.
/// <see cref="Resizable"/> adds a splitter on the content-facing edge (ts/panel.ts): drag, arrow
/// keys, Home/End; the settled size arrives in <see cref="OnSizeChange"/>.
/// </summary>
public sealed class BzPanel : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public PanelSide Side { get; set; } = PanelSide.End;

    public PanelVariant Variant { get; set; } = PanelVariant.Attached;

    /// <summary>The open size, a CSS length (a bare number is px).</summary>
    public string Size { get; set; } = "20rem";

    public bool Resizable { get; set; }

    public string MinSize { get; set; } = "12rem";

    public string MaxSize { get; set; } = "36rem";

    /// <summary>The committed size in px after a drag or a key resize.</summary>
    public Action<double>? OnSizeChange { get; set; }

    public string ResizeLabel { get; set; } = "Resize panel";

    public PanelHandleVariant Handle { get; set; } = PanelHandleVariant.None;

    public Slot? HandleContent { get; set; }

    /// <summary>Shows the handle's grip only on hover, focus or drag.</summary>
    public bool RevealOnHover { get; set; }

    public string? HandleClass { get; set; }

    /// <summary>The handle's cursor (a CSS cursor value).</summary>
    public string? Cursor { get; set; }

    /// <summary>The cursor while dragging.</summary>
    public string? DragCursor { get; set; }

    public Slot? ChildContent { get; set; }

    internal static string AsLength(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? value + "px" : value;

    internal static string SideAttr(PanelSide side) => BzButton.Kebab(side);

    protected override Node Build()
    {
        var state = new Controllable<bool>(Open, DefaultOpen, OnOpenChange);
        var ctx = new PanelContext(state);
        Provide(PanelContext.Context, ctx);

        var side = Side;
        var horizontal = side is PanelSide.Start or PanelSide.End;
        var floating = Variant == PanelVariant.Floating;
        var resized = new Signal<double?>(null);
        var size = AsLength(Size);

        string Wrapper(bool open) => Tw.Merge(
            "bz-panel group/panel relative min-h-0 min-w-0 shrink-0 " +
            "transition-[width,height] duration-300 ease-in-out data-[dragging]:transition-none motion-reduce:transition-none",
            horizontal ? "h-full" : "w-full",
            open
                ? horizontal
                    ? floating ? "w-[calc(var(--panel-size)+1rem)]" : "w-(--panel-size)"
                    : floating ? "h-[calc(var(--panel-size)+1rem)]" : "h-(--panel-size)"
                : horizontal ? "w-0" : "h-0");

        var clip = Tw.Merge(
            "flex h-full w-full overflow-hidden",
            horizontal ? null : "flex-col",
            side is PanelSide.Start or PanelSide.Top ? "justify-end" : null);

        var inner = Tw.Merge(
            "bz-panel-inner flex shrink-0 flex-col bg-background text-foreground " +
            "transition-[width,height] duration-300 ease-in-out group-data-[dragging]/panel:transition-none motion-reduce:transition-none",
            horizontal
                ? floating ? "w-(--panel-size)" : "h-full w-(--panel-size)"
                : floating ? "h-(--panel-size)" : "h-(--panel-size) w-full",
            floating
                ? "m-2 rounded-lg border shadow-sm"
                : side switch
                {
                    PanelSide.Start => "border-e",
                    PanelSide.End => "border-s",
                    PanelSide.Top => "border-b",
                    _ => "border-t",
                });

        var attrs = Attributes;
        var root = El("aside",
            Attr("data-slot", "panel"),
            Attr("data-side", SideAttr(side)),
            Attr("data-variant", BzButton.Kebab(Variant)),
            Attr("data-state", () => Primitive.OpenState(state.Value)),
            Attr("inert", () => state.Value ? null : ""),
            Attr("style", () => "--panel-size:" + (resized.Value is { } px ? Math.Round(px).ToString(CultureInfo.InvariantCulture) + "px" : size)),
            Class(() => Wrapper(state.Value)),
            Html.Splat(attrs),
            Div(Attr("data-slot", "panel-clip"), Class(clip),
                Div(Attr("data-slot", "panel-inner"), Class(inner), ChildContent is null ? Spread() : ChildContent)));

        if (Resizable)
        {
            var handle = BuildHandle(horizontal, floating);
            root.Add(handle);
            var scripts = BzScripts.Current;
            IBzScriptHandle? script = null;
            var onSize = OnSizeChange;
            var (min, max, dragCursor) = (AsLength(MinSize), AsLength(MaxSize), DragCursor);
            OnMount(() => script = scripts.Create("panel", "createPanelResize", new BzArgs()
                .Element(root)
                .Element(handle)
                .Ref(new BzCallbacks((method, args) =>
                {
                    if (method == "OnResizeEnd")
                    {
                        var px = args[0].AsNumber();
                        resized.Value = px;
                        onSize?.Invoke(px);
                    }
                }))
                .String(SideAttr(side))
                .String(min)
                .String(max)
                .String(dragCursor)));
            OnCleanup(() => script?.Dispose());
        }

        return root;
    }

    // A window splitter (role=separator) on the content-facing edge. aria-valuenow is the script's.
    private Element BuildHandle(bool horizontal, bool floating)
    {
        var hasGrip = Handle is not (PanelHandleVariant.None or PanelHandleVariant.Line) || HandleContent is not null;
        var classes = Tw.Merge(
            "bz-panel-handle absolute z-10 flex touch-none items-center justify-center group-data-[state=closed]/panel:hidden " +
            "focus-visible:outline-hidden focus-visible:ring-1 focus-visible:ring-ring " +
            "[&[aria-orientation=horizontal]>div]:rotate-90",
            Handle != PanelHandleVariant.None || HandleContent is not null
                ? "after:absolute after:rounded-full after:transition-colors " +
                  "hover:after:bg-border group-data-[dragging]/panel:after:bg-border " +
                  (horizontal
                      ? "after:inset-y-0 after:start-1/2 after:w-1 after:-translate-x-1/2"
                      : "after:inset-x-0 after:top-1/2 after:h-1 after:-translate-y-1/2")
                : null,
            RevealOnHover
                ? "[&>div]:opacity-0 [&>div]:transition-opacity hover:[&>div]:opacity-100 " +
                  "focus-visible:[&>div]:opacity-100 group-data-[dragging]/panel:[&>div]:opacity-100"
                : null,
            horizontal
                ? Tw.Merge("cursor-ew-resize", hasGrip ? "w-5" : "w-1")
                : Tw.Merge("cursor-ns-resize", hasGrip ? "h-5" : "h-1"),
            (Side, floating) switch
            {
                (PanelSide.Start, false) => "inset-y-0 end-0 ltr:translate-x-1/2 rtl:-translate-x-1/2",
                (PanelSide.Start, true) => "inset-y-2 end-2 ltr:translate-x-1/2 rtl:-translate-x-1/2",
                (PanelSide.End, false) => "inset-y-0 start-0 ltr:-translate-x-1/2 rtl:translate-x-1/2",
                (PanelSide.End, true) => "inset-y-2 start-2 ltr:-translate-x-1/2 rtl:translate-x-1/2",
                (PanelSide.Top, false) => "inset-x-0 bottom-0 translate-y-1/2",
                (PanelSide.Top, true) => "inset-x-2 bottom-2 translate-y-1/2",
                (_, false) => "inset-x-0 top-0 -translate-y-1/2",
                (_, true) => "inset-x-2 top-2 -translate-y-1/2",
            },
            HandleClass);

        Content grip = Handle switch
        {
            PanelHandleVariant.Grip => Div(Class("bg-border z-10 flex h-4 w-3 items-center justify-center rounded-xs border"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-2.5")] }),
            PanelHandleVariant.Dots => Div(Class("text-muted-foreground/70 z-10 flex items-center justify-center"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-4")] }),
            PanelHandleVariant.Knob => Div(Class("bg-background text-muted-foreground z-10 flex size-5 items-center justify-center rounded-full border shadow-sm"),
                new BzIcon { Icon = BzGlyphs.GripVertical, Attributes = [Class("size-3")] }),
            PanelHandleVariant.Pill => Div(Class("bg-muted-foreground/40 z-10 h-8 w-1.5 shrink-0 rounded-full")),
            _ => Spread(),
        };

        return Div(
            Attr("data-slot", "panel-handle"),
            Attr("role", "separator"),
            Attr("tabindex", "0"),
            Attr("aria-orientation", horizontal ? "vertical" : "horizontal"),
            Attr("aria-valuemin", "0"),
            Attr("aria-valuemax", "100"),
            Attr("aria-label", ResizeLabel),
            Class(classes),
            Cursor is not null ? Style("cursor:" + Cursor) : Spread(),
            grip,
            HandleContent is null ? Spread() : HandleContent);
    }
}

/// <summary>
/// Closes the panel: a ghost icon button with an X unless given content, or your own element
/// through <see cref="RenderAs"/>.
/// </summary>
public sealed class BzPanelClose : Component
{
    public string Label { get; set; } = "Close panel";

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = PanelContext.Current;
        var label = Label;
        return new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconSm,
            RenderAs = RenderAs,
            OnClick = () => ctx?.SetOpen(false),
            Attributes = [Class("bz-panel-close"), Attr("data-slot", "panel-close"), Splat(Attributes)],
            ChildContent = ChildContent ?? new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzGlyphs.X },
                Span(Class("sr-only"), Text(label)),
            }),
        }.Render();
    }
}

/// <summary>A stacked region at the top; for a title-and-close row give it <c>flex-row items-center justify-between</c>.</summary>
public sealed class BzPanelHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "panel-header", "bz-panel-header flex flex-col gap-1.5 p-4", Attributes, ChildContent);
}

/// <summary>The panel's heading; point the panel's <c>aria-labelledby</c> at it to name the region.</summary>
public sealed class BzPanelTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "panel-title", "bz-panel-title bz-font-heading text-base font-semibold text-foreground", Attributes, ChildContent);
}

/// <summary>The scrolling middle.</summary>
public sealed class BzPanelContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "panel-content", "bz-panel-content scrollbar-thin min-h-0 flex-1 overflow-y-auto p-4", Attributes, ChildContent);
}

/// <summary>A stacked region at the bottom (actions).</summary>
public sealed class BzPanelFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "panel-footer", "bz-panel-footer mt-auto flex flex-col gap-2 p-4", Attributes, ChildContent);
}
