using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler-zones.mjs.</summary>
internal static partial class ZonesPickerJs
{
    private const string Module = "bz-scheduler-zones";

    /// <summary>Every zone the browser knows, one per line.</summary>
    [JSImport("allZones", Module)]
    public static partial string AllZones();

    /// <summary>The zone's offset from UTC now, in minutes.</summary>
    [JSImport("offsetNow", Module)]
    public static partial double OffsetNow(string zone);
}
