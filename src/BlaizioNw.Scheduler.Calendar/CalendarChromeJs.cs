using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler-calendar.mjs.</summary>
internal static partial class CalendarChromeJs
{
    private const string Module = "bz-scheduler-calendar";

    /// <summary>Keeps the calendar's own shortcuts from the window, and notes where the pointer lets go.</summary>
    [JSImport("attach", Module)]
    public static partial void Attach(JSObject root);

    /// <summary>"left,top,width,height" of where the pointer last let go in the calendar.</summary>
    [JSImport("anchor", Module)]
    public static partial string Anchor(JSObject root);

    /// <summary>The event a finger tapped again (its id, or -1), taken once: read on the root's bz-cal-edit event.</summary>
    [JSImport("takeEdit", Module)]
    public static partial int TakeEdit(JSObject root);

    /// <summary>Focuses the calendar's grid or month.</summary>
    [JSImport("focus", Module)]
    public static partial void Focus(JSObject root);
}
