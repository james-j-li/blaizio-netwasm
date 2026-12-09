namespace BlaizioNw.Ui;

// The glyphs the mail components (BzMailbox, BzMailList, BzMailThread, BzMailComposer) draw with.
// Tabler Icons (MIT, https://tabler.io/icons), like the rest of BzGlyphs; StarFilled is the filled star.
public static partial class BzGlyphs
{
    public static Icon Inbox { get; set; } = new("""<path d="M4 6a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-12z" /><path d="M4 13h3l3 3h4l3 -3h3" />""", IconKind.Outline);

    public static Icon Send { get; set; } = new("""<path d="M10 14l11 -11" /><path d="M21 3l-6.5 18a.55 .55 0 0 1 -1 0l-3.5 -7l-7 -3.5a.55 .55 0 0 1 0 -1l18 -6.5" />""", IconKind.Outline);

    public static Icon Star { get; set; } = new("""<path d="M12 17.75l-6.172 3.245l1.179 -6.873l-5 -4.867l6.9 -1l3.086 -6.253l3.086 6.253l6.9 1l-5 4.867l1.179 6.873z" />""", IconKind.Outline);

    public static Icon StarFilled { get; set; } = new("""<path d="M8.243 7.34l-6.38 .925l-.113 .023a1 1 0 0 0 -.44 1.684l4.622 4.499l-1.09 6.355l-.013 .11a1 1 0 0 0 1.464 .944l5.706 -3l5.693 3l.1 .046a1 1 0 0 0 1.352 -1.1l-1.091 -6.355l4.624 -4.5l.078 -.085a1 1 0 0 0 -.633 -1.62l-6.38 -.926l-2.852 -5.78a1 1 0 0 0 -1.794 0l-2.853 5.78z" />""", IconKind.Filled);

    public static Icon Archive { get; set; } = new("""<path d="M3 4m0 2a2 2 0 0 1 2 -2h14a2 2 0 0 1 2 2v0a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2z" /><path d="M5 8v10a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-10" /><path d="M10 12l4 0" />""", IconKind.Outline);

    public static Icon Trash { get; set; } = new("""<path d="M4 7l16 0" /><path d="M10 11l0 6" /><path d="M14 11l0 6" /><path d="M5 7l1 12a2 2 0 0 0 2 2h8a2 2 0 0 0 2 -2l1 -12" /><path d="M9 7v-3a1 1 0 0 1 1 -1h4a1 1 0 0 1 1 1v3" />""", IconKind.Outline);

    public static Icon Tag { get; set; } = new("""<path d="M7.5 7.5m-1 0a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" /><path d="M3 6v5.172a2 2 0 0 0 .586 1.414l7.71 7.71a2.41 2.41 0 0 0 3.408 0l5.592 -5.592a2.41 2.41 0 0 0 0 -3.408l-7.71 -7.71a2 2 0 0 0 -1.414 -.586h-5.172a3 3 0 0 0 -3 3z" />""", IconKind.Outline);

    public static Icon Reply { get; set; } = new("""<path d="M9 14l-4 -4l4 -4" /><path d="M5 10h11a4 4 0 1 1 0 8h-1" />""", IconKind.Outline);

    public static Icon ReplyAll { get; set; } = new("""<path d="M7 14l-4 -4l4 -4" /><path d="M11 14l-4 -4l4 -4" /><path d="M7 10h7a4 4 0 1 1 0 8h-1" />""", IconKind.Outline);

    public static Icon Forward { get; set; } = new("""<path d="M15 14l4 -4l-4 -4" /><path d="M19 10h-11a4 4 0 1 0 0 8h1" />""", IconKind.Outline);

    public static Icon Pencil { get; set; } = new("""<path d="M4 20h4l10.5 -10.5a2.828 2.828 0 1 0 -4 -4l-10.5 10.5v4" /><path d="M13.5 6.5l4 4" />""", IconKind.Outline);

    public static Icon Mail { get; set; } = new("""<path d="M3 7a2 2 0 0 1 2 -2h14a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-10z" /><path d="M3 7l9 6l9 -6" />""", IconKind.Outline);

    public static Icon MailOpened { get; set; } = new("""<path d="M3 9l9 6l9 -6l-9 -6l-9 6" /><path d="M21 9v10a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-10" /><path d="M3 19l6 -6" /><path d="M15 13l6 6" />""", IconKind.Outline);
}
