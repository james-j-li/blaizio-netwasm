using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler-assistant.mjs.</summary>
internal static partial class AssistantPanelJs
{
    private const string Module = "bz-scheduler-assistant";

    /// <summary>Calls <paramref name="send"/> with "toggle" on Ctrl+/ (⌘/ on a Mac), until <see cref="Unbind"/>.</summary>
    [JSImport("bind", Module)]
    public static partial void Bind(string key, Action<string> send);

    [JSImport("unbind", Module)]
    public static partial void Unbind(string key);

    /// <summary>The panel's width kept under <paramref name="storageKey"/>, or 0.</summary>
    [JSImport("storedWidth", Module)]
    public static partial double StoredWidth(string storageKey);

    /// <summary>Makes <paramref name="handle"/> resize the panel (a drag or the arrow keys), sending "width:NNN" when it is let go.</summary>
    [JSImport("resizer", Module)]
    public static partial void Resizer(JSObject handle, string storageKey, double min, double max, Action<string> send);

    [JSImport("reveal", Module)]
    public static partial void Reveal(JSObject element);
}
