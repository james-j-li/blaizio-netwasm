using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// One row of tools over a <see cref="TimelineModel"/>, wrapping on a narrow screen: Earlier / Today /
/// Later, the zoom, find (with a "5 selected" badge beside it while several events are selected, whose
/// x clears them), then (at the end) Undo, Redo, Level and a View popover with the dependency lines, the
/// row density, the bar style, zebra rows, the critical path and the time ranges (all of them, and each
/// tone that has one). Every part can be hidden;
/// Undo, Redo and Level hide themselves while the timeline is read-only. Built from BlaizioNw buttons,
/// a segmented control, an input group, tooltips, a popover, radio groups and switches.
/// </summary>
public sealed class BzSchedulerToolbar : Component
{
    private static readonly Icon UndoIcon = new("<path d=\"M9 14l-4 -4l4 -4\" /><path d=\"M5 10h11a4 4 0 1 1 0 8h-1\" />", IconKind.Outline);
    private static readonly Icon RedoIcon = new("<path d=\"M15 14l4 -4l-4 -4\" /><path d=\"M19 10h-11a4 4 0 1 0 0 8h1\" />", IconKind.Outline);

    /// <summary>The timeline the tools work on.</summary>
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The timeline's scroll box, to page by what is on screen (<see cref="BzSchedulerChrome.View"/> sets it). Without it, Earlier and Later move a fixed step per zoom.</summary>
    public Func<Element?>? Viewport { get; set; }

    /// <summary>
    /// A prefix for the controls' ids (<c>scheduler</c> gives <c>scheduler-today</c>, <c>scheduler-find</c>,
    /// <c>scheduler-undo</c>, <c>scheduler-redo</c>, <c>scheduler-level</c>, <c>scheduler-view</c>). None by default.
    /// </summary>
    public string? IdPrefix { get; set; }

    /// <summary>The toolbar's accessible name.</summary>
    public string AriaLabel { get; set; } = "Timeline tools";

    public bool ShowNavigation { get; set; } = true;

    public bool ShowZoom { get; set; } = true;

    public bool ShowFind { get; set; } = true;

    public bool ShowHistory { get; set; } = true;

    public bool ShowLevel { get; set; } = true;

    public bool ShowView { get; set; } = true;

    /// <summary>The "5 selected" badge beside find while several events are selected.</summary>
    public bool ShowSelection { get; set; } = true;

    /// <summary>
    /// What the View popover calls each tone of time range (Neutral, Accent, Warning and Danger by
    /// default): say, Warning as "Maintenance". Tones left out keep their own name.
    /// </summary>
    public IReadOnlyDictionary<RangeTone, string>? ToneLabels { get; set; }

    /// <summary>The host's own controls, at the end of the row.</summary>
    public Slot? Trailing { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var prefix = IdPrefix;
        Content IdOf(string part) => prefix is null ? Spread() : Id(prefix + "-" + part);
        var viewport = Viewport;
        var parts = new List<Content>();
        if (ShowNavigation)
        {
            parts.Add(Navigation(m, viewport, IdOf));
        }

        if (ShowZoom)
        {
            parts.Add(Zoom(m));
        }

        if (ShowFind)
        {
            parts.Add(Find(m, IdOf));
        }

        if (ShowSelection)
        {
            parts.Add(SelectionBadge(m, IdOf));
        }

        parts.Add(Div(Class("bz-scheduler-spacer")));
        if (ShowHistory || ShowLevel)
        {
            // Hidden through a wrapper while read-only: a class on the buttons would lose to their own display.
            parts.Add(Div(
                Class("bz-scheduler-group"),
                Attr("data-part", "edit"),
                Attr("hidden", () => m.ReadOnly.Value ? "" : null),
                ShowHistory ? History(m, IdOf) : Spread(),
                ShowLevel ? Level(m, IdOf) : Spread()));
        }

        if (ShowView)
        {
            parts.Add(View(m, IdOf, ToneLabels));
        }

        if (Trailing is { } trailing)
        {
            parts.Add(Div(Class("bz-scheduler-group"), Attr("data-part", "trailing"), trailing));
        }

        return Div([
            Attr("role", "toolbar"),
            Attr("aria-label", AriaLabel),
            Attr("data-slot", "scheduler-toolbar"),
            // The caller's classes join the toolbar's own.
            Splat(Attributes, "bz-scheduler-toolbar"),
            .. parts]);
    }

    // ---- Earlier, Today, Later ----------------------------------------------------------------------

    private static Node Navigation(TimelineModel m, Func<Element?>? viewport, Func<string, Content> idOf)
    {
        void Page(int direction)
        {
            if (BzSchedulerChrome.Measure(viewport?.Invoke()) is { } v && v.Width > TimelineModel.LabelWidth)
            {
                // GoTo puts a time a third of the way across the body: aim so that the left edge moves by 80%.
                var body = v.Width - TimelineModel.LabelWidth;
                var left = Math.Max(0, v.Left + direction * body * 0.8);
                m.GoTo(m.TimeAt(left + body / 3));
                return;
            }

            // Nothing tells where the screen is: step from the middle of the rendered window.
            var w = m.Rendered.Peek();
            var middle = m.TimeAt((w.X0 + w.X1) / 2);
            var step = SchedulerFormat.PageStep(m.ZoomIndex.Peek());
            m.GoTo(direction < 0 ? middle - step : middle + step);
        }

        return Div(
            Class("bz-scheduler-nav"),
            Attr("role", "group"),
            Attr("aria-label", "Date"),
            Tip(new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.IconSm,
                OnClick = () => Page(-1),
                Attributes = [idOf("earlier"), Attr("data-scheduler", "earlier"), Attr("aria-label", "Earlier")],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronLeft }),
            }, "Earlier"),
            Tip(new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = m.GoToToday,
                Attributes = [idOf("today"), Attr("data-scheduler", "today")],
                ChildContent = new Slot(() => "Today"),
            }, "Go to today"),
            Tip(new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.IconSm,
                OnClick = () => Page(1),
                Attributes = [idOf("later"), Attr("data-scheduler", "later"), Attr("aria-label", "Later")],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronRight }),
            }, "Later"));
    }

    // ---- zoom ---------------------------------------------------------------------------------------

    private static Node Zoom(TimelineModel m)
    {
        var zooms = TimelineModel.Zooms;
        var value = new Signal<string>(zooms[m.ZoomIndex.Peek()].Name);
        // Ctrl+wheel zooms the timeline too: follow it.
        _ = new Effect(() =>
        {
            var name = zooms[m.ZoomIndex.Value].Name;
            if (value.Peek() != name)
            {
                value.Value = name;
            }
        });
        return new BzSegmentedControl
        {
            Label = "Zoom",
            Small = true,
            Value = value,
            Options = zooms.Select(z => new Segment(z.Name, z.Name)).ToArray(),
            Attributes = [Attr("data-scheduler", "zoom")],
            OnValueChange = name =>
            {
                var index = Array.FindIndex(zooms, z => z.Name == name);
                if (index >= 0 && index != m.ZoomIndex.Peek())
                {
                    m.ZoomTo(index);
                }
            },
        }.Render();
    }

    // ---- find ---------------------------------------------------------------------------------------

    private static Node Find(TimelineModel m, Func<string, Content> idOf)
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
                        Placeholder = "Find an event",
                        Attributes =
                        [
                            idOf("find"),
                            Attr("data-scheduler", "find"),
                            Attr("aria-label", "Find an event by name (Enter for the next match)"),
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
                            ChildContent = new Slot(() => Text(() => missed.Value ? "No match" : "")),
                        }),
                    },
                }),
            });
    }

    // ---- undo, redo, level --------------------------------------------------------------------------

    private static Node History(TimelineModel m, Func<string, Content> idOf) => Div(
        Class("bz-scheduler-group"),
        Attr("role", "group"),
        Attr("aria-label", "History"),
        HistoryButton(m, idOf("undo"), "undo", "Undo", "Ctrl+Z", "Control+Z", UndoIcon, () => m.History.NextUndo, m.Undo),
        HistoryButton(m, idOf("redo"), "redo", "Redo", "Ctrl+Shift+Z", "Control+Shift+Z", RedoIcon, () => m.History.NextRedo, m.Redo));

    /// <summary>Disabled with nothing to do; its tooltip names what it would do.</summary>
    private static Node HistoryButton(TimelineModel m, Content id, string part, string verb, string keys, string ariaKeys, Icon icon, Func<string?> next, Action run)
    {
        // History is not a signal: read the revision with it so these follow every edit.
        string Title()
        {
            _ = m.Revision.Value;
            return SchedulerFormat.HistoryTitle(verb, next());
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

    private static Node Level(TimelineModel m, Func<string, Content> idOf) => Tip(new BzButton
    {
        Variant = ButtonVariant.Outline,
        Size = ButtonSize.Sm,
        OnClick = m.Level,
        Attributes = [idOf("level"), Attr("data-scheduler", "level")],
        ChildContent = new Slot(() => "Level"),
    }, "Delays events until none overlaps another on its resource, keeping every dependency and calendar; one undo takes it back.");

    // ---- the View popover -----------------------------------------------------------------------------

    private static Node View(TimelineModel m, Func<string, Content> idOf, IReadOnlyDictionary<RangeTone, string>? toneLabels)
    {
        var deps = Mirror(m.DependencyMode, d => d.ToString());
        var density = Mirror(m.Density, d => d.ToString());
        var bars = Mirror(m.BarStyle, b => b.ToString());
        var critical = new Signal<bool>(m.ShowCritical.Peek());
        _ = new Effect(() =>
        {
            var on = m.ShowCritical.Value;
            if (critical.Peek() != on)
            {
                critical.Value = on;
            }
        });

        return new BzPopover
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [idOf("view"), Attr("data-scheduler", "view")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Adjustments }, "View" }),
                },
                new BzPopoverContent
                {
                    Align = Align.End,
                    Attributes = [Class("bz-scheduler-view"), Attr("data-scheduler", "view-panel")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => "View") }),
                        },
                        Choice("Dependencies", "deps", deps,
                            [("Off", "Off"), ("Focus", "Focus"), ("All", "All")],
                            v => m.DependencyMode.Value = Enum.Parse<DependencyMode>(v)),
                        Choice("Density", "density", density,
                            [("Compact", "Compact"), ("Default", "Default"), ("Comfortable", "Comfortable")],
                            v => m.SetDensity(Enum.Parse<TimelineDensity>(v))),
                        Choice("Bars", "bars", bars,
                            [("Soft", "Soft"), ("Solid", "Solid")],
                            v => m.BarStyle.Value = Enum.Parse<BarStyle>(v)),
                        new BzSeparator(),
                        Toggle("Zebra rows", "zebra", m.Zebra, null),
                        Toggle("Critical path", "critical", critical, on =>
                        {
                            if (on != m.ShowCritical.Peek())
                            {
                                m.ToggleCritical();
                            }
                        }),
                        Ranges(m, toneLabels),
                    }),
                },
            }),
        }.Render();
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
                Span(Id(titleId), Class("bz-scheduler-section-title"), "Time ranges"),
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
        Attr("hidden", () => m.Selection.Value.Count > 1 ? null : ""),
        new BzBadge
        {
            Variant = BadgeVariant.Secondary,
            Attributes = [Class("bz-scheduler-selection-badge"), Attr("aria-live", "polite")],
            ChildContent = new Slot(() => Text(() => SchedulerFormat.Selected(m.Selection.Value.Count))),
        },
        new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconXs,
            OnClick = m.ClearSelection,
            Attributes = [idOf("clear-selection"), Attr("data-scheduler", "clear-selection"), Attr("aria-label", "Clear the selection"), Attr("title", "Clear the selection")],
            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
        });

    /// <summary>A labelled radio group of the model's choices; picking one applies it at once.</summary>
    private static Node Choice(string title, string part, Signal<string?> value, (string Value, string Label)[] options, Action<string> apply)
    {
        var titleId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-section"),
            Div(Id(titleId), Class("bz-scheduler-section-title"), title),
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
                    o.Label)).ToArray()),
            });
    }

    private static Node Toggle(string label, string part, Signal<bool> on, Action<bool>? change)
    {
        var labelId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-switch"),
            Span(Id(labelId), label),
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
    private static Signal<string?> Mirror<T>(Signal<T> source, Func<T, string> text)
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

    /// <summary>A control with a Blaizio tooltip that says what it does.</summary>
    internal static Node Tip(BzButton button, string tip)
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
                new BzTooltipContent { Attributes = [Class("bz-scheduler-tip")], ChildContent = new Slot(() => tip) },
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
