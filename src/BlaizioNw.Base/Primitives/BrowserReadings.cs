using System;
using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// Synchronous readings of the page that a component needs while it builds, for its first paint:
/// a script result (<see cref="BzScriptResults.CallAsync"/>) arrives after that paint, which for
/// the sidebar would show it open and then snap it shut. BlaizioNw.Browser fills these in when it
/// loads; elsewhere (tests, prerender, a server) they are <see langword="null"/> and a component
/// falls back to its default.
/// </summary>
/// <remarks>
/// Set outside a server render, a reading is the app's (the browser sets it once, when it loads).
/// Set during a server render, it is that render's only (a <see cref="RenderLocal{T}"/>), so a server
/// can answer from each request (its cookies, say) without one request seeing another's.
/// </remarks>
public static class BrowserReadings
{
    private static Func<string, bool>? s_matchMedia;
    private static Func<string, string?>? s_cookie;

    private static readonly RenderLocal<Readings> Local = new(() => new Readings { MatchMedia = s_matchMedia, Cookie = s_cookie });

    /// <summary>Whether a media query matches now (<c>matchMedia(query).matches</c>).</summary>
    public static Func<string, bool>? MatchMedia
    {
        get => Local.Value.MatchMedia;
        set
        {
            if (!HydrationData.IsServerRendering)
            {
                s_matchMedia = value;
            }

            Local.Value.MatchMedia = value;
        }
    }

    /// <summary>A cookie's value, or <see langword="null"/> when it is not set.</summary>
    public static Func<string, string?>? Cookie
    {
        get => Local.Value.Cookie;
        set
        {
            if (!HydrationData.IsServerRendering)
            {
                s_cookie = value;
            }

            Local.Value.Cookie = value;
        }
    }

    private sealed class Readings
    {
        public Func<string, bool>? MatchMedia;
        public Func<string, string?>? Cookie;
    }
}
