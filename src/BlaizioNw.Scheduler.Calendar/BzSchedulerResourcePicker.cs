using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// Which resources' events a calendar shows: all of them, one or several (<see cref="CalendarModel.SetResources"/>). A button
/// that says "All resources" or "2 of 4" opens a list of checkboxes, in a popover (a bottom sheet on a phone).
/// </summary>
public sealed class BzSchedulerResourcePicker : Component
{
    public CalendarModel Calendar { get; set; } = null!;

    /// <summary>More calendars that show the same resources.</summary>
    public IReadOnlyList<CalendarModel>? Others { get; set; }

    public string? IdPrefix { get; set; }

    /// <summary>The list of checkboxes itself, with no button (inside a sheet of the toolbar's own).</summary>
    public bool Inline { get; set; }

    protected override Node Build()
    {
        var c = Calendar;
        var m = c.Timeline;
        var others = Others ?? [];
        var prefix = IdPrefix;
        var popover = new Signal<bool>(false);
        var sheet = new Signal<bool>(false);
        // What is shown: null for all; read again after each change (Resources is a signal of the calendar).
        var shown = new Signal<int>(0);

        IReadOnlyList<int> Live() => [.. m.Schedule.Resources.Where(r => !r.IsRemoved).Select(r => r.Id)];

        bool On(int id)
        {
            _ = shown.Value;
            return c.Resources is not { } list || list.Contains(id);
        }

        void Set(IReadOnlyList<int>? ids)
        {
            // Every one picked is the same as all (a resource added later shows too).
            var all = Live();
            var value = ids is null || all.All(ids.Contains) ? null : ids;
            c.SetResources(value);
            foreach (var o in others)
            {
                o.SetResources(value);
            }

            shown.Value = shown.Peek() + 1;
        }

        void Toggle(int id, bool on)
        {
            var now = c.Resources is { } list ? list.ToList() : Live().ToList();
            if (on && !now.Contains(id))
            {
                now.Add(id);
            }
            else if (!on)
            {
                now.Remove(id);
            }

            // None at all would show an empty calendar with no way to tell why: keep the last one.
            if (now.Count == 0)
            {
                shown.Value = shown.Peek() + 1;
                return;
            }

            Set(now);
        }

        string Summary()
        {
            _ = shown.Value;
            _ = m.LocaleRevision.Value;
            var all = Live();
            return c.Resources is not { } list
                ? m.T(ChromeText.AllResources)
                : list.Count == 1 && list[0] < m.Schedule.Resources.Count
                    ? m.Schedule.Resources[list[0]].Name
                    : m.F(ChromeText.ResourcesShown, list.Count.ToString(CultureInfo.InvariantCulture), all.Count.ToString(CultureInfo.InvariantCulture));
        }

        Node List() => Div(
            Class("bz-cal-resources"),
            Attr("role", "group"),
            Attr("aria-label", () => m.T(ChromeText.ShowResources)),
            Attr("data-scheduler", "cal-resources-list"),
            Row("all", () => m.T(ChromeText.AllResources), () => { _ = shown.Value; return c.Resources is null; }, on => Set(on ? null : Live().Take(1).ToList())),
            Div([Class("bz-cal-resources-each"), .. Live().Select(id => (Content)Row(
                "res-" + id.ToString(CultureInfo.InvariantCulture),
                () => m.Schedule.Resources[id].Name,
                () => On(id),
                on => Toggle(id, on)))]));

        Node Row(string key, Func<string> text, Func<bool> isOn, Action<bool> change)
        {
            var state = new Signal<CheckedState>(isOn() ? CheckedState.Checked : CheckedState.Unchecked);
            _ = new Effect(() =>
            {
                var v = isOn() ? CheckedState.Checked : CheckedState.Unchecked;
                if (state.Peek() != v)
                {
                    state.Value = v;
                }
            });
            return Label(
                Class("bz-cal-resource"),
                Attr("data-scheduler", "cal-resource"),
                Attr("data-value", key),
                new BzCheckbox { Checked = state, OnCheckedChange = s => change(s == CheckedState.Checked) },
                Span(Class("bz-cal-resource-name"), Text(text)));
        }

        if (Inline)
        {
            return List();
        }

        var button = new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            OnClick = () =>
            {
                if (SchedulerSurface.UseSheet())
                {
                    sheet.Value = true;
                }
                else
                {
                    popover.Value = !popover.Peek();
                }
            },
            Attributes =
            [
                prefix is null ? Spread() : Id(prefix + "-resources"),
                Class("bz-cal-resources-button"),
                Attr("data-scheduler", "cal-resources"),
                Attr("aria-haspopup", "dialog"),
                Attr("aria-expanded", () => popover.Value || sheet.Value ? "true" : "false"),
                Attr("title", () => m.T(ChromeText.ShowResources)),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = CalendarIcons.Users },
                Span(Class("bz-cal-resources-summary"), Text(Summary)),
                new BzIcon { Icon = BzGlyphs.ChevronDown },
            }),
        };

        return Div(
            Class("bz-scheduler-contents"),
            new BzPopover
            {
                Open = popover,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverAnchor { ChildContent = new Slot(() => button) },
                    new BzPopoverContent
                    {
                        Align = Align.Start,
                        Attributes = [Class("bz-cal-resources-popover"), Attr("data-scheduler", "cal-resources-surface"), m.Dir(), m.Lang()],
                        ChildContent = new Slot(() => Each(() => popover.Value ? new[] { 1 } : Array.Empty<int>(), k => k, _ => List())),
                    },
                }),
            },
            new BzSchedulerSheet
            {
                Open = sheet,
                Model = m,
                Part = "cal-resources-sheet",
                Title = new Slot(() => Text(() => m.T(ChromeText.ShowResources))),
                ChildContent = new Slot(() => Each(() => sheet.Value ? new[] { 1 } : Array.Empty<int>(), k => k, _ => List())),
            });
    }
}
