using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Sources;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>One thing still to plan: its key (unique in the list), its name, how long it takes, and a line about it.</summary>
public sealed record SchedulerBacklogItem(string Key, string Name, TimeSpan Work)
{
    /// <summary>A line under the name ("a fitter", "for Ana"), or null.</summary>
    public string? Detail { get; init; }

    /// <summary>The bar colour (0-7) shown beside it, or null.</summary>
    public int? Colour { get; init; }

    /// <summary>Whatever the host keeps with it.</summary>
    public object? Tag { get; init; }
}

/// <summary>The options of <see cref="BzSchedulerBacklog"/>.</summary>
public sealed class SchedulerBacklogOptions
{
    /// <summary>The list's title; null: "Unplanned" in the timeline's language.</summary>
    public string? Title { get; init; }

    /// <summary>
    /// Why <paramref name="item"/> may not land where it is (shown while it is carried there), or null when it may. Asked as
    /// the item moves over a new row or time.
    /// </summary>
    public Func<ExternalDropArgs, SchedulerBacklogItem, string?>? Refuse { get; init; }

    /// <summary>An item was planned: the event made for it (by id). The item leaves the list; Undo brings it back.</summary>
    public Action<SchedulerBacklogItem, int>? OnPlanned { get; init; }

    /// <summary>How long the bar drawn under the pointer is (2 hours by default; the event made is the item's own length).</summary>
    public TimeSpan PreviewWork { get; init; } = TimeSpan.FromHours(2);

    /// <summary>A finger's long press before an item lifts, in ms (400); a swipe before that scrolls the list.</summary>
    public int LongPress { get; init; } = 400;

    /// <summary>A search field over the list (default on).</summary>
    public bool Search { get; init; } = true;
}

/// <summary>
/// The unplanned list (<see cref="SchedulerBacklogExtensions.UseBacklog"/>): things to plan, dragged onto the timeline with a
/// mouse, a finger's long press or the keyboard (Enter, the arrows, Enter). Each shows its length; a place the host refuses
/// says why while the item is over it; a planned item leaves the list, and Undo puts it back. Put <see cref="Panel"/> beside
/// the timeline: on a wide screen it is a column (the toolbar's Unplanned button shows and hides it), on a phone a drawer
/// from the bottom that gets out of the way while an item is carried.
/// </summary>
public sealed class BzSchedulerBacklog : SchedulerChromePart
{
    private static int _count;
    private readonly SchedulerBacklogOptions _options;
    private readonly string _uid = "bz-backlog-" + (++_count).ToString(CultureInfo.InvariantCulture);
    private readonly List<(SchedulerBacklogItem Item, int EventId)> _placed = [];
    private readonly Signal<int> _changed = new(0);
    private readonly Signal<string> _refused = new("");
    private readonly Signal<string> _said = new("");

    public BzSchedulerBacklog(IEnumerable<SchedulerBacklogItem> items, SchedulerBacklogOptions? options = null)
    {
        Items = new Signal<IReadOnlyList<SchedulerBacklogItem>>([.. items]);
        _options = options ?? new SchedulerBacklogOptions();
        Open = new Signal<bool>(!SchedulerChromeKit.UseSheet());
    }

    /// <summary>Everything the list was given (planned or not); set it to change the list.</summary>
    public Signal<IReadOnlyList<SchedulerBacklogItem>> Items { get; }

    /// <summary>Whether the list shows (a wide screen: the column; a phone: the drawer is up).</summary>
    public Signal<bool> Open { get; }

    /// <summary>The items not yet planned, in their order.</summary>
    public IReadOnlyList<SchedulerBacklogItem> Unplanned
    {
        get
        {
            _ = _changed.Value;
            var planned = PlannedKeys();
            return [.. Items.Value.Where(i => !planned.Contains(i.Key))];
        }
    }

    /// <summary>The selector of the list's items (for <see cref="ExternalDrag"/>).</summary>
    public string ItemSelector => "[data-backlog=\"" + _uid + "\"] [data-drag-key]";

    public override SchedulerToolbarItem? ToolbarItem(TimelineModel m) => new(BzSchedulerToolbar.Tip(m, new BzButton
    {
        Variant = ButtonVariant.Outline,
        Size = ButtonSize.Sm,
        OnClick = () => Open.Value = !Open.Peek(),
        Attributes =
        [
            Attr("data-scheduler", "backlog-toggle"),
            Attr("aria-pressed", () => Open.Value ? "true" : "false"),
            Attr("aria-controls", _uid),
            Attr("aria-label", () => TitleOf(m) + " · " + m.F(ChromeText.ToPlan, Num(Unplanned.Count))),
        ],
        ChildContent = new Slot(() => new Content[]
        {
            new BzIcon { Icon = SchedulerIcons.List },
            Span(Class("bz-scheduler-count bz-scheduler-count-quiet"), Attr("hidden", () => Unplanned.Count > 0 ? null : ""), Text(() => Num(Unplanned.Count))),
        }),
    }, () => Open.Value ? m.T(ChromeText.HideList) : m.T(ChromeText.ShowList)), WideOnly: true);

    public override Node? Overlay(TimelineModel m) => Div(
        Class("bz-scheduler-refusal"),
        Attr("data-scheduler", "backlog-refusal"),
        m.Dir(),
        Attr("role", "status"),
        Attr("hidden", () => _refused.Value.Length > 0 ? null : ""),
        new BzIcon { Icon = BzGlyphs.AlertCircle },
        Span(Text(() => m.F(ChromeText.CantGoHere, _refused.Value))));

    /// <summary>The list itself: put it beside the timeline (a flex row), or anywhere on the page.</summary>
    public Node Panel(TimelineModel m) => new BacklogPanel { Backlog = this, Model = m }.Render();

    private string TitleOf(TimelineModel m) => _options.Title ?? m.T(ChromeText.Unplanned);

    private HashSet<string> PlannedKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (Chrome?.Model is not { } m)
        {
            return keys;
        }

        var events = m.Schedule.Events;
        foreach (var (item, id) in _placed)
        {
            if ((uint)id < (uint)events.Count && !events[id].IsRemoved)
            {
                keys.Add(item.Key);
            }
        }

        return keys;
    }

    private SchedulerBacklogItem? Find(string key) => Items.Peek().FirstOrDefault(i => i.Key == key);

    internal static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    internal static string Hours(TimelineModel m, TimeSpan work) =>
        m.F(ChromeText.DurationHours, work.TotalHours.ToString(work.TotalHours % 1 == 0 ? "0" : "0.#", CultureInfo.InvariantCulture));

    /// <summary>The drag: made when the panel is first shown, let go when it goes.</summary>
    internal ExternalDrag Drag(TimelineModel m) => ExternalDrag.Make(ItemSelector, key => Find(key), new ExternalDragOptions
    {
        Target = m,
        Work = _options.PreviewWork,
        LongPress = _options.LongPress,
        AcceptDrop = a =>
        {
            var why = a.Payload is SchedulerBacklogItem item ? _options.Refuse?.Invoke(a, item) : null;
            if ((_refused.Peek() ?? "") != (why ?? ""))
            {
                _refused.Value = why ?? "";
            }

            if (why is not null)
            {
                _said.Value = m.F(ChromeText.CantGoHere, why);
            }

            return why is null;
        },
        OnExternalDragLeave = _ => _refused.Value = "",
        OnExternalDrop = a =>
        {
            _refused.Value = "";
            if (a.Payload is not SchedulerBacklogItem item)
            {
                return;
            }

            a.Create = new ExternalCreate(item.Name, item.Work);
            // The timeline makes it right after this returns (one undo step): then the item leaves the list.
            Timers.After(1, () =>
            {
                if (a.CreatedId is { } id)
                {
                    _placed.Add((item, id));
                    _changed.Value = _changed.Peek() + 1;
                    var row = (uint)a.ResourceId < (uint)m.Schedule.Resources.Count ? m.Schedule.Resources[a.ResourceId].Name : "";
                    _said.Value = m.F(ChromeText.Planned, item.Name, row);
                    _options.OnPlanned?.Invoke(item, id);
                }
            });
        },
    });

    /// <summary>Undo and Redo bring planned items back and take them away again: the schedule's own change says so
    /// (an undo can land after the revision moved), checked a tick later when the edit is whole.</summary>
    internal Action Follow(TimelineModel m)
    {
        var queued = false;
        void Changed(ChangeSet _)
        {
            // Nothing planned from here: nothing to bring back.
            if (queued || _placed.Count == 0)
            {
                return;
            }

            queued = true;
            Timers.After(1, () =>
            {
                queued = false;
                _changed.Value = _changed.Peek() + 1;
            });
        }

        m.Schedule.Changed += Changed;
        return () => m.Schedule.Changed -= Changed;
    }

    /// <summary>The panel, a component so that the drag lives as long as it is shown.</summary>
    private sealed class BacklogPanel : Component
    {
        public BzSchedulerBacklog Backlog { get; set; } = null!;

        public TimelineModel Model { get; set; } = null!;

        protected override Node Build()
        {
            var b = Backlog;
            var m = Model;
            var drag = b.Drag(m);
            OnCleanup(drag.Dispose);
            OnCleanup(b.Follow(m));
            var query = new Signal<string>("");
            var titleId = b._uid + "-title";

            IReadOnlyList<SchedulerBacklogItem> Shown()
            {
                var q = query.Value.Trim();
                var list = b.Unplanned;
                return q.Length == 0 ? list : [.. list.Where(i => i.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
                    || (i.Detail?.Contains(q, StringComparison.CurrentCultureIgnoreCase) ?? false))];
            }

            Node Item(SchedulerBacklogItem i) => Li(
                Class("bz-scheduler-backlog-item"),
                Attr("data-drag-key", i.Key),
                Attr("data-drag-label", i.Name),
                Attr("tabindex", "0"),
                Attr("aria-describedby", b._uid + "-hint"),
                Span(Class("bz-scheduler-dot"), Attr("data-colour", i.Colour is { } c ? Num(c) : "none"), Attr("aria-hidden", "true")),
                Div(
                    Class("bz-scheduler-backlog-text"),
                    Span(Class("bz-scheduler-backlog-name"), i.Name),
                    i.Detail is null ? Spread() : Span(Class("bz-scheduler-hint"), i.Detail)),
                new BzBadge { Variant = BadgeVariant.Secondary, Attributes = [Class("bz-scheduler-backlog-work")], ChildContent = new Slot(() => Text(() => Hours(m, i.Work))) },
                Span(Class("bz-scheduler-backlog-grip"), Attr("aria-hidden", "true"), new BzIcon { Icon = BzGlyphs.GripVertical }));

            return El("aside",
                Id(b._uid),
                Class("bz-scheduler-backlog"),
                Attr("data-backlog", b._uid),
                Attr("data-scheduler", "backlog"),
                Attr("data-open", () => b.Open.Value ? "true" : "false"),
                Attr("aria-labelledby", titleId),
                m.Dir(),
                m.Lang(),
                // A phone: the list is closed to this button at the foot of the screen.
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    OnClick = () =>
                    {
                        b.Open.Value = true;
                        // The drawer covers the bottom of the screen: the chart's first rows go above it, where a job is carried to.
                        b.Chrome?.RevealTimeline();
                    },
                    Attributes = [Class("bz-scheduler-backlog-pill"), Attr("data-scheduler", "backlog-open"), Attr("aria-expanded", "false"), Attr("aria-controls", b._uid + "-body")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzIcon { Icon = SchedulerIcons.List },
                        Text(() => b.TitleOf(m)),
                        Span(Class("bz-scheduler-count"), Attr("hidden", () => b.Unplanned.Count > 0 ? null : ""), Text(() => Num(b.Unplanned.Count))),
                    }),
                },
                Div(
                    Id(b._uid + "-body"),
                    Class("bz-scheduler-backlog-body"),
                    Div(
                        Class("bz-scheduler-backlog-head"),
                        Div(Id(titleId), Class("bz-scheduler-backlog-title"), Attr("role", "heading"), Attr("aria-level", "2"), Text(() => b.TitleOf(m))),
                        Span(Class("bz-scheduler-hint"), Attr("data-scheduler", "backlog-count"), Text(() => m.F(ChromeText.ToPlan, Num(b.Unplanned.Count)))),
                        new BzButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ButtonSize.IconSm,
                            OnClick = () => b.Open.Value = false,
                            Attributes = [Class("bz-scheduler-backlog-close"), Attr("data-scheduler", "backlog-close"), Attr("aria-label", () => m.T(ChromeText.HideList))],
                            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                        }),
                    b._options.Search
                        ? new BzInputGroup
                        {
                            Attributes = [Class("bz-scheduler-backlog-search")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzInputGroupAddon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                                new BzInputGroupInput
                                {
                                    Value = query,
                                    Type = "search",
                                    Attributes =
                                    [
                                        Attr("data-scheduler", "backlog-search"),
                                        Attr("placeholder", () => m.T(ChromeText.FindItem)),
                                        Attr("aria-label", () => m.T(ChromeText.FindItem)),
                                    ],
                                },
                            }),
                        }
                        : Spread(),
                    P(Id(b._uid + "-hint"), Class("bz-scheduler-hint bz-scheduler-backlog-hint"), Text(() => m.T(SchedulerChromeKit.UseSheet() ? ChromeText.DragHintTouch : ChromeText.DragHint))),
                    Ul(
                        Class("bz-scheduler-backlog-list"),
                        Attr("role", "list"),
                        Each(Shown, i => i.Key, Item)),
                    P(
                        Class("bz-scheduler-hint bz-scheduler-backlog-empty"),
                        Attr("hidden", () => Shown().Count > 0 ? "" : null),
                        Text(() => b.Unplanned.Count == 0 ? m.T(ChromeText.NothingToPlan) : m.T(ChromeText.NoItemMatch))),
                    P(Class("bz-scheduler-hint bz-scheduler-backlog-said"), Attr("data-scheduler", "backlog-said"), Attr("aria-live", "polite"), Text(() => b._said.Value))));
        }
    }
}

/// <summary><c>chrome.UseBacklog(items, options)</c>.</summary>
public static class SchedulerBacklogExtensions
{
    /// <summary>Adds the unplanned list (<see cref="BzSchedulerBacklog"/>); render its <see cref="BzSchedulerBacklog.Panel"/> beside the timeline.</summary>
    public static BzSchedulerBacklog UseBacklog(this BzSchedulerChrome chrome, IEnumerable<SchedulerBacklogItem> items, SchedulerBacklogOptions? options = null) =>
        chrome.Use(new BzSchedulerBacklog(items, options));
}
