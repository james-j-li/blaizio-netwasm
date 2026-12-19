using System.Runtime.InteropServices.JavaScript;
using BlaizioNw.Browser;
using BlaizioNw.Grid.Browser;
using BlaizioNw.Plot.Browser;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace Site;

public static partial class Program
{
    public static void Main()
    {
    }

    /// <summary>
    /// True while the app builds its first screen: the page it opens on, which the publish prerendered and the
    /// app now adopts (hydration). What a page defers to after the first paint on a later visit (the
    /// dashboard's timeline) is built at once then, as the prerendered page already shows it.
    /// </summary>
    internal static bool Starting { get; private set; }

    [JSExport("start")]
    public static void Start()
    {
        Starting = true;
        try
        {
            BrowserApp.Start(new App(), new Services().AddBlaizio().AddBlaizioPlot().AddBlaizioGrid(), "#app");
        }
        finally
        {
            Starting = false;
        }
    }
}
