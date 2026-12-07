// Not in upstream Blaizio: the quiet status label product dashboards use everywhere (deployments,
// issues, services): a small coloured dot and a word, instead of a loud filled badge.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>The colour of a status, from the theme's status tokens.</summary>
public enum StatusTone { Neutral, Primary, Success, Warning, Danger, Info }

internal static class StatusTones
{
    public static string Dot(StatusTone tone) => tone switch
    {
        StatusTone.Primary => "bg-primary",
        StatusTone.Success => "bg-success",
        StatusTone.Warning => "bg-warning",
        StatusTone.Danger => "bg-destructive",
        StatusTone.Info => "bg-info",
        _ => "bg-muted-foreground/60",
    };

    public static string Text(StatusTone tone) => tone switch
    {
        StatusTone.Primary => "text-primary",
        StatusTone.Success => "text-success",
        StatusTone.Warning => "text-warning",
        StatusTone.Danger => "text-destructive",
        StatusTone.Info => "text-info",
        _ => "text-muted-foreground",
    };

    public static string Soft(StatusTone tone) => tone switch
    {
        StatusTone.Primary => "bg-primary/10 text-primary",
        StatusTone.Success => "bg-success/10 text-success",
        StatusTone.Warning => "bg-warning/10 text-warning",
        StatusTone.Danger => "bg-destructive/10 text-destructive",
        StatusTone.Info => "bg-info/10 text-info",
        _ => "bg-muted text-muted-foreground",
    };

    public static string Kebab(StatusTone tone) => tone.ToString().ToLowerInvariant();
}

/// <summary>A small coloured dot; with <see cref="Pulse"/> a soft ring breathes around it (live, running).</summary>
public sealed class BzStatusDot : Component
{
    public StatusTone Tone { get; set; } = StatusTone.Neutral;

    public bool Pulse { get; set; }

    protected override Node Build()
    {
        var dot = StatusTones.Dot(Tone);
        return Span(
            Attr("data-slot", "status-dot"),
            Attr("data-tone", StatusTones.Kebab(Tone)),
            Attr("aria-hidden", "true"),
            Primitive.Splat(Attributes, "relative inline-flex size-2 shrink-0"),
            Pulse ? Span(Class("absolute inline-flex size-full animate-ping rounded-full opacity-60 motion-reduce:hidden " + dot)) : Spread(),
            Span(Class("relative inline-flex size-2 rounded-full " + dot)));
    }
}

/// <summary>
/// A status: dot and label. <see cref="Soft"/> puts it on a tinted pill; plain, it is inline text
/// in the foreground colour, so a column of statuses stays calm.
/// </summary>
public sealed class BzStatus : Component
{
    public StatusTone Tone { get; set; } = StatusTone.Neutral;

    public string Label { get; set; } = "";

    public bool Pulse { get; set; }

    public bool Soft { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "status"),
        Attr("data-tone", StatusTones.Kebab(Tone)),
        Primitive.Splat(Attributes, Soft
            ? "inline-flex items-center gap-1.5 rounded-full px-2 py-0.5 text-xs font-medium " + StatusTones.Soft(Tone)
            : "inline-flex items-center gap-2 text-sm text-foreground"),
        new BzStatusDot { Tone = Tone, Pulse = Pulse }.Render(),
        Span(Label));
}
