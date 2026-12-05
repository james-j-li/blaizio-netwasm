using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Browser;

/// <summary>Fills in <see cref="BzEyeDropper"/> when this assembly loads (eyeDropper.mjs).</summary>
internal static partial class EyeDropperJs
{
    private const string Module = "blaizio.eyedropper";

    [JSImport("supported", Module)]
    private static partial bool SupportedJs();

    [JSImport("open", Module)]
    private static partial Task<string?> OpenJs();

#pragma warning disable CA2255 // A library hooks itself up here on purpose: the Base layer cannot reference the browser.
    [ModuleInitializer]
    internal static void Register()
    {
        BzEyeDropper.IsSupported = () => SupportedJs();
        BzEyeDropper.Open = () => OpenJs();
    }
#pragma warning restore CA2255
}
