using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The editor for a dependency the timeline asks for (<c>OnDependencyRequest</c>: a double-click on a
/// line, or Enter while one is selected): a 280 px Blaizio popover at that point, titled "Link", with the
/// two events (each a button that reveals it), the lag in working hours, and Remove link, Cancel and Save.
/// </summary>
/// <remarks>
/// Save calls <see cref="TimelineModel.SetLag"/> and Remove link <see cref="TimelineModel.Unlink"/>: both
/// one undo step. As the editor does for an event, the timeline's <c>CanEdit</c> hook is asked first, as
/// the timeline would ask it (<see cref="EditKind.Link"/> for a new lag, <see cref="EditKind.Unlink"/> for
/// a removal); a refusal, or a read-only timeline, says why and keeps it open. Escape, Cancel or a press
/// outside close it without a change, and the focus goes back to the timeline.
/// </remarks>
public sealed class BzSchedulerLinkEditor : Component
{
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The request: set it (the hook does) to open the editor at its point; null closes it.</summary>
    public Signal<DependencyRequestArgs?> Args { get; set; } = null!;

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    /// <summary>
    /// Pixels at the top of the screen that the page's sticky header covers: the popover stays below them
    /// (and above the screen's bottom), opening above the point instead when there is more room there.
    /// <see cref="BzSchedulerChrome.TopInset"/> sets it.
    /// </summary>
    public double TopInset { get; set; }

    /// <summary>The screen's height in pixels, read when the popover opens (the chrome reads it from the page); null when unknown.</summary>
    public Func<double?>? ScreenHeight { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var inset = TopInset;
        var screen = ScreenHeight;
        var shown = new Signal<Shown?>(null);
        _ = new Effect(() =>
        {
            var a = args.Value;
            if (a is null)
            {
                shown.Peek()?.Close?.Invoke();
            }
            else if (m.Schedule.LagOf(a.From, a.To) is not null)
            {
                shown.Value = new Shown(a);
            }
        });

        return Div(
            Style("display:contents"),
            Each(
                () => shown.Value is { } h ? [h] : Array.Empty<Shown>(),
                h => h,
                h => Editor(m, h, args, shown, refocus, inset, screen?.Invoke() ?? 0)));
    }

    /// <summary>One opening (compared by reference: the same link asked for twice opens twice).</summary>
    private sealed class Shown(DependencyRequestArgs args)
    {
        public DependencyRequestArgs Args { get; } = args;

        public Action? Close { get; set; }
    }

    private static Node Editor(TimelineModel m, Shown h, Signal<DependencyRequestArgs?> args, Signal<Shown?> shown, Action refocus, double inset, double screen)
    {
        var a = h.Args;
        var s = m.Schedule;
        var from = s.Events[a.From];
        var to = s.Events[a.To];
        var open = new Signal<bool>(false);
        var closed = false;
        // Opened once it is on the page, so that its portal comes before any its controls make.
        BzInputNumber<double>? lagInput = null;
        Timers.After(1, () =>
        {
            if (ReferenceEquals(shown.Peek(), h) && !closed)
            {
                open.Value = true;
                // The lag is what there is to change: it takes the focus once the surface is placed and
                // visible (the popover first focuses its first control; a hidden input cannot take it).
                Timers.After(150, () =>
                {
                    if (!closed)
                    {
                        lagInput?.Focus();
                    }
                });
            }
        });
        var hours = new Signal<double>(Math.Round((s.LagOf(a.From, a.To) ?? TimeSpan.Zero).TotalHours, 2));
        var refused = new Signal<string?>(null);

        void Close(bool focus)
        {
            if (closed)
            {
                return;
            }

            closed = true;
            open.Value = false;
            if (ReferenceEquals(args.Peek(), a))
            {
                args.Value = null;
            }

            if (focus)
            {
                BzSchedulerMenu.AfterKey(refocus);
            }

            Timers.After(250, () =>
            {
                if (ReferenceEquals(shown.Peek(), h))
                {
                    shown.Value = null;
                }
            });
        }

        h.Close = () => Close(focus: false);

        // Asked as the timeline asks before its own link edits; false says why and keeps the editor open.
        bool Allowed(EditKind kind)
        {
            if (m.ReadOnly.Peek())
            {
                m.LastAction.Value = "The timeline is read-only: nothing can be changed.";
                refused.Value = m.LastAction.Peek();
                return false;
            }

            if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(kind, a.To, to.ResourceId, to.Start, to.Work, to.Name) { DependencyFrom = a.From }))
            {
                m.LastAction.Value = kind == EditKind.Unlink
                    ? $"Not allowed: remove the link from “{from.Name}” to “{to.Name}”."
                    : $"Not allowed: change the lag from “{from.Name}” to “{to.Name}”.";
                refused.Value = m.LastAction.Peek();
                return false;
            }

            return true;
        }

        string? LagError() => double.IsNaN(hours.Value) || hours.Value < 0 ? "The lag cannot be negative." : null;

        void Save()
        {
            if (LagError() is not null)
            {
                return;
            }

            var lag = SchedulerFormat.LagFromHours(hours.Peek());
            if (s.LagOf(a.From, a.To) is { } before && before != lag)
            {
                if (!Allowed(EditKind.Link))
                {
                    return;
                }

                m.SetLag(a.From, a.To, lag);
            }

            Close(focus: true);
        }

        void Remove()
        {
            if (!Allowed(EditKind.Unlink))
            {
                return;
            }

            Close(focus: true);
            m.Unlink(a.From, a.To);
        }

        var lagId = UseId("bz-scheduler-lag");

        // A read-only row: the event's name, a ghost button that scrolls the timeline to it.
        Node Row(string label, string part, int eventId, string eventName) => Div(
            Class("bz-scheduler-link-row"),
            Span(Class("bz-scheduler-link-label"), label),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.Sm,
                OnClick = () => m.Reveal(eventId),
                Attributes = [Class("bz-scheduler-link-event"), Attr("data-scheduler", part), Attr("title", "Show “" + eventName + "”"), Attr("aria-label", label + ": " + eventName + " (show it)")],
                ChildContent = new Slot(() => Span(Class("bz-scheduler-link-name"), eventName)),
            });

        Node Body() => Form(
            Class("bz-scheduler-editor"),
            Attr("data-scheduler", "link-form"),
            Attr("novalidate", ""),
            OnSubmit(_ => Save()),
            Div(
                Class("bz-scheduler-link-rows"),
                Row("From", "link-from", a.From, from.Name),
                Row("To", "link-to", a.To, to.Name)),
            new BzField
            {
                Error = new Prop<string?>(LagError),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzFieldLabel { For = lagId, ChildContent = new Slot(() => "Lag (hours)") },
                    new BzFieldControl
                    {
                        ChildContent = new Slot<BzRenderProps>(p => lagInput = new BzInputNumber<double>
                        {
                            Value = hours,
                            Min = 0,
                            Step = 0.25,
                            LargeStep = 1,
                            AutoSelect = true,
                            InputAttributes = [Splat(p.Attributes), Id(lagId), Attr("data-scheduler", "link-lag")],
                        }),
                    },
                    new BzFieldDescription { ChildContent = new Slot(() => "Working time between the two.") },
                    new BzFieldError(),
                }),
            },
            P(
                Class("bz-scheduler-refused"),
                Attr("role", "alert"),
                Attr("hidden", () => refused.Value is null ? "" : null),
                Text(() => refused.Value ?? "")),
            Div(
                Class("bz-scheduler-editor-footer"),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    OnClick = Remove,
                    Attributes = [Class("bz-scheduler-delete"), Attr("data-scheduler", "link-remove")],
                    ChildContent = new Slot(() => "Remove link"),
                },
                Div(Class("bz-scheduler-spacer")),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => Close(focus: true),
                    Attributes = [Attr("data-scheduler", "link-cancel")],
                    ChildContent = new Slot(() => "Cancel"),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    Type = "submit",
                    Disabled = new Prop<bool>(() => LagError() is not null),
                    Attributes = [Attr("data-scheduler", "link-save")],
                    ChildContent = new Slot(() => "Save"),
                }));

        // Below a sticky header, and on the side with room (the point is a pixel tall).
        var pointY = a.ClientX <= 0 && a.ClientY <= 0 ? a.ClientY : Math.Max(a.ClientY, inset);
        var (below, room) = a.ClientX <= 0 && a.ClientY <= 0 ? (true, double.PositiveInfinity) : SchedulerFormat.PopoverRoom(pointY, pointY + 1, inset, screen, 8);
        return new BzPopover
        {
            Open = open,
            OnOpenChange = isOpen =>
            {
                if (!isOpen)
                {
                    // Escape or a press outside: nothing is changed, and the selection stays.
                    BzSchedulerMenu.Dismissed(m, () => Close(focus: true));
                }
            },
            ChildContent = new Slot(() => new Content[]
            {
                // The point the timeline gave (the line's chip, or the double-click), fixed where it was.
                new BzPopoverAnchor { Attributes = [Attr("aria-hidden", "true"), Style(PointStyle(a.ClientX, pointY))] },
                new BzPopoverContent
                {
                    Side = below ? Side.Bottom : Side.Top,
                    Align = Align.Center,
                    SideOffset = 8,
                    Attributes =
                    [
                        Class("bz-scheduler-link-popover"),
                        Attr("data-scheduler", "link-surface"),
                        Attr("aria-label", "Link from " + from.Name + " to " + to.Name),
                        double.IsInfinity(room) ? Spread() : Style(string.Create(CultureInfo.InvariantCulture, $"max-height:min(var(--bz-available-height, 100vh), {room:0}px)")),
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => "Link") }),
                        },
                        Body(),
                    }),
                },
            }),
        }.Render();
    }

    /// <summary>
    /// A 1 px fixed box at a client point, kept inside the window (the point of a line selected with the
    /// keyboard can be off screen); the middle of the window when the point is unknown.
    /// </summary>
    internal static string PointStyle(double x, double y) => x <= 0 && y <= 0
        ? "position:fixed;left:50%;top:40%;width:1px;height:1px;pointer-events:none"
        : string.Create(CultureInfo.InvariantCulture,
            $"position:fixed;left:clamp(0.5rem, {x:0.#}px, calc(100vw - 0.5rem));top:clamp(0.5rem, {y:0.#}px, calc(100vh - 0.5rem));width:1px;height:1px;pointer-events:none");
}
