using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Scheduler;

/// <summary>The [JSImport] declarations for bz-scheduler-data.mjs.</summary>
internal static partial class DataJs
{
    private const string Module = "bz-scheduler-data";

    /// <summary>The browser's file picker: <paramref name="done"/> gets the name and the text of the file picked.</summary>
    [JSImport("pickFile", Module)]
    public static partial void PickFile(string accept, Action<string, string> done);
}
