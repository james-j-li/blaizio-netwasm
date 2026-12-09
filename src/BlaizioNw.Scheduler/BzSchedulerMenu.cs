using System.Globalization;
using System.Linq;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The timeline's context menu, a Blaizio context menu opened at the pointer from the timeline's
/// <c>OnContextMenu</c> hook (right-click, long-press, the Menu key or Shift+F10). On an event: its name,
/// Edit…, Rename, Mark as done (or not done), Pin here (or Unpin), Split here (inside its work, a pause
/// of <see cref="SplitGap"/>), Add deadline here (when it has none), Copy, Cut, the previous and next event
/// on its resource, Delete. On one of several selected events: "5 events", Copy, Cut and "Delete 5 events". On empty
/// space: Paste here (when something was copied), New event here (four hours at the time under the
/// pointer, then its name to type), New milestone here, Go to today, Zoom to fit, and Zoom to selection
/// while something is selected (an event's menu has it too). What would edit is left out
/// while the timeline is read-only. Edits go the way the keyboard's do, so the timeline's <c>CanEdit</c>
/// hook is asked. Choosing an item or pressing Escape gives the focus back to the timeline.
/// </summary>
public sealed class BzSchedulerMenu : Component
{
    /// <summary>How long a new event from the menu is.</summary>
    public static readonly TimeSpan NewEventWork = TimeSpan.FromHours(4);

    /// <summary>How long an event split from the menu pauses (working time).</summary>
    public static readonly TimeSpan SplitGap = TimeSpan.FromHours(2);

    public TimelineModel Model { get; set; } = null!;

    /// <summary>The request: set it (the hook does) to open the menu there; null closes it.</summary>
    public Signal<ContextMenuArgs?> Args { get; set; } = null!;

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var open = new Signal<bool>(false);
        // What the menu shows: the last request, kept while it plays its exit animation.
        var shown = new Signal<ContextMenuArgs?>(null);

        return new BzContextMenu
        {
            Open = open,
            OnOpenChange = isOpen =>
            {
                if (!isOpen && args.Peek() is not null)
                {
                    args.Value = null;
                }
            },
            ChildContent = new Slot(() => new Content[]
            {
                new Opener { Args = args, Shown = shown, Open = open },
                new BzContextMenuContent
                {
                    Attributes =
                    [
                        Class("bz-scheduler-menu"),
                        Attr("data-scheduler", "menu"),
                        Attr("aria-label", () => shown.Value is { } a ? Title(m, a) : "Timeline"),
                        OnKeyDown(e =>
                        {
                            if (e.Key == "Escape")
                            {
                                AfterKey(refocus);
                            }
                        }),
                    ],
                    ChildContent = new Slot(() => Each(
                        () => shown.Value is { } a ? [a] : Array.Empty<ContextMenuArgs>(),
                        a => a,
                        a => Items(m, a, run =>
                        {
                            open.Value = false;
                            args.Value = null;
                            AfterKey(() =>
                            {
                                refocus();
                                run();
                            });
                        }))),
                },
            }),
        }.Render();
    }

    private static string Title(TimelineModel m, ContextMenuArgs a) => a.EventId is int id
        ? m.Schedule.Events[id].Name
        : m.Schedule.Resources[a.ResourceId].Name;

    /// <summary>
    /// After the key or click that chose has finished: the timeline listens for keys on the window, so
    /// focusing it while an Escape or Enter is still on its way would hand it that key too.
    /// </summary>
    internal static void AfterKey(Action action) => Timers.After(1, action);

    /// <summary>
    /// Runs <paramref name="close"/> after an Escape or outside press dismissed a surface, keeping the
    /// timeline's selection: the surface hands the focus back while the Escape is still on its way to
    /// the window, where the timeline takes it as "let go of the selection" (it does not look at
    /// whether the key was already used).
    /// </summary>
    internal static void Dismissed(TimelineModel m, Action close)
    {
        var primary = m.Selected.Peek();
        var kept = m.Selection.Value.Where(id => id != primary).ToList();
        if (primary is int p)
        {
            kept.Add(p);
        }

        var line = m.SelectedDependency.Peek();
        AfterKey(() =>
        {
            close();
            if (kept.Count > 0 && m.Selected.Peek() is null)
            {
                m.SelectMany(kept);
            }

            if (line is not null && m.SelectedDependency.Peek() is null && m.Schedule.DependencyOf(line.Value.From, line.Value.To) is not null)
            {
                m.SelectedDependency.Value = line;
            }
        });
    }

    private static Node Items(TimelineModel m, ContextMenuArgs a, Action<Action> close)
    {
        var s = m.Schedule;
        var readOnly = m.ReadOnly.Peek();
        var items = new List<Content>();

        // Closes, gives the focus back, then acts (so a rename box or the editor can take the focus).
        Content Item(string part, string label, string? keys, Action run, bool destructive = false, bool disabled = false) =>
            new BzContextMenuItem
            {
                Variant = destructive ? MenuItemVariant.Destructive : MenuItemVariant.Default,
                Disabled = disabled,
                Attributes = [Attr("data-scheduler", part)],
                OnSelect = e =>
                {
                    e.PreventDefault();
                    close(run);
                },
                ChildContent = new Slot(() => new Content[]
                {
                    label,
                    keys is null ? Spread() : new BzContextMenuShortcut { ChildContent = new Slot(() => keys) },
                }),
            };

        if (a.EventId is int id && !s.Events[id].IsRemoved)
        {
            var e = s.Events[id];
            // Asked as the timeline would ask about a move: pinning and splitting place the event.
            bool MayMove()
            {
                if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(EditKind.Move, id, e.ResourceId, e.Start, e.Work, e.Name)))
                {
                    m.LastAction.Value = "Not allowed: move “" + e.Name + "”.";
                    return false;
                }

                return true;
            }

            // The timeline made the event the primary one of the selection (or selected it alone).
            var count = m.Selected.Peek() == id ? Math.Max(1, m.SelectionCount) : 1;
            if (count > 1)
            {
                // One of several selected: what applies to all of them, the way the keys do it.
                var title = SchedulerFormat.Events(count);
                items.Add(new BzContextMenuLabel
                {
                    Attributes = [Class("bz-scheduler-menu-title")],
                    ChildContent = new Slot(() => title),
                });
                items.Add(Item("copy", "Copy", "Ctrl+C", () => m.Command("copy")));
                items.Add(Item("zoom-selection", "Zoom to selection", null, () => m.ZoomToSelection()));
                if (!readOnly)
                {
                    items.Add(Item("cut", "Cut", "Ctrl+X", () => m.Command("cut")));
                    items.Add(new BzContextMenuSeparator());
                    items.Add(Item("delete", "Delete " + title, "Del", () => m.Command("key:Delete:"), destructive: true));
                }

                return Div([Style("display:contents"), .. items]);
            }

            var (before, after) = Neighbours(s, e);
            items.Add(new BzContextMenuLabel
            {
                Attributes = [Class("bz-scheduler-menu-title"), Attr("title", e.Name)],
                ChildContent = new Slot(() => e.Name),
            });
            if (!readOnly)
            {
                items.Add(Item("edit", "Edit…", "Enter Enter", () => m.RequestEdit(id)));
                items.Add(Item("rename", "Rename", "F2", () => m.StartRename(id)));
                if (!e.IsMilestone)
                {
                    // The progress grip's own path: CanEdit is asked about it.
                    var done = e.PercentDone >= 1;
                    items.Add(Item(done ? "not-done" : "done", done ? "Mark as not done" : "Mark as done", null,
                        () => m.Command(string.Create(CultureInfo.InvariantCulture, $"progress:{id}:{(done ? 0 : 1)}"))));
                }
            }

            if (!readOnly)
            {
                // Where it stays, where it pauses, when it is due: at the point the menu was opened at.
                var at = SchedulerFormat.QuarterHour(a.Time);
                var splitHere = !e.IsMilestone && at > e.Start && at < e.End;
                items.Add(new BzContextMenuSeparator());
                items.Add(e.IsPinned
                    ? Item("unpin", "Unpin", null, () => m.Unpin(id))
                    : Item("pin", "Pin here", null, () =>
                    {
                        if (MayMove())
                        {
                            m.Pin(id);
                        }
                    }));
                if (splitHere)
                {
                    items.Add(Item("split", "Split here", null, () =>
                    {
                        if (MayMove())
                        {
                            m.Split(id, at, SplitGap);
                        }
                    }));
                }

                if (e.Deadline is null)
                {
                    items.Add(Item("deadline", "Add deadline here", null, () => m.SetDeadline(id, at)));
                }
            }

            items.Add(new BzContextMenuSeparator());
            items.Add(Item("copy", "Copy", "Ctrl+C", () => Select(m, id, () => m.Command("copy"))));
            if (!readOnly)
            {
                items.Add(Item("cut", "Cut", "Ctrl+X", () => Select(m, id, () => m.Command("cut"))));
            }

            // The [ and ] keys' own path: select the event, then the key.
            items.Add(Item("previous", "Go to previous on this resource", "[", () => Key(m, id, "["), disabled: before is null));
            items.Add(Item("next", "Go to next on this resource", "]", () => Key(m, id, "]"), disabled: after is null));
            items.Add(Item("zoom-selection", "Zoom to selection", null, () => m.ZoomToSelection()));
            if (!readOnly)
            {
                items.Add(new BzContextMenuSeparator());
                items.Add(Item("delete", "Delete", "Del", () => Key(m, id, "Delete"), destructive: true));
            }
        }
        else
        {
            items.Add(new BzContextMenuLabel
            {
                Attributes = [Class("bz-scheduler-menu-title")],
                ChildContent = new Slot(() => s.Resources[a.ResourceId].Name + ", " + a.Time.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture)),
            });
            if (!readOnly)
            {
                if (m.CanPaste)
                {
                    // Ctrl+V's own path, at the point the menu was opened at.
                    items.Add(Item("paste", "Paste here", "Ctrl+V", () => m.Command(string.Create(CultureInfo.InvariantCulture,
                        $"paste:{m.X(a.Time):0.##}:{m.RowTop(a.ResourceId) + 2}"))));
                }

                items.Add(Item("new", "New event here", null, () => Create(m, a, NewEventWork, "New event")));
                items.Add(Item("new-milestone", "New milestone here", null, () => Create(m, a, TimeSpan.Zero, "Milestone")));
            }

            items.Add(Item("today", "Go to today", null, m.GoToToday));
            items.Add(Item("zoom-fit", "Zoom to fit", "Ctrl+0", () => m.ZoomToFit()));
            if (m.SelectionCount > 0)
            {
                items.Add(Item("zoom-selection", "Zoom to selection", null, () => m.ZoomToSelection()));
            }
        }

        return Div([Style("display:contents"), .. items]);
    }

    /// <summary>A key on the timeline, as if pressed with <paramref name="id"/> selected.</summary>
    private static void Key(TimelineModel m, int id, string key) => Select(m, id, () => m.Command("key:" + key + ":"));

    /// <summary>Selects <paramref name="id"/> alone (unless it already is the selection), then runs <paramref name="then"/>.</summary>
    private static void Select(TimelineModel m, int id, Action then)
    {
        if (m.Selected.Peek() != id || m.SelectionCount > 1)
        {
            m.Select(id.ToString(CultureInfo.InvariantCulture));
        }

        then();
    }

    /// <summary>An event (four hours) or a milestone (no work) at the time under the pointer on that resource, then its name to type.</summary>
    private static void Create(TimelineModel m, ContextMenuArgs a, TimeSpan work, string name)
    {
        // Code edits skip CanEdit; this one is the user's, so ask it as the timeline would.
        if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(EditKind.Create, null, a.ResourceId, a.Time, work, name)))
        {
            m.LastAction.Value = "Not allowed: adding " + (work == TimeSpan.Zero ? "a milestone" : "an event") + " on " + m.Schedule.Resources[a.ResourceId].Name + ".";
            return;
        }

        if (m.Create(a.ResourceId, a.Time, work, name) is int id)
        {
            m.StartRename(id);
        }
    }

    /// <summary>The events just before and after <paramref name="e"/> on its resource, by start.</summary>
    internal static (ScheduledEvent? Before, ScheduledEvent? After) Neighbours(Schedule s, ScheduledEvent e)
    {
        var list = s.EventsOn(e.ResourceId);
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].Id == e.Id)
            {
                return (i > 0 ? list[i - 1] : null, i + 1 < list.Count ? list[i + 1] : null);
            }
        }

        return (null, null);
    }

    /// <summary>Opens the menu at the request's point: it needs the context menu's own context, so it sits inside it.</summary>
    private sealed class Opener : Component
    {
        public Signal<ContextMenuArgs?> Args { get; set; } = null!;

        public Signal<ContextMenuArgs?> Shown { get; set; } = null!;

        public Signal<bool> Open { get; set; } = null!;

        protected override Node Build()
        {
            var menu = ContextMenuContext.Current;
            var args = Args;
            var shown = Shown;
            var open = Open;
            _ = new Effect(() =>
            {
                if (args.Value is { } a)
                {
                    shown.Value = a;
                    menu.OpenAtPoint(new MenuPoint(a.ClientX, a.ClientY));
                }
                else if (open.Peek())
                {
                    open.Value = false;
                }
            });
            return Span(Attr("hidden", ""));
        }
    }
}
