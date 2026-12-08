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
/// Edit…, Rename, the previous and next event on its resource, Delete. On empty space: New event here
/// (four hours at the time under the pointer, then its name to type) and Go to today. What would edit
/// is left out while the timeline is read-only. Edits go the way the keyboard's do, so the timeline's
/// <c>CanEdit</c> hook is asked. Choosing an item or pressing Escape gives the focus back to the timeline.
/// </summary>
public sealed class BzSchedulerMenu : Component
{
    /// <summary>How long a new event from the menu is.</summary>
    public static readonly TimeSpan NewEventWork = TimeSpan.FromHours(4);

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
            }

            // The [ and ] keys' own path: select the event, then the key.
            items.Add(Item("previous", "Go to previous on this resource", "[", () => Key(m, id, "["), disabled: before is null));
            items.Add(Item("next", "Go to next on this resource", "]", () => Key(m, id, "]"), disabled: after is null));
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
                ChildContent = new Slot(() => s.Resources[a.ResourceId].Name + ", " + a.Time.ToString("ddd d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture)),
            });
            if (!readOnly)
            {
                items.Add(Item("new", "New event here", null, () => Create(m, a)));
            }

            items.Add(Item("today", "Go to today", null, m.GoToToday));
        }

        return Div([Style("display:contents"), .. items]);
    }

    /// <summary>A key on the timeline, as if pressed with <paramref name="id"/> selected.</summary>
    private static void Key(TimelineModel m, int id, string key)
    {
        if (m.Selected.Peek() != id)
        {
            m.Select(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        m.Command("key:" + key + ":");
    }

    /// <summary>Four hours at the time under the pointer on that resource, then its name to type.</summary>
    private static void Create(TimelineModel m, ContextMenuArgs a)
    {
        // Code edits skip CanEdit; this one is the user's, so ask it as the timeline would.
        if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(EditKind.Create, null, a.ResourceId, a.Time, NewEventWork, "New event")))
        {
            m.LastAction.Value = "Not allowed: add an event on " + m.Schedule.Resources[a.ResourceId].Name + ".";
            return;
        }

        if (m.Create(a.ResourceId, a.Time, NewEventWork) is int id)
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
