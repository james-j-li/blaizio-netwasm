namespace BlaizioNw.Ui;

// The data table's glyphs (Tabler outline, as the rest of BzGlyphs), in their own part so the
// shared file is left as it is.
public static partial class BzGlyphs
{
    public static Icon ArrowUp { get; set; } = new("""<path d="M12 5l0 14" /><path d="M18 11l-6 -6" /><path d="M6 11l6 -6" />""", IconKind.Outline);

    public static Icon Adjustments { get; set; } = new("""<path d="M4 10a2 2 0 1 0 4 0a2 2 0 0 0 -4 0" /><path d="M6 4v4" /><path d="M6 12v8" /><path d="M10 16a2 2 0 1 0 4 0a2 2 0 0 0 -4 0" /><path d="M12 4v10" /><path d="M12 18v2" /><path d="M16 7a2 2 0 1 0 4 0a2 2 0 0 0 -4 0" /><path d="M18 4v1" /><path d="M18 9v11" />""", IconKind.Outline);
}
