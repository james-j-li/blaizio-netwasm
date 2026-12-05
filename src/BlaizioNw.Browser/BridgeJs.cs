using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;

namespace BlaizioNw.Browser;

/// <summary>The imports of bridge.mjs. Up to three elements travel beside the JSON arguments.</summary>
internal static class BridgeJs
{
    private const string Module = "blaizio.bridge";

    [JSImport("onDispatch", Module)]
    public static extern JSSubscription OnDispatch(Action<string> handler);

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

    [JSImport("preload", Module)]
    public static extern void Preload(string names);
}
