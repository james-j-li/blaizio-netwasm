using System;
using System.Threading.Tasks;
using NetWasm.UI.Reactive;

namespace BlaizioNw;

/// <summary>
/// One-shot timers for the components that wait (a tooltip's hover delay, a toast's lifetime).
/// The port of upstream's <c>Task.Delay</c> plus <c>CancellationTokenSource</c>: the action runs in
/// one scheduler batch, unless the returned handle was disposed first.
/// </summary>
public static class Timers
{
    /// <summary>The wait itself. Tests replace it with a delay they complete by hand.</summary>
    public static Func<int, Task> Delay { get; set; } = static milliseconds => Task.Delay(milliseconds);

    /// <summary>Runs <paramref name="action"/> once, after <paramref name="milliseconds"/>. Dispose to cancel.</summary>
    public static IDisposable After(int milliseconds, Action action)
    {
        var pending = new Pending();
        _ = Run(pending, milliseconds, action);
        return pending;
    }

    private static async Task Run(Pending pending, int milliseconds, Action action)
    {
        await Delay(Math.Max(0, milliseconds));
        if (pending.Cancelled)
        {
            return;
        }

        pending.Cancelled = true;
        Scheduler.Batch(action);
    }

    private sealed class Pending : IDisposable
    {
        public bool Cancelled { get; set; }

        public void Dispose() => Cancelled = true;
    }
}
