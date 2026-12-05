using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Browser;

/// <summary>
/// The first reading of the theme for <see cref="ThemeService"/>: the stored preference and the
/// <c>dark</c> class on <c>&lt;html&gt;</c> (what Blaizio's boot script and ts/theme.ts maintain).
/// Hooked up when this assembly loads, so no registration is needed.
/// </summary>
internal static partial class BrowserThemeState
{
    [JSImport("globalThis.localStorage.getItem")]
    private static partial string? GetItem(string key);

    [JSImport("globalThis.document.documentElement.classList.contains")]
    private static partial bool HasClass(string name);

#pragma warning disable CA2255 // A library hooks itself up here on purpose: the Base layer cannot reference the browser.
    [ModuleInitializer]
    internal static void Register() => ThemeService.BrowserState = Read;
#pragma warning restore CA2255

    private static string[]? Read()
    {
        string? stored;
        try
        {
            stored = GetItem("blaizio-theme");
        }
        catch (JSException)
        {
            stored = null;   // storage unavailable (privacy mode)
        }

        var theme = stored is "light" or "dark" ? stored : "system";
        return [theme, HasClass("dark") ? "dark" : "light"];
    }
}
