namespace BlaizioNw.Ui;

// The glyphs the rich text editor's toolbar and the release notes draw with. Tabler Icons (MIT,
// https://tabler.io/icons), like the rest of BzGlyphs.
public static partial class BzGlyphs
{
    public static Icon Bold { get; set; } = new("""<path d="M7 5h6a3.5 3.5 0 0 1 0 7h-6z" /><path d="M13 12h1a3.5 3.5 0 0 1 0 7h-7v-7" />""", IconKind.Outline);

    public static Icon Italic { get; set; } = new("""<path d="M11 5l6 0" /><path d="M7 19l6 0" /><path d="M14 5l-4 14" />""", IconKind.Outline);

    public static Icon Strikethrough { get; set; } = new("""<path d="M5 12l14 0" /><path d="M16 6.5a4 2 0 0 0 -4 -1.5h-1a3.5 3.5 0 0 0 0 7h2a3.5 3.5 0 0 1 0 7h-1.5a4 2 0 0 1 -4 -1.5" />""", IconKind.Outline);

    public static Icon Code { get; set; } = new("""<path d="M7 8l-4 4l4 4" /><path d="M17 8l4 4l-4 4" /><path d="M14 4l-4 16" />""", IconKind.Outline);

    public static Icon Link { get; set; } = new("""<path d="M9 15l6 -6" /><path d="M11 6l.463 -.536a5 5 0 0 1 7.071 7.072l-.534 .464" /><path d="M13 18l-.397 .534a5.068 5.068 0 0 1 -7.127 0a4.972 4.972 0 0 1 0 -7.071l.524 -.463" />""", IconKind.Outline);

    public static Icon List { get; set; } = new("""<path d="M9 6l11 0" /><path d="M9 12l11 0" /><path d="M9 18l11 0" /><path d="M5 6l0 .01" /><path d="M5 12l0 .01" /><path d="M5 18l0 .01" />""", IconKind.Outline);

    public static Icon ListNumbers { get; set; } = new("""<path d="M11 6h9" /><path d="M11 12h9" /><path d="M12 18h8" /><path d="M4 16a2 2 0 1 1 4 0c0 .591 -.5 1 -1 1.5l-3 2.5h4" /><path d="M6 10v-6l-2 2" />""", IconKind.Outline);

    public static Icon ListCheck { get; set; } = new("""<path d="M3.5 5.5l1.5 1.5l2.5 -2.5" /><path d="M3.5 11.5l1.5 1.5l2.5 -2.5" /><path d="M3.5 17.5l1.5 1.5l2.5 -2.5" /><path d="M11 6l9 0" /><path d="M11 12l9 0" /><path d="M11 18l9 0" />""", IconKind.Outline);

    public static Icon Blockquote { get; set; } = new("""<path d="M6 15h15" /><path d="M21 19h-15" /><path d="M15 11h6" /><path d="M21 7h-6" /><path d="M9 9h1a1 1 0 1 1 -1 1v-2.5a2 2 0 0 1 2 -2" /><path d="M3 9h1a1 1 0 1 1 -1 1v-2.5a2 2 0 0 1 2 -2" />""", IconKind.Outline);

    /// <summary>A code block (Tabler "source-code").</summary>
    public static Icon SourceCode { get; set; } = new("""<path d="M14.5 4h2.5a3 3 0 0 1 3 3v10a3 3 0 0 1 -3 3h-10a3 3 0 0 1 -3 -3v-5" /><path d="M6 5l-2 2l2 2" /><path d="M10 9l2 -2l-2 -2" />""", IconKind.Outline);

    public static Icon TableIcon { get; set; } = new("""<path d="M3 5a2 2 0 0 1 2 -2h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14z" /><path d="M3 10h18" /><path d="M10 3v18" />""", IconKind.Outline);

    /// <summary>A horizontal rule (Tabler "separator").</summary>
    public static Icon Separator { get; set; } = new("""<path d="M3 12l0 .01" /><path d="M7 12l10 0" /><path d="M21 12l0 .01" />""", IconKind.Outline);

    /// <summary>Undo (Tabler "arrow-back-up").</summary>
    public static Icon Undo { get; set; } = new("""<path d="M9 14l-4 -4l4 -4" /><path d="M5 10h11a4 4 0 1 1 0 8h-1" />""", IconKind.Outline);

    /// <summary>Redo (Tabler "arrow-forward-up").</summary>
    public static Icon Redo { get; set; } = new("""<path d="M15 14l4 -4l-4 -4" /><path d="M19 10h-11a4 4 0 1 0 0 8h1" />""", IconKind.Outline);

    /// <summary>What's new (Tabler "gift").</summary>
    public static Icon Gift { get; set; } = new("""<path d="M3 9a1 1 0 0 1 1 -1h16a1 1 0 0 1 1 1v2a1 1 0 0 1 -1 1h-16a1 1 0 0 1 -1 -1z" /><path d="M12 8l0 13" /><path d="M19 12v7a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2v-7" /><path d="M7.5 8a2.5 2.5 0 0 1 0 -5a4.8 8 0 0 1 4.5 5a4.8 8 0 0 1 4.5 -5a2.5 2.5 0 0 1 0 5" />""", IconKind.Outline);
}
