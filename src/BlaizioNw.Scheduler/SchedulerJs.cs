using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler.mjs.</summary>
internal static partial class SchedulerJs
{
    private const string Module = "bz-scheduler";

    /// <summary>Lifts the sheet around <paramref name="marker"/> over the on-screen keyboard, and makes Back call <paramref name="onBack"/>.</summary>
    [JSImport("sheetAttach", Module)]
    public static partial void SheetAttach(JSObject marker, Action onBack);

    /// <summary>The sheet around <paramref name="marker"/> closed.</summary>
    [JSImport("sheetDetach", Module)]
    public static partial void SheetDetach(JSObject marker);
}
