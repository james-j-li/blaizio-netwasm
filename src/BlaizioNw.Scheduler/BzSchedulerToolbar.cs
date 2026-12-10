using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Resource = Scheduling.Resource;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// One row of tools over a <see cref="TimelineModel"/>, wrapping on a narrow screen: Earlier / Today /
/// Later, the zoom (on a screen 1024 px or wider: −, a logarithmic slider, + and a menu of the presets
/// and fits; narrower, the menu alone), find (with a "5 selected" badge beside it while several events
/// are selected, whose x clears them), a row filter with the count of rows it leaves, then (at the end)
/// Undo, Redo, Level (a split button: its arrow opens the levelling options; after it, a toast with
/// Undo and Details) and a View popover: the dependency lines, the time ranges (all of them, and each
/// tone that has one), what an event filter does to the events it filters out, the rows (group by,
/// layout, density, zebra), the footer (summary row, minimap, histograms) and the bars (style, critical
/// path). Every part can be hidden; Undo, Redo and Level hide themselves while the timeline is
/// read-only. Below 768 px the row filter moves into the View popover. Built from BlaizioNw buttons, a
/// slider, a dropdown menu, input groups, tooltips, a popover, a select, radio groups and switches.
/// </summary>
public sealed class BzSchedulerToolbar : Component
{
    private static readonly Icon UndoIcon = new("<path d=\"M9 14l-4 -4l4 -4\" /><path d=\"M5 10h11a4 4 0 1 1 0 8h-1\" />", IconKind.Outline);
    private static readonly Icon RedoIcon = new("<path d=\"M15 14l4 -4l-4 -4\" /><path d=\"M19 10h-11a4 4 0 1 0 0 8h1\" />", IconKind.Outline);
    private static readonly Icon FilterIcon = new("<path d=\"M4 4h16v2.172a2 2 0 0 1 -.586 1.414l-4.414 4.414v7l-6 2v-8.5l-4.48 -4.928a2 2 0 0 1 -.52 -1.345v-2.227z\" />", IconKind.Outline);

    /// <summary>How long the row filter waits after a key before it filters (milliseconds).</summary>
    public const int FilterDelay = 120;

    /// <summary>The timeline the tools work on.</summary>
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The timeline's scroll box, to page by what is on screen (<see cref="BzSchedulerChrome.View"/> sets it). Without it, Earlier and Later move a fixed step per zoom.</summary>
    public Func<Element?>? Viewport { get; set; }

    /// <summary>
    /// A prefix for the controls' ids (<c>scheduler</c> gives <c>scheduler-today</c>, <c>scheduler-find</c>,
    /// <c>scheduler-undo</c>, <c>scheduler-redo</c>, <c>scheduler-level</c>, <c>scheduler-view</c>). None by default.
    /// </summary>
    public string? IdPrefix { get; set; }

    /// <summary>The toolbar's accessible name (null: "Timeline tools" in the timeline's language).</summary>
    public string? AriaLabel { get; set; }

    /// <summary>
    /// The chrome's parts (<see cref="BzSchedulerChrome.Use"/>): their toolbar controls (before Undo), their rows in More, their
    /// settings in View and their strip under the toolbar. <see cref="BzSchedulerChrome.Toolbar"/> sets it.
    /// </summary>
    public IReadOnlyList<SchedulerChromePart>? Parts { get; set; }

    public bool ShowNavigation { get; set; } = true;

    public bool ShowZoom { get; set; } = true;

    public bool ShowFind { get; set; } = true;

    public bool ShowHistory { get; set; } = true;

    public bool ShowLevel { get; set; } = true;

    public bool ShowView { get; set; } = true;

    /// <summary>0.7.0: "Hide weekends" in View (<see cref="TimelineModel.SetHiddenDays"/>: Saturday and Sunday). Off by default.</summary>
    public bool ShowHideWeekends { get; set; }

    /// <summary>
    /// 0.7.0: "Working hours only" in View, with from and to (<see cref="TimelineModel.SetVisibleHours"/>; 08:00 to 18:00 at
    /// first). Off by default.
    /// </summary>
    public bool ShowWorkingHours { get; set; }

    /// <summary>The "5 selected" badge beside find while several events are selected.</summary>
    public bool ShowSelection { get; set; } = true;

    /// <summary>The "Filter rows" field (<see cref="TimelineModel.FilterResources"/>) and its count; in the View popover below 768 px.</summary>
    public bool ShowFilter { get; set; } = true;

    /// <summary>
    /// What the View popover's "Group by" select offers, after its own "None": a label and the group of
    /// each resource (say, <c>("Department", r =&gt; ((Crew)r.Tag!).Department)</c>). An entry whose
    /// function is null is left out (None is already there). Null or empty hides the select; the
    /// timeline's <see cref="TimelineOptions.GroupBy"/> is picked when it is one of these functions.
    /// </summary>
    public IReadOnlyList<(string Label, Func<Resource, string>? By)>? GroupOptions { get; set; }

    /// <summary>
    /// What the View popover calls each tone of time range (Neutral, Accent, Warning and Danger by
    /// default): say, Warning as "Maintenance". Tones left out keep their own name.
    /// </summary>
    public IReadOnlyDictionary<RangeTone, string>? ToneLabels { get; set; }

    /// <summary>The host's own controls, at the end of the row.</summary>
    public Slot? Trailing { get; set; }

    /// <summary>
    /// Where the toast after Level goes (how many moved, with Undo and Details); null: none (the timeline's
    /// status line still says it). <see cref="BzSchedulerChrome.Toolbar"/> sets it when its toasts are on.
    /// </summary>
    public IToastService? Toasts { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var prefix = IdPrefix;
        Content IdOf(string part) => prefix is null ? Spread() : Id(prefix + "-" + part);
        var viewport = Viewport;
        var chromeParts = Parts ?? [];
        var parts = new List<Content>();
        // What only the timeline uses (paging, zoom, find) steps aside while a part shows another view in its place.
        Node TimelineOnly(Node node) => Div(
            Class("bz-scheduler-contents"),
            Attr("data-scheduler-timeline-only", ""),
            Attr("hidden", () => chromeParts.Any(p => p.ActiveView is not null) ? "" : null),
            node);
        if (ShowNavigation)
        {
            parts.Add(TimelineOnly(Navigation(m, viewport, IdOf)));
        }

        if (ShowZoom)
        {
            parts.Add(TimelineOnly(Zoom(m, IdOf)));
        }

        if (ShowFind)
        {
            parts.Add(TimelineOnly(Div(Class("bz-scheduler-wide-only"), Find(m, IdOf("find"), "find"))));
        }

        // One text for every filter field (the toolbar's, the View popover's on a narrow screen, the More sheet's).
        var filter = ShowFilter ? FilterText(m) : null;
        if (filter is not null)
        {
            parts.Add(Div(Class("bz-scheduler-filter-wide"), RowFilter(m, filter, IdOf("filter"), "filter")));
        }

        if (ShowSelection)
        {
            parts.Add(SelectionBadge(m, IdOf));
        }

        parts.Add(Div(Class("bz-scheduler-spacer")));
        // The parts' own controls (sources, save, export): after the spacer, before Undo.
        foreach (var part in chromeParts)
        {
            if (part.ToolbarItem(m) is { } item)
            {
                parts.Add(Div(Class(item.WideOnly ? "bz-scheduler-group bz-scheduler-wide-only" : "bz-scheduler-group"), Attr("data-part", "chrome-part"), item.Node));
            }
        }

        var level = ShowLevel ? SchedulerLevelControl.Build(m, IdOf, Toasts, TimeSpan.FromSeconds(8), () => viewport?.Invoke()?.Focus()) : null;
        if (ShowHistory || ShowLevel)
        {
            // Hidden through a wrapper while read-only: a class on the buttons would lose to their own display.
            parts.Add(Div(
                Class("bz-scheduler-group bz-scheduler-edit"),
                Attr("data-part", "edit"),
                Attr("hidden", () => m.ReadOnly.Value ? "" : null),
                ShowHistory ? History(m, IdOf) : Spread(),
                level is null ? Spread() : level.Button));
        }

        // The View panel's settings: a popover from here on a wide screen, a sheet from More on a phone.
        var viewSheet = new Signal<bool>(false);
        var time = ShowHideWeekends || ShowWorkingHours ? new TimeAxis(m, ShowHideWeekends, ShowWorkingHours) : null;
        if (ShowView)
        {
            parts.Add(Div(Class("bz-scheduler-wide-only"), View(m, IdOf, ToneLabels, filter, GroupOptions, time, chromeParts)));
        }

        if (Trailing is { } trailing)
        {
            parts.Add(Div(Class("bz-scheduler-group"), Attr("data-part", "trailing"), trailing));
        }

        var moreOpen = new Signal<bool>(false);
        var more = More(m, IdOf, moreOpen, ShowFind, filter, level?.SheetOpen, ShowView ? viewSheet : null, chromeParts);
        var label = AriaLabel;
        var under = chromeParts.Select(p => p.UnderToolbar(m)).Where(n => n is not null).Select(n => (Content)n!).ToArray();
        return Div([
            Attr("role", "toolbar"),
            Attr("aria-label", () => label ?? m.T(ChromeText.TimelineTools)),
            // It mirrors with the timeline: in right to left the row runs from the right, and the arrows turn round.
            m.Dir(),
            m.Lang(),
            Attr("data-slot", "scheduler-toolbar"),
            // The caller's classes join the toolbar's own.
            Splat(Attributes, "bz-scheduler-toolbar"),
            // On a phone the controls are one row that scrolls sideways; on a wide screen this wrapper is not there (display: contents).
            Div([Class("bz-scheduler-toolbar-row"), Attr("data-scheduler", "toolbar-row"), .. parts]),
            more,
            ShowSelection ? SelectionBar(m, IdOf) : Spread(),
            under.Length == 0 ? Spread() : Div([Class("bz-scheduler-under"), Attr("data-scheduler", "under-toolbar"), .. under]),
            // The sheets a phone gets: they portal to the page, so where they sit here does not matter.
            Div(
                Style("display:contents"),
                level is null ? Spread() : level.Sheets,
                ShowView ? ViewSheet(m, ToneLabels, GroupOptions, viewSheet, time, chromeParts) : Spread()),
        ]);
    }

    /// <summary>
    /// "More" (a phone only): a sheet with what the row leaves out there: find, the row filter, the level options and View.
    /// </summary>
    private static Node More(TimelineModel m, Func<string, Content> idOf, Signal<bool> open, bool find, Signal<string>? filter, Signal<bool>? levelSheet, Signal<bool>? viewSheet,
        IReadOnlyList<SchedulerChromePart> chromeParts)
    {
        // From More to another sheet: More closes first, then the other opens (one sheet at a time).
        void Then(Signal<bool> next)
        {
            open.Value = false;
            Timers.After(320, () => next.Value = true);
        }

        Node Row(string part, Func<string> label, Func<string> hint, Icon icon, Action run) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            OnClick = run,
            Attributes = [Class("bz-scheduler-sheet-item"), Attr("data-scheduler", part)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = icon },
                Span(Class("bz-scheduler-sheet-item-label"), Text(label)),
                Span(Class("bz-scheduler-hint"), Text(hint)),
            }),
        }.Render();
        var partRows = chromeParts.Select(p => p.MoreItem(m)).Where(r => r is not null).Select(r => (Content)Row(r!.Part, r.Label, r.Hint, r.Icon, () =>
        {
            open.Value = false;
            SchedulerChromeKit.AfterMore(r.Open);
        })).ToArray();

        return Div(
            Class("bz-scheduler-more-tools"),
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => open.Value = true,
                Attributes = [idOf("more"), Attr("data-scheduler", "more"), Attr("aria-haspopup", "dialog"), Attr("aria-expanded", () => open.Value ? "true" : "false")],
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Dots }, Text(() => m.T(ChromeText.More)) }),
            },
            new BzSchedulerSheet
            {
                Open = open,
                Part = "more-panel",
                Model = m,
                Attributes = [Class("bz-scheduler-more-sheet")],
                Title = new Slot(() => Text(() => m.T(ChromeText.More))),
                ChildContent = new Slot(() => Div(
                    Class("bz-scheduler-more-body"),
                    find ? Div(Class("bz-scheduler-section"), Find(m, idOf("find-more"), "find-more")) : Spread(),
                    filter is null ? Spread() : Div(Class("bz-scheduler-section"), RowFilter(m, filter, idOf("filter-more"), "filter-more")),
                    Div(
                        Class("bz-scheduler-sheet-menu"),
                        Attr("role", "group"),
                        Attr("aria-label", () => m.T(ChromeText.MoreTools)),
                        levelSheet is null
                            ? Spread()
                            : Div(
                                Class("bz-scheduler-contents"),
                                Attr("hidden", () => m.ReadOnly.Value ? "" : null),
                                Row("more-level", () => m.T(ChromeText.LevelOptions), () => m.T(ChromeText.LevelOptionsHint), BzGlyphs.Tool, () => Then(levelSheet))),
                        Div([Class("bz-scheduler-contents"), .. partRows]),
                        viewSheet is null ? Spread() : Row("more-view", () => m.T(ChromeText.View), () => m.T(ChromeText.ViewHint), BzGlyphs.Adjustments, () => Then(viewSheet))))),
            });
    }

    // ---- Earlier, Today, Later ----------------------------------------------------------------------

    private static Node Navigation(TimelineModel m, Func<Element?>? viewport, Func<string, Content> idOf)
    {
        void Page(int direction)
        {
            var scale = m.Scale.Peek();
            var grid = m.GridWidth.Peek();
            if (BzSchedulerChrome.Measure(viewport?.Invoke()) is { } v && v.Width > grid)
            {
                // GoTo puts a time a third of the way across the body: aim so that the left edge moves by
                // 80% of what is on screen, whatever the scale.
                var body = v.Width - grid;
                var hours = SchedulerFormat.PageHours(body, scale);
                var left = m.TimeAt(v.Left).AddHours(direction * hours);
                m.GoTo(left.AddHours(body / 3 / scale));
                return;
            }

            // Nothing tells where the screen is: step from the middle of the rendered window (the screen
            // and a chunk on each side), by most of a third of it.
            var w = m.Rendered.Peek();
            var middle = m.TimeAt((w.X0 + w.X1) / 2);
            var step = SchedulerFormat.PageHours((w.X1 - w.X0) / 3, scale);
            m.GoTo(middle.AddHours(direction * step));
        }

        return Div(
            Class("bz-scheduler-nav"),
            Attr("role", "group"),
            Attr("aria-label", () => m.T(ChromeText.DateGroup)),
            Tip(m, new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.IconSm,
                OnClick = () => Page(-1),
                Attributes = [idOf("earlier"), Class("bz-scheduler-flip"), Attr("data-scheduler", "earlier"), Attr("aria-label", () => m.T(ChromeText.Earlier))],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronLeft }),
            }, () => m.T(ChromeText.Earlier)),
            Tip(m, new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = m.GoToToday,
                Attributes = [idOf("today"), Attr("data-scheduler", "today")],
                ChildContent = new Slot(() => Text(() => m.T(ChromeText.Today))),
            }, () => m.T(ChromeText.GoToToday)),
            Tip(m, new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.IconSm,
                OnClick = () => Page(1),
                Attributes = [idOf("later"), Class("bz-scheduler-flip"), Attr("data-scheduler", "later"), Attr("aria-label", () => m.T(ChromeText.Later))],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronRight }),
            }, () => m.T(ChromeText.Later)));
    }

    // ---- zoom ---------------------------------------------------------------------------------------

    /// <summary>The timeline's presets as name and scale, for <see cref="SchedulerFormat"/>.</summary>
    private static readonly (string Name, double PxPerHour)[] PresetScales =
        TimelineModel.Presets.Select(p => (p.Name, p.PxPerHour)).ToArray();

    /// <summary>How much − and + change the scale.</summary>
    private const double ZoomStep = 1.5;

    /// <summary>
    /// −, a slider over the whole range (logarithmic: each step multiplies the scale by the same factor,
    /// so the presets sit evenly along it), + and the preset menu; below 1024 px the menu alone. The
    /// slider and the menu follow Ctrl+wheel, pinch and every fit.
    /// </summary>
    private static Node Zoom(TimelineModel m, Func<string, Content> idOf)
    {
        const double min = TimelineModel.MinScale, max = TimelineModel.MaxScale;
        var position = new Signal<double>(SchedulerFormat.SliderFromScale(m.Scale.Peek(), min, max));
        _ = new Effect(() =>
        {
            var p = SchedulerFormat.SliderFromScale(m.Scale.Value, min, max);
            if (position.Peek() != p)
            {
                position.Value = p;
            }
        });

        // A scale close to a preset lands on it, so the menu names it (and its header units are the preset's).
        void Apply(double scale)
        {
            if (SchedulerFormat.NearPreset(scale, PresetScales) is { } name)
            {
                scale = TimelineModel.Presets.First(z => z.Name == name).PxPerHour;
            }

            if (Math.Abs(scale - m.Scale.Peek()) > scale * 1e-9)
            {
                m.SetScale(scale);
            }
        }

        Node Step(string part, ChromeText label, Icon icon, double factor) => Tip(m, new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconSm,
            OnClick = () => Apply(m.Scale.Peek() * factor),
            Disabled = new Prop<bool>(() => factor > 1 ? m.Scale.Value >= max : m.Scale.Value <= min),
            Attributes = [idOf(part), Attr("data-scheduler", part), Attr("aria-label", () => m.T(label))],
            ChildContent = new Slot(() => new BzIcon { Icon = icon }),
        }, () => m.T(label));

        return Div(
            Class("bz-scheduler-zoom"),
            Attr("role", "group"),
            Attr("aria-label", () => m.T(ChromeText.Zoom)),
            Attr("data-scheduler", "zoom"),
            // Hidden through a wrapper below 1024 px (the stylesheet): the menu stays.
            Div(
                Class("bz-scheduler-zoom-range"),
                Step("zoom-out", ChromeText.ZoomOut, BzGlyphs.Minus, 1 / ZoomStep),
                Div(
                    Class("bz-scheduler-zoom-slider"),
                    new BzSlider
                    {
                        Value = position,
                        Min = 0,
                        Max = SchedulerFormat.ZoomSteps,
                        Step = 1,
                        AriaLabel = m.T(ChromeText.Zoom),
                        // The scale itself, not the rounded slider step: a preset reads as its name.
                        AriaValueText = _ => SchedulerFormat.ZoomValueText(m.Scale.Value, PresetScales),
                        OnValueChange = p => Apply(SchedulerFormat.ScaleFromSlider(p, min, max)),
                        Attributes = [idOf("zoom-slider"), Attr("data-scheduler", "zoom-slider")],
                    }),
                Step("zoom-in", ChromeText.ZoomIn, BzGlyphs.Plus, ZoomStep)),
            ZoomMenu(m, idOf));
    }

    /// <summary>A small button naming the preset (or "Custom") that opens the presets, Fit project and Fit selection.</summary>
    private static Node ZoomMenu(TimelineModel m, Func<string, Content> idOf)
    {
        var preset = Mirror(m.Preset, p => p?.Name ?? "");
        // After the click or key that chose: the timeline listens for keys on the window.
        void Later(Action action) => BzSchedulerMenu.AfterKey(action);

        return new BzDropdownMenu
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes =
                        [
                            idOf("zoom-menu"),
                            Attr("data-scheduler", "zoom-menu"),
                            Class("bz-scheduler-zoom-menu"),
                            Attr("aria-label", () => m.T(ChromeText.Zoom) + ": " + PresetName(m, m.Preset.Value?.Name)),
                            Splat(p.Attributes),
                        ],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Span(Class("bz-scheduler-zoom-name"), Text(() => PresetName(m, m.Preset.Value?.Name))),
                            new BzIcon { Icon = BzGlyphs.ChevronDown },
                        }),
                    }),
                },
                new BzDropdownMenuContent
                {
                    Align = Align.End,
                    Attributes = [Class("bz-scheduler-zoom-list"), Attr("data-scheduler", "zoom-list")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDropdownMenuRadioGroup
                        {
                            Value = preset,
                            OnValueChange = name =>
                            {
                                if (name is { Length: > 0 } n)
                                {
                                    Later(() => m.ZoomToPreset(n));
                                }
                            },
                            ChildContent = new Slot(() => TimelineModel.Presets.Select(z => (Content)new BzDropdownMenuRadioItem
                            {
                                Value = z.Name,
                                Attributes = [Attr("data-scheduler", "preset-" + z.Name.ToLowerInvariant())],
                                ChildContent = new Slot(() => Text(() => PresetName(m, z.Name))),
                            }).ToArray()),
                        },
                        new BzDropdownMenuSeparator(),
                        new BzDropdownMenuItem
                        {
                            Attributes = [Attr("data-scheduler", "fit"), Attr("aria-keyshortcuts", "Control+0")],
                            OnSelect = _ => Later(() => m.ZoomToFit()),
                            ChildContent = new Slot(() => new Content[]
                            {
                                Text(() => m.T(ChromeText.FitProject)),
                                new BzDropdownMenuShortcut { ChildContent = new Slot(() => "Ctrl+0") },
                            }),
                        },
                        new BzDropdownMenuItem
                        {
                            Disabled = new Prop<bool>(() => m.Selection.Value.Count == 0),
                            Attributes = [Attr("data-scheduler", "fit-selection")],
                            OnSelect = _ => Later(() => m.ZoomToSelection()),
                            ChildContent = new Slot(() => Text(() => m.T(ChromeText.FitSelection))),
                        },
                    }),
                },
            }),
        }.Render();
    }

    /// <summary>A zoom preset's name in the timeline's language ("Custom" between presets).</summary>
    internal static string PresetName(TimelineModel m, string? preset) => preset switch
    {
        "Hours" => m.T(ChromeText.Hours),
        "Days" => m.T(ChromeText.Days),
        "Weeks" => m.T(ChromeText.Weeks),
        "Months" => m.T(ChromeText.Months),
        "Quarters" => m.T(ChromeText.Quarters),
        null or "" => m.T(ChromeText.Custom),
        _ => preset,
    };

    // ---- the row filter -----------------------------------------------------------------------------

    /// <summary>The filter's text: the timeline filters its rows a moment after the last change (at once when cleared).</summary>
    private static Signal<string> FilterText(TimelineModel m)
    {
        var text = new Signal<string>(m.FilterText ?? "");
        IDisposable? pending = null;
        _ = new Effect(() =>
        {
            var t = text.Value;
            pending?.Dispose();
            if (t.Trim().Length == 0)
            {
                pending = null;
                m.FilterResources(null);
                return;
            }

            pending = Timers.After(FilterDelay, () => m.FilterResources(t));
        });
        return text;
    }

    /// <summary>"Filter rows", a clear button while it has text, and (while a filter is on) "120 of 1,000 rows".</summary>
    private static Node RowFilter(TimelineModel m, Signal<string> text, Content id, string part) => Div(
        Class("bz-scheduler-filter"),
        Attr("data-state", () => text.Value.Length > 0 ? "filled" : null),
        new BzInputGroup
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzInputGroupAddon { ChildContent = new Slot(() => new BzIcon { Icon = FilterIcon }) },
                new BzInputGroupInput
                {
                    Value = text,
                    Attributes =
                    [
                        id,
                        Attr("data-scheduler", part),
                        Attr("placeholder", () => m.T(ChromeText.FilterRows)),
                        Attr("aria-label", () => m.T(ChromeText.FilterRowsLabel)),
                        Attr("autocomplete", "off"),
                    ],
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Escape" && text.Peek().Length > 0)
                        {
                            text.Value = "";
                        }
                    },
                },
                new BzInputGroupAddon
                {
                    Align = InputGroupAddonAlign.InlineEnd,
                    Attributes = [Class("bz-scheduler-filter-clear"), Attr("hidden", () => text.Value.Length > 0 ? null : "")],
                    ChildContent = new Slot(() => new BzInputGroupButton
                    {
                        Size = InputGroupButtonSize.IconXs,
                        OnClick = () => text.Value = "",
                        Attributes = [Attr("data-scheduler", part + "-clear"), Attr("aria-label", () => m.T(ChromeText.ClearFilter))],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                    }),
                },
            }),
        },
        Span(
            Class("bz-scheduler-count"),
            Attr("data-scheduler", part + "-count"),
            Attr("aria-live", "polite"),
            Text(() =>
            {
                _ = m.RowList.Value;
                return m.FilterText is not null || m.ResourceFilter.Value is not null ? m.CountText : "";
            })));

    // ---- find ---------------------------------------------------------------------------------------

    private static Node Find(TimelineModel m, Content id, string part)
    {
        var query = new Signal<string>("");
        var missed = new Signal<bool>(false);
        IDisposable? clear = null;
        return Div(
            Class("bz-scheduler-find"),
            Attr("data-state", () => missed.Value ? "no-match" : null),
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
                            id,
                            Attr("data-scheduler", part),
                            Attr("placeholder", () => m.T(ChromeText.FindEvent)),
                            Attr("aria-label", () => m.T(ChromeText.FindEventLabel)),
                            Attr("aria-invalid", () => missed.Value ? "true" : null),
                        ],
                        OnKeyDown = e =>
                        {
                            if (e.Key != "Enter")
                            {
                                return;
                            }

                            var text = query.Peek();
                            if (text.Trim().Length == 0 || m.FindNext(text))
                            {
                                missed.Value = false;
                                return;
                            }

                            // No match: a muted note for a moment, then the field as it was.
                            missed.Value = true;
                            clear?.Dispose();
                            clear = Timers.After(1500, () => missed.Value = false);
                        },
                    },
                    new BzInputGroupAddon
                    {
                        Align = InputGroupAddonAlign.InlineEnd,
                        Attributes = [Attr("aria-live", "polite")],
                        ChildContent = new Slot(() => new BzInputGroupText
                        {
                            Attributes = [Class("bz-scheduler-no-match")],
                            ChildContent = new Slot(() => Text(() => missed.Value ? m.T(ChromeText.NoMatch) : "")),
                        }),
                    },
                }),
            });
    }

    // ---- undo, redo, level --------------------------------------------------------------------------

    internal static Node History(TimelineModel m, Func<string, Content> idOf) => Div(
        Class("bz-scheduler-group"),
        Attr("role", "group"),
        Attr("aria-label", () => m.T(ChromeText.History)),
        HistoryButton(m, idOf("undo"), "undo", true, "Ctrl+Z", "Control+Z", UndoIcon, () => m.History.NextUndo, m.Undo),
        HistoryButton(m, idOf("redo"), "redo", false, "Ctrl+Shift+Z", "Control+Shift+Z", RedoIcon, () => m.History.NextRedo, m.Redo));

    /// <summary>Disabled with nothing to do; its tooltip names what it would do.</summary>
    private static Node HistoryButton(TimelineModel m, Content id, string part, bool undo, string keys, string ariaKeys, Icon icon, Func<string?> next, Action run)
    {
        // History is not a signal: read the revision with it so these follow every edit.
        string Title()
        {
            _ = m.Revision.Value;
            return next() is { Length: > 0 } what
                ? m.F(undo ? ChromeText.UndoThis : ChromeText.RedoThis, what)
                : m.T(undo ? ChromeText.NothingToUndo : ChromeText.NothingToRedo);
        }

        return new BzTooltip
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzTooltipTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.IconSm,
                        OnClick = run,
                        Disabled = new Prop<bool>(() =>
                        {
                            _ = m.Revision.Value;
                            return next() is null || m.ReadOnly.Value;
                        }),
                        Attributes =
                        [
                            id,
                            Attr("data-scheduler", part),
                            // The name says what it would undo: "Undo “Move Job 4”", or "Nothing to undo".
                            Attr("aria-label", Title),
                            Attr("aria-keyshortcuts", ariaKeys),
                            Splat(p.Attributes),
                        ],
                        ChildContent = new Slot(() => new BzIcon { Icon = icon }),
                    }),
                },
                new BzTooltipContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        Span(Text(Title)),
                        Span(Class("bz-scheduler-keys"), keys),
                    }),
                },
            }),
        }.Render();
    }

    // ---- the View popover -----------------------------------------------------------------------------

    private static Node View(
        TimelineModel m,
        Func<string, Content> idOf,
        IReadOnlyDictionary<RangeTone, string>? toneLabels,
        Signal<string>? filter,
        IReadOnlyList<(string Label, Func<Resource, string>? By)>? groupOptions,
        TimeAxis? time,
        IReadOnlyList<SchedulerChromePart> chromeParts) => new BzPopover
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [idOf("view"), Attr("data-scheduler", "view")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Adjustments }, Text(() => m.T(ChromeText.View)) }),
                },
                new BzPopoverContent
                {
                    Align = Align.End,
                    Attributes = [Class("bz-scheduler-view"), Attr("data-scheduler", "view-panel"), m.Dir(), m.Lang()],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => Text(() => m.T(ChromeText.View))) }),
                        },
                        // On a narrow screen the row filter lives here (the stylesheet hides one of the two).
                        filter is null
                            ? Spread()
                            : Div(Class("bz-scheduler-filter-narrow"), RowFilter(m, filter, idOf("filter-view"), "filter-view")),
                        Div([Class("bz-scheduler-contents"), .. ViewBody(m, toneLabels, groupOptions, time, chromeParts)]),
                    }),
                },
            }),
        }.Render();

    /// <summary>The View settings as a bottom sheet (a phone, from More).</summary>
    private static Node ViewSheet(
        TimelineModel m,
        IReadOnlyDictionary<RangeTone, string>? toneLabels,
        IReadOnlyList<(string Label, Func<Resource, string>? By)>? groupOptions,
        Signal<bool> open,
        TimeAxis? time,
        IReadOnlyList<SchedulerChromePart> chromeParts) => new BzSchedulerSheet
        {
            Open = open,
            Part = "view-panel",
            Model = m,
            Attributes = [Class("bz-scheduler-view-sheet")],
            Title = new Slot(() => Text(() => m.T(ChromeText.View))),
            ChildContent = new Slot(() => Div([Class("bz-scheduler-view-body"), .. ViewBody(m, toneLabels, groupOptions, time, chromeParts)])),
        }.Render();

    /// <summary>
    /// What View sets: the dependency lines, the time ranges, what the event filter does, the rows, the footer and the
    /// bars. Built for each surface that shows it (the popover and the sheet), each with its own mirrors of the model.
    /// </summary>
    private static Content[] ViewBody(
        TimelineModel m,
        IReadOnlyDictionary<RangeTone, string>? toneLabels,
        IReadOnlyList<(string Label, Func<Resource, string>? By)>? groupOptions,
        TimeAxis? time,
        IReadOnlyList<SchedulerChromePart> chromeParts)
    {
        var deps = Mirror(m.DependencyMode, d => d.ToString());
        var density = Mirror(m.Density, d => d.ToString());
        var bars = Mirror(m.BarStyle, b => b.ToString());
        var layout = Mirror(m.EventLayout, l => l.ToString());
        var filterMode = Mirror(m.FilterMode, f => f.ToString());
        var summary = Mirror(m.SummaryMode, s => s.ToString());
        var critical = new Signal<bool>(m.ShowCritical.Peek());
        _ = new Effect(() =>
        {
            var on = m.ShowCritical.Value;
            if (critical.Peek() != on)
            {
                critical.Value = on;
            }
        });

        // Every row's histogram, or none: on while each resource shows one.
        bool AllHistograms()
        {
            _ = m.Histograms.Value;
            return m.Schedule.Resources.Count > 0 && m.HistogramCount >= m.Schedule.Resources.Count;
        }

        var histograms = new Signal<bool>(AllHistograms());
        _ = new Effect(() =>
        {
            var on = AllHistograms();
            if (histograms.Peek() != on)
            {
                histograms.Value = on;
            }
        });

        // The parts' own settings first (the language and the time zones).
        var partSections = chromeParts.Select(p => p.ViewSection(m)).Where(n => n is not null).Select(n => (Content)n!).ToArray();
        return
        [
            Div([Class("bz-scheduler-contents"), .. partSections]),
            Choice(m, ChromeText.Dependencies, "deps", deps,
                [("Off", ChromeText.Off), ("Focus", ChromeText.Focus), ("All", ChromeText.All)],
                v => m.DependencyMode.Value = Enum.Parse<DependencyMode>(v)),
            Ranges(m, toneLabels),
            time is null ? Spread() : Time(m, time),
            // Only while the host has set an event filter.
            Div(
                Class("bz-scheduler-section"),
                Attr("data-scheduler", "filter-mode-section"),
                Attr("hidden", () => m.EventFilter.Value is null ? "" : null),
                new BzSeparator(),
                Choice(m, ChromeText.FilteredEvents, "filter-mode", filterMode,
                    [("Hide", ChromeText.Hide), ("Dim", ChromeText.Dim)],
                    v => m.FilterMode.Value = Enum.Parse<FilterMode>(v))),
            Group(m, ChromeText.Rows),
            GroupBy(m, groupOptions),
            Div(
                Class("bz-scheduler-section"),
                Choice(m, ChromeText.Layout, "layout", layout,
                    [("Stack", ChromeText.Stack), ("Pack", ChromeText.Pack), ("Overlap", ChromeText.Overlap)],
                    v => m.SetLayout(Enum.Parse<EventLayout>(v))),
                P(Class("bz-scheduler-hint"), Attr("data-scheduler", "layout-hint"), Text(() => m.T(layout.Value switch
                {
                    "Pack" => ChromeText.LayoutPackHint,
                    "Overlap" => ChromeText.LayoutOverlapHint,
                    _ => ChromeText.LayoutStackHint,
                })))),
            Choice(m, ChromeText.Density, "density", density,
                [("Compact", ChromeText.Compact), ("Default", ChromeText.Default), ("Comfortable", ChromeText.Comfortable)],
                v => m.SetDensity(Enum.Parse<TimelineDensity>(v))),
            Toggle(m, ChromeText.ZebraRows, "zebra", m.Zebra, null),
            Group(m, ChromeText.Footer),
            Choice(m, ChromeText.Summary, "summary", summary,
                [("Off", ChromeText.Off), ("Events", ChromeText.Events), ("Hours", ChromeText.Hours)],
                v => m.SetSummary(Enum.Parse<SummaryMode>(v))),
            Toggle(m, ChromeText.Minimap, "minimap", m.ShowMinimap, null),
            Toggle(m, ChromeText.Histograms, "histograms", histograms, on =>
            {
                if (on != AllHistograms())
                {
                    m.ShowAllHistograms(on);
                }
            }),
            Group(m, ChromeText.Bars),
            Choice(m, ChromeText.Style, "bars", bars,
                [("Soft", ChromeText.Soft), ("Solid", ChromeText.Solid)],
                v => m.BarStyle.Value = Enum.Parse<BarStyle>(v)),
            Toggle(m, ChromeText.CriticalPath, "critical", critical, on =>
            {
                if (on != m.ShowCritical.Peek())
                {
                    m.ToggleCritical();
                }
            }),
        ];
    }

    /// <summary>
    /// 0.7.0: View's "Hide weekends" and "Working hours only", one state for the popover and the sheet (the timeline's hidden
    /// days and visible hours, as this toolbar last set them).
    /// </summary>
    internal sealed class TimeAxis
    {
        private static readonly DayOfWeek[] Weekend = [DayOfWeek.Saturday, DayOfWeek.Sunday];

        public TimeAxis(TimelineModel m, bool weekends, bool hours)
        {
            Model = m;
            Weekends = weekends;
            Hours = hours;
            var hidden = m.HiddenDays;
            HideWeekends = new(hidden is { } h && h.Contains(DayOfWeek.Saturday) && h.Contains(DayOfWeek.Sunday));
            var visible = m.VisibleHours;
            WorkingOnly = new(visible is not null);
            From = new((visible?.From ?? 8).ToString(CultureInfo.InvariantCulture));
            To = new((visible?.To ?? 18).ToString(CultureInfo.InvariantCulture));
        }

        public TimelineModel Model { get; }

        public bool Weekends { get; }

        public bool Hours { get; }

        public Signal<bool> HideWeekends { get; }

        public Signal<bool> WorkingOnly { get; }

        public Signal<string?> From { get; }

        public Signal<string?> To { get; }

        public void SetWeekends(bool on)
        {
            HideWeekends.Value = on;
            // The days hidden apart from the weekend (a host's own) stay hidden.
            var others = (Model.HiddenDays ?? []).Where(d => d is not DayOfWeek.Saturday and not DayOfWeek.Sunday).ToArray();
            var days = on ? others.Concat(Weekend).ToArray() : others;
            Model.SetHiddenDays(days.Length == 0 ? null : days);
        }

        /// <summary>The hours as the switch and the two selects say (a range that is not one leaves them as they are).</summary>
        public void ApplyHours()
        {
            if (!WorkingOnly.Peek())
            {
                Model.SetVisibleHours(null);
            }
            else if (SchedulerFormat.WorkingHours(From.Peek(), To.Peek()) is { } h)
            {
                Model.SetVisibleHours(new HourRange(h.From, h.To));
            }
        }
    }

    private static Node Time(TimelineModel m, TimeAxis t)
    {
        Node HourSelect(ChromeText label, string part, Signal<string?> value, int first, int last)
        {
            var hours = new List<Content>();
            for (var h = first; h <= last; h++)
            {
                var v = h.ToString(CultureInfo.InvariantCulture);
                hours.Add(new BzSelectItem { Value = v, Attributes = [Attr("data-value", v)], ChildContent = new Slot(() => SchedulerFormat.Hour(int.Parse(v, CultureInfo.InvariantCulture))) });
            }

            var labelId = UseId("bz-scheduler-" + part);
            return Div(
                Class("bz-scheduler-field bz-scheduler-hour"),
                new BzLabel { Attributes = [Id(labelId)], ChildContent = new Slot(() => Text(() => m.T(label))) },
                new BzSelect
                {
                    Value = value,
                    OnValueChange = v =>
                    {
                        value.Value = v;
                        t.ApplyHours();
                    },
                    Disabled = new Prop<bool>(() => !t.WorkingOnly.Value),
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabelledBy = labelId,
                            Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", part)],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent { ChildContent = new Slot(() => hours.ToArray()) },
                    }),
                });
        }

        return Div(
            Class("bz-scheduler-contents"),
            Group(m, ChromeText.Time),
            t.Weekends ? Toggle(m, ChromeText.HideWeekends, "hide-weekends", t.HideWeekends, t.SetWeekends) : Spread(),
            t.Hours
                ? Div(
                    Class("bz-scheduler-section"),
                    Toggle(m, ChromeText.WorkingHoursOnly, "working-hours", t.WorkingOnly, on =>
                    {
                        t.WorkingOnly.Value = on;
                        t.ApplyHours();
                    }),
                    Div(
                        Class("bz-scheduler-hours"),
                        HourSelect(ChromeText.From, "working-from", t.From, 0, 23),
                        HourSelect(ChromeText.To, "working-to", t.To, 1, 24)),
                    P(
                        Class("bz-scheduler-field-error"),
                        Attr("data-scheduler", "working-error"),
                        Attr("hidden", () => !t.WorkingOnly.Value || SchedulerFormat.WorkingHours(t.From.Value, t.To.Value) is not null ? "" : null),
                        Text(() => m.T(ChromeText.ToAfterFrom))))
                : Spread());
    }

    /// <summary>A separator and a heading over a group of the View popover's settings.</summary>
    internal static Node Group(TimelineModel m, ChromeText title) => Div(
        Class("bz-scheduler-view-group"),
        new BzSeparator(),
        Div(Class("bz-scheduler-view-heading"), Attr("role", "heading"), Attr("aria-level", "3"), Text(() => m.T(title))));

    /// <summary>
    /// "Group by": a select of None and the host's <paramref name="options"/>, and while grouped, Collapse
    /// all and Expand all. Hidden without options.
    /// </summary>
    private static Node GroupBy(TimelineModel m, IReadOnlyList<(string Label, Func<Resource, string>? By)>? options)
    {
        var list = (options ?? []).Where(o => o.By is not null && !string.IsNullOrWhiteSpace(o.Label)).ToArray();
        if (list.Length == 0)
        {
            return Div(Attr("hidden", ""));
        }

        const string none = "None";
        string Current(Func<Resource, string>? by) =>
            by is null ? none : list.FirstOrDefault(o => ReferenceEquals(o.By, by)).Label ?? none;
        var value = new Signal<string?>(Current(m.GroupBy.Peek()));
        _ = new Effect(() =>
        {
            var v = Current(m.GroupBy.Value);
            if (value.Peek() != v)
            {
                value.Value = v;
            }
        });
        var titleId = UseId("bz-scheduler-group-by");
        return Div(
            Class("bz-scheduler-section"),
            Attr("data-scheduler", "group-by-section"),
            Div(Id(titleId), Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.GroupBy))),
            new BzSelect
            {
                Value = value,
                OnValueChange = v =>
                {
                    var by = list.FirstOrDefault(o => o.Label == v).By;
                    if (!ReferenceEquals(by, m.GroupBy.Peek()))
                    {
                        m.SetGroupBy(by);
                    }
                },
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        AriaLabelledBy = titleId,
                        Attributes = [Class("bz-scheduler-group-by"), Attr("data-scheduler", "group-by")],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Attributes = [Attr("data-scheduler", "group-by-list")],
                        ChildContent = new Slot(() => new[] { none }.Concat(list.Select(o => o.Label)).Select(label => (Content)new BzSelectItem
                        {
                            Value = label,
                            Attributes = [Attr("data-value", label)],
                            ChildContent = new Slot(() => label == none ? Text(() => m.T(ChromeText.None)) : Text(label)),
                        }).ToArray()),
                    },
                }),
            },
            Div(
                Class("bz-scheduler-folds"),
                Attr("hidden", () => m.GroupBy.Value is null && m.ParentOf.Value is null ? "" : null),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Xs,
                    OnClick = m.CollapseAll,
                    Attributes = [Attr("data-scheduler", "collapse-all")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.CollapseAll))),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Xs,
                    OnClick = m.ExpandAll,
                    Attributes = [Attr("data-scheduler", "expand-all")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.ExpandAll))),
                }));
    }

    /// <summary>
    /// The time ranges: a switch for all of them and, under it, a checkbox per tone that has a range,
    /// each with a swatch of its colour. Hidden while the timeline has no ranges.
    /// </summary>
    private static Node Ranges(TimelineModel m, IReadOnlyDictionary<RangeTone, string>? toneLabels)
    {
        var titleId = UseId("bz-scheduler-ranges");
        return Div(
            Class("bz-scheduler-section"),
            Attr("data-scheduler", "ranges"),
            Attr("hidden", () => m.Ranges.Value.Count == 0 ? "" : null),
            new BzSeparator(),
            Div(
                Class("bz-scheduler-switch"),
                Span(Id(titleId), Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.TimeRanges))),
                new BzSwitch
                {
                    Checked = m.ShowRanges,
                    Size = SwitchSize.Sm,
                    AriaLabelledBy = titleId,
                    Attributes = [Attr("data-scheduler", "ranges-all")],
                }),
            Div(
                Class("bz-scheduler-tones"),
                Attr("role", "group"),
                Attr("aria-labelledby", titleId),
                Each(() => SchedulerTones.Present(m.Ranges.Value), t => t, tone => Tone(m, tone, SchedulerTones.Label(tone, toneLabels)))));
    }

    private static Node Tone(TimelineModel m, RangeTone tone, string label)
    {
        var name = SchedulerTones.Name(tone);
        var on = new Signal<CheckedState>(m.IsToneVisible(tone) ? CheckedState.Checked : CheckedState.Unchecked);
        return Label(
            Class("bz-scheduler-tone"),
            Attr("data-tone", name),
            new BzCheckbox
            {
                Checked = on,
                Disabled = new Prop<bool>(() => !m.ShowRanges.Value),
                OnCheckedChange = state => m.SetToneVisible(tone, state == CheckedState.Checked),
                Attributes = [Attr("data-scheduler", "tone-" + name)],
            },
            Span(Class("bz-scheduler-swatch"), Attr("data-tone", name), Attr("aria-hidden", "true")),
            Span(label));
    }

    // ---- the selection ------------------------------------------------------------------------------

    /// <summary>"5 selected" and an x that lets go of them, while more than one event is selected.</summary>
    private static Node SelectionBadge(TimelineModel m, Func<string, Content> idOf) => Div(
        Class("bz-scheduler-selection"),
        Attr("data-scheduler", "selection"),
        // In selection mode the selection bar says it (with Done) instead.
        Attr("hidden", () => m.Selection.Value.Count > 1 && !m.SelectionMode.Value ? null : ""),
        new BzBadge
        {
            Variant = BadgeVariant.Secondary,
            Attributes = [Class("bz-scheduler-selection-badge"), Attr("aria-live", "polite")],
            ChildContent = new Slot(() => Text(() => m.F(ChromeText.Selected, m.Selection.Value.Count.ToString("N0", CultureInfo.InvariantCulture)))),
        },
        new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconXs,
            OnClick = m.ClearSelection,
            Attributes = [idOf("clear-selection"), Attr("data-scheduler", "clear-selection"), Attr("aria-label", () => m.T(ChromeText.ClearSelection)), Attr("title", () => m.T(ChromeText.ClearSelection))],
            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
        });

    /// <summary>
    /// While the timeline is in selection mode (a long press, or "Select several"): how many are selected, Delete, Copy and
    /// Done. In the toolbar on a wide screen; on a phone a bar at the bottom of the screen, above the safe area.
    /// </summary>
    internal static Node SelectionBar(TimelineModel m, Func<string, Content> idOf)
    {
        var none = new Prop<bool>(() => m.Selection.Value.Count == 0);
        return Div(
            Class("bz-scheduler-selection-bar"),
            Attr("data-scheduler", "selection-bar"),
            Attr("role", "toolbar"),
            Attr("aria-label", () => m.T(ChromeText.Selection)),
            Attr("hidden", () => m.SelectionMode.Value ? null : ""),
            Span(
                Class("bz-scheduler-selection-count"),
                Attr("data-scheduler", "selection-count"),
                Attr("aria-live", "polite"),
                Text(() => m.F(ChromeText.Selected, m.Selection.Value.Count.ToString("N0", CultureInfo.InvariantCulture)))),
            Div(
                Class("bz-scheduler-contents"),
                Attr("hidden", () => m.ReadOnly.Value ? "" : null),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    Disabled = none,
                    OnClick = () => m.RunTouchAction(TouchActions.Delete),
                    Attributes = [idOf("selection-delete"), Class("bz-scheduler-selection-delete"), Attr("data-scheduler", "selection-delete")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Delete))),
                }),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.Sm,
                Disabled = none,
                OnClick = () => m.RunTouchAction(TouchActions.Copy),
                Attributes = [idOf("selection-copy"), Attr("data-scheduler", "selection-copy")],
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Copy }, Text(() => m.T(ChromeText.Copy)) }),
            },
            new BzButton
            {
                Size = ButtonSize.Sm,
                OnClick = () =>
                {
                    m.SetSelectionMode(false);
                    m.ClearSelection();
                },
                Attributes = [idOf("selection-done"), Attr("data-scheduler", "selection-done")],
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Check }, Text(() => m.T(ChromeText.Done)) }),
            });
    }

    /// <summary>A labelled radio group of the model's choices; picking one applies it at once.</summary>
    internal static Node Choice(TimelineModel m, ChromeText title, string part, Signal<string?> value, (string Value, ChromeText Label)[] options, Action<string> apply)
    {
        var titleId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-section"),
            Div(Id(titleId), Class("bz-scheduler-section-title"), Text(() => m.T(title))),
            new BzRadioGroup
            {
                Value = value,
                AriaLabelledBy = titleId,
                Orientation = Orientation.Horizontal,
                Attributes = [Class("bz-scheduler-radios"), Attr("data-scheduler", part)],
                OnValueChange = v =>
                {
                    if (v is not null)
                    {
                        apply(v);
                    }
                },
                ChildContent = new Slot(() => options.Select(o => (Content)Label(
                    Class("bz-scheduler-radio"),
                    new BzRadioGroupItem { Value = o.Value, Attributes = [Attr("data-value", o.Value)] },
                    Text(() => m.T(o.Label)))).ToArray()),
            });
    }

    internal static Node Toggle(TimelineModel m, ChromeText label, string part, Signal<bool> on, Action<bool>? change)
    {
        var labelId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-switch"),
            Span(Id(labelId), Text(() => m.T(label))),
            new BzSwitch
            {
                Checked = on,
                Size = SwitchSize.Sm,
                AriaLabelledBy = labelId,
                OnCheckedChange = change,
                Attributes = [Attr("data-scheduler", part)],
            });
    }

    /// <summary>A string signal that follows a model signal (the radio groups' value).</summary>
    internal static Signal<string?> Mirror<T>(Signal<T> source, Func<T, string> text)
    {
        var mirror = new Signal<string?>(text(source.Peek()));
        _ = new Effect(() =>
        {
            var v = text(source.Value);
            if (mirror.Peek() != v)
            {
                mirror.Value = v;
            }
        });
        return mirror;
    }

    /// <summary>A control with a Blaizio tooltip that says what it does, in the timeline's language.</summary>
    internal static Node Tip(TimelineModel m, BzButton button, Func<string> tip)
    {
        var own = button.Attributes;
        return new BzTooltip
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzTooltipTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p =>
                    {
                        button.Attributes = [.. own, Splat(p.Attributes)];
                        return button;
                    }),
                },
                new BzTooltipContent { Attributes = [Class("bz-scheduler-tip"), m.Dir()], ChildContent = new Slot(() => Text(tip)) },
            }),
        }.Render();
    }
}

/// <summary>The time ranges' tones as the View popover lists them.</summary>
internal static class SchedulerTones
{
    /// <summary>The tones that have at least one range, in the enum's order.</summary>
    public static IReadOnlyList<RangeTone> Present(IReadOnlyList<TimeRange> ranges)
    {
        var seen = 0;
        foreach (var r in ranges)
        {
            seen |= 1 << (int)r.Tone;
        }

        var tones = new List<RangeTone>(4);
        foreach (var tone in Enum.GetValues<RangeTone>())
        {
            if ((seen & (1 << (int)tone)) != 0)
            {
                tones.Add(tone);
            }
        }

        return tones;
    }

    /// <summary>"neutral", "accent", "warning", "danger": the token's and the swatch's name.</summary>
    public static string Name(RangeTone tone) => SchedulerFormat.ToneName((int)tone);

    public static string Label(RangeTone tone, IReadOnlyDictionary<RangeTone, string>? labels) =>
        labels is not null && labels.TryGetValue(tone, out var label) && !string.IsNullOrWhiteSpace(label) ? label : SchedulerFormat.ToneLabel((int)tone);
}
