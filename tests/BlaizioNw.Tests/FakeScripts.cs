using BlaizioNw;

namespace BlaizioNw.Tests;

/// <summary>
/// Records what the components ask of Blaizio's scripts, and lets a test play a script's callback
/// (a dismiss request, a placement). Register it with <c>new Services().Add&lt;IBzScripts&gt;(fake)</c>.
/// A call whose result C# awaits (<c>CallAsync</c>, <c>InvokeAsync</c>) gets the JSON set with
/// <see cref="Answer"/> (or <see cref="Created.Answer"/>), else <c>null</c>; with
/// <see cref="HoldAnswers"/> the results wait until <see cref="Release"/>, to play a slow script.
/// </summary>
public sealed class FakeScripts : IBzScripts, IBzScriptResults
{
    private readonly Dictionary<string, Func<BzArgs, string?>> _answers = new();
    private readonly List<Action> _held = new();

    public List<Created> Live { get; } = new();

    public List<string> Calls { get; } = new();

    /// <summary>Results wait for <see cref="Release"/> instead of arriving at once.</summary>
    public bool HoldAnswers { get; set; }

    public IBzScriptHandle Create(string module, string function, BzArgs args)
    {
        var c = new Created(this, module + "." + function, args);
        Live.Add(c);
        return c;
    }

    public void Call(string module, string function, BzArgs args) => Calls.Add(module + "." + function);

    public Task<BzJsonValue> CallAsync(string module, string function, BzArgs args)
    {
        var name = module + "." + function;
        Calls.Add(name);
        return Reply(_answers.TryGetValue(name, out var a) ? a(args) : null);
    }

    /// <summary>What <c>CallAsync(module, function)</c> resolves with (<c>"hotkeys.getPlatform"</c>, <c>"\"mac\""</c>).</summary>
    public void Answer(string name, string json) => _answers[name] = _ => json;

    /// <summary>An answer computed from the call's arguments.</summary>
    public void Answer(string name, Func<BzArgs, string?> answer) => _answers[name] = answer;

    /// <summary>
    /// Delivers the held results, in the order they were asked for. The code awaiting them (with
    /// <c>ConfigureAwait(false)</c>) continues before this returns, as in the browser.
    /// </summary>
    public void Release()
    {
        var held = _held.ToArray();
        _held.Clear();
        // The test runner's synchronization context would stop the continuations running inline.
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            foreach (var deliver in held)
            {
                deliver();
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(context);
        }
    }

    private Task<BzJsonValue> Reply(string? json)
    {
        var value = BzJsonValue.Parse(json);
        if (!HoldAnswers)
        {
            return Task.FromResult(value);
        }

        var source = new TaskCompletionSource<BzJsonValue>();
        _held.Add(() => NetWasm.UI.Reactive.Scheduler.Batch(() => source.SetResult(value)));
        return source.Task;
    }

    /// <summary>The live script object of <paramref name="name"/> (<c>"dismissableLayer.createDismissableLayer"</c>).</summary>
    public Created Find(string name) => Live.Single(c => c.Name == name);

    public sealed class Created(FakeScripts owner, string name, BzArgs args) : IBzScriptHandle, IBzScriptHandleResults
    {
        private readonly Dictionary<string, Func<BzArgs, string?>> _answers = new();

        public string Name { get; } = name;

        public BzArgs Args { get; } = args;

        public List<string> Invoked { get; } = new();

        /// <summary>Each <c>Invoke</c> with its arguments as JSON (<c>["..."]</c>), in order.</summary>
        public List<(string Method, string Args)> InvokedWith { get; } = new();

        /// <summary>Plays the script calling back: <c>ref.invokeMethodAsync(method, ...)</c>.</summary>
        public string? Callback(string method, string argsJson = "[]") =>
            Args.CallbackObjects.Single().OnScriptCall(method, BzJsonValue.Parse(argsJson));

        /// <summary>Plays the script calling back and awaiting the answer (an <see cref="IBzAsyncCallbacks"/>).</summary>
        public Task<string?> CallbackAsync(string method, string argsJson = "[]") =>
            ((IBzAsyncCallbacks)Args.CallbackObjects.Single()).OnScriptCallAsync(method, BzJsonValue.Parse(argsJson));

        public void Invoke(string method, BzArgs? args = null)
        {
            Invoked.Add(method);
            InvokedWith.Add((method, args?.ToJson() ?? "[]"));
        }

        /// <summary>What <c>InvokeAsync(method)</c> on this object resolves with.</summary>
        public void Answer(string method, string json) => _answers[method] = _ => json;

        public Task<BzJsonValue> InvokeAsync(string method, BzArgs? args = null)
        {
            Invoked.Add(method);
            return owner.Reply(_answers.TryGetValue(method, out var a) ? a(args ?? new BzArgs()) : null);
        }

        public void Dispose() => owner.Live.Remove(this);
    }
}
