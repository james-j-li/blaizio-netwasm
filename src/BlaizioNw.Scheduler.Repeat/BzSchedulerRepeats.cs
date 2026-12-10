using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Recurrence;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// Repeating events in the chrome (<see cref="SchedulerRepeatExtensions.UseRepeats"/>): a Repeat section in the event editor's
/// Schedule tab (a rule in plain words, with a one-line summary, and a Repeats badge by the title), the dialog that asks which
/// occurrences an edit is for (<see cref="Ask"/>, for <see cref="SeriesSetOptions.OnRecurringEdit"/>), and Edit series and
/// Detach from series in an occurrence's menu.
/// </summary>
/// <example><code>
/// var repeats = chrome.UseRepeats();
/// var series = new SeriesSet(schedule, timeline.History, new SeriesSetOptions { OnRecurringEdit = repeats.Ask });
/// repeats.Series = series;
/// SeriesTimeline.Attach(series, timeline);
/// </code></example>
public sealed class BzSchedulerRepeats : SchedulerChromePart
{
    private static int _made;
    private readonly Signal<RecurringEditArgs?> _asked = new(null);

    /// <summary>The series the timeline shows (set it once made).</summary>
    public SeriesSet? Series { get; set; }

    /// <summary>How a new series gets its id (default "repeat-1", "repeat-2", … not already used).</summary>
    public Func<string>? NewSeriesId { get; set; }

    /// <summary>The question that is open, if any.</summary>
    public Signal<RecurringEditArgs?> Asked => _asked;

    /// <summary>Asks which occurrences the edit is for (give it to <see cref="SeriesSetOptions.OnRecurringEdit"/>).</summary>
    public void Ask(RecurringEditArgs args)
    {
        if (_asked.Peek() is { Answered: false } open)
        {
            open.Cancel();
        }

        // A conflict raised by the same edit just before: this question comes first (the conflict stays as it is).
        if (Chrome is not null && Chrome.Conflict.Peek() is not null)
        {
            Chrome.Conflict.Value = null;
        }

        _asked.Value = args;
    }

    public override bool Asking => _asked.Peek() is { Answered: false };

    public override Node? Overlay(TimelineModel m) => new BzSchedulerRecurringDialog { Model = m, Args = _asked }.Render();

    public override IEnumerable<SchedulerMenuItem> EventMenuItems(TimelineModel m, ContextMenuArgs a, int eventId)
    {
        if (Series?.SeriesOf(eventId) is null || m.ReadOnly.Peek())
        {
            yield break;
        }

        var series = Series;
        yield return new SchedulerMenuItem("edit-series", m.T(ChromeText.EditSeries), () => m.RequestEdit(eventId));
        yield return new SchedulerMenuItem("detach", m.T(ChromeText.DetachFromSeries), () => series.Detach(eventId));
    }

    public override SchedulerEditorSection? EditorSection(TimelineModel m, int eventId) =>
        Series is null ? null : new RepeatSection(this, m, eventId);

    internal string NextId()
    {
        if (NewSeriesId is { } own)
        {
            return own();
        }

        string id;
        do
        {
            id = "repeat-" + (++_made).ToString(CultureInfo.InvariantCulture);
        }
        while (Series?.Find(id) is not null);
        return id;
    }

    /// <summary>The Repeat section of one opening of the editor.</summary>
    private sealed class RepeatSection : SchedulerEditorSection
    {
        private readonly BzSchedulerRepeats _part;
        private readonly TimelineModel _m;
        private readonly int _id;
        private readonly RecurringSeries? _series;
        private readonly RepeatForm _form;
        private readonly string _was;
        private readonly Signal<int> _rev = new(0);

        public RepeatSection(BzSchedulerRepeats part, TimelineModel m, int id)
        {
            _part = part;
            _m = m;
            _id = id;
            _series = part.Series!.SeriesOf(id);
            var e = m.Schedule.Events[id];
            _form = _series is { } s ? RepeatForm.FromRule(s.Rule, s.Start, s.Exceptions) : RepeatForm.For(e.Start);
            _was = Key(_form);
        }

        // What Save compares: the rule and the days skipped.
        private static string Key(RepeatForm f) => (f.ToRule()?.ToString() ?? "-") + "|" + string.Join(",", f.Skips.Select(d => d.ToString("yyyyMMdd", CultureInfo.InvariantCulture)));

        private void Touch() => _rev.Value = _rev.Peek() + 1;

        public override bool Changed() => Key(_form) != _was;

        public override string? Error()
        {
            _ = _rev.Value;
            return _form.Error(_m.Locale.Name);
        }

        public override Node? TitleBadge() => Span(
            Class("bz-scheduler-repeat-badge"),
            Attr("data-scheduler", "repeat-badge"),
            Attr("hidden", () =>
            {
                _ = _rev.Value;
                return _form.Kind == RepeatKind.None ? "" : null;
            }),
            new BzBadge
            {
                Variant = BadgeVariant.Secondary,
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = SchedulerIcons.Repeat }, Text(() => _m.T(ChromeText.Repeats)) }),
            });

        public override void Apply(int eventId)
        {
            var set = _part.Series!;
            var rule = _form.ToRule();
            var e = _m.Schedule.Events[eventId];
            if (_series is { } s)
            {
                if (rule is null)
                {
                    // An occurrence that should no longer repeat: it leaves the series, as an event of its own.
                    set.Detach(eventId);
                    return;
                }

                set.UpdateSeries(s.WithRule(rule).WithExceptions(_form.Exceptions(s.Start)));
                return;
            }

            if (rule is null)
            {
                return;
            }

            // An event that now repeats: a series from it (its name, row, start and length), in its place.
            var made = new RecurringSeries(_part.NextId(), e.Name, e.ResourceId, e.Start, e.Work, rule).WithExceptions(_form.Exceptions(e.Start));
            _m.Delete(eventId);
            set.AddSeries(made);
        }

        public override Node Body()
        {
            var m = _m;
            var f = _form;
            var titleId = UseId("bz-scheduler-repeat");
            var kind = new Signal<string?>(f.Kind.ToString());
            var monthly = new Signal<string?>(f.Monthly.ToString());
            var end = new Signal<string?>(f.End.ToString());
            var interval = new Signal<double>(f.Interval);
            var count = new Signal<double>(f.Count);
            var until = new Signal<DateTime?>(f.Until);
            var skip = new Signal<DateTime?>(null);
            _ = new Effect(() =>
            {
                f.Interval = Math.Max(1, (int)Math.Round(interval.Value));
                f.Count = Math.Max(1, (int)Math.Round(count.Value));
                f.Until = until.Value;
                if (f.End == RepeatEnd.OnDate && f.Until is null)
                {
                    f.Until = m.Schedule.Events[_id].Start.Date.AddMonths(3);
                }

                Touch();
            });

            bool Shown(params RepeatKind[] kinds)
            {
                _ = _rev.Value;
                return kinds.Contains(f.Kind);
            }

            string Unit() => f.Kind switch
            {
                RepeatKind.Daily => m.T(ChromeText.UnitDays),
                RepeatKind.Weekly => m.T(ChromeText.UnitWeeks),
                RepeatKind.Monthly => m.T(ChromeText.UnitMonths),
                _ => m.T(ChromeText.UnitYears),
            };

            string Ordinal() => f.Ordinal switch
            {
                1 => m.T(ChromeText.Ordinal1),
                2 => m.T(ChromeText.Ordinal2),
                3 => m.T(ChromeText.Ordinal3),
                4 => m.T(ChromeText.Ordinal4),
                _ => m.T(ChromeText.OrdinalLast),
            };

            Node DayToggle(DayOfWeek d) => new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () =>
                {
                    if (!f.Days.Remove(d))
                    {
                        f.Days.Add(d);
                    }

                    Touch();
                },
                Attributes =
                [
                    Class("bz-scheduler-day-toggle"),
                    Attr("data-scheduler", "repeat-day"),
                    Attr("data-day", ((int)d).ToString(CultureInfo.InvariantCulture)),
                    Attr("aria-pressed", () =>
                    {
                        _ = _rev.Value;
                        return f.Days.Contains(d) ? "true" : "false";
                    }),
                    Attr("aria-label", () =>
                    {
                        _ = m.LocaleRevision.Value;
                        return m.Locale.Days[(int)d];
                    }),
                ],
                ChildContent = new Slot(() => Text(() =>
                {
                    _ = m.LocaleRevision.Value;
                    return m.Locale.ShortDays[(int)d];
                })),
            }.Render();

            var week = Enumerable.Range(0, 7).Select(i => (DayOfWeek)(((int)m.Locale.FirstDayOfWeek + i) % 7)).ToArray();
            var everyId = UseId("bz-scheduler-repeat-every");
            var endsId = UseId("bz-scheduler-repeat-ends");

            return Div(
                Class("bz-scheduler-repeat"),
                Attr("data-scheduler", "repeat"),
                Attr("role", "group"),
                Attr("aria-labelledby", titleId),
                SchedulerChromeKit.SectionTitle(titleId, () => m.T(ChromeText.Repeat)),
                new BzSelect
                {
                    Value = kind,
                    OnValueChange = v =>
                    {
                        if (Enum.TryParse<RepeatKind>(v, out var k))
                        {
                            f.Kind = k;
                            if (k == RepeatKind.Weekly && f.Days.Count == 0)
                            {
                                f.Days.Add(m.Schedule.Events[_id].Start.DayOfWeek);
                            }

                            Touch();
                        }
                    },
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabelledBy = titleId,
                            Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "repeat-kind")],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent
                        {
                            Attributes = [Attr("data-scheduler", "repeat-kind-list")],
                            ChildContent = new Slot(() => new (RepeatKind Kind, ChromeText Label)[]
                            {
                                (RepeatKind.None, ChromeText.DoesNotRepeat),
                                (RepeatKind.Daily, ChromeText.Daily),
                                (RepeatKind.Weekly, ChromeText.Weekly),
                                (RepeatKind.Monthly, ChromeText.Monthly),
                                (RepeatKind.Yearly, ChromeText.Yearly),
                            }.Select(o => (Content)new BzSelectItem
                            {
                                Value = o.Kind.ToString(),
                                Attributes = [Attr("data-value", o.Kind.ToString())],
                                ChildContent = new Slot(() => Text(() => m.T(o.Label))),
                            }).ToArray()),
                        },
                    }),
                },
                Div(
                    Class("bz-scheduler-repeat-rule"),
                    Attr("hidden", () => Shown(RepeatKind.None) ? "" : null),
                    // Every [2] weeks
                    Div(
                        Class("bz-scheduler-repeat-line"),
                        Span(Id(everyId), Text(() => m.T(ChromeText.Every))),
                        new BzInputNumber<double>
                        {
                            Value = interval,
                            Min = 1,
                            Max = 99,
                            FieldClass = "bz-scheduler-repeat-number",
                            InputAttributes = [Attr("aria-labelledby", everyId), Attr("data-scheduler", "repeat-interval")],
                        },
                        Span(Text(() =>
                        {
                            _ = _rev.Value;
                            return Unit();
                        }))),
                    // On M T W T F S S
                    Div(
                        Class("bz-scheduler-repeat-line"),
                        Attr("hidden", () => Shown(RepeatKind.Weekly) ? null : ""),
                        Span(Text(() => m.T(ChromeText.OnDays))),
                        Div([Class("bz-scheduler-days"), Attr("role", "group"), Attr("aria-label", () => m.T(ChromeText.OnDays)), .. week.Select(d => (Content)DayToggle(d))])),
                    // On day 12 / On the second Tuesday
                    Div(
                        Attr("hidden", () => Shown(RepeatKind.Monthly) ? null : ""),
                        new BzRadioGroup
                        {
                            Value = monthly,
                            Attributes = [Class("bz-scheduler-radios bz-scheduler-radios-stacked"), Attr("data-scheduler", "repeat-monthly")],
                            OnValueChange = v =>
                            {
                                if (Enum.TryParse<RepeatMonthly>(v, out var k))
                                {
                                    f.Monthly = k;
                                    Touch();
                                }
                            },
                            ChildContent = new Slot(() => new Content[]
                            {
                                Label(Class("bz-scheduler-radio"), new BzRadioGroupItem { Value = nameof(RepeatMonthly.DayOfMonth) },
                                    Text(() => m.F(ChromeText.OnDayOfMonth, f.DayOfMonth.ToString(CultureInfo.InvariantCulture)))),
                                Label(Class("bz-scheduler-radio"), new BzRadioGroupItem { Value = nameof(RepeatMonthly.WeekdayOfMonth) },
                                    Text(() => m.F(ChromeText.OnWeekdayOfMonth, Ordinal(), m.Locale.Days[(int)f.Weekday]))),
                            }),
                        }),
                    // Ends: never / on a date / after n times
                    Div(
                        Class("bz-scheduler-section"),
                        Div(Id(endsId), Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.Ends))),
                        new BzRadioGroup
                        {
                            Value = end,
                            AriaLabelledBy = endsId,
                            Attributes = [Class("bz-scheduler-radios bz-scheduler-radios-stacked"), Attr("data-scheduler", "repeat-ends")],
                            OnValueChange = v =>
                            {
                                if (Enum.TryParse<RepeatEnd>(v, out var k))
                                {
                                    f.End = k;
                                    if (k == RepeatEnd.OnDate && until.Peek() is null)
                                    {
                                        until.Value = m.Schedule.Events[_id].Start.Date.AddMonths(3);
                                    }

                                    Touch();
                                }
                            },
                            ChildContent = new Slot(() => new Content[]
                            {
                                Label(Class("bz-scheduler-radio"), new BzRadioGroupItem { Value = nameof(RepeatEnd.Never), Attributes = [Attr("data-value", "Never")] }, Text(() => m.T(ChromeText.EndsNever))),
                                Div(
                                    Class("bz-scheduler-repeat-end"),
                                    Label(Class("bz-scheduler-radio"), new BzRadioGroupItem { Value = nameof(RepeatEnd.OnDate), Attributes = [Attr("data-value", "OnDate")] }, Text(() => m.T(ChromeText.EndsOnDate))),
                                    Div(
                                        Attr("hidden", () => end.Value == nameof(RepeatEnd.OnDate) ? null : ""),
                                        new BzInputDate { Value = until, ShowCalendar = true, InputAttributes = [Attr("data-scheduler", "repeat-until"), Attr("aria-label", () => m.T(ChromeText.EndsOnDate))] })),
                                Div(
                                    Class("bz-scheduler-repeat-end"),
                                    Label(Class("bz-scheduler-radio"), new BzRadioGroupItem { Value = nameof(RepeatEnd.After), Attributes = [Attr("data-value", "After")] }, Text(() => m.T(ChromeText.EndsAfter))),
                                    Div(
                                        Class("bz-scheduler-repeat-line"),
                                        Attr("hidden", () => end.Value == nameof(RepeatEnd.After) ? null : ""),
                                        new BzInputNumber<double>
                                        {
                                            Value = count,
                                            Min = 1,
                                            Max = 999,
                                            FieldClass = "bz-scheduler-repeat-number",
                                            InputAttributes = [Attr("data-scheduler", "repeat-count"), Attr("aria-label", () => m.T(ChromeText.EndsAfter))],
                                        },
                                        Span(Text(() => m.T(ChromeText.Times))))),
                            }),
                        }),
                    // Skip these dates
                    Div(
                        Class("bz-scheduler-section"),
                        Div(Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.SkipDates))),
                        Div(
                            Class("bz-scheduler-skips"),
                            Attr("data-scheduler", "repeat-skips"),
                            Each(() =>
                            {
                                _ = _rev.Value;
                                return f.Skips.ToArray();
                            }, d => d, d => Span(
                                Class("bz-scheduler-skip"),
                                Text(() => m.Locale.ShortDay(d) + " " + m.Locale.DayMonth(d)),
                                new BzButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ButtonSize.IconXs,
                                    OnClick = () =>
                                    {
                                        f.Skips.Remove(d);
                                        Touch();
                                    },
                                    Attributes = [Attr("data-scheduler", "repeat-skip-remove"), Attr("aria-label", () => m.T(ChromeText.Remove) + " " + m.Locale.DayMonth(d))],
                                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                                })),
                            Span(Class("bz-scheduler-hint"), Attr("hidden", () =>
                            {
                                _ = _rev.Value;
                                return f.Skips.Count == 0 ? null : "";
                            }), Text(() => m.T(ChromeText.NoSkips)))),
                        Div(
                            Class("bz-scheduler-repeat-line"),
                            new BzInputDate { Value = skip, ShowCalendar = true, InputAttributes = [Attr("data-scheduler", "repeat-skip-date"), Attr("aria-label", () => m.T(ChromeText.AddDate))] },
                            new BzButton
                            {
                                Variant = ButtonVariant.Outline,
                                Size = ButtonSize.Sm,
                                Disabled = new Prop<bool>(() => skip.Value is null),
                                OnClick = () =>
                                {
                                    if (skip.Peek() is DateTime d)
                                    {
                                        f.Skips.Add(d.Date);
                                        skip.Value = null;
                                        Touch();
                                    }
                                },
                                Attributes = [Attr("data-scheduler", "repeat-skip-add")],
                                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, Text(() => m.T(ChromeText.AddDate)) }),
                            }))),
                // The rule in one line.
                P(Class("bz-scheduler-repeat-summary"), Attr("data-scheduler", "repeat-summary"), Attr("aria-live", "polite"), Text(() =>
                {
                    _ = _rev.Value;
                    _ = m.LocaleRevision.Value;
                    return RepeatSummary.Of(f, m.Locale.Name, m.Locale.Days, m.Locale.Months, m.Locale.FirstDayOfWeek, m.Locale.DayMonthPattern);
                })));
        }
    }
}

/// <summary><c>chrome.UseRepeats()</c>.</summary>
public static class SchedulerRepeatExtensions
{
    /// <summary>Adds repeating events to the chrome (<see cref="BzSchedulerRepeats"/>); set its <see cref="BzSchedulerRepeats.Series"/> once made.</summary>
    public static BzSchedulerRepeats UseRepeats(this BzSchedulerChrome chrome, SeriesSet? series = null) =>
        chrome.Use(new BzSchedulerRepeats { Series = series });
}
