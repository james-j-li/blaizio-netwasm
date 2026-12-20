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

    [JSImport("pathName", Module)]
    public static partial string PathName();

    [JSImport("mark", Module)]
    public static partial void Mark(string name);

    [JSImport("query", Module)]
    public static partial string Query(string name);

    [JSImport("focusSoon", Module)]
    public static partial void FocusSoon(string selector);

    [JSImport("centerInBox", Module)]
    public static partial void CenterInBox(string boxSelector, string itemSelector);

    [JSImport("openExternal", Module)]
    public static partial bool OpenExternal(string url);

    /// <summary>A scheduler demo's file picker: <paramref name="done"/> gets the name and the text of the file picked.</summary>
    [JSImport("pickFile", Module)]
    public static partial void PickFile(string accept, Action<string, string> done);

    /// <summary>Has the browser download <paramref name="text"/> as <paramref name="fileName"/>.</summary>
    [JSImport("download", Module)]
    public static partial void Download(string fileName, string mediaType, string text);

    [JSImport("benchHooks", Module)]
    public static partial JSSubscription BenchHooks(Action<string> filter);
}
