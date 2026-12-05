namespace BlaizioNw.Ui;

// The glyphs the "data" families (Carousel, MessageScroller, Attachment, ...) draw with. Tabler
// Icons (MIT), outline, copied from Blaizio.Icons.Tabler like the rest of BzGlyphs.
public static partial class BzGlyphs
{
    public static Icon ArrowLeft { get; set; } = new("""<path d="M5 12l14 0" /><path d="M5 12l6 6" /><path d="M5 12l6 -6" />""", IconKind.Outline);

    public static Icon ArrowRight { get; set; } = new("""<path d="M5 12l14 0" /><path d="M13 18l6 -6" /><path d="M13 6l6 6" />""", IconKind.Outline);

    public static Icon ArrowDown { get; set; } = new("""<path d="M12 5l0 14" /><path d="M18 13l-6 6" /><path d="M6 13l6 6" />""", IconKind.Outline);

    public static Icon PlayerPlay { get; set; } = new("""<path d="M7 4v16l13 -8l-13 -8" />""", IconKind.Outline);

    public static Icon PlayerPause { get; set; } = new("""<path d="M6 6a1 1 0 0 1 1 -1h2a1 1 0 0 1 1 1v12a1 1 0 0 1 -1 1h-2a1 1 0 0 1 -1 -1l0 -12" /><path d="M14 6a1 1 0 0 1 1 -1h2a1 1 0 0 1 1 1v12a1 1 0 0 1 -1 1h-2a1 1 0 0 1 -1 -1l0 -12" />""", IconKind.Outline);
}
