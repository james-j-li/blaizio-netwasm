using BlaizioNw;

namespace BlaizioNw.Tests;

/// <summary>
/// Records what the components ask of Blaizio's scripts, and lets a test play a script's callback
/// (a dismiss request, a placement). Register it with <c>new Services().Add&lt;IBzScripts&gt;(fake)</c>.
/// </summary>
public sealed class FakeScripts : IBzScripts
{
    public List<Created> Live { get; } = new();

    public List<string> Calls { get; } = new();

    public IBzScriptHandle Create(string module, string function, BzArgs args)
    {
        var c = new Created(this, module + "." + function, args);
        Live.Add(c);
        return c;
    }

    public void Call(string module, string function, BzArgs args) => Calls.Add(module + "." + function);

    /// <summary>The live script object of <paramref name="name"/> (<c>"dismissableLayer.createDismissableLayer"</c>).</summary>
    public Created Find(string name) => Live.Single(c => c.Name == name);

    public sealed class Created(FakeScripts owner, string name, BzArgs args) : IBzScriptHandle
    {
        public string Name { get; } = name;

        public BzArgs Args { get; } = args;

        public List<string> Invoked { get; } = new();

        /// <summary>Plays the script calling back: <c>ref.invokeMethodAsync(method, ...)</c>.</summary>
        public string? Callback(string method, string argsJson = "[]") =>
            Args.CallbackObjects.Single().OnScriptCall(method, BzJsonValue.Parse(argsJson));

        public void Invoke(string method, BzArgs? args = null) => Invoked.Add(method);

        public void Dispose() => owner.Live.Remove(this);
    }
}
