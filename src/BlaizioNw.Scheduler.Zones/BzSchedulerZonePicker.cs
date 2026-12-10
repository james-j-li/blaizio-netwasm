using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using Scheduling.TimeZones;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// A time zone picker for a schedule of UTC instants (<see cref="TimeKind.Utc"/>): the zone the timeline shows its times in
/// (<see cref="TimelineModel.SetDisplayTimeZone"/>), or with <see cref="Second"/> a second zone's header row
/// (<see cref="TimelineModel.SetSecondaryTimeZone"/>, with None). A button names the zone and its offset now; it opens, in
/// place, a search over every zone the browser knows, with your own zone and the common ones first.
/// </summary>
public sealed class BzSchedulerZonePicker : Component
{
    private static string[]? _all;
    private static readonly Dictionary<string, int> Offsets = new(StringComparer.Ordinal);

    // A zone's offset now, asked of the browser once per zone.
    private static int OffsetNow(string id)
    {
        if (!Offsets.TryGetValue(id, out var minutes))
        {
            Offsets[id] = minutes = (int)Math.Round(ZonesPickerJs.OffsetNow(id));
        }

        return minutes;
    }

    /// <summary>The timeline.</summary>
    public TimelineModel Model { get; set; } = null!;

    /// <summary>Picks the second zone (with None) rather than the zone the times are shown in.</summary>
    public bool Second { get; set; }

    /// <summary>The label; null: "Time zone" (or "Second zone") in the timeline's language.</summary>
    public string? Label { get; set; }

    /// <summary>The <c>data-scheduler</c> value (the list and the search add "-list" and "-search").</summary>
    public string Part { get; set; } = "zone";

    /// <summary>The zones listed first; null: <see cref="TimeZones.Common"/>.</summary>
    public IReadOnlyList<string>? Common { get; set; }

    /// <summary>"UTC+01:00", "UTC−05:00", "UTC".</summary>
    public static string OffsetText(int minutes)
    {
        if (minutes == 0)
        {
            return "UTC";
        }

        var a = Math.Abs(minutes);
        return "UTC" + (minutes < 0 ? "−" : "+") + (a / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (a % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>"Europe/New_York" as "New York · Europe".</summary>
    public static string Readable(string id)
    {
        var slash = id.LastIndexOf('/');
        return slash < 0 ? id.Replace('_', ' ') : id[(slash + 1)..].Replace('_', ' ') + " · " + id[..slash].Replace('_', ' ');
    }

    /// <summary>"America/New_York" as "New York": the place alone (a button's short name; the list names the region too).</summary>
    public static string City(string id) => id[(id.LastIndexOf('/') + 1)..].Replace('_', ' ');

    private static IReadOnlyList<string> All()
    {
        if (_all is null)
        {
            var text = ZonesPickerJs.AllZones();
            _all = text.Length == 0 ? [.. TimeZones.Common] : text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }

        return _all;
    }

    protected override Node Build()
    {
        var m = Model;
        var second = Second;
        var part = Part;
        var label = Label;
        var common = Common ?? TimeZones.Common;
        var open = new Signal<bool>(false);
        var query = new Signal<string>("");
        var labelId = UseId("bz-scheduler-" + part);
        var listId = UseId("bz-scheduler-" + part + "-list");
        Element? button = null;
        var local = TimeZones.LocalId();

        string? Current()
        {
            _ = m.ZoneRevision.Value;
            return second ? m.SecondaryTimeZone?.Id : m.DisplayZone?.Id ?? "UTC";
        }

        string Shown(string? id) => id is null ? m.T(ChromeText.None) : City(id) + " · " + OffsetText(OffsetNow(id));

        void Choose(string? id)
        {
            open.Value = false;
            query.Value = "";
            var zone = id is null ? null : TimeZones.Find(id);
            SchedulerChromeKit.AfterKey(() =>
            {
                if (second)
                {
                    m.SetSecondaryTimeZone(zone);
                }
                else if (zone is not null || id is null)
                {
                    m.SetDisplayTimeZone(zone);
                }

                button?.Focus();
            });
        }

        bool Matches(string id, string q) =>
            q.Length == 0
            || id.Replace('_', ' ').Contains(q, StringComparison.OrdinalIgnoreCase)
            || OffsetText(OffsetNow(id)).Contains(q, StringComparison.OrdinalIgnoreCase);

        Node Option(string? id, string group) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            OnClick = () => Choose(id),
            Attributes =
            [
                Class("bz-scheduler-zone-option"),
                Attr("data-scheduler", part + "-option"),
                Attr("data-zone", id ?? ""),
                Attr("data-group", group),
                Attr("role", "option"),
                Attr("aria-selected", () => Current() == id ? "true" : "false"),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                Span(Class("bz-scheduler-zone-name"), id is null ? m.T(ChromeText.None) : Readable(id)),
                id is null ? Spread() : Span(Class("bz-scheduler-zone-offset"), OffsetText(OffsetNow(id))),
                Span(Class("bz-scheduler-zone-check"), Attr("aria-hidden", "true"), Attr("hidden", () => Current() == id ? null : ""), new BzIcon { Icon = BzGlyphs.Check }),
            }),
        }.Render();

        // The groups: none (the second zone), your zone, the common ones, then (while searching) every other that matches.
        // Worked out once per search text.
        var options = new Signal<IReadOnlyList<(string Key, string? Id, string Group)>>([]);
        _ = new Effect(() =>
        {
            var q = query.Value;
            if (open.Value)
            {
                options.Value = Find(q);
            }
        });

        IReadOnlyList<(string Key, string? Id, string Group)> Options() => options.Value;

        IReadOnlyList<(string Key, string? Id, string Group)> Find(string text)
        {
            var q = text.Trim();
            var list = new List<(string, string?, string)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (second && q.Length == 0)
            {
                list.Add(("none", null, "none"));
            }

            if (Matches(local, q) && seen.Add(local))
            {
                list.Add(("yours:" + local, local, "yours"));
            }

            foreach (var id in common)
            {
                if (Matches(id, q) && seen.Add(id))
                {
                    list.Add(("common:" + id, id, "common"));
                }
            }

            if (q.Length > 0)
            {
                var n = 0;
                foreach (var id in All())
                {
                    if (n < 40 && Matches(id, q) && seen.Add(id))
                    {
                        list.Add(("other:" + id, id, "other"));
                        n++;
                    }
                }
            }

            // The first of each group carries its heading (in its key, so that a row moved up gets one).
            var groups = new HashSet<string>();
            for (var k = 0; k < list.Count; k++)
            {
                if (groups.Add(list[k].Item3) && list[k].Item3 != "none")
                {
                    list[k] = (list[k].Item1 + "|first", list[k].Item2, list[k].Item3);
                }
            }

            return list;
        }

        string Heading(string group) => group switch
        {
            "yours" => m.T(ChromeText.YourZone),
            "common" => m.T(ChromeText.CommonZones),
            "other" => m.T(ChromeText.OtherZones),
            _ => "",
        };

        Node Row((string Key, string? Id, string Group) o) => Div(
            Class("bz-scheduler-zone-row"),
            o.Key.EndsWith("|first", StringComparison.Ordinal)
                ? Div(Class("bz-scheduler-zone-heading"), Attr("role", "presentation"), Heading(o.Group))
                : Spread(),
            Option(o.Id, o.Group));

        var trigger = new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => open.Value = !open.Peek(),
                Attributes =
                [
                    Class("bz-scheduler-zone-button"),
                    Attr("data-scheduler", part),
                    Attr("aria-labelledby", labelId + " " + labelId + "-value"),
                    Attr("aria-expanded", () => open.Value ? "true" : "false"),
                    Attr("aria-controls", listId),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = SchedulerIcons.Globe },
                    Span(Id(labelId + "-value"), Class("bz-scheduler-zone-current"), Text(() => Shown(Current()))),
                    new BzIcon { Icon = BzGlyphs.ChevronDown },
                }),
            }.Render();
        button = trigger as Element;

        return Div(
            Class("bz-scheduler-field bz-scheduler-zone"),
            Attr("data-scheduler", part + "-field"),
            new BzLabel { Attributes = [Id(labelId)], ChildContent = new Slot(() => Text(() => label ?? m.T(second ? ChromeText.SecondZone : ChromeText.TimeZone))) },
            trigger,
            Div(
                Class("bz-scheduler-zone-panel"),
                Attr("hidden", () => open.Value ? null : ""),
                new BzInputGroup
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzInputGroupAddon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                        new BzInputGroupInput
                        {
                            Value = query,
                            Type = "search",
                            Attributes =
                            [
                                Attr("data-scheduler", part + "-search"),
                                Attr("placeholder", () => m.T(ChromeText.FindZone)),
                                Attr("aria-label", () => m.T(ChromeText.FindZone)),
                                Attr("aria-controls", listId),
                            ],
                            OnKeyDown = e =>
                            {
                                if (e.Key == "Escape")
                                {
                                    open.Value = false;
                                    button?.Focus();
                                }
                                else if (e.Key == "Enter" && Options().FirstOrDefault(o => o.Id is not null) is { Id: { } first })
                                {
                                    Choose(first);
                                }
                            },
                        },
                    }),
                },
                Div(
                    Id(listId),
                    Class("bz-scheduler-zone-list"),
                    Attr("role", "listbox"),
                    Attr("aria-labelledby", labelId),
                    Attr("data-scheduler", part + "-list"),
                    Each(Options, o => o.Key, Row),
                    P(Class("bz-scheduler-hint"), Attr("hidden", () => Options().Count > 0 ? "" : null), Text(() => m.T(ChromeText.NoZoneFound))))));
    }
}

/// <summary>The zone pickers in View (<see cref="SchedulerZoneExtensions.UseZones"/>).</summary>
public sealed class SchedulerZonesPart(bool secondZone, IReadOnlyList<string>? common) : SchedulerChromePart
{
    public override Node? ViewSection(TimelineModel m) => m.Schedule.TimeKind != TimeKind.Utc
        ? null
        : Div(
            Class("bz-scheduler-zones"),
            Attr("data-scheduler", "view-zones"),
            new BzSchedulerZonePicker { Model = m, Part = "view-zone", Common = common }.Render(),
            secondZone ? new BzSchedulerZonePicker { Model = m, Second = true, Part = "view-second-zone", Common = common }.Render() : Spread());
}

public static class SchedulerZoneExtensions
{
    /// <summary>
    /// Adds the time zone pickers to View: the zone the times are shown in and (with <paramref name="secondZone"/>) a second
    /// zone's header row. Only for a schedule of UTC instants (<see cref="TimeKind.Utc"/>); a wall-clock schedule shows none.
    /// </summary>
    public static SchedulerZonesPart UseZones(this BzSchedulerChrome chrome, bool secondZone = true, IReadOnlyList<string>? common = null) =>
        chrome.Use(new SchedulerZonesPart(secondZone, common));
}
