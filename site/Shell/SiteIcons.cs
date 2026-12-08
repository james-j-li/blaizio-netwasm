using BlaizioNw.Ui;

namespace Site;

/// <summary>Glyphs only the website draws (Tabler Icons, MIT, outline), beside the library's BzGlyphs.</summary>
internal static class SiteIcons
{
    /// <summary>The BlaizioNw cat (after the maintainer's cat): white on the tile it sits on, its eyes, nose and mouth
    /// in the theme's primary, so it follows the preset and dark mode. Same drawing as wwwroot/favicon.svg.</summary>
    public static readonly Icon Cat = new("""<path fill="#fff" d="M11.5 30 L13.2 15 Q13.6 12.6 15.8 13.6 L25.5 21.5 Z" /><path fill="#fff" d="M52.5 30 L50.8 15 Q50.4 12.6 48.2 13.6 L38.5 21.5 Z" /><path fill="#fff" d="M53.1 31.4 Q55.5 34.3 54 37.6 Q55.5 41 52.3 43.6 Q52.8 47.5 48.4 48.8 Q47.6 52.9 42.6 52.7 Q40.3 56.5 35.7 54.7 Q32 57.8 28.3 54.7 Q23.7 56.5 21.4 52.7 Q16.4 52.9 15.6 48.8 Q11.2 47.5 11.7 43.6 Q8.5 41 10 37.6 Q8.5 34.3 10.9 31.4 A22 18.9 0 0 1 53.1 31.4 Z" /><path style="fill:var(--primary)" d="M19.6 33 Q24 32.1 28.4 34 Q24 37.5 19.6 33 Z M35.6 34 Q40 32.1 44.4 33 Q40 37.5 35.6 34 Z M29.4 39.4 Q32 38.4 34.6 39.4 Q34.4 41.4 32 42.6 Q29.6 41.4 29.4 39.4 Z" /><path fill="none" style="stroke:var(--primary)" stroke-width="1.6" d="M32 42.6 V44 M28.8 45.4 Q30.8 46.4 32 44 Q33.2 46.4 35.2 45.4" />""", IconKind.Filled, "0 0 64 64");

    public static readonly Icon Github = new("""<path d="M9 19c-4.3 1.4 -4.3 -2.5 -6 -3m12 5v-3.5c0 -1 .1 -1.4 -.5 -2c2.8 -.3 5.5 -1.4 5.5 -6a4.6 4.6 0 0 0 -1.3 -3.2a4.2 4.2 0 0 0 -.1 -3.2s-1.1 -.3 -3.5 1.3a12.3 12.3 0 0 0 -6.2 0c-2.4 -1.6 -3.5 -1.3 -3.5 -1.3a4.2 4.2 0 0 0 -.1 3.2a4.6 4.6 0 0 0 -1.3 3.2c0 4.6 2.7 5.7 5.5 6c-.6 .6 -.6 1.2 -.5 2v3.5" />""", IconKind.Outline);

    public static readonly Icon Keyboard = new("""<path d="M2 8a2 2 0 0 1 2 -2h16a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2l0 -8" /><path d="M6 10l0 .01" /><path d="M10 10l0 .01" /><path d="M14 10l0 .01" /><path d="M18 10l0 .01" /><path d="M6 14l0 .01" /><path d="M18 14l0 .01" /><path d="M10 14l4 .01" />""", IconKind.Outline);

    public static readonly Icon Layers = new("""<path d="M12 4l-8 4l8 4l8 -4l-8 -4" /><path d="M4 12l8 4l8 -4" /><path d="M4 16l8 4l8 -4" />""", IconKind.Outline);

    public static readonly Icon Code = new("""<path d="M7 8l-4 4l4 4" /><path d="M17 8l4 4l-4 4" /><path d="M14 4l-4 16" />""", IconKind.Outline);

    public static readonly Icon Bolt = new("""<path d="M13 3l0 7l6 0l-8 11l0 -7l-6 0l8 -11" />""", IconKind.Outline);

    public static readonly Icon ArrowUpRight = new("""<path d="M17 7l-10 10" /><path d="M8 7l9 0l0 9" />""", IconKind.Outline);
}
