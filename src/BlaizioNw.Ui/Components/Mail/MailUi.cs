// New here (not in upstream Blaizio).
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Small parts the mail components share: avatars, label chips and dots.</summary>
internal static class MailUi
{
    public static string DotClass(StatusColor color) => color switch
    {
        StatusColor.Success => "inline-block size-2 shrink-0 rounded-full bg-success",
        StatusColor.Warning => "inline-block size-2 shrink-0 rounded-full bg-warning",
        StatusColor.Info => "inline-block size-2 shrink-0 rounded-full bg-info",
        StatusColor.Destructive => "inline-block size-2 shrink-0 rounded-full bg-destructive",
        _ => "inline-block size-2 shrink-0 rounded-full bg-primary",
    };

    public static Node LabelChip(MailLabel label) => Span(
        Attr("data-slot", "mail-label"),
        Attr("data-label", label.Id),
        Class("inline-flex h-5 max-w-32 shrink-0 items-center gap-1 rounded-full border border-border/80 px-1.5 text-[11px] font-medium text-muted-foreground"),
        Span(Attr("aria-hidden", "true"), Class(DotClass(label.Color))),
        Span(Class("truncate"), label.Name));

    // A colour per person, picked from their address so it stays the same.
    private static readonly string[] Tints =
    [
        "bg-primary/15 text-primary",
        "bg-success/15 text-success",
        "bg-info/15 text-info",
        "bg-warning/20 text-foreground",
        "bg-destructive/15 text-destructive",
        "bg-muted text-foreground",
    ];

    public static Node Avatar(MailAddress who, string? extra = null)
    {
        var h = 0;
        foreach (var c in who.Email)
        {
            h = (h * 31 + c) & 0x7fffffff;
        }

        return Span(
            Attr("data-slot", "mail-avatar"),
            Attr("aria-hidden", "true"),
            Class(Tw.Merge("flex size-9 shrink-0 select-none items-center justify-center rounded-full text-xs font-semibold", Tints[h % Tints.Length], extra)),
            who.Initials);
    }
}
