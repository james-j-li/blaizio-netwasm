using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Browser;

/// <summary>Fills in <see cref="BrowserReadings"/> when this assembly loads.</summary>
internal static partial class BrowserReadingsJs
{
    [JSImport("globalThis.matchMedia")]
    private static partial JSObject MatchMediaJs(string query);

#pragma warning disable CA2255 // A library hooks itself up here on purpose: the Base layer cannot reference the browser.
    [ModuleInitializer]
    internal static void Register()
    {
        BrowserReadings.MatchMedia = MatchMedia;
        BrowserReadings.Cookie = Cookie;
    }
#pragma warning restore CA2255

    private static bool MatchMedia(string query)
    {
        using var list = MatchMediaJs(query);
        return list.GetPropertyAsBoolean("matches");
    }

    private static string? Cookie(string name)
    {
        using var document = JSHost.GlobalThis.GetPropertyAsJSObject("document");
        var cookies = document?.GetPropertyAsString("cookie") ?? "";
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
