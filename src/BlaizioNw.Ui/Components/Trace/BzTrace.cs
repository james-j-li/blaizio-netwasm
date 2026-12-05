using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Port of Blaizio.Ui's Trace family. The collapsible rows (BzTraceCollapsible, ...Trigger,
// ...Content) are thin wrappers over BzCollapsible, as upstream. @bind-Open becomes
// Signal<bool> Open + OnOpenChange; AutoOpen is a Prop<bool>, so a signal drives it.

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

/// <summary>
/// A <see cref="BzTrace"/> row that expands: a <see cref="BzTraceCollapsibleTrigger"/> wrapping the
/// <see cref="BzTraceLine"/>, then the detail in a <see cref="BzTraceCollapsibleContent"/>. Rows start
/// closed; <see cref="DefaultOpen"/> starts one open and <see cref="Open"/> controls it.
/// <see cref="AutoOpen"/> is for streaming work: the row opens while it is true and closes when it
/// turns false; once the reader opens or closes the row themselves, their choice wins.
/// </summary>
public sealed class BzTraceCollapsible : Component
{
    /// <summary>Controlled open state. Leave <see langword="null"/> to let the row (and <see cref="AutoOpen"/>) own it.</summary>
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    /// <summary>Raised with the new state when the reader toggles the row.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>
    /// Open the row while this is true and close it when it turns false (bind it to whether the step
    /// is still running). Once the reader toggles the row, their choice wins. Ignored with <see cref="Open"/>.
    /// </summary>
    public Prop<bool> AutoOpen { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var onChange = OnOpenChange;
        var open = Open;
        if (open is null)
        {
            // The reader's own choice, once made; until then the row follows AutoOpen (or DefaultOpen).
            var auto = AutoOpen;
            var defaultOpen = DefaultOpen;
            var readerChose = false;
            var own = new Signal<bool>(defaultOpen);   // the effect below sets it at once
            _ = new Effect(() =>
            {
                var follow = auto.Value || defaultOpen;
                if (!readerChose)
                {
                    own.Value = follow;
                }
            });
            open = own;
            var callerChange = onChange;
            onChange = v =>
            {
                readerChose = true;
                callerChange?.Invoke(v);
            };
        }

        return new BzCollapsible
        {
            Open = open,
            OnOpenChange = onChange,
            Disabled = Disabled,
            ChildContent = ChildContent,
            Attributes = [Class("bz-trace-collapsible flex w-full min-w-0 flex-col"), Attr("data-slot", "trace-collapsible"), Splat(Attributes)],
        }.Render();
    }
}

/// <summary>
/// The button that opens and closes a <see cref="BzTraceCollapsible"/> row; put the
/// <see cref="BzTraceLine"/> inside. It adds a chevron after the line that turns down when the row
/// opens (mirrored in right-to-left pages). An error line inside turns the trigger destructive.
/// </summary>
public sealed class BzTraceCollapsibleTrigger : Component
{
    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-trace-collapsible-trigger group/trace-collapsible-trigger flex w-fit max-w-full min-w-0 cursor-pointer " +
        "items-center text-start text-muted-foreground transition-colors outline-none hover:text-foreground " +
        "has-[[data-status=error]]:text-destructive";

    private const string ChevronClasses =
        "transition-transform rtl:-scale-x-100 group-aria-expanded/trace-collapsible-trigger:rotate-90 " +
        "group-aria-expanded/trace-collapsible-trigger:rtl:scale-x-100";

    protected override Node Build()
    {
        var child = ChildContent;
        return new BzCollapsibleTrigger
        {
            Attributes = [Class(BaseClasses), Attr("data-slot", "trace-collapsible-trigger"), Splat(Attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                new BzTraceIcon
                {
                    Attributes = [Class(ChevronClasses)],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronRight }),
                },
            }),
        }.Render();
    }
}

/// <summary>
/// The detail of a <see cref="BzTraceCollapsible"/> row, indented under a rail; it mutes its text.
/// <see cref="KeepRendered"/> keeps it in the page while closed: nested rows keep their state, and
/// find-in-page reaches the closed text and opens the row.
/// </summary>
public sealed class BzTraceCollapsibleContent : Component
{
    public bool KeepRendered { get; set; }

    /// <summary>Extra classes for the detail (the inner wrapper).</summary>
    public string? Class { get; set; }

    public Slot? ChildContent { get; set; }

    private const string InnerClasses =
        "bz-trace-collapsible-content-inner min-w-0 wrap-break-word text-muted-foreground";

    protected override Node Build() => new BzCollapsibleContent
    {
        KeepRendered = KeepRendered,
        Class = Tw.Merge(InnerClasses, Class),
        ChildContent = ChildContent,
        Attributes = [Html.Class("bz-trace-collapsible-content min-w-0"), Attr("data-slot", "trace-collapsible-content"), Splat(Attributes)],
    }.Render();
}
