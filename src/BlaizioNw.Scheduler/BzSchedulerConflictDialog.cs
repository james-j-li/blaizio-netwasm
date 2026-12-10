using System.Globalization;
using System.Linq;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// What the timeline asks when an edit runs into a rule (<c>OnConflict</c>: a date rule it can no longer
/// meet, a pinned event's broken link, a link that would close a loop, an overlap): titled with what
/// happened, the ways out as radio rows (each with what it will do), Apply, and the last way out (take
/// the change back, or make no link) as a secondary button.
/// </summary>
/// <remarks>
/// A popover just below the event's bar on a wide screen; a bottom sheet on a phone; a centred dialog when the
/// bar is not on screen. Escape, "Keep as it is" or a press outside keep the edit as it is, and the focus goes
/// back to the timeline. After a fix, a toast says what was done, with Undo (the edit and the fix are one
/// undo step, so Undo takes both back).
/// </remarks>
public sealed class BzSchedulerConflictDialog : Component
{
    public required TimelineModel Model { get; set; }

    /// <summary>The request: set it (the chrome's <c>OnConflict</c> does) to ask; null closes it.</summary>
    public required Signal<ConflictArgs?> Args { get; set; }

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    /// <summary>Where the toast after a fix goes; null: no toast.</summary>
    public IToastService? Toasts { get; set; }

    /// <summary>How long that toast stays.</summary>
    public TimeSpan ToastDuration { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>Pixels at the top of the screen that the page's sticky header covers (see <see cref="BzSchedulerChrome.TopInset"/>).</summary>
    public double TopInset { get; set; }

    /// <summary>The screen's height in pixels, read when it opens; null when unknown.</summary>
    public Func<double?>? ScreenHeight { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var toasts = Toasts;
        var duration = ToastDuration;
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
            else if (a.Fixes.Count > 0)
            {
                shown.Peek()?.Close?.Invoke();
                shown.Value = new Shown(a);
            }
        });

        return Div(
            Style("display:contents"),
            Each(
                () => shown.Value is { } h ? [h] : Array.Empty<Shown>(),
                h => h,
                h => Surface(m, h, args, shown, refocus, toasts, duration, inset, screen?.Invoke() ?? 0)));
    }

    private sealed class Shown(ConflictArgs args)
    {
        public ConflictArgs Args { get; } = args;

        public Action? Close { get; set; }
    }

    private static Node Surface(TimelineModel m, Shown h, Signal<ConflictArgs?> args, Signal<Shown?> shown, Action refocus,
        IToastService? toasts, TimeSpan duration, double inset, double screen)
    {
        var a = h.Args;
        var cancel = a.Fixes[^1].Kind == ConflictFixKind.Cancel ? a.Fixes[^1] : null;
        var fixes = a.Fixes.Where(f => !ReferenceEquals(f, cancel)).ToArray();
        var choice = new Signal<string?>(fixes.Length > 0 ? "0" : null);
        var sheet = SchedulerSurface.UseSheet();
        var placed = a.ClientX > 0 || a.ClientY > 0;
        var open = new Signal<bool>(false);
        var closed = false;
        var touched = false;
        Element? body = null;
        Timers.After(1, () =>
        {
            if (ReferenceEquals(shown.Peek(), h) && !closed)
            {
                open.Value = true;
                // The chosen way out (the first radio; with none, the first button) takes the focus once
                // the surface is placed and visible.
                foreach (var delay in new[] { 60, 150, 350 })
                {
                    Timers.After(delay, () =>
                    {
                        if (!closed && !touched)
                        {
                            body?.FocusFirst();
                        }
                    });
                }
            }
        });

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

        void Run(ConflictFix fix)
        {
            var edit = m.History.NextUndo;
            var count = m.History.UndoCount;
            Close(focus: true);
            fix.Apply();
            // A fix does nothing once another edit came between; then there is nothing to tell.
            if (toasts is null || fix.Kind == ConflictFixKind.Cancel || a.Kind == ConflictKind.Loop && m.History.UndoCount == count
                || a.Kind != ConflictKind.Loop && ReferenceEquals(m.History.NextUndo, edit))
            {
                return;
            }

            var step = m.History.NextUndo;
            Timers.After(1, () => toasts.Show(SchedulerFormat.FixToast(fix.Label), new ToastOptions
            {
                Description = edit is null || a.Kind == ConflictKind.Loop ? null : "With “" + edit + "”.",
                Duration = duration,
                Action = new ToastAction("Undo", () =>
                {
                    // That step, and nothing else: once it is no longer the last one, Undo does nothing.
                    if (ReferenceEquals(m.History.NextUndo, step) && !m.ReadOnly.Peek())
                    {
                        m.Undo();
                    }

                    BzSchedulerMenu.AfterKey(refocus);
                }),
            }));
        }

        void Apply()
        {
            if (choice.Peek() is { } c && int.TryParse(c, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i >= 0 && i < fixes.Length)
            {
                Run(fixes[i]);
            }
        }

        var titleId = UseId("bz-scheduler-conflict-title");

        Node Row(ConflictFix fix, int i)
        {
            var itemId = UseId("bz-scheduler-conflict-fix");
            var hintId = UseId("bz-scheduler-conflict-hint");
            var value = i.ToString(CultureInfo.InvariantCulture);
            var item = new BzRadioGroupItem
            {
                Value = value,
                Attributes = [Id(itemId), Attr("aria-describedby", hintId), Attr("data-scheduler", "conflict-radio")],
            };
            return Div(
                Class("bz-scheduler-fix"),
                Attr("data-scheduler", "conflict-fix"),
                Attr("data-kind", fix.Kind.ToString()),
                Attr("data-checked", () => choice.Value == value ? "" : null),
                item,
                Div(
                    Class("bz-scheduler-fix-text"),
                    Label(Attr("for", itemId), Class("bz-scheduler-fix-label"), fix.Label),
                    P(Id(hintId), Class("bz-scheduler-hint"), fix.Consequence)));
        }

        var loop = a.Kind == ConflictKind.Loop;
        string CancelText() => loop ? "Don’t link" : "Take it back";

        Node Body() => body = Div(
            Class("bz-scheduler-conflict"),
            Attr("data-scheduler", "conflict"),
            On("pointerdown", () => touched = true),
            On("keydown", () => touched = true),
            fixes.Length == 0
                ? Spread()
                : new BzRadioGroup
                {
                    Value = choice,
                    AriaLabelledBy = titleId,
                    Attributes = [Class("bz-scheduler-fixes"), Attr("data-scheduler", "conflict-fixes")],
                    ChildContent = new Slot(() => fixes.Select((f, i) => (Content)Row(f, i)).ToArray()),
                },
            // A loop's link is not made until a fix makes it: keeping it as it is and not linking are one.
            loop ? Spread() : P(Class("bz-scheduler-hint"), "Keep as it is (or Escape) leaves the change as it is now."),
            Div(
                Class("bz-scheduler-editor-footer bz-scheduler-conflict-footer"),
                loop
                    ? Spread()
                    : new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        OnClick = () => Close(focus: true),
                        Attributes = [Attr("data-scheduler", "conflict-keep")],
                        ChildContent = new Slot(() => "Keep as it is"),
                    },
                Div(Class("bz-scheduler-spacer")),
                cancel is null
                    ? Spread()
                    : new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        OnClick = () => Run(cancel),
                        Attributes = [Attr("data-scheduler", "conflict-cancel"), Attr("title", cancel.Consequence)],
                        ChildContent = new Slot(() => CancelText()),
                    },
                fixes.Length == 0
                    ? Spread()
                    : new BzButton
                    {
                        Size = ButtonSize.Sm,
                        OnClick = Apply,
                        Attributes = [Attr("data-scheduler", "conflict-apply")],
                        ChildContent = new Slot(() => "Apply"),
                    }));

        void Changed(bool isOpen)
        {
            if (!isOpen)
            {
                // Escape or a press outside: the edit stays as it is, and so does the selection.
                BzSchedulerMenu.Dismissed(m, () => Close(focus: true));
            }
        }

        Node Title() => Span(Id(titleId), Attr("data-scheduler", "conflict-title"), a.Message);

        if (sheet)
        {
            return new BzSchedulerSheet
            {
                Open = open,
                Model = m,
                OnOpenChange = Changed,
                Part = "conflict-surface",
                Attributes = [Class("bz-scheduler-conflict-sheet"), Attr("role", "alertdialog"), Attr("aria-labelledby", titleId)],
                Title = new Slot(() => Title()),
                ChildContent = new Slot(() => Body()),
            }.Render();
        }

        if (!placed)
        {
            return new BzDialog
            {
                Open = open,
                OnOpenChange = Changed,
                ChildContent = new Slot(() => new BzDialogContent
                {
                    Attributes = [Class("bz-scheduler-conflict-dialog"), Attr("data-scheduler", "conflict-surface")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogHeader
                        {
                            ChildContent = new Slot(() => new BzDialogTitle { ChildContent = new Slot(() => Title()) }),
                        },
                        Body(),
                    }),
                }),
            }.Render();
        }

        var pointY = Math.Max(a.ClientY, inset);
        var (below, room) = SchedulerFormat.PopoverRoom(pointY - 6, pointY, inset, screen, 4);
        return new BzPopover
        {
            Open = open,
            OnOpenChange = Changed,
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverAnchor { Attributes = [Attr("aria-hidden", "true"), Style(BzSchedulerLinkEditor.PointStyle(a.ClientX, pointY))] },
                new BzPopoverContent
                {
                    Side = below ? Side.Bottom : Side.Top,
                    Align = Align.Start,
                    SideOffset = below ? 2 : 10,
                    Attributes =
                    [
                        Class("bz-scheduler-conflict-popover"),
                        Attr("data-scheduler", "conflict-surface"),
                        Attr("role", "alertdialog"),
                        Attr("aria-labelledby", titleId),
                        double.IsInfinity(room) ? Spread() : Style(string.Create(CultureInfo.InvariantCulture, $"max-height:min(var(--bz-available-height, 100vh), {room:0}px)")),
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => Title()) }),
                        },
                        Body(),
                    }),
                },
            }),
        }.Render();
    }
}
