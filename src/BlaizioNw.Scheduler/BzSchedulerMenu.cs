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

    /// <summary>The chrome's parts, whose own items an event's menu lists (Edit series, Detach from series).</summary>
    public IReadOnlyList<SchedulerChromePart>? Parts { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var chromeParts = Parts ?? [];
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var open = new Signal<bool>(false);
        // What the menu shows: the last request, kept while it plays its exit animation.
        var shown = new Signal<ContextMenuArgs?>(null);
        // On a phone: a sheet, one per request (null while none).
        var sheet = new Signal<SheetShown?>(null);
        _ = new Effect(() =>
        {
            var a = args.Value;
            if (a is null)
            {
                if (sheet.Peek() is { } h)
                {
                    h.Open.Value = false;
                    Timers.After(300, () =>
                    {
                        if (ReferenceEquals(sheet.Peek(), h))
                        {
                            sheet.Value = null;
                        }
                    });
                }
            }
            else if (SchedulerSurface.UseSheet())
            {
                sheet.Value = new SheetShown(a);
            }
        });

        void Choose(Action run)
        {
            open.Value = false;
            args.Value = null;
            AfterKey(() =>
            {
                refocus();
                run();
            });
        }

        return Div(
            Style("display:contents"),
            new BzContextMenu
            {
                Open = open,
                OnOpenChange = isOpen =>
                {
                    if (!isOpen && args.Peek() is not null && sheet.Peek() is null)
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
                            m.Dir(),
                            m.Lang(),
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
                            a => SchedulerMenuSheet.Items(Entries(m, a, chromeParts), Choose))),
                    },
                }),
            },
            Each(
                () => sheet.Value is { } h ? [h] : Array.Empty<SheetShown>(),
                h => h,
                h => Sheet(m, h, args, sheet, refocus, chromeParts)));
    }

    /// <summary>One request shown as a sheet (compared by reference).</summary>
    internal sealed class SheetShown(ContextMenuArgs args)
    {
        public ContextMenuArgs Args { get; } = args;

        public Signal<bool> Open { get; } = new(false);
    }

    private static Node Sheet(TimelineModel m, SheetShown h, Signal<ContextMenuArgs?> args, Signal<SheetShown?> shown, Action refocus, IReadOnlyList<SchedulerChromePart> chromeParts)
    {
        var a = h.Args;
        // Opened once it is on the page (so that it animates in).
        Timers.After(1, () => h.Open.Value = ReferenceEquals(shown.Peek(), h) && ReferenceEquals(args.Peek(), a));

        // Letting go of the request closes the sheet (the effect in Build).
        void Gone()
        {
            if (ReferenceEquals(args.Peek(), a))
            {
                args.Value = null;
            }
        }

        void Choose(Action run)
        {
            Gone();
            AfterKey(() =>
            {
                refocus();
                run();
            });
        }

        var entries = Entries(m, a, chromeParts);
        var title = entries.FirstOrDefault(e => e.IsTitle)?.Label ?? Title(m, a);
        return new BzSchedulerSheet
        {
            Open = h.Open,
            Model = m,
            OnOpenChange = isOpen =>
            {
                if (!isOpen)
                {
                    // A swipe, the backdrop, Escape or Back: nothing is done, and the selection stays.
                    Dismissed(m, Gone);
                }
            },
            Part = "menu",
            Attributes = [Class("bz-scheduler-menu-sheet"), Attr("aria-label", title)],
            Title = new Slot(() => Span(Class("bz-scheduler-sheet-title-text"), title)),
            ChildContent = new Slot(() => SchedulerMenuSheet.Rows(entries, title, "menu-items", Choose)),
        }.Render();
    }

    private static string Title(TimelineModel m, ContextMenuArgs a) => a.EventId is int id
        ? m.Schedule.Events[id].IsRemoved ? "Event" : m.Schedule.Events[id].Name
        : m.Schedule.Resources[a.ResourceId].Name + ", " + a.Time.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture);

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

    internal static IReadOnlyList<SchedulerMenuEntry> Entries(TimelineModel m, ContextMenuArgs a, IReadOnlyList<SchedulerChromePart>? chromeParts = null)
    {
        string W(ChromeText key) => SchedulerChromeText.Get(m.Locale.Name, key);
        var s = m.Schedule;
        var readOnly = m.ReadOnly.Peek();
        var items = new List<SchedulerMenuEntry>();
        // Another view in the timeline's place (the calendar): the editor and the rename open there, and the timeline's own
        // zoom and paging are left out.
        ISchedulerView? view = null;
        foreach (var part in chromeParts ?? [])
        {
            view ??= part.ActiveView;
        }

        var timeline = view is null;

        // Each closes the menu, gives the focus back, then acts (so a rename box or the editor can take the focus).
        static SchedulerMenuEntry Item(string part, string label, string? keys, Action run, bool destructive = false, bool disabled = false) =>
            new(part, label, run, keys, destructive, disabled);

        // A long press: the timeline's touch actions (ContextMenuArgs.Actions) stand in for the items that would need a
        // key or a modifier, each once, through RunTouchAction. A mouse keeps the items as they were.
        var touch = a.Touch;
        void Swap(TouchActions flag, Func<SchedulerMenuEntry>? desktop)
        {
            if (!touch)
            {
                if (desktop is not null)
                {
                    items.Add(desktop());
                }

                return;
            }

            if (SchedulerFormat.TouchActionItem((int)a.Actions, (int)flag) is { } t)
            {
                // The timeline's own name for the action in its language (English keeps the chrome's words).
                var label = m.Locale.Name == "en" ? t.Label : m.Locale.ActionName(flag);
                items.Add(new(t.Part, label, () => m.RunTouchAction(flag, a), null, Destructive: flag == TouchActions.Delete));
            }
        }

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
                items.Add(SchedulerMenuEntry.Title(title));
                Swap(TouchActions.Copy, () => Item("copy", W(ChromeText.Copy), "Ctrl+C", () => m.Command("copy")));
                if (timeline)
                {
                    items.Add(Item("zoom-selection", W(ChromeText.ZoomToSelection), null, () => m.ZoomToSelection()));
                }

                Swap(TouchActions.Cut, readOnly ? null : () => Item("cut", W(ChromeText.Cut), "Ctrl+X", () => m.Command("cut")));
                if (!readOnly)
                {
                    items.Add(SchedulerMenuEntry.Separator);
                }

                Swap(TouchActions.Delete, readOnly ? null : () => Item("delete", "Delete " + title, "Del", () => m.Command("key:Delete:"), destructive: true));

                return items;
            }

            var (before, after) = Neighbours(s, e);
            items.Add(SchedulerMenuEntry.Title(e.Name));
            Swap(TouchActions.Edit, readOnly ? null : () => Item("edit", W(ChromeText.EditMenu), "Enter Enter", () => _ = view?.RequestEdit(id) ?? m.RequestEdit(id)));
            Swap(TouchActions.Rename, readOnly ? null : () => Item("rename", W(ChromeText.Rename), "F2", () =>
            {
                if (view is not null)
                {
                    view.StartRename(id);
                }
                else
                {
                    m.StartRename(id);
                }
            }));
            if (!readOnly)
            {
                if (!e.IsMilestone)
                {
                    // The progress grip's own path: CanEdit is asked about it.
                    var done = e.PercentDone >= 1;
                    items.Add(Item(done ? "not-done" : "done", done ? W(ChromeText.MarkNotDone) : W(ChromeText.MarkDone), null,
                        () => m.Command(string.Create(CultureInfo.InvariantCulture, $"progress:{id}:{(done ? 0 : 1)}"))));
                }
            }

            Swap(TouchActions.SelectSeveral, null);

            if (!readOnly)
            {
                // Where it stays, where it pauses, when it is due: at the point the menu was opened at.
                var at = SchedulerFormat.QuarterHour(a.Time);
                var splitHere = !e.IsMilestone && at > e.Start && at < e.End;
                items.Add(SchedulerMenuEntry.Separator);
                if (e.IsPinned)
                {
                    Swap(TouchActions.Unpin, () => Item("unpin", W(ChromeText.Unpin), null, () => m.Unpin(id)));
                }
                else
                {
                    // On touch "Pin here" pins the event where the next drag drops it (the Alt-drag's stand-in).
                    Swap(TouchActions.PinHere, () => Item("pin", W(ChromeText.PinHere), null, () =>
                    {
                        if (MayMove())
                        {
                            m.Pin(id);
                        }
                    }));
                }

                Swap(TouchActions.MoveWhole, null);
                if (splitHere)
                {
                    items.Add(Item("split", W(ChromeText.SplitHere), null, () =>
                    {
                        if (MayMove())
                        {
                            m.Split(id, at, SplitGap);
                        }
                    }));
                }

                if (e.Deadline is null)
                {
                    items.Add(Item("deadline", W(ChromeText.AddDeadlineHere), null, () => m.SetDeadline(id, at)));
                }
            }

            // The parts' own (Edit series, Detach from series).
            var own = new List<SchedulerMenuEntry>();
            foreach (var part in chromeParts ?? [])
            {
                foreach (var item in part.EventMenuItems(m, a, id))
                {
                    own.Add(new(item.Part, item.Label, item.Run, null, item.Destructive));
                }
            }

            if (own.Count > 0)
            {
                items.Add(SchedulerMenuEntry.Separator);
                items.AddRange(own);
            }

            items.Add(SchedulerMenuEntry.Separator);
            Swap(TouchActions.Copy, () => Item("copy", W(ChromeText.Copy), "Ctrl+C", () => Select(m, id, () => m.Command("copy"))));
            Swap(TouchActions.Cut, readOnly ? null : () => Item("cut", W(ChromeText.Cut), "Ctrl+X", () => Select(m, id, () => m.Command("cut"))));

            // The [ and ] keys' own path: select the event, then the key.
            if (timeline)
            {
                items.Add(Item("previous", W(ChromeText.PreviousOnRow), "[", () => Key(m, id, "["), disabled: before is null));
                items.Add(Item("next", W(ChromeText.NextOnRow), "]", () => Key(m, id, "]"), disabled: after is null));
                items.Add(Item("zoom-selection", W(ChromeText.ZoomToSelection), null, () => m.ZoomToSelection()));
            }

            if (!readOnly)
            {
                items.Add(SchedulerMenuEntry.Separator);
            }

            Swap(TouchActions.Delete, readOnly ? null : () => Item("delete", W(ChromeText.Delete), "Del", () => Key(m, id, "Delete"), destructive: true));
        }
        else
        {
            items.Add(SchedulerMenuEntry.Title(s.Resources[a.ResourceId].Name + ", " + a.Time.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture)));
            // Ctrl+V's own path, at the point the menu was opened at.
            Swap(TouchActions.Paste, readOnly || !m.CanPaste ? null : () => Item("paste", W(ChromeText.PasteHere), "Ctrl+V", () => m.Command(string.Create(CultureInfo.InvariantCulture,
                $"paste:{m.X(a.Time):0.##}:{m.RowTop(a.ResourceId) + 2}"))));
            if (!readOnly)
            {
                items.Add(Item("new", W(ChromeText.NewEventHere), null, () => Create(m, a, NewEventWork, W(ChromeText.NewEvent), view)));
            }

            Swap(TouchActions.Milestone, readOnly ? null : () => Item("new-milestone", W(ChromeText.NewMilestoneHere), null, () => Create(m, a, TimeSpan.Zero, W(ChromeText.Milestone), view)));

            items.Add(Item("today", W(ChromeText.GoToToday), null, view is null ? m.GoToToday : view.GoToToday));
            if (timeline)
            {
                items.Add(Item("zoom-fit", W(ChromeText.ZoomToFit), "Ctrl+0", () => m.ZoomToFit()));
            }

            if (timeline && m.SelectionCount > 0)
            {
                items.Add(Item("zoom-selection", W(ChromeText.ZoomToSelection), null, () => m.ZoomToSelection()));
            }
        }

        return items;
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
    private static void Create(TimelineModel m, ContextMenuArgs a, TimeSpan work, string name, ISchedulerView? view)
    {
        // Code edits skip CanEdit; this one is the user's, so ask it as the timeline would.
        if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(EditKind.Create, null, a.ResourceId, a.Time, work, name)))
        {
            m.LastAction.Value = "Not allowed: adding " + (work == TimeSpan.Zero ? "a milestone" : "an event") + " on " + m.Schedule.Resources[a.ResourceId].Name + ".";
            return;
        }

        if (m.Create(a.ResourceId, a.Time, work, name) is int id)
        {
            if (view is not null)
            {
                view.StartRename(id);
            }
            else
            {
                m.StartRename(id);
            }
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
                    if (SchedulerSurface.UseSheet())
                    {
                        // A phone: the sheet shows it (BzSchedulerMenu.Build).
                        return;
                    }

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
