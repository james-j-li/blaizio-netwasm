using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>One line of the chrome's menus: a title, a separator, or an item that runs <see cref="Run"/>.</summary>
internal sealed record SchedulerMenuEntry(string Part, string Label, Action? Run = null, string? Keys = null, bool Destructive = false, bool Disabled = false, string? Hint = null)
{
    public static SchedulerMenuEntry Separator { get; } = new("", "");

    public static SchedulerMenuEntry Title(string label) => new("title", label);

    public bool IsSeparator => Part.Length == 0;

    public bool IsTitle => Part == "title";
}

/// <summary>
/// The chrome's menus (<see cref="BzSchedulerMenu"/>, <see cref="BzSchedulerRowMenu"/>) from one list of entries: as
/// Blaizio context menu items at the pointer, or as a bottom sheet of 44 px rows on a phone (buttons in a group: a sheet is a small dialog, not a menu bar).
/// </summary>
internal static class SchedulerMenuSheet
{
    /// <summary>The entries as context menu items; choosing one calls <paramref name="choose"/> with its action.</summary>
    public static Node Items(IReadOnlyList<SchedulerMenuEntry> entries, Action<Action> choose)
    {
        var items = new List<Content>();
        foreach (var e in entries)
        {
            if (e.IsSeparator)
            {
                items.Add(new BzContextMenuSeparator());
            }
            else if (e.IsTitle)
            {
                items.Add(new BzContextMenuLabel
                {
                    Attributes = [Class("bz-scheduler-menu-title"), Attr("title", e.Label)],
                    ChildContent = new Slot(() => e.Label),
                });
            }
            else
            {
                var run = e.Run ?? (() => { });
                items.Add(new BzContextMenuItem
                {
                    Variant = e.Destructive ? MenuItemVariant.Destructive : MenuItemVariant.Default,
                    Disabled = e.Disabled,
                    Attributes = [Attr("data-scheduler", e.Part), e.Hint is null ? Spread() : Attr("title", e.Hint)],
                    OnSelect = ev =>
                    {
                        ev.PreventDefault();
                        choose(run);
                    },
                    ChildContent = new Slot(() => new Content[]
                    {
                        e.Label,
                        e.Keys is null ? Spread() : new BzContextMenuShortcut { ChildContent = new Slot(() => e.Keys) },
                    }),
                });
            }
        }

        return Div([Style("display:contents"), .. items]);
    }

    /// <summary>
    /// The entries as a sheet's body: a menu of full-width rows (the title is the sheet's own); choosing one calls
    /// <paramref name="choose"/> with its action.
    /// </summary>
    public static Node Rows(IReadOnlyList<SchedulerMenuEntry> entries, string label, string part, Action<Action> choose)
    {
        var rows = new List<Content>();
        var separate = false;
        foreach (var e in entries)
        {
            if (e.IsTitle)
            {
                continue;
            }

            if (e.IsSeparator)
            {
                // A line between groups: never first, last or twice in a row.
                separate = rows.Count > 0;
                continue;
            }

            if (separate)
            {
                rows.Add(Div(Class("bz-scheduler-sheet-separator"), Attr("role", "separator")));
                separate = false;
            }

            var run = e.Run ?? (() => { });
            rows.Add(new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Disabled = e.Disabled,
                OnClick = () => choose(run),
                Attributes =
                [
                    Class(e.Destructive ? "bz-scheduler-sheet-item bz-scheduler-delete" : "bz-scheduler-sheet-item"),
                    Attr("data-scheduler", e.Part),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    Span(Class("bz-scheduler-sheet-item-label"), e.Label),
                    e.Hint is null ? Spread() : Span(Class("bz-scheduler-hint"), e.Hint),
                }),
            }.Render());
        }

        return Div([Class("bz-scheduler-sheet-menu"), Attr("role", "group"), Attr("aria-label", label), Attr("data-scheduler", part), .. rows]);
    }
}
