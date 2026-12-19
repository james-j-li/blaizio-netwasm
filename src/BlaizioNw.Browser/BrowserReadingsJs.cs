using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Browser;

/// <summary>
/// Fills in <see cref="BrowserReadings"/> when this assembly loads. Read through bridge.mjs, which
/// answers false and no cookies where there is no page (prerendering in Node).
/// </summary>
internal static class BrowserReadingsJs
{
    [JSImport("matchesMedia", "blaizio.bridge")]
    private static extern bool MatchesMedia(string query);

    [JSImport("cookies", "blaizio.bridge")]
    private static extern string Cookies();

#pragma warning disable CA2255 // A library hooks itself up here on purpose: the Base layer cannot reference the browser.
    [ModuleInitializer]
    internal static void Register()
    {
        BrowserReadings.MatchMedia = MatchMedia;
        BrowserReadings.Cookie = Cookie;
    }
#pragma warning restore CA2255

    private static bool MatchMedia(string query) => MatchesMedia(query);

    private static string? Cookie(string name)
    {
        var cookies = Cookies();
        foreach (var part in cookies.Split(';'))
        {
            var eq = part.IndexOf('=', StringComparison.Ordinal);
            if (eq > 0 && part[..eq].Trim() == name)
            {
                return Uri.UnescapeDataString(part[(eq + 1)..].Trim());
            }
        }

        return null;
    }
}
