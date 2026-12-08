using System.Linq;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The menu for a row of the resource grid or a group header, opened at the pointer from the timeline's
/// <c>OnRowContextMenu</c> hook: on a resource, its name, Show (or Hide) this row's histogram, Collapse
/// (or Expand) for a parent in a tree, and Level this resource; on a group header, Collapse (or Expand)
/// the group. The same Blaizio context menu as <see cref="BzSchedulerMenu"/>, with what would edit left
/// out while the timeline is read-only. Choosing an item or pressing Escape gives the focus back to the
/// timeline.
/// </summary>
public sealed class BzSchedulerRowMenu : Component
{
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The request: set it (the hook does) to open the menu there; null closes it.</summary>
    public Signal<RowContextMenuArgs?> Args { get; set; } = null!;

    /// <summary>Puts the focus back on the timeline (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    /// <summary>Where the toast after Level this resource goes; null: none.</summary>
    public IToastService? Toasts { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var toasts = Toasts;
        var open = new Signal<bool>(false);
        var shown = new Signal<RowContextMenuArgs?>(null);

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
                        Attr("data-scheduler", "row-menu"),
                        Attr("aria-label", () => shown.Value is { } a ? Title(m, a) : "Row"),
                        OnKeyDown(e =>
                        {
                            if (e.Key == "Escape")
                            {
                                BzSchedulerMenu.AfterKey(refocus);
                            }
                        }),
                    ],
                    ChildContent = new Slot(() => Each(
                        () => shown.Value is { } a ? [a] : Array.Empty<RowContextMenuArgs>(),
                        a => a,
                        a => Items(m, a, toasts, refocus, run =>
                        {
                            open.Value = false;
                            args.Value = null;
                            BzSchedulerMenu.AfterKey(() =>
                            {
                                refocus();
                                run();
                            });
                        }))),
                },
            }),
        }.Render();
    }

    private static string Title(TimelineModel m, RowContextMenuArgs a) =>
        a.Group ?? (a.ResourceId is int id && id >= 0 && id < m.Schedule.Resources.Count ? m.Schedule.Resources[id].Name : "Row");

    /// <summary>Whether a resource has rows under it in the timeline's tree.</summary>
    internal static bool HasChildren(TimelineModel m, int resourceId)
    {
        if (m.ParentOf.Peek() is not { } parentOf)
        {
            return false;
        }

        foreach (var r in m.Schedule.Resources)
        {
            if (parentOf(r) == resourceId)
            {
                return true;
            }
        }

        return false;
    }

    private static Node Items(TimelineModel m, RowContextMenuArgs a, IToastService? toasts, Action refocus, Action<Action> close)
    {
        var readOnly = m.ReadOnly.Peek();
        var items = new List<Content>();

        Content Item(string part, string label, Action run) => new BzContextMenuItem
        {
            Attributes = [Attr("data-scheduler", part)],
            OnSelect = e =>
            {
                e.PreventDefault();
                close(run);
            },
            ChildContent = new Slot(() => label),
        };

        var title = Title(m, a);
        items.Add(new BzContextMenuLabel
        {
            Attributes = [Class("bz-scheduler-menu-title"), Attr("title", title)],
            ChildContent = new Slot(() => title),
        });

        if (a.Group is { } group)
        {
            var folded = m.IsCollapsed(group);
            items.Add(Item(folded ? "row-expand" : "row-collapse", folded ? "Expand this group" : "Collapse this group", () =>
            {
                if (folded)
                {
                    m.Expand(group);
                }
                else
                {
                    m.Collapse(group);
                }
            }));
        }
        else if (a.ResourceId is int id && id >= 0 && id < m.Schedule.Resources.Count)
        {
            var histogram = m.HasHistogram(id);
            items.Add(Item(histogram ? "row-hide-histogram" : "row-show-histogram", histogram ? "Hide this row’s histogram" : "Show this row’s histogram", () => m.ShowHistogram(id, !histogram)));
            if (HasChildren(m, id))
            {
                var folded = m.IsCollapsed(id);
                items.Add(Item(folded ? "row-expand" : "row-collapse", folded ? "Expand" : "Collapse", () =>
                {
                    if (folded)
                    {
                        m.Expand(id);
                    }
                    else
                    {
                        m.Collapse(id);
                    }
                }));
            }

            if (!readOnly)
            {
                items.Add(new BzContextMenuSeparator());
                items.Add(Item("row-level", "Level this resource", () =>
                    SchedulerLevelControl.LevelAndTell(m, new LevelOptions { Resources = new[] { id } }, toasts, TimeSpan.FromSeconds(8), refocus, null)));
            }
        }

        return Div([Style("display:contents"), .. items]);
    }

    /// <summary>Opens the menu at the request's point, from inside the context menu (it needs its context).</summary>
    private sealed class Opener : Component
    {
        public Signal<RowContextMenuArgs?> Args { get; set; } = null!;

        public Signal<RowContextMenuArgs?> Shown { get; set; } = null!;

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
