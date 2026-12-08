using System.Runtime.InteropServices.JavaScript;
using BlaizioNw.Browser;
using BlaizioNw.Grid.Browser;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace Gallery;

public static partial class Program
{
    public static void Main()
    {
    }

    [JSExport("start")]
    public static void Start() =>
        BrowserApp.Start(new App(), new Services().AddBlaizio().AddBlaizioGrid(), "#app");
}
