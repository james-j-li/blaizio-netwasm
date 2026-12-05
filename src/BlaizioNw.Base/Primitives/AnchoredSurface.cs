using System;
using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// Anchored positioning (ts/positioning.ts) for a surface that plays an exit animation: the
/// floating surfaces (popover, tooltip, hover card) use this rather than
/// <see cref="Surfaces.Floating"/>.
/// </summary>
/// <remarks>
/// A surface inside <c>When(...).AnimateExit()</c> has its scope disposed the moment it closes, while
/// NetWasm.UI keeps the element for its exit animation. Disposing the positioning script then would
/// hide it (<c>positioning.dispose()</c> sets <c>visibility: hidden</c>), so the fade-out would play
/// on an invisible element. Upstream disposes positioning after the exit animation
/// (<c>FloatingSurfaceBase</c> with <c>ts/presence.ts</c>); this does the same: on close it asks
/// ts/presence.ts to report the end of the exit animation, and only then lets positioning go.
/// </remarks>
public static class AnchoredSurface
{
    /// <summary>
    /// The inline style a positioned surface starts with: fixed and hidden, so it never shows in flow
    /// before the script places it. Give it to the element and as <c>Splat</c>'s <c>baseStyle</c>.
    /// </summary>
    public const string HiddenUntilPlaced = "position:fixed;top:0;left:0;visibility:hidden";

    /// <summary>
    /// Anchors <paramref name="floating"/> to the element matching <paramref name="anchorSelector"/>
    /// while the calling scope is alive, and until its exit animation has finished. The script
    /// always gets <c>inline: true</c>: a surface that must escape clipping is portalled by NetWasm.UI.
    /// </summary>
    /// <param name="onPlaced">The side and alignment the surface landed on, after a flip.</param>
    /// <param name="onExitComplete">The surface has finished its exit animation.</param>
    public static void Position(
        string anchorSelector,
        Element floating,
        FloatingOptions options,
        Action<string, string>? onPlaced = null,
        Action? onExitComplete = null)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? positioning = null;
        IBzScriptHandle? presence = null;
        var released = false;

        void Release()
        {
            if (released)
            {
                return;
            }

            released = true;
            positioning?.Dispose();
            presence?.Dispose();
            onExitComplete?.Invoke();
        }

        Html.OnMount(() =>
        {
            positioning = scripts.Create("positioning", "createPositioning", new BzArgs()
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
                    if (method == "OnPlaced" && !released)
                    {
                        onPlaced?.Invoke(args[0].AsString() ?? "", args[1].AsString() ?? "");
                    }
                })));
            presence = scripts.Create("presence", "createPresence", new BzArgs()
                .Element(floating)
                .Ref(new BzCallbacks((method, _) =>
                {
                    if (method == "OnCloseFinished")
                    {
                        Release();
                    }
                })));
        });
        Html.OnCleanup(() =>
        {
            if (presence is null)
            {
                Release();
                return;
            }

            // Reports OnCloseFinished when the exit animation ends (or at once without one).
            presence.Invoke("onClosing");
        });
    }
}
