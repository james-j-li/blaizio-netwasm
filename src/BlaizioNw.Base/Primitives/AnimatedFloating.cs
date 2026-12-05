using System;
using System.Runtime.CompilerServices;
using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// <see cref="Surfaces.Floating"/> for a surface that plays an exit animation. Positioning's
/// <c>dispose()</c> hides the surface (<c>visibility: hidden</c>); called the moment a
/// <c>When(...).AnimateExit()</c> branch closes, it hid the menu before its fade and zoom could play.
/// Here the script lets go of the surface only once the animation is over (its node is gone by then),
/// and keeps it glued to its anchor while it fades. Upstream does the same: its presence script
/// releases positioning after the exit animation.
/// </summary>
public static class AnimatedFloating
{
    /// <summary>How long a closing surface keeps its position: the longest exit animation in the styles, with margin.</summary>
    public const int ExitMilliseconds = 400;

    // A surface that outlives its open state (a select's listbox stays rendered, hidden) can open again
    // before the last release ran; that release would then hide the newly placed surface. Opening
    // again releases the old placement at once instead.
    private static readonly ConditionalWeakTable<Element, Action> PendingRelease = new();

    /// <summary>Call while building the surface (inside its <c>When</c> branch).</summary>
    /// <param name="factory"><c>createPositioning</c>, or <c>createItemAlignedPositioning</c> for a select over its trigger.</param>
    /// <param name="releaseAtOnce">
    /// Asked when the surface closes: <see langword="true"/> drops it at once without its animation
    /// (a submenu whose whole menu is closing goes with it, as upstream does).
    /// </param>
    public static void Attach(
        string anchorSelector,
        Element floating,
        FloatingOptions options,
        Action<string, string>? onPlaced = null,
        string factory = "createPositioning",
        Func<bool>? releaseAtOnce = null)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? handle = null;
        if (PendingRelease.TryGetValue(floating, out var releaseNow))
        {
            releaseNow();
        }

        Html.OnMount(() => handle = scripts.Create("positioning", factory, new BzArgs()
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
        Html.OnCleanup(() =>
        {
            var h = handle;
            if (h is null)
            {
                return;
            }

            if (releaseAtOnce?.Invoke() == true)
            {
                h.Dispose();
            }
            else
            {
                IDisposable? timer = null;
                Action release = () =>
                {
                    timer?.Dispose();
                    PendingRelease.Remove(floating);
                    h.Dispose();
                };
                PendingRelease.Remove(floating);
                PendingRelease.Add(floating, release);
                timer = Deferred.After(ExitMilliseconds, release);
            }
        });
    }
}
