namespace BlaizioNw.Ui;

/// <summary>
/// The glyphs the styled components draw with, as upstream's <c>BzGlyphs</c>: one place to swap a
/// glyph app-wide. The bodies are Tabler Icons (MIT, https://tabler.io/icons), outline, copied from
/// Blaizio.Icons.Tabler; only the ones the components use are here.
/// </summary>
public static partial class BzGlyphs
{
    public static Icon Check { get; set; } = new("""<path d="M5 12l5 5l10 -10" />""", IconKind.Outline);

    public static Icon X { get; set; } = new("""<path d="M18 6l-12 12" /><path d="M6 6l12 12" />""", IconKind.Outline);

    public static Icon ChevronDown { get; set; } = new("""<path d="M6 9l6 6l6 -6" />""", IconKind.Outline);

    public static Icon ChevronUp { get; set; } = new("""<path d="M6 15l6 -6l6 6" />""", IconKind.Outline);

    public static Icon ChevronLeft { get; set; } = new("""<path d="M15 6l-6 6l6 6" />""", IconKind.Outline);

    public static Icon ChevronRight { get; set; } = new("""<path d="M9 6l6 6l-6 6" />""", IconKind.Outline);

    public static Icon Selector { get; set; } = new("""<path d="M8 9l4 -4l4 4" /><path d="M16 15l-4 4l-4 -4" />""", IconKind.Outline);

    public static Icon Minus { get; set; } = new("""<path d="M5 12l14 0" />""", IconKind.Outline);

    public static Icon Plus { get; set; } = new("""<path d="M12 5l0 14" /><path d="M5 12l14 0" />""", IconKind.Outline);

    public static Icon Circle { get; set; } = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0" />""", IconKind.Outline);

    public static Icon CircleCheck { get; set; } = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0" /><path d="M9 12l2 2l4 -4" />""", IconKind.Outline);

    public static Icon InfoCircle { get; set; } = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0" /><path d="M12 9h.01" /><path d="M11 12h1v4h1" />""", IconKind.Outline);

    public static Icon AlertCircle { get; set; } = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0" /><path d="M12 8v4" /><path d="M12 16h.01" />""", IconKind.Outline);

    public static Icon AlertTriangle { get; set; } = new("""<path d="M12 9v4" /><path d="M10.363 3.591l-8.106 13.534a1.914 1.914 0 0 0 1.636 2.871h16.214a1.914 1.914 0 0 0 1.636 -2.87l-8.106 -13.536a1.914 1.914 0 0 0 -3.274 0" /><path d="M12 16h.01" />""", IconKind.Outline);

    public static Icon Loader2 { get; set; } = new("""<path d="M12 3a9 9 0 1 0 9 9" />""", IconKind.Outline);

    public static Icon DotsVertical { get; set; } = new("""<path d="M11 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M11 19a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M11 5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" />""", IconKind.Outline);

    public static Icon Dots { get; set; } = new("""<path d="M4 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M11 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M18 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" />""", IconKind.Outline);

    public static Icon Search { get; set; } = new("""<path d="M3 10a7 7 0 1 0 14 0a7 7 0 1 0 -14 0" /><path d="M21 21l-6 -6" />""", IconKind.Outline);

    public static Icon GripVertical { get; set; } = new("""<path d="M8 5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M8 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M8 19a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M14 5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M14 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M14 19a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" />""", IconKind.Outline);

    public static Icon Menu2 { get; set; } = new("""<path d="M4 6l16 0" /><path d="M4 12l16 0" /><path d="M4 18l16 0" />""", IconKind.Outline);

    public static Icon Copy { get; set; } = new("""<path d="M7 9.667a2.667 2.667 0 0 1 2.667 -2.667h8.666a2.667 2.667 0 0 1 2.667 2.667v8.666a2.667 2.667 0 0 1 -2.667 2.667h-8.666a2.667 2.667 0 0 1 -2.667 -2.667l0 -8.666" /><path d="M4.012 16.737a2.005 2.005 0 0 1 -1.012 -1.737v-10c0 -1.1 .9 -2 2 -2h10c.75 0 1.158 .385 1.5 1" />""", IconKind.Outline);

    public static Icon LayoutSidebar { get; set; } = new("""<path d="M4 6a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2l0 -12" /><path d="M9 4l0 16" />""", IconKind.Outline);

    public static Icon Sun { get; set; } = new("""<path d="M8 12a4 4 0 1 0 8 0a4 4 0 1 0 -8 0" /><path d="M3 12h1m8 -9v1m8 8h1m-9 8v1m-6.4 -15.4l.7 .7m12.1 -.7l-.7 .7m0 11.4l.7 .7m-12.1 -.7l-.7 .7" />""", IconKind.Outline);

    public static Icon Moon { get; set; } = new("""<path d="M12 3c.132 0 .263 0 .393 0a7.5 7.5 0 0 0 7.92 12.446a9 9 0 1 1 -8.313 -12.454l0 .008" />""", IconKind.Outline);

    public static Icon DeviceDesktop { get; set; } = new("""<path d="M3 5a1 1 0 0 1 1 -1h16a1 1 0 0 1 1 1v10a1 1 0 0 1 -1 1h-16a1 1 0 0 1 -1 -1v-10" /><path d="M7 20h10" /><path d="M9 16v4" /><path d="M15 16v4" />""", IconKind.Outline);

    public static Icon RotateClockwise { get; set; } = new("""<path d="M4.05 11a8 8 0 1 1 .5 4m-.5 5v-5h5" />""", IconKind.Outline);
}
