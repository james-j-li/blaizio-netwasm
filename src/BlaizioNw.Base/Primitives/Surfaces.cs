using System;
using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// The behaviour every floating or overlay surface shares, from Blaizio's scripts. Each call is
/// made while a component builds: it attaches once the element is in the document (<c>OnMount</c>)
/// and detaches when the component goes away (<c>OnCleanup</c>), which for a surface inside
/// <c>When(...)</c> is the moment it closes.
/// </summary>
public static class Surfaces
{
    /// <summary>
    /// Keeps focus in <paramref name="container"/> (ts/focusScope.ts): moves it in on open, wraps Tab
    /// when <paramref name="loop"/>, holds it when <paramref name="trapped"/>, and gives it back to
    /// where it was when the surface goes away. Nested scopes pause the ones beneath them.
    /// </summary>
    public static void FocusScope(Element container, bool trapped, bool loop, bool passive = false)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? handle = null;
        Html.OnMount(() => handle = scripts.Create("focusScope", "createFocusScope", new BzArgs()
            .Element(container)
            .Ref(new BzCallbacks((_, _) => { }))
            .Object(o => o
                .Name("loop").Bool(loop)
                .Name("trapped").Bool(trapped)
                .Name("hasOpenAutoFocus").Bool(false)
                .Name("hasCloseAutoFocus").Bool(false)
                .Name("passive").Bool(passive))));
        Html.OnCleanup(() => handle?.Dispose());
    }

    /// <summary>
    /// Makes <paramref name="surface"/> a dismissable layer (ts/dismissableLayer.ts): only the topmost
    /// layer reacts, so one Escape closes one surface and a press inside a dialog is not "outside" a
    /// popover beneath it.
    /// </summary>
    /// <param name="anchorSelector">A press on the trigger is not "outside": the trigger toggles itself.</param>
    public static void DismissableLayer(
        Element surface,
        Action onDismiss,
        string? anchorSelector = null,
        bool dismissOnEscape = true,
        bool dismissOnOutsidePress = true,
        bool dismissOnScroll = false)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? handle = null;
        Html.OnMount(() => handle = scripts.Create("dismissableLayer", "createDismissableLayer", new BzArgs()
            .Element(surface)
            .Ref(new BzCallbacks((method, _) =>
            {
                if (method == "OnDismissRequested")
                {
                    onDismiss();
                }
            }))
            .Object(o => o
                .Name("anchorSelector").String(anchorSelector)
                .Name("dismissOnEscape").Bool(dismissOnEscape)
                .Name("dismissOnOutsidePress").Bool(dismissOnOutsidePress)
                .Name("dismissOnScroll").Bool(dismissOnScroll))));
        Html.OnCleanup(() => handle?.Dispose());
    }

    /// <summary>Locks page scroll while the calling component is alive (ts/scrollLock.ts; counted, so nested locks are fine).</summary>
    public static void ScrollLock()
    {
        var scripts = BzScripts.Current;
        var locked = false;
        Html.OnMount(() =>
        {
            locked = true;
            scripts.Call("scrollLock", "lock", new BzArgs());
        });
        Html.OnCleanup(() =>
        {
            if (locked)
            {
                scripts.Call("scrollLock", "unlock", new BzArgs());
            }
        });
    }

    /// <summary>
    /// Anchors <paramref name="floating"/> to the element matching <paramref name="anchorSelector"/>
    /// (ts/positioning.ts, Floating UI): flips and shifts to stay on screen, follows scrolling and
    /// resizing, and reports the side it landed on, which the caller publishes as
    /// <c>data-side</c> / <c>data-align</c> for the styles' slide-in direction.
    /// </summary>
    /// <remarks>
    /// The surface stays where NetWasm.UI rendered it (<c>inline</c>): a surface that must escape
    /// clipping is put in a <c>Portal("body", ...)</c> by its component, so the framework, not the
    /// script, decides where its nodes live.
    /// </remarks>
    public static void Floating(
        string anchorSelector,
        Element floating,
        FloatingOptions options,
        Action<string, string>? onPlaced = null)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? handle = null;
        Html.OnMount(() => handle = scripts.Create("positioning", "createPositioning", new BzArgs()
            .String(anchorSelector)
            .Element(floating)
            .Object(o => o
                .Name("side").String(options.Side.ToAttribute())
                .Name("align").String(options.Align.ToAttribute())
                .Name("sideOffset").Number(options.SideOffset)
                .Name("alignOffset").Number(options.AlignOffset)
                .Name("collisionPadding").Number(options.CollisionPadding)
                .Name("inline").Bool(true))
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method == "OnPlaced")
                {
                    onPlaced?.Invoke(args[0].AsString() ?? "", args[1].AsString() ?? "");
                }
            }))));
        Html.OnCleanup(() => handle?.Dispose());
    }
}

/// <summary>Where a floating surface goes relative to its anchor.</summary>
public sealed record FloatingOptions(
    Side Side = Side.Bottom,
    Align Align = Align.Center,
    double SideOffset = 4,
    double AlignOffset = 0,
    double CollisionPadding = 8);

public enum Side
{
    Top,
    Right,
    Bottom,
    Left,
}

public enum Align
{
    Start,
    Center,
    End,
}

public static class PlacementExtensions
{
    public static string ToAttribute(this Side side) => side switch
    {
        Side.Top => "top",
        Side.Right => "right",
        Side.Left => "left",
        _ => "bottom",
    };

    public static string ToAttribute(this Align align) => align switch
    {
        Align.Start => "start",
        Align.End => "end",
        _ => "center",
    };
}
