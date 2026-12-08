using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The editor the timeline asks for (Enter twice on a bar, Shift+Enter, a double-click with
/// <c>EditOnDoubleClick</c>, or <see cref="TimelineModel.RequestEdit"/>): a Blaizio popover beside the bar
/// (a dialog on a screen narrower than 640 px) with the event's name, resource, earliest start, work,
/// progress and whether it is a milestone, what the schedule makes of them, and Delete, Cancel and Save.
/// </summary>
/// <remarks>
/// Save applies everything at once through <see cref="TimelineModel.Edit"/>: it animates like a drag and
/// is ONE undo step. An empty "start no earlier than" saves as "as soon as possible" (the event's own
/// constraint is taken away). A milestone has no work and no progress. The timeline's <c>CanEdit</c> hook
/// is asked first about each kind of change (move, resize, rename, progress), as a drag would ask it: if
/// any is refused, nothing changes, and the editor says why and stays open (as it does while read-only).
/// </remarks>
public sealed class BzSchedulerEventEditor : Component
{
    /// <summary>The narrowest screen that gets the popover; below it, a dialog.</summary>
    public const string WideQuery = "(min-width: 640px)";

    /// <summary>The popover's distance from the bar.</summary>
    private const double Gap = 6;

    public TimelineModel Model { get; set; } = null!;

    /// <summary>The request: set it (the hook does) to open the editor at the bar; null closes it.</summary>
    public Signal<EditRequestArgs?> Args { get; set; } = null!;

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    /// <summary>At most this many resources are listed at once; typing narrows them down.</summary>
    public int MaxResourceOptions { get; set; } = 50;

    /// <summary>
    /// Pixels at the top of the screen that the page's sticky header covers: the popover stays below them
    /// (and above the screen's bottom), opening above the bar instead when there is more room there.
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
        var cap = MaxResourceOptions;
        var inset = TopInset;
        var screen = ScreenHeight;
        // Resource names, made unique once (a timeline keeps its resources).
        string[]? keys = null;
        string[] Keys() => keys ??= SchedulerFormat.UniqueKeys(m.Schedule.Resources.Select(r => r.Name).ToArray());

        // The editor on screen, apart from the request: the request goes back to null as soon as the editor
        // closes (so the same request again still counts), while the editor plays its exit animation.
        var shown = new Signal<Shown?>(null);
        _ = new Effect(() =>
        {
            var a = args.Value;
            if (a is null)
            {
                shown.Peek()?.Close?.Invoke();
            }
            else if (a.EventId >= 0 && a.EventId < m.Schedule.Events.Count && !m.Schedule.Events[a.EventId].IsRemoved)
            {
                shown.Value = new Shown(a);
            }
        });

        return Div(
            Style("display:contents"),
            Each(
                () => shown.Value is { } h ? [h] : Array.Empty<Shown>(),
                h => h,
                h => Editor(m, h, args, shown, refocus, Keys, cap, inset, screen?.Invoke() ?? 0)));
    }

    /// <summary>One opening of the editor (compared by reference: two equal requests are two openings).</summary>
    private sealed class Shown(EditRequestArgs args)
    {
        public EditRequestArgs Args { get; } = args;

        /// <summary>Closes it without changes (the request was taken back).</summary>
        public Action? Close { get; set; }
    }

    private static Node Editor(TimelineModel m, Shown h, Signal<EditRequestArgs?> args, Signal<Shown?> shown, Action refocus, Func<string[]> keysOf, int cap, double inset, double screen)
    {
        var a = h.Args;
        var s = m.Schedule;
        var id = a.EventId;
        var e = s.Events[id];
        var keys = keysOf();
        var wide = BrowserReadings.MatchMedia?.Invoke(WideQuery) ?? true;

        // Opened once it is on the page, not while it is built: the surface's portal then exists before
        // the ones its own popups (the resource list, the calendar) make, so they stack above it.
        var open = new Signal<bool>(false);
        var closed = false;
        Timers.After(1, () =>
        {
            if (ReferenceEquals(shown.Peek(), h) && !closed)
            {
                open.Value = true;
            }
        });
        var name = new Signal<string>(e.Name);
        var resource = new Signal<string?>(keys[e.ResourceId]);
        var date = new Signal<DateTime?>(e.NotBefore?.Date);
        var time = new Signal<TimeSpan?>(e.NotBefore?.TimeOfDay);
        // A milestone opens with an hour ready for when the switch is turned off.
        var hours = new Signal<double>(e.IsMilestone ? 1 : Math.Round(e.Work.TotalHours, 2));
        var milestone = new Signal<bool>(e.IsMilestone);
        var progress = new Signal<double>(SchedulerFormat.PercentStep(e.PercentDone));
        var zero = new Signal<double>(0);
        var refused = new Signal<string?>(null);
        var found = new Signal<IReadOnlyList<string>>(SchedulerFormat.Matches(keys, null, cap, keys[e.ResourceId]));
        var shownOf = new Signal<int>(keys.Length);

        string? NameError() => SchedulerFormat.NameError(name.Value);
        string? WorkError() => milestone.Value ? null : SchedulerFormat.WorkError(hours.Value);
        bool Valid() => NameError() is null && WorkError() is null;

        // Closing: the request is let go at once, the surface animates out, then it is removed.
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

        // Asked as the timeline asks before a drag: false refuses, and says so.
        bool Allowed(EditKind kind, int resourceId, DateTime start, TimeSpan work, string newName, double? done = null)
        {
            if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(kind, id, resourceId, start, work, newName) { PercentDone = done }))
            {
                m.LastAction.Value = kind switch
                {
                    EditKind.Delete => $"Not allowed: delete “{e.Name}”.",
                    EditKind.Rename => $"Not allowed: rename “{e.Name}”.",
                    EditKind.Resize => $"Not allowed: change the work of “{e.Name}”.",
                    EditKind.Progress => $"Not allowed: change how much of “{e.Name}” is done.",
                    _ => $"Not allowed: move “{e.Name}” to {s.Resources[resourceId].Name}.",
                };
                return false;
            }

            return true;
        }

        bool ReadOnlyRefusal()
        {
            if (!m.ReadOnly.Peek())
            {
                return false;
            }

            // The model's own words for it.
            m.LastAction.Value = "The timeline is read-only: nothing can be changed.";
            refused.Value = m.LastAction.Peek();
            return true;
        }

        void Save()
        {
            if (!Valid() || ReadOnlyRefusal())
            {
                return;
            }

            var newName = name.Peek().Trim();
            var resourceId = Array.IndexOf(keys, resource.Peek() ?? "");
            resourceId = resourceId < 0 ? e.ResourceId : resourceId;
            DateTime? notBefore = date.Peek() is { } d ? d.Date + (time.Peek() ?? TimeSpan.Zero) : null;
            var isMilestone = milestone.Peek();
            var work = isMilestone ? TimeSpan.Zero : SchedulerFormat.WorkFromHours(hours.Peek());
            double? done = isMilestone ? null : progress.Peek() / 100;
            var moves = resourceId != e.ResourceId || notBefore != e.NotBefore;
            var resizes = work != e.Work;
            var renames = newName != e.Name;
            var progresses = done is double p && Math.Abs(p - e.PercentDone) > 1e-9;

            // Every change is asked about before any is made: all of it, or none.
            if ((moves && !Allowed(EditKind.Move, resourceId, notBefore ?? e.Start, e.Work, e.Name))
                || (resizes && !Allowed(EditKind.Resize, resourceId, e.Start, work, e.Name))
                || (renames && !Allowed(EditKind.Rename, e.ResourceId, e.Start, e.Work, newName))
                || (progresses && !Allowed(EditKind.Progress, e.ResourceId, e.Start, e.Work, e.Name, done)))
            {
                refused.Value = m.LastAction.Peek();
                return;
            }

            // One edit, one undo step. No "not before" means as soon as what it waits for allows.
            m.Edit(id, name: newName, notBefore: notBefore, resourceId: resourceId, work: work, percentDone: done, asSoonAsPossible: notBefore is null);
            Close(focus: true);
        }

        void Delete()
        {
            if (ReadOnlyRefusal())
            {
                return;
            }

            if (!Allowed(EditKind.Delete, e.ResourceId, e.Start, e.Work, e.Name))
            {
                refused.Value = m.LastAction.Peek();
                return;
            }

            Close(focus: true);
            m.Delete(id);
        }

        var nameId = UseId("bz-scheduler-name");
        var resourceLabelId = UseId("bz-scheduler-resource");
        var startLabelId = UseId("bz-scheduler-start");
        var workId = UseId("bz-scheduler-work");
        var milestoneId = UseId("bz-scheduler-milestone");
        var progressId = UseId("bz-scheduler-progress");

        Node Body() => Form(
            Class("bz-scheduler-editor"),
            Attr("data-scheduler", "editor"),
            Attr("novalidate", ""),
            OnSubmit(_ => Save()),
            new BzField
            {
                Error = new Prop<string?>(NameError),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzFieldLabel { ChildContent = new Slot(() => "Name") },
                    new BzFieldControl
                    {
                        ChildContent = new Slot<BzRenderProps>(p => new BzInputText
                        {
                            Value = name,
                            AutoFocus = true,
                            AutoSelect = true,
                            Attributes = [Id(nameId), Attr("data-scheduler", "editor-name"), Attr("autocomplete", "off"), Splat(p.Attributes)],
                        }),
                    },
                    new BzFieldError(),
                }),
            },
            Div(
                Class("bz-scheduler-field"),
                new BzLabel { Attributes = [Id(resourceLabelId)], ChildContent = new Slot(() => "Resource") },
                new BzCombobox<string>
                {
                    Items = found,
                    Value = resource,
                    ShouldFilter = false,
                    Label = "Resource",
                    OnSearchChange = q =>
                    {
                        found.Value = SchedulerFormat.Matches(keys, q, cap, resource.Peek());
                        shownOf.Value = SchedulerFormat.CountMatches(keys, q, resource.Peek());
                    },
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxInput { Placeholder = "Find a resource", Attributes = [Attr("data-scheduler", "editor-resource")] },
                        new BzComboboxContent
                        {
                            Attributes = [Attr("data-scheduler", "editor-resources")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxEmpty { ChildContent = new Slot(() => "No resource matches.") },
                                new BzComboboxList<string>
                                {
                                    ChildContent = new Slot<string>(k => new BzComboboxItem<string> { Value = k, ChildContent = new Slot(() => k) }),
                                },
                                Div(
                                    Class("bz-scheduler-more"),
                                    Attr("hidden", () => shownOf.Value > found.Value.Count ? null : ""),
                                    Text(() => string.Create(CultureInfo.InvariantCulture, $"{found.Value.Count} of {shownOf.Value:N0}: type to narrow them down"))),
                            }),
                        },
                    }),
                }),
            Div(
                Class("bz-scheduler-field"),
                new BzLabel { Attributes = [Id(startLabelId)], ChildContent = new Slot(() => "Start no earlier than") },
                Div(
                    Class("bz-scheduler-start"),
                    new BzInputDate
                    {
                        Value = date,
                        ShowCalendar = true,
                        InputAttributes = [Attr("aria-labelledby", startLabelId), Attr("data-scheduler", "editor-date")],
                    },
                    new BzInputTime
                    {
                        Value = time,
                        HourCycle = InputTimeHourCycle.TwentyFourHour,
                        MinuteStep = 15,
                        InputAttributes = [Attr("data-scheduler", "editor-time")],
                    }),
                P(Class("bz-scheduler-hint"), Text(() => date.Value is null
                    ? "Empty: as soon as what it waits for allows."
                    : "It starts then, or later if what it waits for ends later."))),
            // The work, and beside it whether the event is a milestone (no work: a diamond on the timeline).
            Div(
                Class("bz-scheduler-work"),
                new BzField
                {
                    Error = new Prop<string?>(WorkError),
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzFieldLabel { For = workId, ChildContent = new Slot(() => "Work (hours)") },
                        new BzFieldControl
                        {
                            // A milestone shows 0, disabled; the hours typed before come back with the switch off.
                            ChildContent = new Slot<BzRenderProps>(p => Div(
                                Style("display:contents"),
                                Each(() => new[] { milestone.Value }, on => on, on => new BzInputNumber<double>
                                {
                                    Value = on ? zero : hours,
                                    Min = on ? 0 : 0.25,
                                    Step = 0.25,
                                    LargeStep = 1,
                                    Disabled = on,
                                    InputAttributes = [Splat(p.Attributes), Id(workId), Attr("data-scheduler", "editor-work")],
                                }.Render()))),
                        },
                        new BzFieldError(),
                    }),
                },
                Div(
                    Class("bz-scheduler-milestone"),
                    Span(Id(milestoneId), Class("bz-scheduler-milestone-label"), "Milestone"),
                    new BzSwitch
                    {
                        Checked = milestone,
                        AriaLabelledBy = milestoneId,
                        Attributes = [Attr("data-scheduler", "editor-milestone")],
                    })),
            Div(
                Class("bz-scheduler-progress-row"),
                new BzLabel { Attributes = [Id(progressId)], ChildContent = new Slot(() => "Progress") },
                Div(
                    Class("bz-scheduler-progress"),
                    new BzSlider
                    {
                        Value = progress,
                        Min = 0,
                        Max = 100,
                        Step = 5,
                        AriaLabel = "Progress",
                        Disabled = new Prop<bool>(() => milestone.Value),
                        Attributes = [Attr("data-scheduler", "editor-progress")],
                    },
                    Span(
                        Class("bz-scheduler-progress-value"),
                        Attr("data-scheduler", "editor-progress-value"),
                        Text(() => milestone.Value ? "–" : SchedulerFormat.Percent(progress.Value / 100))))),
            Summary(m, id),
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
                    OnClick = Delete,
                    Attributes = [Class("bz-scheduler-delete"), Attr("data-scheduler", "editor-delete")],
                    ChildContent = new Slot(() => "Delete"),
                },
                Div(Class("bz-scheduler-spacer")),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => Close(focus: true),
                    Attributes = [Attr("data-scheduler", "editor-cancel")],
                    ChildContent = new Slot(() => "Cancel"),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    Type = "submit",
                    Disabled = new Prop<bool>(() => !Valid()),
                    Attributes = [Attr("data-scheduler", "editor-save")],
                    ChildContent = new Slot(() => "Save"),
                }));

        void Changed(bool isOpen)
        {
            if (!isOpen)
            {
                // Escape or a press outside: nothing is changed.
                Close(focus: true);
            }
        }

        if (!wide)
        {
            return new BzDialog
            {
                Open = open,
                OnOpenChange = Changed,
                ChildContent = new Slot(() => new BzDialogContent
                {
                    Attributes = [Class("bz-scheduler-editor-dialog"), Attr("data-scheduler", "editor-surface")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogHeader
                        {
                            ChildContent = new Slot(() => new BzDialogTitle { ChildContent = new Slot(() => "Edit event") }),
                        },
                        Body(),
                    }),
                }),
            }.Render();
        }

        var anchorTop = Math.Max(a.Top, inset - Math.Max(1, a.Height));
        var anchorHeight = Math.Max(1, a.Height);
        var (below, room) = SchedulerFormat.PopoverRoom(anchorTop, anchorTop + anchorHeight, inset, screen, Gap);
        return new BzPopover
        {
            Open = open,
            OnOpenChange = Changed,
            ChildContent = new Slot(() => new Content[]
            {
                // The bar's rectangle, fixed where it was when the editor was asked for (a bar under a
                // sticky header counts from the header's edge).
                new BzPopoverAnchor
                {
                    Attributes = [Attr("aria-hidden", "true"), Style(string.Create(CultureInfo.InvariantCulture,
                        $"position:fixed;left:{a.Left:0.#}px;top:{anchorTop:0.#}px;width:{Math.Max(1, a.Width):0.#}px;height:{anchorHeight:0.#}px;pointer-events:none"))],
                },
                new BzPopoverContent
                {
                    Side = below ? Side.Bottom : Side.Top,
                    Align = Align.Start,
                    SideOffset = Gap,
                    Attributes =
                    [
                        Class("bz-scheduler-editor-popover"),
                        Attr("data-scheduler", "editor-surface"),
                        // Never taller than the room on its side: it scrolls inside instead.
                        double.IsInfinity(room) ? Spread() : Style(string.Create(CultureInfo.InvariantCulture, $"max-height:min(var(--bz-available-height, 100vh), {room:0}px)")),
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => "Edit event") }),
                        },
                        Body(),
                    }),
                },
            }),
        }.Render();
    }

    /// <summary>What the schedule made of it, live: when it runs, and badges for what is true.</summary>
    private static Node Summary(TimelineModel m, int id)
    {
        var s = m.Schedule;
        return Div(
            Class("bz-scheduler-summary"),
            Attr("data-scheduler", "editor-summary"),
            Span(Class("bz-scheduler-summary-text"), Text(() =>
            {
                _ = m.Revision.Value;
                var e = s.Events[id];
                return e.IsRemoved ? "Deleted" : SchedulerFormat.When(e.Start, e.End, e.IsMilestone);
            })),
            Each(() => Badges(m, id), b => b, b => new BzBadge
            {
                Variant = b.StartsWith("Critical", StringComparison.Ordinal) ? BadgeVariant.Warning
                    : b.StartsWith("Overlaps", StringComparison.Ordinal) ? BadgeVariant.Destructive
                    : BadgeVariant.Secondary,
                ChildContent = new Slot(() => b),
            }.Render()));
    }

    private static IReadOnlyList<string> Badges(TimelineModel m, int id)
    {
        _ = m.Revision.Value;
        var s = m.Schedule;
        var e = s.Events[id];
        var badges = new List<string>();
        if (e.IsRemoved)
        {
            return badges;
        }

        if (m.ShowCritical.Value && e.Critical)
        {
            badges.Add("Critical");
        }

        var overlaps = 0;
        foreach (var other in s.EventsOn(e.ResourceId))
        {
            overlaps += other.Id != id && !other.IsRemoved && other.Start < e.End && e.Start < other.End ? 1 : 0;
        }

        if (overlaps > 0)
        {
            badges.Add("Overlaps " + overlaps.ToString(CultureInfo.InvariantCulture));
        }

        var waits = s.PredecessorsOf(id).Count;
        if (waits > 0)
        {
            badges.Add("Waits for " + waits.ToString(CultureInfo.InvariantCulture));
        }

        return badges;
    }
}
