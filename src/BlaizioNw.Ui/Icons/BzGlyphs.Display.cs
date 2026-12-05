namespace BlaizioNw.Ui;

// Glyphs used by the display families (Breadcrumb, Pagination, CodeBlock, Trace, Image), Tabler
// outline bodies copied from Blaizio.Icons.Tabler.
public static partial class BzGlyphs
{
    public static Icon ChevronsLeft { get; set; } = new("""<path d="M11 7l-5 5l5 5" /><path d="M17 7l-5 5l5 5" />""", IconKind.Outline);

    public static Icon ChevronsRight { get; set; } = new("""<path d="M7 7l5 5l-5 5" /><path d="M13 7l5 5l-5 5" />""", IconKind.Outline);

    public static Icon TextWrap { get; set; } = new("""<path d="M4 6l16 0" /><path d="M4 18l5 0" /><path d="M4 12h13a3 3 0 0 1 0 6h-4l2 -2m0 4l-2 -2" />""", IconKind.Outline);

    public static Icon CircleDashed { get; set; } = new("""<path d="M8.56 3.69a9 9 0 0 0 -2.92 1.95" /><path d="M3.69 8.56a9 9 0 0 0 -.69 3.44" /><path d="M3.69 15.44a9 9 0 0 0 1.95 2.92" /><path d="M8.56 20.31a9 9 0 0 0 3.44 .69" /><path d="M15.44 20.31a9 9 0 0 0 2.92 -1.95" /><path d="M20.31 15.44a9 9 0 0 0 .69 -3.44" /><path d="M20.31 8.56a9 9 0 0 0 -1.95 -2.92" /><path d="M15.44 3.69a9 9 0 0 0 -3.44 -.69" />""", IconKind.Outline);

    public static Icon CircleX { get; set; } = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0" /><path d="M10 10l4 4m0 -4l-4 4" />""", IconKind.Outline);

    public static Icon Photo { get; set; } = new("""<path d="M15 8h.01" /><path d="M3 6a3 3 0 0 1 3 -3h12a3 3 0 0 1 3 3v12a3 3 0 0 1 -3 3h-12a3 3 0 0 1 -3 -3v-12" /><path d="M3 16l5 -5c.928 -.893 2.072 -.893 3 0l5 5" /><path d="M14 14l1 -1c.928 -.893 2.072 -.893 3 0l3 3" />""", IconKind.Outline);
}
