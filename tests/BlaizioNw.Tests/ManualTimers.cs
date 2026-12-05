using BlaizioNw;

namespace BlaizioNw.Tests;

/// <summary>
/// Replaces <see cref="Timers.Delay"/> while alive: every wait is held until the test calls
/// <see cref="Elapse"/>, which completes them on the test's own thread.
/// </summary>
public sealed class ManualTimers : IDisposable
{
    private readonly Func<int, Task> _previous = Timers.Delay;
    private readonly List<(int Ms, TaskCompletionSource Done)> _waits = new();

    public ManualTimers() => Timers.Delay = ms =>
    {
        var done = new TaskCompletionSource();
        _waits.Add((ms, done));
        return done.Task;
    };

    /// <summary>The waits started and not yet elapsed, in milliseconds.</summary>
    public IReadOnlyList<int> Pending => _waits.Select(w => w.Ms).ToList();

    /// <summary>Completes every wait started so far (cancelled ones then do nothing).</summary>
    public void Elapse() => Elapse(int.MaxValue);

    /// <summary>Completes the waits started so far of at most <paramref name="milliseconds"/>.</summary>
    public void Elapse(int milliseconds)
    {
        var due = _waits.Where(w => w.Ms <= milliseconds).ToList();
        _waits.RemoveAll(w => w.Ms <= milliseconds);
        foreach (var (_, done) in due)
        {
            done.SetResult();
        }
    }

    public void Dispose() => Timers.Delay = _previous;
}
