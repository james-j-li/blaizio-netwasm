using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Not ported yet: BzTraceCollapsible, BzTraceCollapsibleTrigger and BzTraceCollapsibleContent.
// They are thin wrappers over the Collapsible family (another port group); add them on top of
// BzCollapsible once it lands. Until then, wrap a line in any button, link or dialog trigger.

public enum TraceStatus { Done, Running, Error, Pending }

/// <summary>
/// A list of the steps an agent takes, one <see cref="BzTraceLine"/> per step. A line does
/// something when you wrap it (a link, a dialog trigger); the trace styles whatever link or button
/// directly wraps a line.
/// </summary>
public sealed class BzTrace : Component
{
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-trace flex w-full min-w-0 flex-col *:has-[>[data-slot=trace-line]]:flex " +
        "*:has-[>[data-slot=trace-line]]:w-fit *:has-[>[data-slot=trace-line]]:max-w-full " +
        "*:has-[>[data-slot=trace-line]]:min-w-0 *:has-[>[data-slot=trace-line]]:text-start " +
        "*:has-[>[data-slot=trace-line]]:outline-none";

    protected override Node Build() => SimplePart.Render("div", "trace", BaseClasses, Attributes, ChildContent);
}

/// <summary>
/// One step: an icon, a title, an optional description. A <c>span</c>, never a tab stop. Running
/// shimmers the title, error turns it destructive, pending dims it; say the status in the title
/// too. <see cref="Status"/> may be a getter, for a step that is streaming.
/// </summary>
public sealed class BzTraceLine : Component
{
    internal static readonly Context<Prop<TraceStatus>?> Context = new("BlaizioNw.Ui.TraceLine", null);

    public Prop<TraceStatus> Status { get; set; } = TraceStatus.Done;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-trace-line flex w-fit max-w-full min-w-0 items-center text-muted-foreground transition-colors " +
        "in-[a,button]:cursor-pointer in-[a:hover,button:hover]:text-foreground " +
        "data-[status=error]:text-destructive data-[status=error]:in-[a:hover,button:hover]:text-destructive " +
        "data-[status=pending]:text-muted-foreground/92 data-[status=pending]:in-[a:hover,button:hover]:text-foreground " +
        "data-[status=pending]:*:data-[slot$=icon]:opacity-70 data-[status=running]:*:data-[slot=trace-title]:shimmer";

    protected override Node Build()
    {
        var status = Status;
        Provide(Context, status);
        return SimplePart.Render("span", "trace-line", BaseClasses, Attributes, ChildContent, null,
            Attr("data-status", () => status.Value == TraceStatus.Done ? null : BzButton.Kebab(status.Value)));
    }
}

/// <summary>The step's one-line title ("Edited Program.cs"); truncates.</summary>
public sealed class BzTraceTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("span", "trace-title", "bz-trace-title min-w-0 truncate", Attributes, ChildContent);
}

/// <summary>Secondary text after the title (a duration, a count); never truncates.</summary>
public sealed class BzTraceDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("span", "trace-description", "bz-trace-description shrink-0 text-muted-foreground/92 tabular-nums", Attributes, ChildContent);
}

/// <summary>A decorative icon, hidden from assistive technology: the title is the accessible name.</summary>
public sealed class BzTraceIcon : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("span", "trace-icon", "bz-trace-icon flex shrink-0 items-center justify-center [&_svg]:pointer-events-none", Attributes, ChildContent, null,
            Attr("aria-hidden", "true"));
}

/// <summary>
/// A trace icon that draws its line's status: a spinner while running, an alert on error, a dashed
/// circle while pending, a check once done. Set <see cref="Status"/> to draw another one.
/// </summary>
public sealed class BzTraceStatusIcon : Component
{
    public TraceStatus? Status { get; set; }

    protected override Node Build()
    {
        var line = Use(BzTraceLine.Context);
        var fixedStatus = Status;
        TraceStatus Current() => fixedStatus ?? line?.Value ?? TraceStatus.Done;
        return new BzTraceIcon
        {
            Attributes = [Attr("data-slot", "trace-status-icon"), Splat(Attributes)],
            ChildContent = new Slot(() => Each(() => new[] { Current() }, s => s, s => s switch
            {
                TraceStatus.Running => new BzIcon { Icon = BzGlyphs.Loader2, Attributes = [Class("animate-spin")] }.Render(),
                TraceStatus.Error => new BzIcon { Icon = BzGlyphs.AlertCircle }.Render(),
                TraceStatus.Pending => new BzIcon { Icon = BzGlyphs.CircleDashed }.Render(),
                _ => new BzIcon { Icon = BzGlyphs.CircleCheck }.Render(),
            })),
        }.Render();
    }
}
