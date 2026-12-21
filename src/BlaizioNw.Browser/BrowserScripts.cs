using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Browser;

/// <summary>
/// <see cref="IBzScripts"/> in the browser: Blaizio's TypeScript modules through bridge.mjs.
/// Register it once with <see cref="BlaizioServices.AddBlaizio"/>.
/// </summary>
public sealed class BrowserScripts : IBzScripts, IBzScriptPreloader, IBzScriptResults
{
    private readonly Dictionary<int, IBzCallbacks> _callbacks = new();
    private readonly Dictionary<int, TaskCompletionSource<BzJsonValue>> _results = new();
    private int _nextCallback = 1;
    private int _nextResult = 1;
    private JSSubscription? _dispatch;

    // Publish-time prerendering runs the app in Node, where OnMount callbacks still run but elements have
    // no DOM node and Blaizio's modules cannot load: there the scripts do what BzScripts.None does, and the
    // browser starts them when the app hydrates.
    private static readonly bool s_hasPage = BridgeJs.HasPage();

    public IBzScriptHandle Create(string module, string function, BzArgs args)
    {
        if (!s_hasPage)
        {
            return BzScripts.None.Create(module, function, args);
        }

        EnsureDispatcher();
        var ids = new int[args.CallbackObjects.Count];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = _nextCallback++;
            _callbacks[ids[i]] = args.CallbackObjects[i];
        }

        var json = args.ToJson(i => ids[i]);
        int handle;
        using (var els = new ElementHandles(args.Elements))
        {
            handle = BridgeJs.Create(module, function, json, els.E0, els.E1, els.E2);
        }

        return new Handle(this, handle, ids);
    }

    public void Call(string module, string function, BzArgs args)
    {
        if (args.CallbackObjects.Count > 0)
        {
            throw new ArgumentException("A fire-and-forget call cannot take callbacks; use Create.", nameof(args));
        }

        if (!s_hasPage)
        {
            return;
        }

        using var els = new ElementHandles(args.Elements);
        BridgeJs.Call(module, function, args.ToJson(), els.E0, els.E1, els.E2);
    }

    public Task<BzJsonValue> CallAsync(string module, string function, BzArgs args)
    {
        if (args.CallbackObjects.Count > 0)
        {
            throw new ArgumentException("A call that returns a value cannot take callbacks; use Create.", nameof(args));
        }

        if (!s_hasPage)
        {
            return Task.FromResult(BzJsonValue.Null);
        }

        var (id, task) = Expect();
        using var els = new ElementHandles(args.Elements);
        BridgeJs.CallAsync(module, function, args.ToJson(), els.E0, els.E1, els.E2, id);
        return task;
    }

    // A result arrives through the dispatcher, so it must be listening before the call goes out.
    private (int Id, Task<BzJsonValue> Task) Expect()
    {
        EnsureDispatcher();
        var id = _nextResult++;
        var source = new TaskCompletionSource<BzJsonValue>();
        _results[id] = source;
        return (id, source.Task);
    }

    /// <summary>Starts loading modules before their first use.</summary>
    public void Preload(string[] modules)
    {
        if (s_hasPage)
        {
            BridgeJs.Preload(string.Join(",", modules));
        }
    }

    private void EnsureDispatcher() => _dispatch ??= BridgeJs.OnDispatch(Dispatch);

    private void Dispatch(string message)
    {
        // A callback arrives outside the framework's event handlers: batch its signal writes.
        BzJsonValue msg;
        try
        {
            msg = BzJsonValue.Parse(message);
        }
        catch (FormatException)
        {
            return;
        }

        if (msg["result"].Kind == BzJsonKind.Number)
        {
            var resultId = msg["result"].AsInt();
            if (_results.TryGetValue(resultId, out var source))
            {
                _results.Remove(resultId);
                // The awaiting code continues here, synchronously: batch what it writes.
                Scheduler.Batch(() => source.TrySetResult(msg["value"]));
            }

            return;
        }

        var id = msg["id"].AsInt();
        if (!_callbacks.TryGetValue(id, out var target))
        {
            return;   // released: a script reporting after its component went away
        }

        var call = msg["call"].AsInt();
        if (target is IBzAsyncCallbacks awaited)
        {
            Task<string?>? task = null;
            Scheduler.Batch(() => task = awaited.OnScriptCallAsync(msg["method"].AsString() ?? "", msg["args"]));
            if (task!.IsCompleted)
            {
                Answer(call, task);
                return;
            }

            // The script's promise waits past this dispatch; the answer comes when the task does.
            BridgeJs.Defer(call);
            _ = AnswerLater(call, task);
            return;
        }

        string? result = null;
        Scheduler.Batch(() => result = target.OnScriptCall(msg["method"].AsString() ?? "", msg["args"]));
        if (result is not null)
        {
            BridgeJs.Resolve(call, result);
        }
    }

    private static async Task AnswerLater(int call, Task<string?> task)
    {
        try
        {
            await task;
        }
        catch
        {
            // Answered below: a failed callback resolves with no value, so the script never waits forever.
        }

        Answer(call, task);
    }

    private static void Answer(int call, Task<string?> task)
    {
        if (task.Status == TaskStatus.RanToCompletion)
        {
            BridgeJs.Resolve(call, task.Result);
            return;
        }

        BridgeJs.Resolve(call, null);
        if (task.Exception is { } failure)
        {
            Console.Error.WriteLine("BlaizioNw: a script callback failed. " + failure.GetBaseException());
        }
    }

    private sealed class Handle(BrowserScripts owner, int id, int[] callbackIds) : IBzScriptHandle, IBzScriptHandleResults
    {
        private bool _disposed;

        public void Invoke(string method, BzArgs? args = null)
        {
            if (_disposed)
            {
                return;
            }

            args ??= new BzArgs();
            using var els = new ElementHandles(args.Elements);
            BridgeJs.Invoke(id, method, args.ToJson(), els.E0, els.E1, els.E2);
        }

        public Task<BzJsonValue> InvokeAsync(string method, BzArgs? args = null)
        {
            if (_disposed)
            {
                return Task.FromResult(BzJsonValue.Null);
            }

            args ??= new BzArgs();
            var (result, task) = owner.Expect();
            using var els = new ElementHandles(args.Elements);
            BridgeJs.InvokeAsync(id, method, args.ToJson(), els.E0, els.E1, els.E2, result);
            return task;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            BridgeJs.Dispose(id);
            foreach (var c in callbackIds)
            {
                owner._callbacks.Remove(c);
            }
        }
    }

    private readonly struct ElementHandles : IDisposable
    {
        public readonly JSObject? E0;
        public readonly JSObject? E1;
        public readonly JSObject? E2;

        public ElementHandles(IReadOnlyList<Element> elements)
        {
            if (elements.Count > 3)
            {
                // More than fit beside the call: staged one by one, and the call passes none.
                foreach (var element in elements)
                {
                    using var staged = BrowserDom.GetHandle(element);
                    BridgeJs.StageElement(staged);
                }

                E0 = E1 = E2 = null;
                return;
            }

            E0 = elements.Count > 0 ? BrowserDom.GetHandle(elements[0]) : null;
            E1 = elements.Count > 1 ? BrowserDom.GetHandle(elements[1]) : null;
            E2 = elements.Count > 2 ? BrowserDom.GetHandle(elements[2]) : null;
        }

        public void Dispose()
        {
            E0?.Dispose();
            E1?.Dispose();
            E2?.Dispose();
        }
    }
}

/// <summary>Registration.</summary>
public static class BlaizioServices
{
    /// <summary>Registers <see cref="IBzScripts"/> for the browser. Call where the app builds its services.</summary>
    public static Services AddBlaizio(this Services services) =>
        services.Add<IBzScripts>(new BrowserScripts());
}
