namespace BlaizioNw.Ui;

// The glyphs the AI building blocks (BzChat, BzPromptInput, BzToolCall, BzApproval, BzChatView) draw with. Tabler Icons (MIT,
// https://tabler.io/icons), like the rest of BzGlyphs; Stop is the filled player-stop.
public static partial class BzGlyphs
{
    public static Icon Paperclip { get; set; } = new("""<path d="M15 7l-6.5 6.5a1.5 1.5 0 0 0 3 3l6.5 -6.5a3 3 0 0 0 -6 -6l-6.5 6.5a4.5 4.5 0 0 0 9 9l6.5 -6.5" />""", IconKind.Outline);

    public static Icon Stop { get; set; } = new("""<path d="M17 4h-10a3 3 0 0 0 -3 3v10a3 3 0 0 0 3 3h10a3 3 0 0 0 3 -3v-10a3 3 0 0 0 -3 -3z" />""", IconKind.Filled);

    public static Icon Refresh { get; set; } = new("""<path d="M20 11a8.1 8.1 0 0 0 -15.5 -2m-.5 -4v4h4" /><path d="M4 13a8.1 8.1 0 0 0 15.5 2m.5 4v-4h-4" />""", IconKind.Outline);

    public static Icon Sparkles { get; set; } = new("""<path d="M16 18a2 2 0 0 1 2 2a2 2 0 0 1 2 -2a2 2 0 0 1 -2 -2a2 2 0 0 1 -2 2zm0 -12a2 2 0 0 1 2 2a2 2 0 0 1 2 -2a2 2 0 0 1 -2 -2a2 2 0 0 1 -2 2zm-7 12a6 6 0 0 1 6 -6a6 6 0 0 1 -6 -6a6 6 0 0 1 -6 6a6 6 0 0 1 6 6z" />""", IconKind.Outline);

    /// <summary>A tool call (Tabler "tool").</summary>
    public static Icon Tool { get; set; } = new("""<path d="M7 10h3v-3l-3.5 -3.5a6 6 0 0 1 8 8l6 6a2 2 0 0 1 -3 3l-6 -6a6 6 0 0 1 -8 -8l3.5 3.5" />""", IconKind.Outline);

    /// <summary>A question that needs the person's go-ahead (Tabler "shield").</summary>
    public static Icon Shield { get; set; } = new("""<path d="M12 3a12 12 0 0 0 8.5 3a12 12 0 0 1 -8.5 15a12 12 0 0 1 -8.5 -15a12 12 0 0 0 8.5 -3" />""", IconKind.Outline);

    /// <summary>Opens something larger (Tabler "arrows-diagonal").</summary>
    public static Icon Expand { get; set; } = new("""<path d="M16 4l4 0l0 4" /><path d="M14 10l6 -6" /><path d="M8 20l-4 0l0 -4" /><path d="M4 20l6 -6" />""", IconKind.Outline);

    public static Icon File { get; set; } = new("""<path d="M14 3v4a1 1 0 0 0 1 1h4" /><path d="M17 21h-10a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2h7l5 5v11a2 2 0 0 1 -2 2" />""", IconKind.Outline);
}
