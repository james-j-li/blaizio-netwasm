using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-my-schedule.mjs.</summary>
internal static partial class MyShellJs
{
    private const string Module = "bz-my-schedule";

    /// <summary>Pull to refresh (sends "refresh") and the room above the keyboard, on the shell around <paramref name="marker"/>.</summary>
    [JSImport("attach", Module)]
    public static partial void Attach(JSObject marker, string key, Action<string> send);

    [JSImport("detach", Module)]
    public static partial void Detach(string key);

    /// <summary>Saves <paramref name="text"/> as a file.</summary>
    [JSImport("download", Module)]
    public static partial void Download(string name, string type, string text);

    /// <summary>Focuses the first match of <paramref name="selector"/> in the shell around <paramref name="marker"/>.</summary>
    [JSImport("focusIn", Module)]
    public static partial void FocusIn(JSObject marker, string selector);
}
