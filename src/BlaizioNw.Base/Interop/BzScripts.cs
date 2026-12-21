using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// The browser-side behaviour the headless components ask for: Blaizio's TypeScript modules
/// (positioning, the stack of dismissable layers, scroll lock, focus scope, height measuring...).
/// <c>BlaizioNw.Browser</c> implements it in the browser; without it (prerendering, unit tests)
/// <see cref="BzScripts.None"/> does nothing, and the components still render and react to the
/// keyboard and the pointer, they only miss what needs a real layout.
/// </summary>
/// <remarks>
/// A module is one of Blaizio's script names (<c>"positioning"</c>, <c>"dismissableLayer"</c>);
/// a function is one of its exports. Its arguments are written with <see cref="BzArgs"/>, where an
/// <see cref="Element"/> arrives in the script as its DOM element and an <see cref="IBzCallbacks"/>
/// as the object Blaizio's scripts call back into (<c>invokeMethodAsync</c>).
/// </remarks>
public interface IBzScripts
{
    /// <summary>
    /// Calls a factory (<c>createPositioning</c>, <c>createDismissableLayer</c>) and keeps what it
    /// returns. Loading the module is asynchronous; calls on the handle made before it is ready are
    /// queued, and disposing it early disposes the script's object as soon as it exists.
    /// </summary>
    IBzScriptHandle Create(string module, string function, BzArgs args);

    /// <summary>Calls a function and forgets it (<c>scrollLock.lock</c>). It may take no callbacks.</summary>
    void Call(string module, string function, BzArgs args);
}

/// <summary>What a script factory returned. Dispose it to call the object's <c>dispose()</c>.</summary>
public interface IBzScriptHandle : IDisposable
{
    /// <summary>Calls a method on the script's object (<c>update</c>, <c>restore</c>).</summary>
    void Invoke(string method, BzArgs? args = null);
}

/// <summary>
/// A C# object a script calls back into: the port of Blazor's <c>DotNetObjectReference</c> plus
/// <c>[JSInvokable]</c>. The script calls <c>ref.invokeMethodAsync("OnPlaced", side, align)</c>.
/// </summary>
public interface IBzCallbacks
{
    /// <summary>
    /// Runs the named callback. <paramref name="args"/> is the array of arguments. Return JSON for a
    /// callback whose result the script awaits, or <see langword="null"/>.
    /// </summary>
    string? OnScriptCall(string method, BzJsonValue args);
}

/// <summary>An <see cref="IBzCallbacks"/> from a delegate.</summary>
public sealed class BzCallbacks : IBzCallbacks
{
    private readonly Func<string, BzJsonValue, string?> _handler;

    /// <summary>Callbacks with no result, the common case.</summary>
    public BzCallbacks(Action<string, BzJsonValue> handler) =>
        _handler = (m, a) =>
        {
            handler(m, a);
            return null;
        };

    private BzCallbacks(Func<string, BzJsonValue, string?> handler) => _handler = handler;

    /// <summary>Callbacks that answer the script: return JSON, or <see langword="null"/> for none.</summary>
    public static BzCallbacks WithResult(Func<string, BzJsonValue, string?> handler) => new(handler);

    public string? OnScriptCall(string method, BzJsonValue args) => _handler(method, args);

    /// <summary>
    /// Callbacks that answer the script later: the task's JSON (or <see langword="null"/> for none)
    /// resolves the script's <c>invokeMethodAsync</c> once it completes, as an awaited
    /// <c>[JSInvokable]</c> Task does in Blazor. A task that completed at once answers at once.
    /// </summary>
    public static IBzAsyncCallbacks WithAsyncResult(Func<string, BzJsonValue, Task<string?>> handler) => new AsyncCallbacks(handler);

    private sealed class AsyncCallbacks(Func<string, BzJsonValue, Task<string?>> handler) : IBzAsyncCallbacks
    {
        public Task<string?> OnScriptCallAsync(string method, BzJsonValue args) => handler(method, args);

        // A host that only knows the synchronous call still gets an answer when there is one already.
        public string? OnScriptCall(string method, BzJsonValue args)
        {
            var task = handler(method, args);
            return task.Status == TaskStatus.RanToCompletion ? task.Result : null;
        }
    }
}

/// <summary>
/// An <see cref="IBzCallbacks"/> whose answers may come later: the host awaits
/// <see cref="OnScriptCallAsync"/> and resolves the script's promise with its JSON. Made with
/// <see cref="BzCallbacks.WithAsyncResult"/>.
/// </summary>
public interface IBzAsyncCallbacks : IBzCallbacks
{
    /// <summary>Runs the named callback; the task's JSON answers the script (<see langword="null"/>: no value).</summary>
    Task<string?> OnScriptCallAsync(string method, BzJsonValue args);
}

/// <summary>The arguments of a script call, in order.</summary>
public sealed class BzArgs
{
    private readonly List<Action<BzJsonWriter, BzArgsContext>> _items = new();
    private readonly List<Element> _elements = new();
    private readonly List<IBzCallbacks> _callbacks = new();

    /// <summary>The elements, in the order the JSON refers to them (<c>{"$bzEl":i}</c>).</summary>
    public IReadOnlyList<Element> Elements => _elements;

    /// <summary>The callback objects, in the order the JSON refers to them.</summary>
    public IReadOnlyList<IBzCallbacks> CallbackObjects => _callbacks;

    public BzArgs Element(Element element)
    {
        var index = _elements.Count;
        _elements.Add(element);
        _items.Add((w, _) => w.BeginObject().Name("$bzEl").Number(index).EndObject());
        return this;
    }

    /// <summary>
    /// An array of elements as one argument (<c>readPanelOrder(panels, handles)</c>). Elements beyond
    /// three are staged ahead of the call, so a list may be any length.
    /// </summary>
    public BzArgs ElementList(IEnumerable<Element> elements)
    {
        var indices = new List<int>();
        foreach (var element in elements)
        {
            indices.Add(_elements.Count);
            _elements.Add(element);
        }

        _items.Add((w, _) =>
        {
            w.BeginArray();
            foreach (var index in indices)
            {
                w.BeginObject().Name("$bzEl").Number(index).EndObject();
            }

            w.EndArray();
        });
        return this;
    }

    public BzArgs Ref(IBzCallbacks callbacks)
    {
        var index = _callbacks.Count;
        _callbacks.Add(callbacks);
        _items.Add((w, ctx) => w.BeginObject().Name("$bzRef").Number(ctx.CallbackId(index)).EndObject());
        return this;
    }

    public BzArgs String(string? value)
    {
        _items.Add((w, _) => w.String(value));
        return this;
    }

    public BzArgs Number(double value)
    {
        _items.Add((w, _) => w.Number(value));
        return this;
    }

    public BzArgs Bool(bool value)
    {
        _items.Add((w, _) => w.Bool(value));
        return this;
    }

    public BzArgs Null()
    {
        _items.Add((w, _) => w.NullValue());
        return this;
    }

    /// <summary>An options object: <c>a.Object(o =&gt; o.Name("side").String("bottom"))</c>.</summary>
    public BzArgs Object(Action<BzJsonWriter> write)
    {
        _items.Add((w, _) =>
        {
            w.BeginObject();
            write(w);
            w.EndObject();
        });
        return this;
    }

    /// <summary>
    /// The arguments as a JSON array. <paramref name="callbackId"/> gives the id a callback object is
    /// registered under in the browser.
    /// </summary>
    public string ToJson(Func<int, int>? callbackId = null)
    {
        var w = new BzJsonWriter().BeginArray();
        var ctx = new BzArgsContext(callbackId ?? (i => i));
        foreach (var item in _items)
        {
            item(w, ctx);
        }

        return w.EndArray().ToString();
    }
}

/// <summary>Maps an argument's callback index to the id the browser registered it under.</summary>
public sealed class BzArgsContext(Func<int, int> callbackId)
{
    public int CallbackId(int index) => callbackId(index);
}

/// <summary>Well-known implementations.</summary>
public static class BzScripts
{
    /// <summary>Does nothing: for prerendering and tests, where there is no layout to work with.</summary>
    public static readonly IBzScripts None = new NoScripts();

    /// <summary>
    /// Starts loading <paramref name="modules"/>, so the first open of a surface does not wait for
    /// them. Call while building, from the component that owns the surface.
    /// </summary>
    public static void Preload(string[] modules)
    {
        if (Current is IBzScriptPreloader preloader)
        {
            Html.OnMount(() => preloader.Preload(modules));
        }
    }

    /// <summary>The scripts registered for this component tree, or <see cref="None"/>. Call while building.</summary>
    public static IBzScripts Current => Html.TryInject<IBzScripts>(out var s) ? s : None;

    private sealed class NoScripts : IBzScripts
    {
        public IBzScriptHandle Create(string module, string function, BzArgs args) => NoHandle.Instance;

        public void Call(string module, string function, BzArgs args)
        {
        }
    }

    private sealed class NoHandle : IBzScriptHandle
    {
        public static readonly NoHandle Instance = new();

        public void Invoke(string method, BzArgs? args = null)
        {
        }

        public void Dispose()
        {
        }
    }
}

/// <summary>
/// Scripts that can answer: the port of <c>IJSObjectReference.InvokeAsync&lt;T&gt;</c>. Call it through
/// <see cref="BzScriptResults.CallAsync"/>, which also works on scripts that cannot answer.
/// </summary>
public interface IBzScriptResults
{
    /// <summary>
    /// Calls <c>module[function](...args)</c> and resolves with what it returned (awaited if it is a
    /// promise), as JSON. <see cref="BzJsonValue.Null"/> when it returned nothing or failed.
    /// </summary>
    Task<BzJsonValue> CallAsync(string module, string function, BzArgs args);
}

/// <summary>A script handle that can answer. Call it through <see cref="BzScriptResults.InvokeAsync"/>.</summary>
public interface IBzScriptHandleResults
{
    /// <summary>
    /// Calls a method on the script's object and resolves with its result, as JSON;
    /// <see cref="BzJsonValue.Null"/> when it returned nothing, failed, or the handle was disposed first.
    /// </summary>
    Task<BzJsonValue> InvokeAsync(string method, BzArgs? args = null);
}

/// <summary>
/// Getting a value back from a script. Where the scripts cannot answer (<see cref="BzScripts.None"/>,
/// prerendering, a test fake that does not implement it) the result is <see cref="BzJsonValue.Null"/>,
/// at once, so a component keeps its default.
/// </summary>
public static class BzScriptResults
{
    /// <summary>
    /// Calls <c>module[function](...args)</c> and resolves with its result (<c>hotkeys.getPlatform</c>).
    /// It may take no callbacks. Capture <c>BzScripts.Current</c> while building, then call this
    /// from <c>OnMount</c> or an event: the continuation runs batched, outside the build. Await it
    /// with <c>ConfigureAwait(false)</c>, so it also continues inline under a test runner's
    /// synchronization context (the browser has none).
    /// </summary>
    public static Task<BzJsonValue> CallAsync(this IBzScripts scripts, string module, string function, BzArgs args) =>
        scripts is IBzScriptResults results ? results.CallAsync(module, function, args) : Task.FromResult(BzJsonValue.Null);

    /// <summary>Calls a method on the script's object and resolves with its result.</summary>
    public static Task<BzJsonValue> InvokeAsync(this IBzScriptHandle handle, string method, BzArgs? args = null) =>
        handle is IBzScriptHandleResults results ? results.InvokeAsync(method, args) : Task.FromResult(BzJsonValue.Null);
}

/// <summary>Loading ahead of first use.</summary>
public interface IBzScriptPreloader
{
    void Preload(string[] modules);
}
