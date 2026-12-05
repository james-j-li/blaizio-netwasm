using System;

namespace BlaizioNw;

/// <summary>
/// Synchronous readings of the page that a component needs while it builds (IBzScripts cannot
/// return a value). BlaizioNw.Browser fills these in when it loads; elsewhere (tests, prerender)
/// they are <see langword="null"/> and a component falls back to its default.
/// </summary>
public static class BrowserReadings
{
    /// <summary>Whether a media query matches now (<c>matchMedia(query).matches</c>).</summary>
    public static Func<string, bool>? MatchMedia { get; set; }

    /// <summary>A cookie's value, or <see langword="null"/> when it is not set.</summary>
    public static Func<string, string?>? Cookie { get; set; }
}
