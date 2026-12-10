using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler-event-dialog.mjs.</summary>
internal static partial class EventDialogJs
{
    private const string Module = "bz-scheduler-event-dialog";

    /// <summary>Its keys (Ctrl+Enter, Escape), the focus to give back, and the room the keyboard leaves on a phone.</summary>
    [JSImport("attach", Module)]
    public static partial void Attach(JSObject root, Action save, Action escape);

    /// <summary>Stops following; with <paramref name="restore"/>, gives the focus back.</summary>
    [JSImport("detach", Module)]
    public static partial void Detach(JSObject root, bool restore);

    /// <summary>Focuses a field by its data-ed-field name.</summary>
    [JSImport("focusField", Module)]
    public static partial bool FocusField(JSObject root, string name);

    /// <summary>Focuses the first element matching a selector.</summary>
    [JSImport("focusSelector", Module)]
    public static partial void FocusSelector(JSObject root, string selector);

    /// <summary>Scrolls the section shown to its top.</summary>
    [JSImport("focusSection", Module)]
    public static partial void FocusSection(JSObject root);
}
