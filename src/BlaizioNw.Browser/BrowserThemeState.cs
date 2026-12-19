using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace BlaizioNw.Browser;

/// <summary>
/// The first reading of the theme for <see cref="ThemeService"/>: the stored preference and the
/// <c>dark</c> class on <c>&lt;html&gt;</c> (what Blaizio's boot script and ts/theme.ts maintain).
/// Hooked up when this assembly loads, so no registration is needed. <see cref="ThemeService"/>
/// reads it on mount only, so the first render (prerendered or server-rendered, then hydrated) never
/// depends on it. Read through bridge.mjs, which answers null where there is no page (prerendering in
/// Node): a raw import of <c>document.documentElement</c> cannot even be bound there.
/// </summary>
internal static class BrowserThemeState
{
    [JSImport("themeState", "blaizio.bridge")]
    private static extern string? ThemeState();

#pragma warning disable CA2255 // A library hooks itself up here on purpose: the Base layer cannot reference the browser.
    [ModuleInitializer]
    internal static void Register() => ThemeService.BrowserState = Read;
#pragma warning restore CA2255

    private static string[]? Read() => ThemeState()?.Split(',') is { Length: 2 } state ? state : null;
}
