// Not in upstream Blaizio: an activity feed (who did what, when) as on GitHub's issue timeline or
// Linear's activity: a quiet vertical rule with a marker per event.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>A vertical feed of <see cref="BzTimelineItem"/>s joined by a hairline (an <c>&lt;ol&gt;</c>).</summary>
public sealed class BzTimeline : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => El("ol",
        Attr("data-slot", "timeline"),
        Primitive.Splat(Attributes, "bz-timeline m-0 flex list-none flex-col p-0"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// One event: a marker (a tinted <see cref="Icon"/>, or a dot in <see cref="Tone"/>, or your own
/// <see cref="Marker"/> such as an avatar), the <see cref="Title"/> line, its <see cref="Time"/>,
/// and optional detail in <see cref="ChildContent"/>.
/// </summary>
public sealed class BzTimelineItem : Component
{
    public StatusTone Tone { get; set; } = StatusTone.Neutral;

    public Icon? Icon { get; set; }

    public Slot? Marker { get; set; }

    public Slot? Title { get; set; }

    public string? Time { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Content marker = Marker is { } custom
            ? custom
            : Icon is { } icon
                ? Span(Class("flex size-6 items-center justify-center rounded-full " + StatusTones.Soft(Tone)),
                    new BzIcon { Icon = icon, Attributes = [Class("size-3.5")] })
                : Span(Class("flex size-6 items-center justify-center"), new BzStatusDot { Tone = Tone });
        return Li(
            Attr("data-slot", "timeline-item"),
            Attr("data-tone", StatusTones.Kebab(Tone)),
            Primitive.Splat(Attributes,
                "group/timeline relative flex gap-3 pb-5 last:pb-0 " +
                "before:absolute before:start-3 before:top-7 before:bottom-1 before:w-px before:-translate-x-1/2 before:bg-border " +
                "rtl:before:translate-x-1/2 last:before:hidden"),
            Div(Attr("data-slot", "timeline-marker"), Class("relative z-10 flex shrink-0 bg-background"), marker),
            Div(Class("flex min-w-0 flex-1 flex-col gap-1 pt-0.5"),
                Div(Class("flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5"),
                    Div(Attr("data-slot", "timeline-title"), Class("min-w-0 text-sm text-foreground"), Title is null ? Spread() : Title),
                    Time is null ? Spread() : El("time", Class("shrink-0 text-xs text-muted-foreground tabular-nums"), Time)),
                ChildContent is null ? Spread() : Div(Class("text-sm text-muted-foreground"), ChildContent)));
    }
}
