using System.Runtime.InteropServices.JavaScript;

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
}
