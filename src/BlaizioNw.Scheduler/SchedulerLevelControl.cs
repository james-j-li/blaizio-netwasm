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
/// The toolbar's Level, a split button: the main part levels everything; the arrow opens the options
/// (a date range, only the selected events, some resources, priority, splits, a longest delay). After
/// levelling, a toast says how many events moved, with Undo and Details: a popover by the button listing
/// each move ("Weld frame: Mon 4 Jan 08:00 to Tue 5 Jan 13:00 (+1 d 5 h, split)").
/// </summary>
internal static class SchedulerLevelControl
{
    private static readonly Icon ChevronIcon = new("<path d=\"M6 9l6 6l6 -6\" />", IconKind.Outline);

    /// <summary>The most moves the details list; the rest are counted.</summary>
    internal const int MaxDetails = 200;

    /// <summary>The split button (desktop), and the sheets a phone gets instead of its popovers (the options from the toolbar's More).</summary>
    internal sealed record Parts(Node Button, Node Sheets, Signal<bool> SheetOpen);

    public static Parts Build(TimelineModel m, Func<string, Content> idOf, IToastService? toasts, TimeSpan duration, Action refocus)
    {
        var s = m.Schedule;
        // The options, kept from one opening to the next.
        var from = new Signal<DateTime?>(null);
        var to = new Signal<DateTime?>(null);
        var onlySelected = new Signal<bool>(false);
        var resources = new Signal<IReadOnlyList<string>>(Array.Empty<string>());
        var priority = new Signal<bool>(true);
        var splits = new Signal<bool>(false);
        var maxDelay = new Signal<double?>(null);
        var optionsOpen = new Signal<bool>(false);
        var detailsOpen = new Signal<bool>(false);
        // A phone: the same options and details as bottom sheets.
        var sheetOpen = new Signal<bool>(false);
        var detailsSheetOpen = new Signal<bool>(false);
        var last = new Signal<(LevelResult Result, int Split)?>(null);
        string[]? keys = null;
        string[] Keys() => keys ??= SchedulerFormat.UniqueKeys(s.Resources.Select(r => r.Name).ToArray());

        int Selected()
        {
            _ = m.Revision.Value;
            _ = m.Selected.Value;
            return m.SelectionCount;
        }

        string? RangeError() => SchedulerFormat.RangeError(from.Value, to.Value?.AddDays(1));
        string? DelayError() => SchedulerFormat.MaxDelayError(maxDelay.Value);
        bool Valid() => RangeError() is null && DelayError() is null && (!onlySelected.Value || Selected() > 0);

        void Run(LevelOptions options)
        {
            optionsOpen.Value = false;
            detailsOpen.Value = false;
            sheetOpen.Value = false;
            detailsSheetOpen.Value = false;
            void ShowDetails()
            {
                if (SchedulerSurface.UseSheet())
                {
                    detailsSheetOpen.Value = true;
                }
                else
                {
                    detailsOpen.Value = true;
                }
            }

            if (LevelAndTell(m, options, toasts, duration, refocus, ShowDetails) is { } result)
            {
                last.Value = (result, result.Moves.Count(x => x.Split));
            }
        }

        LevelOptions Options()
        {
            var o = new LevelOptions
            {
                From = from.Peek(),
                To = to.Peek()?.AddDays(1),
                RespectPriority = priority.Peek(),
                AllowSplits = splits.Peek(),
                MaxDelay = maxDelay.Peek() is double h ? TimeSpan.FromMinutes(Math.Round(h * 60)) : null,
            };
            if (onlySelected.Peek())
            {
                o.Events = m.Selection.Value.ToArray();
            }

            if (resources.Peek() is { Count: > 0 } picked)
            {
                var index = Keys().Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i, StringComparer.Ordinal);
                o.Resources = picked.Where(index.ContainsKey).Select(k => index[k]).ToArray();
            }

            return o;
        }

        var main = BzSchedulerToolbar.Tip(m, new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            OnClick = () => Run(new LevelOptions()),
            Attributes = [idOf("level"), Attr("data-scheduler", "level")],
            ChildContent = new Slot(() => Text(() => m.T(ChromeText.Level))),
        }, () => m.T(ChromeText.LevelTip));

        var optionsPopover = new BzPopover
        {
            Open = optionsOpen,
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.IconSm,
                    Attributes = [idOf("level-options"), Attr("data-scheduler", "level-options"), Attr("aria-label", () => m.T(ChromeText.LevelOptions)), Attr("title", () => m.T(ChromeText.LevelOptions))],
                    ChildContent = new Slot(() => new BzIcon { Icon = ChevronIcon }),
                },
                new BzPopoverContent
                {
                    Align = Align.End,
                    Attributes = [Class("bz-scheduler-view bz-scheduler-level"), Attr("data-scheduler", "level-panel")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzPopoverTitle { ChildContent = new Slot(() => Text(() => m.T(ChromeText.Level))) },
                                new BzPopoverDescription { ChildContent = new Slot(() => "Only what these let move is delayed; the rest stays and is worked around.") },
                            }),
                        },
                        Panel(m, Keys, from, to, onlySelected, Selected, resources, priority, splits, maxDelay, RangeError, DelayError),
                        Footer(optionsOpen),
                    }),
                },
            }),
        };

        // Cancel and Level, at the foot of the options (always in view: the footer sticks).
        Node Footer(Signal<bool> open) => Div(
            Class("bz-scheduler-editor-footer"),
            Div(Class("bz-scheduler-spacer")),
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => open.Value = false,
                Attributes = [Attr("data-scheduler", "level-cancel")],
                ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
            },
            new BzButton
            {
                Size = ButtonSize.Sm,
                Disabled = new Prop<bool>(() => !Valid()),
                OnClick = () =>
                {
                    if (Valid())
                    {
                        Run(Options());
                    }
                },
                Attributes = [Attr("data-scheduler", "level-run")],
                ChildContent = new Slot(() => Text(() => m.T(ChromeText.Level))),
            });

        var sheets = Div(
            Style("display:contents"),
            new BzSchedulerSheet
            {
                Open = sheetOpen,
                Part = "level-panel",
                Attributes = [Class("bz-scheduler-level-sheet")],
                Title = new Slot(() => Text(() => m.T(ChromeText.Level))),
                Model = m,
                Description = "Only what these let move is delayed; the rest stays and is worked around.",
                ChildContent = new Slot(() => Div(
                    Class("bz-scheduler-editor"),
                    Panel(m, Keys, from, to, onlySelected, Selected, resources, priority, splits, maxDelay, RangeError, DelayError),
                    Footer(sheetOpen))),
            },
            new BzSchedulerSheet
            {
                Open = detailsSheetOpen,
                Part = "level-details",
                Attributes = [Class("bz-scheduler-level-details-sheet")],
                Title = new Slot(() => Text(() => last.Value is { } l ? SchedulerFormat.LevelToast(l.Result.Moves.Count, l.Split) : "Levelled")),
                ChildContent = new Slot(() => Details(m, last)),
            });

        // The details hang from the whole split button.
        var button = new BzPopover
        {
            Open = detailsOpen,
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverAnchor
                {
                    Attributes = [Class("bz-scheduler-level-anchor")],
                    ChildContent = new Slot(() => new BzButtonGroup
                    {
                        Attributes = [Attr("aria-label", "Level"), Attr("data-scheduler", "level-group")],
                        ChildContent = new Slot(() => new Content[] { main, optionsPopover }),
                    }),
                },
                new BzPopoverContent
                {
                    Align = Align.End,
                    Attributes = [Class("bz-scheduler-view bz-scheduler-level-details"), Attr("data-scheduler", "level-details")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            ChildContent = new Slot(() => new BzPopoverTitle
                            {
                                ChildContent = new Slot(() => Text(() => last.Value is { } l ? SchedulerFormat.LevelToast(l.Result.Moves.Count, l.Split) : "Levelled")),
                            }),
                        },
                        Details(m, last),
                    }),
                },
            }),
        }.Render();
        return new Parts(button, sheets, sheetOpen);
    }

    /// <summary>
    /// Levels with <paramref name="options"/> (one undo step), then, with <paramref name="toasts"/>, says how
    /// many events moved, with Undo (that levelling, while nothing came after it) and, given
    /// <paramref name="details"/>, a Details button that calls it.
    /// </summary>
    internal static LevelResult? LevelAndTell(TimelineModel m, LevelOptions options, IToastService? toasts, TimeSpan duration, Action refocus, Action? details)
    {
        var result = m.Level(options);
        if (result is null || toasts is null)
        {
            return result;
        }

        var count = m.History.UndoCount;
        var step = m.History.NextUndo;
        var moved = result.Moves.Count;
        var text = SchedulerFormat.LevelToast(moved, result.Moves.Count(x => x.Split));
        Timers.After(1, () => toasts.Show(text, new ToastOptions
        {
            Duration = duration,
            Action = moved == 0 ? null : new ToastAction("Undo", () =>
            {
                // That levelling, and nothing else: once another edit came after it, Undo does nothing.
                if (m.History.UndoCount == count && m.History.NextUndo == step && !m.ReadOnly.Peek())
                {
                    m.Undo();
                }

                BzSchedulerMenu.AfterKey(refocus);
            }),
            Cancel = moved == 0 || details is null ? null : new ToastAction("Details", () => BzSchedulerMenu.AfterKey(details)),
        }));
        return result;
    }

    private static Node Panel(
        TimelineModel m,
        Func<string[]> keys,
        Signal<DateTime?> from,
        Signal<DateTime?> to,
        Signal<bool> onlySelected,
        Func<int> selected,
        Signal<IReadOnlyList<string>> resources,
        Signal<bool> priority,
        Signal<bool> splits,
        Signal<double?> maxDelay,
        Func<string?> rangeError,
        Func<string?> delayError)
    {
        var fromId = UseId("bz-scheduler-level-from");
        var toId = UseId("bz-scheduler-level-to");
        var resourcesId = UseId("bz-scheduler-level-resources");
        var delayId = UseId("bz-scheduler-level-delay");
        return Div(
            Class("bz-scheduler-view-group"),
            Div(
                Class("bz-scheduler-section"),
                Div(Class("bz-scheduler-section-title"), "Events that start"),
                Div(
                    Class("bz-scheduler-level-dates"),
                    Div(
                        Class("bz-scheduler-field"),
                        new BzLabel { Attributes = [Id(fromId)], ChildContent = new Slot(() => "From") },
                        new BzInputDate { Value = from, ShowCalendar = true, InputAttributes = [Attr("aria-labelledby", fromId), Attr("data-scheduler", "level-from")] }),
                    Div(
                        Class("bz-scheduler-field"),
                        new BzLabel { Attributes = [Id(toId)], ChildContent = new Slot(() => "Until") },
                        new BzInputDate { Value = to, ShowCalendar = true, InputAttributes = [Attr("aria-labelledby", toId), Attr("data-scheduler", "level-to")] })),
                P(Class("bz-scheduler-hint"), "Empty: no limit on that side; “Until” counts the whole day."),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("data-scheduler", "level-range-error"), Attr("hidden", () => rangeError() is null ? "" : null), Text(() => rangeError() ?? ""))),
            Div(
                Class("bz-scheduler-section"),
                SwitchRow("Only the selected events", () => selected() switch
                {
                    0 => "Select events on the timeline first.",
                    1 => "1 is selected.",
                    var n => n.ToString("N0", CultureInfo.InvariantCulture) + " are selected.",
                }, "level-selected", onlySelected, () => selected() == 0 && !onlySelected.Value)),
            Div(
                Class("bz-scheduler-section"),
                Div(Id(resourcesId), Class("bz-scheduler-section-title"), "Resources"),
                new BzSelect
                {
                    SelectionMode = SelectionMode.Multiple,
                    Values = resources,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabelledBy = resourcesId,
                            Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "level-resources")],
                            ChildContent = new Slot(() => new BzSelectValue { Placeholder = "All resources" }),
                        },
                        new BzSelectContent
                        {
                            Attributes = [Attr("data-scheduler", "level-resource-list")],
                            ChildContent = new Slot(() => keys().Select(k => (Content)new BzSelectItem
                            {
                                Value = k,
                                Attributes = [Attr("data-value", k)],
                                ChildContent = new Slot(() => k),
                            }).ToArray()),
                        },
                    }),
                },
                P(Class("bz-scheduler-hint"), "None picked: every resource.")),
            Div(
                Class("bz-scheduler-section"),
                SwitchRow("Respect priority", () => "The higher priority keeps its place; the lower waits.", "level-priority", priority, null),
                SwitchRow("Allow splits", () => "An event may pause around what is in the way, when that ends it sooner.", "level-splits", splits, null)),
            Div(
                Class("bz-scheduler-section"),
                new BzLabel { Attributes = [Id(delayId)], ChildContent = new Slot(() => "Longest delay (hours)") },
                new BzInputNumber<double?>
                {
                    Value = maxDelay,
                    Min = 0,
                    Step = 1,
                    LargeStep = 8,
                    Placeholder = "No limit",
                    Buttons = false,
                    InputAttributes = [Attr("aria-labelledby", delayId), Attr("data-scheduler", "level-max-delay")],
                },
                P(Class("bz-scheduler-hint"), "An event that would wait longer stays where it is, still overlapping."),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("hidden", () => delayError() is null ? "" : null), Text(() => delayError() ?? ""))));
    }

    private static Node SwitchRow(string label, Func<string> hint, string part, Signal<bool> on, Func<bool>? disabled)
    {
        var labelId = UseId("bz-scheduler-" + part);
        var hintId = UseId("bz-scheduler-" + part + "-hint");
        return Div(
            Class("bz-scheduler-switch-row"),
            Div(
                Class("bz-scheduler-switch-text"),
                Span(Id(labelId), Class("bz-scheduler-switch-label"), label),
                Span(Id(hintId), Class("bz-scheduler-hint"), Text(hint))),
            new BzSwitch
            {
                Checked = on,
                Size = SwitchSize.Sm,
                AriaLabelledBy = labelId,
                Disabled = disabled is null ? default : new Prop<bool>(disabled),
                Attributes = [Attr("aria-describedby", hintId), Attr("data-scheduler", part)],
            });
    }

    private static Node Details(TimelineModel m, Signal<(LevelResult Result, int Split)?> last) => Div(
        Class("bz-scheduler-level-moves"),
        Each(
            () => last.Value is { } l ? [l] : Array.Empty<(LevelResult Result, int Split)>(),
            l => l.Result,
            l =>
            {
                var s = m.Schedule;
                var moves = l.Result.Moves;
                var shown = moves.Take(MaxDetails).ToArray();
                return Div(
                    Class("contents"),
                    Ul(
                        [Class("bz-scheduler-level-list"),
                        Attr("data-scheduler", "level-moves"),
                        .. shown.Select(x => (Content)Li(
                            new BzButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ButtonSize.Sm,
                                OnClick = () => m.Reveal(x.EventId),
                                Attributes = [Class("bz-scheduler-level-move"), Attr("data-scheduler", "level-move"), Attr("title", "Show it on the timeline")],
                                ChildContent = new Slot(() => SchedulerFormat.LevelMove(
                                    x.EventId >= 0 && x.EventId < s.Events.Count ? s.Events[x.EventId].Name : "Event " + x.EventId,
                                    x.From,
                                    x.To,
                                    x.Split)),
                            }))]),
                    moves.Count > shown.Length
                        ? P(Class("bz-scheduler-hint"), "and " + SchedulerFormat.Events(moves.Count - shown.Length) + " more.")
                        : Spread());
            }));
}
