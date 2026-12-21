using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;

namespace BlaizioNw.Browser;

/// <summary>
/// The imports of bridge.mjs. Up to three elements travel beside the JSON arguments; a call with
/// more stages each one first (<see cref="StageElement"/>) and passes none.
/// </summary>
internal static class BridgeJs
{
    private const string Module = "blaizio.bridge";

    [JSImport("hasPage", Module)]
    public static extern bool HasPage();

    [JSImport("onDispatch", Module)]
    public static extern JSSubscription OnDispatch(Action<string> handler);

    [JSImport("defer", Module)]
    public static extern void Defer(int call);

    [JSImport("resolve", Module)]
    public static extern void Resolve(int call, string? json);

    [JSImport("create", Module)]
    public static extern int Create(string module, string function, string json, JSObject? e0, JSObject? e1, JSObject? e2);

    [JSImport("invoke", Module)]
    public static extern void Invoke(int id, string method, string json, JSObject? e0, JSObject? e1, JSObject? e2);

    [JSImport("dispose", Module)]
    public static extern void Dispose(int id);

    [JSImport("call", Module)]
    public static extern void Call(string module, string function, string json, JSObject? e0, JSObject? e1, JSObject? e2);

    [JSImport("invokeAsync", Module)]
    public static extern void InvokeAsync(int id, string method, string json, JSObject? e0, JSObject? e1, JSObject? e2, int result);

    [JSImport("callAsync", Module)]
    public static extern void CallAsync(string module, string function, string json, JSObject? e0, JSObject? e1, JSObject? e2, int result);

    [JSImport("stageElement", Module)]
    public static extern void StageElement(JSObject element);

    [JSImport("preload", Module)]
    public static extern void Preload(string names);
}
