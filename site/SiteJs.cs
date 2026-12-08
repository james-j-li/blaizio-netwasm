using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;

namespace Site;

/// <summary>The [JSImport] declarations for site.interop.mjs.</summary>
internal static partial class SiteJs
{
    private const string Module = "site.interop";

    [JSImport("fetchText", Module)]
    public static partial Task<string> FetchText(string path);

    [JSImport("setTitle", Module)]
    public static partial void SetTitle(string title);

    [JSImport("mark", Module)]
    public static partial void Mark(string name);

    [JSImport("query", Module)]
    public static partial string Query(string name);

    [JSImport("benchHooks", Module)]
    public static partial JSSubscription BenchHooks(Action<string> filter);
}
