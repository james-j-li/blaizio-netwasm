// Port of Blaizio.Base/Components/ContextMenu.
// Left out: the module warm-up's JSDisconnectedException handling (Blazor Server) - the warm-up is a
// BzScripts.Preload; OnParametersSet state reconciliation (Controllable reads the signal you pass);
// OnExitComplete (no presence callback in NetWasm.UI's AnimateExit); the OverlayLayer z-index cascade.
// Items, checkbox/radio items, groups, labels and submenus are the BaseDropdownMenu* parts, as upstream.
using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>A viewport-relative point (the coordinates of a right-click), where a context menu opens.</summary>
public readonly record struct MenuPoint(double X, double Y);

/// <summary>
/// What a <see cref="BaseContextMenu"/> shares with its <see cref="BaseContextMenuTrigger"/>: opening the
/// menu at a point. The open state, ids and close request are the shared <see cref="DropdownMenuContext"/>.
/// </summary>
public sealed class ContextMenuContext
{
    internal static readonly Context<ContextMenuContext> Context = new("BlaizioNw.ContextMenu");

    private readonly Action<MenuPoint> _openAtPoint;

    internal ContextMenuContext(Action<MenuPoint> openAtPoint) => _openAtPoint = openAtPoint;

    /// <summary>Opens the menu anchored at the given viewport point.</summary>
    public void OpenAtPoint(MenuPoint point) => _openAtPoint(point);

    /// <summary>The context menu this part is inside. Throws outside one. Call while building.</summary>
    public static ContextMenuContext Current => Use(Context);
}

/// <summary>
/// A right-click menu. Renders nothing of its own beyond a 0x0 invisible marker parked at the point that
/// was right-clicked, which the content positions against. Shares the dropdown's context, so every
/// <c>BaseDropdownMenu*</c> item and submenu works inside it unchanged. Non-modal.
/// </summary>
public sealed class BaseContextMenu : Component
{
    /// <summary>Controlled open state. Leave unset for uncontrolled.</summary>
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    /// <summary>Called when the user opens or closes the menu.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>The trigger and content.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<bool>(Open, DefaultOpen, OnOpenChange);
        var point = new Signal<MenuPoint>(default);
        var id = UseId("bz-context-menu");
        Provide(DropdownMenuContext.Context, new DropdownMenuContext(
            id,
            "[data-bz-context-menu-anchor='" + id + "']",
            () => state.Value,
            () => state.Signal.Peek(),
            () => MenuFocusIntent.None,
            _ => state.Set(true),
            () => state.Set(false)));
        Provide(ContextMenuContext.Context, new ContextMenuContext(p =>
        {
            point.Value = p;
            state.Set(true);
        }));
        BzScripts.Preload(["positioning", "dismissableLayer", "focusScope", "menu"]);

        // A 0x0 fixed, click-through marker at the captured point: the content's anchor. Always
        // rendered, so the close animation never loses it.
        Content Marker() => Div(
            Attr("data-bz-context-menu-anchor", id),
            Attr("aria-hidden", "true"),
            Attr("style", () =>
            {
                var p = point.Value;
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "position:fixed;left:{0}px;top:{1}px;width:0;height:0;pointer-events:none",
                    p.X,
                    p.Y);
            }));
        var child = ChildContent;
        return Contents.Of(Attributes, new Slot(() => new Content[] { child is null ? Spread() : child, Marker() }));
    }
}

/// <summary>
/// The right-clickable region of a <see cref="BaseContextMenu"/>: a <c>&lt;div&gt;</c> whose
/// <c>contextmenu</c> event opens the menu at the pointer instead of the browser's own menu.
/// </summary>
public sealed class BaseContextMenuTrigger : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = ContextMenuContext.Current;
        return Div(
            Attr("data-bz-context-menu-trigger", ""),
            Splat(Attributes),
            On("contextmenu", e => context.OpenAtPoint(new MenuPoint(e.ClientX, e.ClientY)), ListenerFlags.PreventDefault),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The floating surface of a <see cref="BaseContextMenu"/>: the dropdown's surface, anchored to the
/// click point. It opens with its top-start corner at the cursor, carries no <c>aria-labelledby</c>
/// (no trigger names it) and closes when the page scrolls (the point it hangs from would be stranded).
/// </summary>
public sealed class BaseContextMenuContent : Component
{
    /// <summary>Gap in pixels between the click point and the content. Defaults to 0.</summary>
    public double SideOffset { get; set; }

    /// <summary>Arrow navigation wraps at the ends. Defaults to <see langword="true"/>.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        return MenuSurface.Render(
            new MenuSurfaceSpec
            {
                Open = () => menu.Open,
                PeekOpen = () => menu.PeekOpen,
                Intent = () => MenuFocusIntent.None,
                ContentId = menu.ContentId,
                AnchorSelector = menu.AnchorSelector,
                RequestClose = menu.RequestClose,
                Placement = new FloatingOptions(Side.Bottom, Align.Start, SideOffset, 0),
                DismissOnScroll = true,
                Loop = Loop,
                Inline = Inline,
            },
            Attributes,
            ChildContent);
    }
}
