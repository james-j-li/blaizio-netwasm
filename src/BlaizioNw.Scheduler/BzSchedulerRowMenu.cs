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
        // On a phone: a sheet, one per request.
        var sheet = new Signal<(RowContextMenuArgs Args, Signal<bool> Open)?>(null);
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
                        if (sheet.Peek() is { } now && ReferenceEquals(now.Args, h.Args))
                        {
                            sheet.Value = null;
                        }
                    });
                }
            }
            else if (SchedulerSurface.UseSheet())
            {
                sheet.Value = (a, new Signal<bool>(false));
            }
        });

        void Choose(Action run)
        {
            open.Value = false;
            args.Value = null;
            BzSchedulerMenu.AfterKey(() =>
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
                            a => SchedulerMenuSheet.Items(Entries(m, a, toasts, refocus), Choose))),
                    },
                }),
            },
            Each(
                () => sheet.Value is { } h ? [h] : Array.Empty<(RowContextMenuArgs Args, Signal<bool> Open)>(),
                h => h.Args,
                h =>
                {
                    var a = h.Args;
                    Timers.After(1, () => h.Open.Value = ReferenceEquals(args.Peek(), a));
                    var title = Title(m, a);
                    return new BzSchedulerSheet
                    {
                        Open = h.Open,
                        Model = m,
                        OnOpenChange = isOpen =>
                        {
                            if (!isOpen)
                            {
                                BzSchedulerMenu.Dismissed(m, () =>
                                {
                                    if (ReferenceEquals(args.Peek(), a))
                                    {
                                        args.Value = null;
                                    }
                                });
                            }
                        },
                        Part = "row-menu",
                        Attributes = [Class("bz-scheduler-menu-sheet"), Attr("aria-label", title)],
                        Title = new Slot(() => Span(Class("bz-scheduler-sheet-title-text"), title)),
                        ChildContent = new Slot(() => SchedulerMenuSheet.Rows(Entries(m, a, toasts, refocus), title, "row-menu-items", Choose)),
                    }.Render();
                }));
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

    internal static IReadOnlyList<SchedulerMenuEntry> Entries(TimelineModel m, RowContextMenuArgs a, IToastService? toasts, Action refocus)
    {
        var readOnly = m.ReadOnly.Peek();
        var items = new List<SchedulerMenuEntry>();

        static SchedulerMenuEntry Item(string part, string label, Action run) => new(part, label, run);

        var title = Title(m, a);
        items.Add(SchedulerMenuEntry.Title(title));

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
                items.Add(SchedulerMenuEntry.Separator);
                items.Add(Item("row-level", "Level this resource", () =>
                    SchedulerLevelControl.LevelAndTell(m, new LevelOptions { Resources = new[] { id } }, toasts, TimeSpan.FromSeconds(8), refocus, null)));
            }
        }

        return items;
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
                    if (SchedulerSurface.UseSheet())
                    {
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
