using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The four tabs of <see cref="BzSchedulerEventEditor"/>, each built from a <see cref="SchedulerEventDraft"/>:
/// a tab is built again each time it is shown, its values living in the draft's signals.
/// </summary>
internal static class SchedulerEditorTabs
{
    private static readonly Icon RemoveIcon = BzGlyphs.X;

    // ---- General --------------------------------------------------------------------------------------

    public static Node General(TimelineModel m, SchedulerEventDraft d, string[] keys, int cap, bool focus, Action<BzInputText>? nameInput = null)
    {
        var nameId = UseId("bz-scheduler-name");
        var resourceLabelId = UseId("bz-scheduler-resource");
        var workId = UseId("bz-scheduler-work");
        var milestoneId = UseId("bz-scheduler-milestone");
        var progressId = UseId("bz-scheduler-progress");
        var zero = new Signal<double>(0);
        return Div(
            Class("bz-scheduler-panel-body"),
            new BzField
            {
                Error = new Prop<string?>(d.NameError),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzFieldLabel { For = nameId, ChildContent = new Slot(() => Text(() => m.T(ChromeText.Name))) },
                    new BzFieldControl
                    {
                        ChildContent = new Slot<BzRenderProps>(p =>
                        {
                            var input = new BzInputText
                            {
                                Value = d.Name,
                                AutoFocus = focus,
                                AutoSelect = focus,
                                Attributes = [Id(nameId), Attr("data-scheduler", "editor-name"), Attr("autocomplete", "off"), Splat(p.Attributes)],
                            };
                            nameInput?.Invoke(input);
                            return input;
                        }),
                    },
                    new BzFieldError(),
                }),
            },
            Div(
                Class("bz-scheduler-field"),
                new BzLabel { Attributes = [Id(resourceLabelId)], ChildContent = new Slot(() => Text(() => m.T(ChromeText.Resource))) },
                ResourcePicker(d.Resource, keys, cap, "Resource", [Attr("data-scheduler", "editor-resource"), Attr("aria-labelledby", resourceLabelId)], "editor-resources", count: true)),
            // The work, and beside it whether the event is a milestone (no work: a diamond on the timeline).
            Div(
                Class("bz-scheduler-work"),
                new BzField
                {
                    Error = new Prop<string?>(d.WorkError),
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzFieldLabel { For = workId, ChildContent = new Slot(() => Text(() => m.T(ChromeText.WorkHours))) },
                        new BzFieldControl
                        {
                            // A milestone shows 0, disabled; the hours typed before come back with the switch off.
                            ChildContent = new Slot<BzRenderProps>(p => Div(
                                Style("display:contents"),
                                Each(() => new[] { d.Milestone.Value }, on => on, on => new BzInputNumber<double>
                                {
                                    Value = on ? zero : d.Hours,
                                    Min = on ? 0 : 0.25,
                                    Step = 0.25,
                                    LargeStep = 1,
                                    Disabled = on,
                                    InputAttributes = [Splat(p.Attributes), Id(workId), Attr("data-scheduler", "editor-work")],
                                }.Render()))),
                        },
                        new BzFieldError(),
                    }),
                },
                Div(
                    Class("bz-scheduler-milestone"),
                    Span(Id(milestoneId), Class("bz-scheduler-milestone-label"), Text(() => m.T(ChromeText.Milestone))),
                    new BzSwitch
                    {
                        Checked = d.Milestone,
                        AriaLabelledBy = milestoneId,
                        Attributes = [Attr("data-scheduler", "editor-milestone")],
                    })),
            Div(
                Class("bz-scheduler-progress-row"),
                new BzLabel { Attributes = [Id(progressId)], ChildContent = new Slot(() => Text(() => m.T(ChromeText.Progress))) },
                Div(
                    Class("bz-scheduler-progress"),
                    new BzSlider
                    {
                        Value = d.Progress,
                        Min = 0,
                        Max = 100,
                        Step = 5,
                        AriaLabel = m.T(ChromeText.Progress),
                        Disabled = new Prop<bool>(() => d.Milestone.Value),
                        Attributes = [Attr("data-scheduler", "editor-progress")],
                    },
                    Span(
                        Class("bz-scheduler-progress-value"),
                        Attr("data-scheduler", "editor-progress-value"),
                        Text(() => d.Milestone.Value ? "–" : SchedulerFormat.Percent(d.Progress.Value / 100))))));
    }

    // ---- Schedule -------------------------------------------------------------------------------------

    public static Node Schedule(TimelineModel m, SchedulerEventDraft d, IReadOnlyList<SchedulerEditorSection>? sections = null)
    {
        var ruleId = UseId("bz-scheduler-rule");
        var deadlineId = UseId("bz-scheduler-deadline");
        var pinnedId = UseId("bz-scheduler-pinned");
        var calendarId = UseId("bz-scheduler-calendar");
        var priorityId = UseId("bz-scheduler-priority");
        var beforeId = UseId("bz-scheduler-buffer-before");
        var afterId = UseId("bz-scheduler-buffer-after");
        var e = d.Event;

        return Div(
            Class("bz-scheduler-panel-body"),
            // The chrome parts' own sections first (Repeat), each with what it needs fixed.
            Div([Class("bz-scheduler-contents"), .. (sections ?? []).Select(x => (Content)Div(
                Class("bz-scheduler-editor-section"),
                x.Body(),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("hidden", () => x.Error() is null ? "" : null), Text(() => x.Error() ?? ""))))]),
            // The date rule: a select, and its date (disabled for the two without one).
            Div(
                Class("bz-scheduler-field"),
                new BzLabel { Attributes = [Id(ruleId)], ChildContent = new Slot(() => "Date rule") },
                new BzSelect
                {
                    Value = d.Rule,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabelledBy = ruleId,
                            Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "editor-rule")],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent
                        {
                            Attributes = [Attr("data-scheduler", "editor-rules")],
                            ChildContent = new Slot(() => SchedulerFormat.RuleOrder.Select(r => (Content)new BzSelectItem
                            {
                                Value = r.ToString(CultureInfo.InvariantCulture),
                                Attributes = [Attr("data-value", r.ToString(CultureInfo.InvariantCulture))],
                                ChildContent = new Slot(() => SchedulerFormat.RuleName(r)),
                            }).ToArray()),
                        },
                    }),
                },
                Div(
                    Style("display:contents"),
                    Each(() => new[] { SchedulerFormat.RuleHasDate(d.RuleNumber) }, on => on, on => DateAndTime(d.RuleDate, d.RuleTime, ruleId, "editor-rule-date", "editor-rule-time", disabled: !on))),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("data-scheduler", "editor-rule-error"), Attr("hidden", () => d.RuleError() is null ? "" : null), Text(() => d.RuleError() ?? "")),
                P(Class("bz-scheduler-hint"), Text(() => SchedulerFormat.RuleHint(d.RuleNumber))),
                P(
                    Class("bz-scheduler-warn"),
                    Attr("data-scheduler", "editor-rule-broken"),
                    Attr("hidden", () => { _ = m.Revision.Value; return e.ConstraintViolated ? null : ""; }),
                    "Not met now: what it waits for puts it later.")),
            // The deadline: a date and time, or none.
            Div(
                Class("bz-scheduler-field"),
                Div(
                    Class("bz-scheduler-label-row"),
                    new BzLabel { Attributes = [Id(deadlineId)], ChildContent = new Slot(() => "Deadline") },
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Xs,
                        OnClick = () =>
                        {
                            d.DeadlineDate.Value = null;
                            d.DeadlineTime.Value = null;
                        },
                        Attributes =
                        [
                            Attr("data-scheduler", "editor-deadline-clear"),
                            Attr("aria-label", "Clear the deadline"),
                            Attr("hidden", () => d.DeadlineDate.Value is null ? "" : null),
                        ],
                        ChildContent = new Slot(() => "Clear"),
                    }),
                DateAndTime(d.DeadlineDate, d.DeadlineTime, deadlineId, "editor-deadline-date", "editor-deadline-time", disabled: false),
                P(Class("bz-scheduler-hint"), Text(() => d.DeadlineDate.Value is null
                    ? "None. A deadline is a flag on the bar; nothing moves for it."
                    : "A flag on the bar; nothing moves for it. Without a time, 17:00.")),
                P(
                    Class("bz-scheduler-warn"),
                    Attr("data-scheduler", "editor-deadline-missed"),
                    Attr("hidden", () => { _ = m.Revision.Value; return e.MissesDeadline ? null : ""; }),
                    Text(() =>
                    {
                        _ = m.Revision.Value;
                        return e.Deadline is { } dl && e.End > dl ? "Missed now: it ends " + SchedulerFormat.Delay(e.End - dl).TrimStart('+') + " after it." : "";
                    }))),
            // Pinned.
            Div(
                Class("bz-scheduler-switch-row"),
                Div(
                    Class("bz-scheduler-switch-text"),
                    Span(Id(pinnedId), Class("bz-scheduler-switch-label"), "Pinned"),
                    Span(Class("bz-scheduler-hint"), "It stays where it is; a link it breaks is drawn dashed.")),
                new BzSwitch
                {
                    Checked = d.Pinned,
                    AriaLabelledBy = pinnedId,
                    Attributes = [Attr("data-scheduler", "editor-pinned")],
                }),
            // The calendar, when the host names some.
            d.Calendars.Count == 0
                ? Spread()
                : Div(
                    Class("bz-scheduler-field"),
                    new BzLabel { Attributes = [Id(calendarId)], ChildContent = new Slot(() => "Calendar") },
                    new BzSelect
                    {
                        Value = d.Calendar,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSelectTrigger
                            {
                                Size = SelectTriggerSize.Sm,
                                AriaLabelledBy = calendarId,
                                Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "editor-calendar")],
                                ChildContent = new Slot(() => new BzSelectValue()),
                            },
                            new BzSelectContent
                            {
                                Attributes = [Attr("data-scheduler", "editor-calendars")],
                                ChildContent = new Slot(() => CalendarItems(d)),
                            },
                        }),
                    }),
            // Priority and the buffers.
            Div(
                Class("bz-scheduler-pair"),
                NumberField("Priority", priorityId, "editor-priority", d.Priority, d.PriorityError, min: 0, max: 1000, step: 50, largeStep: 100),
                Div(Class("bz-scheduler-hint bz-scheduler-pair-hint"), "Levelling books the higher first; 500 is the usual.")),
            Div(
                Class("bz-scheduler-pair"),
                NumberField("Buffer before (h)", beforeId, "editor-buffer-before", d.BufferBefore, d.BufferBeforeError, min: 0, max: null, step: 0.25, largeStep: 1),
                NumberField("Buffer after (h)", afterId, "editor-buffer-after", d.BufferAfter, d.BufferAfterError, min: 0, max: null, step: 0.25, largeStep: 1)),
            P(Class("bz-scheduler-hint"), "Buffers keep its rows free before and after it (set-up, clean-up); links ignore them."),
            d.Rules ? Rules(d) : Spread());
    }

    /// <summary>The lock mark (a padlock), for the editor's title badge and the site's legend.</summary>
    public static readonly Icon LockIcon = new(
        "<path d=\"M5 13a2 2 0 0 1 2 -2h10a2 2 0 0 1 2 2v6a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2z\" /><path d=\"M11 16a1 1 0 1 0 2 0a1 1 0 0 0 -2 0\" /><path d=\"M8 11v-4a4 4 0 1 1 8 0v4\" />",
        IconKind.Outline);

    /// <summary>
    /// "Locked" or "Partly locked" beside the editor's title while the event (as saved) cannot be changed in some way from the
    /// timeline; nothing while it can.
    /// </summary>
    public static Node LockBadge(TimelineModel m, int id)
    {
        string? Text()
        {
            _ = m.Revision.Value;
            var e = m.Schedule.Events[id];
            var o = m.Options;
            var editable = e.Editable ?? o.Editable;
            return SchedulerFormat.LockText(editable, e.StartEditable ?? o.StartEditable, e.DurationEditable ?? o.DurationEditable, e.ResourceEditable ?? o.ResourceEditable);
        }

        return Span(
            Class("bz-scheduler-lock"),
            Attr("data-scheduler", "editor-lock"),
            Attr("hidden", () => Text() is null ? "" : null),
            new BzBadge
            {
                Variant = BadgeVariant.Outline,
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = LockIcon }, Html.Text(() => Text() ?? "") }),
            });
    }

    // 0.7.0, with BzSchedulerChrome.EditRules: what a drag or a key may do to the event, and the days it must stay within.
    private static Node Rules(SchedulerEventDraft d)
    {
        var locksId = UseId("bz-scheduler-locks");
        var betweenId = UseId("bz-scheduler-between");
        Node Lock(string label, string hint, Signal<bool> on, string part)
        {
            var labelId = UseId("bz-scheduler-" + part);
            return Div(
                Class("bz-scheduler-switch-row"),
                Div(
                    Class("bz-scheduler-switch-text"),
                    Span(Id(labelId), Class("bz-scheduler-switch-label"), label),
                    Span(Class("bz-scheduler-hint"), hint)),
                new BzSwitch { Checked = on, AriaLabelledBy = labelId, Attributes = [Attr("data-scheduler", part)] });
        }

        return Div(
            Class("bz-scheduler-contents"),
            Div(
                Class("bz-scheduler-section bz-scheduler-locks"),
                Attr("role", "group"),
                Attr("aria-labelledby", locksId),
                Attr("data-scheduler", "editor-locks"),
                Div(Id(locksId), Class("bz-scheduler-section-title"), "Locks"),
                Lock("Can move", "Its start, by a drag or the arrow keys.", d.CanMove, "editor-lock-move"),
                Lock("Can resize", "Its length, by the end edge.", d.CanResize, "editor-lock-resize"),
                Lock("Can change row", "Dragged onto another resource.", d.CanChangeRow, "editor-lock-row"),
                Lock("May overlap", "Dropped over another event on its row.", d.MayOverlap, "editor-lock-overlap")),
            Div(
                Class("bz-scheduler-field"),
                Attr("data-scheduler", "editor-only-between"),
                Div(
                    Class("bz-scheduler-label-row"),
                    new BzLabel { Attributes = [Id(betweenId)], ChildContent = new Slot(() => "Only between") },
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Xs,
                        OnClick = () =>
                        {
                            d.OnlyFrom.Value = null;
                            d.OnlyUntil.Value = null;
                        },
                        Attributes =
                        [
                            Attr("data-scheduler", "editor-only-clear"),
                            Attr("aria-label", "Clear the dates it must stay between"),
                            Attr("hidden", () => d.OnlyFrom.Value is null && d.OnlyUntil.Value is null ? "" : null),
                        ],
                        ChildContent = new Slot(() => "Clear"),
                    }),
                Div(
                    Class("bz-scheduler-start"),
                    new BzInputDate
                    {
                        Value = d.OnlyFrom,
                        ShowCalendar = true,
                        InputAttributes = [Attr("aria-label", "Only between: from"), Attr("data-scheduler", "editor-only-from")],
                    },
                    new BzInputDate
                    {
                        Value = d.OnlyUntil,
                        ShowCalendar = true,
                        InputAttributes = [Attr("aria-label", "Only between: until"), Attr("data-scheduler", "editor-only-until")],
                    }),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("data-scheduler", "editor-only-error"), Attr("hidden", () => d.OnlyBetweenError() is null ? "" : null), Text(() => d.OnlyBetweenError() ?? "")),
                P(Class("bz-scheduler-hint"), Text(() => SchedulerFormat.OnlyBetweenHint(d.OnlyFrom.Value, d.OnlyUntil.Value)))));
    }

    private static Content[] CalendarItems(SchedulerEventDraft d)
    {
        var items = new List<Content>
        {
            Item(SchedulerEventDraft.ResourceCalendar, "Its resource's calendar"),
        };
        foreach (var (name, _) in d.Calendars)
        {
            items.Add(Item(name, name));
        }

        if (d.Calendar.Peek() == SchedulerEventDraft.OwnCalendar)
        {
            items.Add(Item(SchedulerEventDraft.OwnCalendar, "Its own calendar"));
        }

        return [.. items];

        static Content Item(string value, string label) => new BzSelectItem
        {
            Value = value,
            Attributes = [Attr("data-value", value)],
            ChildContent = new Slot(() => label),
        };
    }

    /// <summary>A date and a time side by side, both labelled by <paramref name="labelId"/>.</summary>
    private static Node DateAndTime(Signal<DateTime?> date, Signal<TimeSpan?> time, string labelId, string datePart, string timePart, bool disabled) => Div(
        Class("bz-scheduler-start"),
        new BzInputDate
        {
            Value = date,
            ShowCalendar = true,
            Disabled = disabled,
            InputAttributes = [Attr("aria-labelledby", labelId), Attr("data-scheduler", datePart)],
        },
        new BzInputTime
        {
            Value = time,
            HourCycle = InputTimeHourCycle.TwentyFourHour,
            MinuteStep = 15,
            Disabled = disabled,
            InputAttributes = [Attr("data-scheduler", timePart)],
        });

    /// <summary>A labelled number field with its message.</summary>
    private static Node NumberField(string label, string id, string part, Signal<double> value, Func<string?> error, double? min, double? max, double step, double largeStep) =>
        new BzField
        {
            Error = new Prop<string?>(error),
            ChildContent = new Slot(() => new Content[]
            {
                new BzFieldLabel { For = id, ChildContent = new Slot(() => label) },
                new BzFieldControl
                {
                    ChildContent = new Slot<BzRenderProps>(p => new BzInputNumber<double>
                    {
                        Value = value,
                        Min = min,
                        Max = max,
                        Step = step,
                        LargeStep = largeStep,
                        InputAttributes = [Splat(p.Attributes), Id(id), Attr("data-scheduler", part)],
                    }),
                },
                new BzFieldError(),
            }),
        }.Render();

    // ---- Resources ------------------------------------------------------------------------------------

    public static Node Resources(SchedulerEventDraft d, string[] keys, int cap)
    {
        var effortId = UseId("bz-scheduler-effort");
        var listId = UseId("bz-scheduler-assignments");
        return Div(
            Class("bz-scheduler-panel-body"),
            Div(
                Class("bz-scheduler-field"),
                Div(Class("bz-scheduler-assign-head"), Attr("aria-hidden", "true"), Span("Resource"), Span("Units"), Span()),
                Div(
                    Id(listId),
                    Class("bz-scheduler-assign-list"),
                    Attr("role", "group"),
                    Attr("aria-label", "Resources on this event"),
                    Attr("data-scheduler", "editor-assignments"),
                    Each(() => d.Assignments.Value, r => r.Key, r => AssignmentRowView(d, r, keys, cap))),
                P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("hidden", () => d.DuplicateError() is null ? "" : null), Text(() => d.DuplicateError() ?? "")),
                Div(
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Xs,
                        OnClick = d.AddAssignment,
                        Disabled = new Prop<bool>(() => d.Assignments.Value.Count >= keys.Length),
                        Attributes = [Attr("data-scheduler", "editor-add-assignment")],
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, "Add a resource" }),
                    })),
            Div(
                Class("bz-scheduler-switch-row"),
                Div(
                    Class("bz-scheduler-switch-text"),
                    Span(Id(effortId), Class("bz-scheduler-switch-label"), "Effort-driven"),
                    Span(Class("bz-scheduler-hint"), "The work is shared: more hands, less time.")),
                new BzSwitch
                {
                    Checked = d.EffortDriven,
                    AriaLabelledBy = effortId,
                    Attributes = [Attr("data-scheduler", "editor-effort")],
                }),
            P(
                Class("bz-scheduler-duration"),
                Attr("data-scheduler", "editor-duration"),
                Attr("aria-live", "polite"),
                Text(() =>
                {
                    var rows = d.Assignments.Value;
                    var units = 0.0;
                    foreach (var r in rows)
                    {
                        units += SchedulerFormat.UnitsFromPercent(r.Percent.Value);
                    }

                    return SchedulerFormat.DurationLine(d.Work, d.EffortDriven.Value, units, rows.Count);
                })));
    }

    private static Node AssignmentRowView(SchedulerEventDraft d, AssignmentRow row, string[] keys, int cap)
    {
        var unitsId = UseId("bz-scheduler-units");
        string Name() => row.Resource.Value ?? "this resource";
        return Div(
            Class("bz-scheduler-assign"),
            Attr("data-scheduler", "editor-assignment"),
            Div(
                Class("bz-scheduler-assign-row"),
                ResourcePicker(row.Resource, keys, cap, "Resource", [Attr("data-scheduler", "editor-assignment-resource"), Attr("aria-label", "Resource")], "editor-assignment-resources", count: false),
                Div(
                    Class("bz-scheduler-units"),
                    new BzInputNumber<double>
                    {
                        Value = row.Percent,
                        Min = 1,
                        Max = 10000,
                        Step = 1,
                        LargeStep = 25,
                        Buttons = false,
                        InputAttributes = [Id(unitsId), Attr("data-scheduler", "editor-units"), Attr("aria-label", "Units, percent of full time")],
                    },
                    Span(Class("bz-scheduler-units-sign"), Attr("aria-hidden", "true"), "%")),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = () => d.RemoveAssignment(row),
                    Disabled = new Prop<bool>(() => d.Assignments.Value.Count < 2),
                    Attributes = [Attr("data-scheduler", "editor-remove-assignment"), Attr("aria-label", () => "Take " + Name() + " off"), Attr("title", "Take it off this event")],
                    ChildContent = new Slot(() => new BzIcon { Icon = RemoveIcon }),
                }),
            P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("hidden", () => SchedulerEventDraft.UnitsError(row) is null ? "" : null), Text(() => SchedulerEventDraft.UnitsError(row) ?? "")));
    }

    // ---- Links ----------------------------------------------------------------------------------------

    public static Node Links(TimelineModel m, SchedulerEventDraft d, int cap)
    {
        var s = m.Schedule;
        // Every other live event, by a unique name, for the add pickers.
        string[]? eventKeys = null;
        int[]? eventIds = null;
        (string[] Keys, int[] Ids) Events()
        {
            if (eventKeys is null)
            {
                var ids = s.Events.Where(x => !x.IsRemoved && x.Id != d.Id).Select(x => x.Id).ToArray();
                eventKeys = SchedulerFormat.UniqueKeys(ids.Select(i => s.Events[i].Name).ToArray());
                eventIds = ids;
            }

            return (eventKeys, eventIds!);
        }

        return Div(
            Class("bz-scheduler-panel-body"),
            LinkSection(m, d, "Waits for", "preds", d.Predecessors, predecessor: true, "Add an event it waits for", Events, cap),
            LinkSection(m, d, "Followed by", "succs", d.Successors, predecessor: false, "Add an event that waits for it", Events, cap));
    }

    private static Node LinkSection(TimelineModel m, SchedulerEventDraft d, string title, string part, Signal<IReadOnlyList<LinkRow>> rows, bool predecessor, string addLabel,
        Func<(string[] Keys, int[] Ids)> events, int cap)
    {
        var titleId = UseId("bz-scheduler-" + part);
        var pick = new Signal<string?>(null);
        var search = new Signal<string?>("");
        var found = new Signal<IReadOnlyList<string>>(Array.Empty<string>());
        var said = new Signal<string?>(null);

        void Search(string? q) => found.Value = SchedulerFormat.Matches(events().Keys, q, cap);

        void Add(string? key)
        {
            if (key is null)
            {
                return;
            }

            var (keys, ids) = events();
            var i = Array.IndexOf(keys, key);
            if (i < 0)
            {
                return;
            }

            var other = ids[i];
            var already = rows.Peek().Any(r => r.Other == other);
            said.Value = already ? m.Schedule.Events[other].Name + " is in the list already." : null;
            if (!already)
            {
                rows.Value = [.. rows.Peek(), d.NewLink(other)];
            }

            // Ready for the next one.
            Timers.After(1, () =>
            {
                pick.Value = null;
                search.Value = "";
            });
        }

        return Div(
            Class("bz-scheduler-field"),
            Attr("data-scheduler", "editor-" + part),
            Div(Id(titleId), Class("bz-scheduler-section-title"), title),
            Div(
                Class("bz-scheduler-link-list"),
                Attr("role", "group"),
                Attr("aria-labelledby", titleId),
                Each(() => rows.Value, r => r.Key, r => LinkRowView(m, d, r, rows, predecessor)),
                P(Class("bz-scheduler-hint"), Attr("hidden", () => rows.Value.Count == 0 ? null : ""), "None.")),
            new BzCombobox<string>
            {
                Items = found,
                Value = pick,
                Search = search,
                ShouldFilter = false,
                Label = addLabel,
                OnOpenChange = isOpen =>
                {
                    if (isOpen)
                    {
                        Search(search.Peek());
                    }
                },
                OnSearchChange = Search,
                OnValueChange = Add,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzComboboxInput { Placeholder = addLabel, Attributes = [Attr("data-scheduler", "editor-add-" + part), Attr("aria-label", addLabel)] },
                    new BzComboboxContent
                    {
                        Attributes = [Attr("data-scheduler", "editor-" + part + "-options")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzComboboxEmpty { ChildContent = new Slot(() => "No event matches.") },
                            new BzComboboxList<string>
                            {
                                ChildContent = new Slot<string>(k => new BzComboboxItem<string> { Value = k, ChildContent = new Slot(() => k) }),
                            },
                        }),
                    },
                }),
            },
            P(Class("bz-scheduler-hint"), Attr("role", "status"), Attr("hidden", () => said.Value is null ? "" : null), Text(() => said.Value ?? "")));
    }

    private static Node LinkRowView(TimelineModel m, SchedulerEventDraft d, LinkRow row, Signal<IReadOnlyList<LinkRow>> rows, bool predecessor)
    {
        var s = m.Schedule;
        var other = s.Events[row.Other].Name;
        var self = d.Event.Name;
        var (from, to) = predecessor ? (other, self) : (self, other);
        var typeId = UseId("bz-scheduler-link-type");
        var lagId = UseId("bz-scheduler-link-lag");
        return Div(
            Class("bz-scheduler-link-item"),
            Attr("data-scheduler", "editor-link"),
            Attr("data-other", row.Other.ToString(CultureInfo.InvariantCulture)),
            Div(
                Class("bz-scheduler-link-item-head"),
                Span(Class("bz-scheduler-link-name"), Attr("title", other), other),
                row.IsNew ? new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "New") }.Render() : Spread(),
                Span(
                    Class("bz-scheduler-warn bz-scheduler-link-broken"),
                    Attr("hidden", () =>
                    {
                        _ = m.Revision.Value;
                        var (a, b) = predecessor ? (row.Other, d.Id) : (d.Id, row.Other);
                        return !row.IsNew && s.LagOf(a, b) is not null && s.LinkSlip(a, b) > TimeSpan.Zero ? null : "";
                    }),
                    "Broken"),
                Div(Class("bz-scheduler-spacer")),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconXs,
                    OnClick = () => rows.Value = rows.Peek().Where(r => !ReferenceEquals(r, row)).ToArray(),
                    Attributes = [Attr("data-scheduler", "editor-remove-link"), Attr("aria-label", "Remove the link with " + other), Attr("title", "Remove this link")],
                    ChildContent = new Slot(() => new BzIcon { Icon = RemoveIcon }),
                }),
            Div(
                Class("bz-scheduler-link-item-row"),
                new BzSelect
                {
                    Value = row.Type,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabel = "Link type with " + other,
                            Attributes = [Id(typeId), Class("bz-scheduler-select"), Attr("data-scheduler", "editor-link-type")],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent
                        {
                            ChildContent = new Slot(() => Enumerable.Range(0, 4).Select(t => (Content)new BzSelectItem
                            {
                                Value = t.ToString(CultureInfo.InvariantCulture),
                                Attributes = [Attr("data-value", t.ToString(CultureInfo.InvariantCulture))],
                                ChildContent = new Slot(() => SchedulerFormat.LinkTypeName(t)),
                            }).ToArray()),
                        },
                    }),
                },
                Div(
                    Class("bz-scheduler-lag"),
                    new BzInputNumber<double>
                    {
                        Value = row.Hours,
                        Step = 0.25,
                        LargeStep = 1,
                        Buttons = false,
                        InputAttributes = [Id(lagId), Attr("data-scheduler", "editor-link-lag"), Attr("aria-label", "Lag in hours (below 0: a lead)")],
                    },
                    Span(Class("bz-scheduler-lag-word"), Attr("data-scheduler", "editor-link-lag-word"), Text(() => "h " + SchedulerFormat.LagWord(row.Hours.Value).ToLowerInvariant())))),
            P(Class("bz-scheduler-hint"), Text(() => SchedulerFormat.LinkTypeExplanation(row.TypeNumber, from, to))),
            P(Class("bz-scheduler-field-error"), Attr("role", "alert"), Attr("hidden", () => d.LoopError(row, predecessor) is null ? "" : null), Text(() => d.LoopError(row, predecessor) ?? "")));
    }

    // ---- shared -----------------------------------------------------------------------------------------

    /// <summary>A combobox of resources by unique name, narrowed by typing; with <paramref name="count"/>, "50 of 1,204" under a capped list.</summary>
    internal static Node ResourcePicker(Signal<string?> value, string[] keys, int cap, string label, Content[] inputAttributes, string listPart, bool count)
    {
        var found = new Signal<IReadOnlyList<string>>(SchedulerFormat.Matches(keys, null, cap, value.Peek()));
        var shownOf = new Signal<int>(keys.Length);
        return new BzCombobox<string>
        {
            Items = found,
            Value = value,
            ShouldFilter = false,
            Label = label,
            OnSearchChange = q =>
            {
                found.Value = SchedulerFormat.Matches(keys, q, cap, value.Peek());
                shownOf.Value = SchedulerFormat.CountMatches(keys, q, value.Peek());
            },
            ChildContent = new Slot(() => new Content[]
            {
                new BzComboboxInput { Placeholder = "Find a resource", Attributes = inputAttributes },
                new BzComboboxContent
                {
                    Attributes = [Attr("data-scheduler", listPart)],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxEmpty { ChildContent = new Slot(() => "No resource matches.") },
                        new BzComboboxList<string>
                        {
                            ChildContent = new Slot<string>(k => new BzComboboxItem<string> { Value = k, ChildContent = new Slot(() => k) }),
                        },
                        count
                            ? Div(
                                Class("bz-scheduler-more"),
                                Attr("hidden", () => shownOf.Value > found.Value.Count ? null : ""),
                                Text(() => string.Create(CultureInfo.InvariantCulture, $"{found.Value.Count} of {shownOf.Value:N0}: type to narrow them down")))
                            : Spread(),
                    }),
                },
            }),
        }.Render();
    }
}
