// Port of Blaizio.Base/Components/Popover. Left out: the dev-time console warning for a popover
// with no title or aria-label (upstream's WarnIfUnnamedAsync), and OnOpenAutoFocus/OnCloseAutoFocus
// (the focus scope moves focus in and back on its own). Added: BasePopoverAnchor, which positions
// the content against another element than the trigger (a date input's field, a colour swatch).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BasePopover"/> shares with its trigger, anchor, content, title, description
/// and close button: the open state and the ids that wire up ARIA and positioning.
/// </summary>
public sealed class PopoverContext
{
    internal static readonly Context<PopoverContext> Context = new("BlaizioNw.Popover");

    internal PopoverContext(Controllable<bool> state, string baseId)
    {
        State = state;
        AnchorId = baseId;
        ContentId = baseId + "-content";
        TitleId = baseId + "-title";
        DescriptionId = baseId + "-description";
    }

    public Controllable<bool> State { get; }

    /// <summary>Whether the popover is open (tracked).</summary>
    public bool Open => State.Value;

    public string ContentId { get; }

    public string TitleId { get; }

    public string DescriptionId { get; }

    /// <summary>
    /// The value of the <c>data-bz-popover-anchor</c> hook the content positions against: on the
    /// trigger, or on a <see cref="BasePopoverAnchor"/> when there is one.
    /// </summary>
    public string AnchorId { get; }

    /// <summary>The selector of the element the content positions against.</summary>
    public string AnchorSelector => "[data-bz-popover-anchor='" + AnchorId + "']";

    /// <summary>A <see cref="BasePopoverAnchor"/> is rendered: the trigger no longer carries the anchor hook.</summary>
    public Signal<bool> HasCustomAnchor { get; } = new(false);

    /// <summary>A title is rendered: the content is labelled by it.</summary>
    public Signal<bool> HasTitle { get; } = new(false);

    public Signal<bool> HasDescription { get; } = new(false);

    /// <summary>Opens or closes the popover as a user action (tells <c>OnOpenChange</c>).</summary>
    public void SetOpen(bool open) => State.Set(open);

    /// <summary>Opens a closed popover and closes an open one.</summary>
    public void Toggle() => State.Set(!State.Signal.Peek());

    /// <summary>The popover this part is inside. Throws outside a <see cref="BasePopover"/>.</summary>
    public static PopoverContext Current => Use(Context);
}

/// <summary>
/// A click-triggered floating panel. Renders no box of its own: it owns the open state and shares it
/// with <see cref="BasePopoverTrigger"/>, <see cref="BasePopoverAnchor"/>, <see cref="BasePopoverContent"/>,
/// <see cref="BasePopoverTitle"/>, <see cref="BasePopoverDescription"/> and <see cref="BasePopoverClose"/>.
/// Non-modal: the page stays interactive while it is open (no overlay, no scroll lock, no trap).
/// Escape and a press outside close it.
/// </summary>
public sealed class BasePopover : Component
{
    /// <summary>Controlled open state. Leave unset for uncontrolled.</summary>
    public Signal<bool>? Open { get; set; }

    /// <summary>Initial state when uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Called when the user opens or closes the popover.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = new PopoverContext(new Controllable<bool>(Open, DefaultOpen, OnOpenChange), UseId("bz-popover"));
        Provide(PopoverContext.Context, context);
        BzScripts.Preload(["positioning", "presence", "focusScope", "dismissableLayer"]);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// The button that toggles the popover. Carries <c>aria-haspopup</c>/<c>-expanded</c>/<c>-controls</c>,
/// <c>data-state</c>, and the <c>data-bz-popover-anchor</c> hook unless a <see cref="BasePopoverAnchor"/> takes it.
/// </summary>
public sealed class BasePopoverTrigger : Component
{
    /// <summary>Render your own element with the trigger's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        Content[] attrs =
        [
            RenderAs is null ? Attr("type", "button") : Spread(),
            Attr("data-bz-popover-anchor", () => popover.HasCustomAnchor.Value ? null : popover.AnchorId),
            Attr("aria-haspopup", "dialog"),
            Attr("aria-expanded", () => Primitive.Aria(popover.Open)),
            Attr("aria-controls", popover.ContentId),
            Attr("data-state", () => Primitive.OpenState(popover.Open)),
            Splat(Attributes),
            OnClick(popover.Toggle),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// Positions the content against this element instead of the trigger (Radix's <c>PopoverAnchor</c>).
/// A press inside it does not count as outside the popover, so put the trigger inside it when both
/// are used (a field with a calendar button).
/// </summary>
public sealed class BasePopoverAnchor : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        popover.HasCustomAnchor.Value = true;
        OnCleanup(() => popover.HasCustomAnchor.Value = false);
        Content[] attrs = [Attr("data-bz-popover-anchor", popover.AnchorId), Splat(Attributes)];
        return Primitive.Render("div", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The floating panel: a <c>role="dialog"</c> surface anchored to the trigger (ts/positioning.ts),
/// in a focus scope (focus moves in on open and back to the trigger on close; Tab loops inside unless
/// <see cref="Loop"/> is off, but focus is not trapped), dismissed by Escape or a press outside
/// (ts/dismissableLayer.ts, topmost layer first). <c>data-side</c>/<c>data-align</c> follow the
/// placement the script reports after a flip.
/// </summary>
public sealed class BasePopoverContent : Component
{
    /// <summary>Preferred side of the anchor. Flips to stay in view.</summary>
    public Side Side { get; set; } = Side.Bottom;

    /// <summary>Alignment along the anchor's edge.</summary>
    public Align Align { get; set; } = Align.Center;

    /// <summary>Gap in pixels between the anchor and the content.</summary>
    public double SideOffset { get; set; } = 4;

    /// <summary>Offset in pixels along the alignment axis.</summary>
    public double AlignOffset { get; set; }

    /// <summary>Tab wraps within the panel. Defaults to <see langword="true"/>.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    /// <summary>Called after the exit animation has finished.</summary>
    public Action? OnExitComplete { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        var dir = BaseDirectionProvider.Current;
        var attributes = Attributes;
        var child = ChildContent;
        var inline = Inline;
        var options = new FloatingOptions(Side, Align, SideOffset, AlignOffset);
        var loop = Loop;
        var onExit = OnExitComplete;
        Content surface = When(
            () => popover.Open,
            () => Surface(popover, options, loop, attributes, child, inline ? null : dir, onExit))
            .AnimateExit();
        return Contents.Of([], new Slot(() => inline ? surface : Portal("body", surface)));
    }

    private static Element Surface(
        PopoverContext popover,
        FloatingOptions options,
        bool loop,
        Content[] attributes,
        Slot? child,
        Direction? portalDir,
        Action? onExit)
    {
        var side = new Signal<string>(options.Side.ToAttribute());
        var align = new Signal<string>(options.Align.ToAttribute());
        var surface = Div(
            Attr("role", "dialog"),
            Id(popover.ContentId),
            Attr("data-side", () => side.Value),
            Attr("data-align", () => align.Value),
            Attr("aria-labelledby", () => popover.HasTitle.Value ? popover.TitleId : null),
            Attr("aria-describedby", () => popover.HasDescription.Value ? popover.DescriptionId : null),
            portalDir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            // Fixed and hidden until the positioning script places it (a caller's style is joined to it).
            Style(AnchoredSurface.HiddenUntilPlaced),
            Splat(attributes, baseStyle: AnchoredSurface.HiddenUntilPlaced),
            child is null ? Spread() : child);

        Surfaces.FocusScope(surface, trapped: false, loop: loop);
        Surfaces.DismissableLayer(surface, () => popover.SetOpen(false), anchorSelector: popover.AnchorSelector);
        AnchoredSurface.Position(popover.AnchorSelector, surface, options, (s, a) =>
        {
            side.Value = s;
            align.Value = a;
        }, onExit);
        return surface;
    }
}

/// <summary>The little arrow pointing back at the anchor (the <c>data-bz-arrow</c> hook ts/positioning.ts places). Decorative.</summary>
public sealed class BasePopoverArrow : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Span(Attr("data-bz-arrow", ""), Attr("aria-hidden", "true"), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The popover's accessible name. Renders an <c>h2</c> unless <see cref="Element"/> says otherwise.</summary>
public sealed class BasePopoverTitle : Component
{
    /// <summary>The element to render; pick the heading level that fits the page.</summary>
    public string Element { get; set; } = "h2";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        popover.HasTitle.Value = true;
        OnCleanup(() => popover.HasTitle.Value = false);
        return El(Element, Id(popover.TitleId), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The popover's description. Renders a <c>p</c>.</summary>
public sealed class BasePopoverDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        popover.HasDescription.Value = true;
        OnCleanup(() => popover.HasDescription.Value = false);
        return P(Id(popover.DescriptionId), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>Closes the popover.</summary>
public sealed class BasePopoverClose : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var popover = PopoverContext.Current;
        Content[] attrs = [RenderAs is null ? Attr("type", "button") : Spread(), Splat(Attributes), OnClick(() => popover.SetOpen(false))];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}
