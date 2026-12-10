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
/// <c>EditOnDoubleClick</c>, a tap on the selected bar, or <see cref="TimelineModel.RequestEdit"/>): a Blaizio popover beside the bar
/// (a bottom sheet, <see cref="BzSchedulerSheet"/>, on a phone) with four tabs. General: the name, resource, work,
/// progress and whether it is a milestone. Schedule: the date rule and its date, a deadline, pinned, the
/// calendar (when the host names some), the priority and the buffers. Resources: every resource on it
/// with its units, effort-driven, and how long that makes it. Links: what it waits for and what waits for
/// it, each with its type and lag (or lead). Under the tabs, what the schedule makes of it; then Delete,
/// Cancel and Save.
/// </summary>
/// <remarks>
/// Save applies everything at once in ONE undo step (<see cref="EditHistory.Batch(string)"/>, "Edit
/// name"), through the model's own edits, so it animates like a drag. Cancel, Escape or a press outside
/// change nothing. A tab with something to fix has a dot (and says so to a screen reader), and Save
/// waits until it is fixed; a tab where the event breaks a rule (its date rule, its deadline, a pinned
/// link) has an amber dot. The timeline's <c>CanEdit</c> hook is asked first about each kind of change
/// (move, resize, rename, progress, link, unlink), as a drag would ask it: if any is refused, nothing
/// changes, and the editor says why and stays open (as it does while read-only).
/// </remarks>
public sealed class BzSchedulerEventEditor : Component
{
    /// <summary>The narrowest screen that gets the popover; below it (and on a short touch screen), a bottom sheet (<see cref="SchedulerSurface.SheetQuery"/>).</summary>
    public const string WideQuery = "(min-width: 640px)";

    /// <summary>The popover's distance from the bar.</summary>
    private const double Gap = 6;

    public TimelineModel Model { get; set; } = null!;

    /// <summary>The request: set it (the hook does) to open the editor at the bar; null closes it.</summary>
    public Signal<EditRequestArgs?> Args { get; set; } = null!;

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    /// <summary>At most this many resources (and events, on the Links tab) are listed at once; typing narrows them down.</summary>
    public int MaxResourceOptions { get; set; } = 50;

    /// <summary>
    /// Named calendars the Schedule tab offers for an event of its own (a night shift on a day crew's row),
    /// after "Its resource's calendar". None: the select is not shown.
    /// <see cref="BzSchedulerChrome.Calendars"/> sets it.
    /// </summary>
    public IReadOnlyList<(string Name, WorkCalendar Calendar)>? Calendars { get; set; }

    /// <summary>
    /// Pixels at the top of the screen that the page's sticky header covers: the popover stays below them
    /// (and above the screen's bottom), opening above the bar instead when there is more room there.
    /// <see cref="BzSchedulerChrome.TopInset"/> sets it.
    /// </summary>
    public double TopInset { get; set; }

    /// <summary>The screen's height in pixels, read when the popover opens (the chrome reads it from the page); null when unknown.</summary>
    public Func<double?>? ScreenHeight { get; set; }

    /// <summary>0.7.0: the Schedule tab's Locks (can move, resize, change row, overlap) and "Only between" dates. Off by default.</summary>
    public bool EditRules { get; set; }

    /// <summary>The chrome's parts, whose own sections the Schedule tab shows (Repeat) and Save applies in the same undo step.</summary>
    public IReadOnlyList<SchedulerChromePart>? Parts { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var cap = MaxResourceOptions;
        var inset = TopInset;
        var screen = ScreenHeight;
        var calendars = Calendars;
        var rules = EditRules;
        var chromeParts = Parts ?? [];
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
                h => Editor(m, h, args, shown, refocus, Keys, cap, calendars, inset, screen?.Invoke() ?? 0, rules, chromeParts)));
    }

    /// <summary>One opening of the editor (compared by reference: two equal requests are two openings).</summary>
    private sealed class Shown(EditRequestArgs args)
    {
        public EditRequestArgs Args { get; } = args;

        /// <summary>Closes it without changes (the request was taken back).</summary>
        public Action? Close { get; set; }
    }

    private static Node Editor(TimelineModel m, Shown h, Signal<EditRequestArgs?> args, Signal<Shown?> shown, Action refocus, Func<string[]> keysOf, int cap,
        IReadOnlyList<(string Name, WorkCalendar Calendar)>? calendars, double inset, double screen, bool rules, IReadOnlyList<SchedulerChromePart> chromeParts)
    {
        var a = h.Args;
        var s = m.Schedule;
        var id = a.EventId;
        var e = s.Events[id];
        var keys = keysOf();
        var sheet = SchedulerSurface.UseSheet();
        var draft = new SchedulerEventDraft(m, id, keys, calendars, rules);
        // The parts' sections (Repeat): one each for this opening.
        var sections = chromeParts.Select(p => p.EditorSection(m, id)).Where(x => x is not null).Select(x => x!).ToList();
        bool Valid() => draft.Valid() && sections.All(x => x.Error() is null);
        string? Mark(string tab) => tab == "schedule" && sections.Any(x => x.Error() is not null) ? "error" : draft.Mark(tab);
        Content Title() => Span(
            Class("contents"),
            Text(() => m.T(ChromeText.EditEvent)),
            SchedulerEditorTabs.LockBadge(m, id),
            Div([Class("contents"), .. sections.Select(x => x.TitleBadge()).Where(b => b is not null).Select(b => (Content)b!)]));

        // Opened once it is on the page, not while it is built: the surface's portal then exists before
        // the ones its own popups (the resource list, the calendar) make, so they stack above it.
        var open = new Signal<bool>(false);
        var closed = false;
        BzInputText? nameInput = null;
        var touched = false;
        var tab = new Signal<string?>("general");
        Timers.After(1, () =>
        {
            if (ReferenceEquals(shown.Peek(), h) && !closed)
            {
                open.Value = true;
                // The name takes the focus once the surface is placed and visible (the popover first
                // focuses its first control, and a hidden input cannot take it): asked again a few times
                // while the surface settles, until a key or a press inside says the person has begun.
                // Not in a sheet: on a phone that would raise the keyboard over half of it.
                foreach (var delay in sheet ? Array.Empty<int>() : new[] { 60, 150, 350, 700 })
                {
                    Timers.After(delay, () =>
                    {
                        if (!closed && !touched && tab.Peek() == "general")
                        {
                            nameInput?.Focus();
                        }
                    });
                }
            }
        });
        var refused = new Signal<string?>(null);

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
                    EditKind.Link => $"Not allowed: change the links of “{e.Name}”.",
                    EditKind.Unlink => $"Not allowed: remove a link of “{e.Name}”.",
                    _ => resourceId == e.ResourceId ? $"Not allowed: change when “{e.Name}” runs." : $"Not allowed: move “{e.Name}” to {s.Resources[resourceId].Name}.",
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

            var c = draft.Changes();

            // Every change is asked about before any is made: all of it, or none.
            if ((c.Moves && !Allowed(EditKind.Move, c.ResourceId, e.Start, e.Work, e.Name))
                || (c.Resizes && !Allowed(EditKind.Resize, c.ResourceId, e.Start, c.Work, e.Name))
                || (c.Renames && !Allowed(EditKind.Rename, e.ResourceId, e.Start, e.Work, c.Name))
                || (c.Progresses && !Allowed(EditKind.Progress, e.ResourceId, e.Start, e.Work, e.Name, c.Done))
                || (c.Links && !Allowed(EditKind.Link, e.ResourceId, e.Start, e.Work, e.Name))
                || (c.Unlinks && !Allowed(EditKind.Unlink, e.ResourceId, e.Start, e.Work, e.Name)))
            {
                refused.Value = m.LastAction.Peek();
                return;
            }

            // One undo step for all of it, the parts' sections included.
            draft.Apply(sections.Count == 0 ? null : now =>
            {
                foreach (var x in sections)
                {
                    if (x.Changed())
                    {
                        x.Apply(now);
                    }
                }
            });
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

        // A tab, with a dot while something on it needs a fix (or a rule there is broken).
        Content Trigger(string value, Func<string> label) => new BzTabsTrigger
        {
            Value = value,
            Attributes = [Attr("data-scheduler", "editor-tab-" + value), Attr("data-mark", () => Mark(value))],
            ChildContent = new Slot(() => new Content[]
            {
                Span(Text(label)),
                Span(Class("bz-scheduler-tab-dot"), Attr("aria-hidden", "true"), Attr("data-mark", () => Mark(value)), Attr("hidden", () => Mark(value) is null ? "" : null)),
                Span(Class("bz-scheduler-sr"), Text(() => Mark(value) switch
                {
                    "error" => " " + m.T(ChromeText.NeedsFix),
                    "warn" => " " + m.T(ChromeText.RuleNotMetMark),
                    _ => "",
                })),
            }),
        };

        // The name takes the focus when the editor opens, not each time General is shown again.
        var first = true;
        Content Panel(string value, Func<Node> body) => new BzTabsContent
        {
            Value = value,
            Attributes = [Class("bz-scheduler-panel"), Attr("data-scheduler", "editor-panel-" + value)],
            ChildContent = new Slot(() => body()),
        };

        Node Body() => Form(
            Class("bz-scheduler-editor"),
            Attr("data-scheduler", "editor"),
            Attr("novalidate", ""),
            OnSubmit(_ => Save()),
            On("pointerdown", () => touched = true),
            On("keydown", () => touched = true),
            new BzTabs
            {
                Value = tab,
                PanelFocusable = false,
                Attributes = [Class("bz-scheduler-tabs"), Attr("data-scheduler", "editor-tabs")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzTabsList
                    {
                        AriaLabel = m.T(ChromeText.EventDetails),
                        Attributes = [Class("bz-scheduler-tabs-list")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Trigger("general", () => m.T(ChromeText.General)),
                            Trigger("schedule", () => m.T(ChromeText.ScheduleTab)),
                            Trigger("resources", () => m.T(ChromeText.ResourcesTab)),
                            Trigger("links", () => m.T(ChromeText.LinksTab)),
                        }),
                    },
                    Panel("general", () =>
                    {
                        // In a sheet the name does not take the focus (the keyboard would cover half the sheet).
                        var focus = first && !sheet;
                        first = false;
                        return SchedulerEditorTabs.General(m, draft, keys, cap, focus, focus ? i => nameInput = i : null);
                    }),
                    Panel("schedule", () => SchedulerEditorTabs.Schedule(m, draft, sections)),
                    Panel("resources", () => SchedulerEditorTabs.Resources(draft, keys, cap)),
                    Panel("links", () => SchedulerEditorTabs.Links(m, draft, cap)),
                }),
            },
            Summary(m, id),
            P(
                Class("bz-scheduler-refused"),
                Attr("role", "alert"),
                Attr("hidden", () => refused.Value is null ? "" : null),
                Text(() => refused.Value ?? "")),
            P(
                Class("bz-scheduler-hint bz-scheduler-blocked"),
                Attr("data-scheduler", "editor-blocked"),
                Attr("aria-live", "polite"),
                Text(() => Valid() ? "" : m.T(ChromeText.SaveWaits))),
            Div(
                Class("bz-scheduler-editor-footer"),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    OnClick = Delete,
                    Attributes = [Class("bz-scheduler-delete"), Attr("data-scheduler", "editor-delete")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Delete))),
                },
                Div(Class("bz-scheduler-spacer")),
                // A part's fuller editor (BlaizioNw.Scheduler.EventDialog): this one closes, that one opens on the event.
                chromeParts.Select(p => p.FullEditor(m)).FirstOrDefault(f => f is not null) is { } full
                    ? new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        OnClick = () =>
                        {
                            Close(focus: false);
                            Timers.After(260, () => full(id));
                        },
                        Attributes = [Class("bz-scheduler-more-options"), Attr("data-scheduler", "editor-more-options"), Attr("aria-haspopup", "dialog")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.MoreOptions))),
                    }
                    : Spread(),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => Close(focus: true),
                    Attributes = [Attr("data-scheduler", "editor-cancel")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    Type = "submit",
                    Disabled = new Prop<bool>(() => !Valid()),
                    Attributes = [Attr("data-scheduler", "editor-save")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Save))),
                }));

        void Changed(bool isOpen)
        {
            if (!isOpen)
            {
                // Escape or a press outside: nothing is changed, and the selection stays.
                BzSchedulerMenu.Dismissed(m, () => Close(focus: true));
            }
        }

        if (sheet)
        {
            return new BzSchedulerSheet
            {
                Open = open,
                Model = m,
                OnOpenChange = Changed,
                Part = "editor-surface",
                Attributes = [Class("bz-scheduler-editor-sheet")],
                Title = new Slot(() => Span(Class("bz-scheduler-editor-title"), Title())),
                ChildContent = new Slot(() => Body()),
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
                        m.Dir(),
                        m.Lang(),
                        // Never taller than the room on its side: it scrolls inside instead.
                        double.IsInfinity(room) ? Spread() : Style(string.Create(CultureInfo.InvariantCulture, $"max-height:min(var(--bz-available-height, 100vh), {room:0}px)")),
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle
                            {
                                Attributes = [Class("bz-scheduler-editor-title")],
                                ChildContent = new Slot(() => Title()),
                            }),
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
                    : b.StartsWith("Overlaps", StringComparison.Ordinal) || b.StartsWith("Rule not met", StringComparison.Ordinal) || b.StartsWith("Misses", StringComparison.Ordinal) ? BadgeVariant.Destructive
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

        if (e.ConstraintViolated)
        {
            badges.Add("Rule not met");
        }

        if (e.MissesDeadline)
        {
            badges.Add("Misses its deadline");
        }

        if (e.IsPinned)
        {
            badges.Add("Pinned");
        }

        if (e.SegmentCount > 1)
        {
            badges.Add(e.SegmentCount.ToString(CultureInfo.InvariantCulture) + " parts");
        }

        if (e.AssignmentCount > 1)
        {
            badges.Add(e.AssignmentCount.ToString(CultureInfo.InvariantCulture) + " resources");
        }

        var waits = s.PredecessorsOf(id).Count;
        if (waits > 0)
        {
            badges.Add("Waits for " + waits.ToString(CultureInfo.InvariantCulture));
        }

        return badges;
    }
}
