using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw;

/// <summary>
/// Work that runs later: after a delay (a menu's hover-open delay, a navigation menu's close delay)
/// or after the DOM has caught up with the current update. Upstream used <c>Task.Delay</c> with a
/// cancellation token and Blazor's <c>InvokeAsync</c>; NetWasm.UI has no timer that outlives the
/// component scope that started it, and none that an event handler may start, so this is it.
/// </summary>
/// <remarks>
/// Off the browser (unit tests, prerendering) a delay of any length runs at once and synchronously:
/// there is no clock worth waiting for, a test sees the result of a hover straight away, and no
/// callback ever lands on another thread.
/// </remarks>
public static class Deferred
{
    /// <summary>Whether this is the browser, where delays are real.</summary>
    public static bool InBrowser { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Create("BROWSER"));

    /// <summary>
    /// Runs <paramref name="action"/> once, <paramref name="milliseconds"/> from now, in its own batch.
    /// Dispose the result to cancel it.
    /// </summary>
    public static IDisposable After(int milliseconds, Action action)
    {
        var timer = new Timer();
        if (!InBrowser || milliseconds <= 0)
        {
            Scheduler.Batch(action);
            return timer;
        }

        _ = timer.Run(milliseconds, action);
        return timer;
    }

    /// <summary>
    /// Runs <paramref name="action"/> once the update in progress has reached the DOM (its ops applied).
    /// For a cleanup that must see the DOM as the update leaves it: a surface that has just been marked
    /// <c>data-state="closed"</c>, say. <c>Html.OnMount</c> does this for a scope still being built; this
    /// works from anywhere, a cleanup included.
    /// </summary>
    public static void AfterFlush(Action action)
    {
        Action? handler = null;
        handler = () =>
        {
            Scheduler.Flushed -= handler;
            action();
        };
        Scheduler.Flushed += handler;
        if (!Scheduler.InBatch)
        {
            Scheduler.Flush();
        }
    }

    private sealed class Timer : IDisposable
    {
        private bool _cancelled;

        public async Task Run(int milliseconds, Action action)
        {
            await Task.Delay(milliseconds);
            if (_cancelled)
            {
                return;
            }

            try
            {
                Scheduler.Batch(action);
            }
            catch (Exception ex)
            {
                // A timer has nobody to throw to. Report it like an unhandled event handler would.
                Console.Error.WriteLine(ex);
            }
        }

        public void Dispose() => _cancelled = true;
    }
}
