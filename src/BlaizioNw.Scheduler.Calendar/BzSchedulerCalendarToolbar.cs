using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The calendar's toolbar, usable alone over any <see cref="CalendarModel"/>: the title (<see cref="CalendarModel.Title"/>),
/// previous, today and next, a date jump (Blaizio's date picker in a popover, a bottom sheet on a phone), the view switcher
/// (the views in <see cref="Views"/>; a select on a phone), and optionally a resource picker (all, one or several), "Hide
/// weekends", Undo and Redo and the phone's selection bar. Its words are the chrome's (<see cref="SchedulerChromeText"/>), in
/// the timeline's language, and it mirrors right to left with it. The tooltips name the calendar's own keys.
/// </summary>
/// <example><code>new BzSchedulerCalendarToolbar { Calendar = calendar, ShowResources = true }</code></example>
public sealed class BzSchedulerCalendarToolbar : Component
{
    public CalendarModel Calendar { get; set; } = null!;

    /// <summary>More calendars the arrows, Today, the date jump and the view switcher drive too (one per resource, side by side).</summary>
    public IReadOnlyList<CalendarModel>? Others { get; set; }

    /// <summary>The views offered, in this order (a view not listed is not offered); one or none: no switcher.</summary>
    public IReadOnlyList<CalendarViewKind> Views { get; set; } = [CalendarViewKind.Month, CalendarViewKind.Week, CalendarViewKind.Day];

    /// <summary>A prefix for the controls' ids (<c>{prefix}-today</c>...), or none.</summary>
    public string? IdPrefix { get; set; }

    public bool ShowDateJump { get; set; } = true;

    /// <summary>"All resources" / "2 of 4": which resources' events show (<see cref="CalendarModel.SetResources"/>).</summary>
    public bool ShowResources { get; set; }

    /// <summary>"Hide weekends" (the timeline's HiddenDays, so the timeline hides them too).</summary>
    public bool ShowHideWeekends { get; set; }

    /// <summary>Undo and Redo (off where the timeline's toolbar has them already).</summary>
    public bool ShowHistory { get; set; } = true;

    /// <summary>The selection bar of a phone's selection mode (off where the timeline's toolbar has it already).</summary>
    public bool ShowSelection { get; set; } = true;

    /// <summary>The toolbar's accessible name (default: "Calendar view" in the timeline's language).</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Controls of the host's own, at the end.</summary>
    public Slot? Trailing { get; set; }

    protected override Node Build()
    {
        var c = Calendar;
        var m = c.Timeline;
        var others = Others ?? [];
        var prefix = IdPrefix;
        Content IdOf(string part) => prefix is null ? Spread() : Id(prefix + "-" + part);
        void All(Action<CalendarModel> act)
        {
            act(c);
            foreach (var o in others)
            {
                act(o);
            }
        }

        var views = Views.Distinct().ToArray();
        var label = AriaLabel;
        return Div(
            Attr("role", "toolbar"),
            Attr("aria-label", () => label ?? m.T(ChromeText.CalendarViewLabel)),
            m.Dir(),
            m.Lang(),
            Attr("data-slot", "scheduler-calendar-toolbar"),
            Splat(Attributes, "bz-cal-toolbar"),
            Div(
                Class("bz-cal-toolbar-main"),
                Div(
                    Class("bz-scheduler-nav bz-cal-nav"),
                    Attr("role", "group"),
                    Attr("aria-label", () => m.T(ChromeText.DateGroup)),
                    KeyTip(m, new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.IconSm,
                        OnClick = () => All(k => k.Previous()),
                        Attributes = [IdOf("previous"), Class("bz-scheduler-flip"), Attr("data-scheduler", "cal-previous"), Attr("aria-label", () => m.T(ChromeText.PreviousPeriod)), Attr("aria-keyshortcuts", "PageUp")],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronLeft }),
                    }, () => m.T(ChromeText.PreviousPeriod), "Page Up"),
                    KeyTip(m, new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        OnClick = () => All(k => k.Today()),
                        Attributes = [IdOf("today"), Attr("data-scheduler", "cal-today"), Attr("aria-keyshortcuts", "Home")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.Today))),
                    }, () => m.T(ChromeText.GoToToday), "Home"),
                    KeyTip(m, new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.IconSm,
                        OnClick = () => All(k => k.Next()),
                        Attributes = [IdOf("next"), Class("bz-scheduler-flip"), Attr("data-scheduler", "cal-next"), Attr("aria-label", () => m.T(ChromeText.NextPeriod)), Attr("aria-keyshortcuts", "PageDown")],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronRight }),
                    }, () => m.T(ChromeText.NextPeriod), "Page Down")),
                ShowDateJump ? DateJump(c, All, IdOf) : Spread(),
                H2(
                    Class("bz-cal-title"),
                    Attr("data-scheduler", "cal-title"),
                    Attr("aria-live", "polite"),
                    IdOf("title"),
                    Text(() => c.Title)),
                views.Length > 1 ? ViewSwitcher(c, views, All, IdOf) : Spread()),
            ShowResources || ShowHideWeekends || ShowHistory || Trailing is not null
                ? Div(
                    Class("bz-cal-toolbar-extra"),
                    ShowResources ? Div(Class("bz-cal-extra-item"), new BzSchedulerResourcePicker { Calendar = c, Others = others, IdPrefix = prefix }) : Spread(),
                    ShowHideWeekends ? Div(Class("bz-cal-extra-item"), HideWeekends(m, IdOf)) : Spread(),
                    ShowHistory
                        ? Div(Class("bz-cal-extra-item bz-scheduler-edit"), Attr("data-part", "edit"), Attr("hidden", () => m.ReadOnly.Value ? "" : null), BzSchedulerToolbar.History(m, IdOf))
                        : Spread(),
                    Trailing is { } trailing ? Div(Class("bz-cal-extra-item"), Attr("data-part", "trailing"), trailing) : Spread())
                : Spread(),
            ShowSelection ? BzSchedulerToolbar.SelectionBar(m, IdOf) : Spread());
    }

    // ---- the date jump ------------------------------------------------------------------------------------------------

    private static Node DateJump(CalendarModel c, Action<Action<CalendarModel>> all, Func<string, Content> idOf)
    {
        var m = c.Timeline;
        var popover = new Signal<bool>(false);
        var sheet = new Signal<bool>(false);

        void Pick(DateTime? day)
        {
            if (day is not DateTime d)
            {
                return;
            }

            popover.Value = false;
            sheet.Value = false;
            all(k => k.GoTo(d.Date));
        }

        // Built when opened: the month shown is the calendar's.
        Node Picker() => Div(Class("bz-scheduler-contents"), Each(
            () => popover.Value || sheet.Value ? new[] { c.Date.Peek().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + m.LocaleRevision.Peek() } : Array.Empty<string>(),
            k => k,
            _ => new BlaizioNw.Ui.BzCalendar
            {
                DefaultValue = c.Date.Peek(),
                DefaultMonth = new DateTime(c.Date.Peek().Year, c.Date.Peek().Month, 1),
                OnValueChange = Pick,
                Today = c.TodayDate,
                WeekStartsOn = m.Locale.FirstDayOfWeek,
                Culture = SchedulerCalendarCulture.Of(m.Locale),
                NativeDigits = false,
                Dir = m.IsRtl ? Direction.Rtl : Direction.Ltr,
                PreviousMonthAriaLabel = m.T(ChromeText.PreviousPeriod),
                NextMonthAriaLabel = m.T(ChromeText.NextPeriod),
                Attributes = [Class("bz-cal-jump-calendar"), Attr("data-scheduler", "cal-jump-picker")],
            }.Render()));

        var button = new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.IconSm,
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
                idOf("jump"),
                Attr("data-scheduler", "cal-jump"),
                Attr("aria-haspopup", "dialog"),
                Attr("aria-expanded", () => popover.Value || sheet.Value ? "true" : "false"),
                Attr("aria-label", () => m.T(ChromeText.GoToDate)),
            ],
            ChildContent = new Slot(() => new BzIcon { Icon = CalendarIcons.Calendar }),
        };
        return Div(
            Class("bz-cal-jump"),
            new BzPopover
            {
                Open = popover,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverAnchor { ChildContent = new Slot(() => KeyTip(m, button, () => m.T(ChromeText.GoToDate), null)) },
                    new BzPopoverContent
                    {
                        Align = Align.Start,
                        Attributes = [Class("bz-cal-jump-popover"), Attr("data-scheduler", "cal-jump-surface"), Attr("aria-label", () => m.T(ChromeText.GoToDate)), m.Dir(), m.Lang()],
                        ChildContent = new Slot(() => Picker()),
                    },
                }),
            },
            new BzSchedulerSheet
            {
                Open = sheet,
                Model = m,
                Part = "cal-jump-sheet",
                Attributes = [Class("bz-cal-jump-sheet")],
                Title = new Slot(() => Text(() => m.T(ChromeText.GoToDate))),
                ChildContent = new Slot(() => Div(Class("bz-cal-jump-sheet-body"), Picker())),
            });
    }

    // ---- the view switcher ------------------------------------------------------------------------------------------

    private static string Key(CalendarViewKind v) => v switch { CalendarViewKind.Month => "month", CalendarViewKind.Day => "day", _ => "week" };

    private static ChromeText Word(CalendarViewKind v) => v switch { CalendarViewKind.Month => ChromeText.ViewMonth, CalendarViewKind.Day => ChromeText.ViewDay, _ => ChromeText.ViewWeek };

    private static Node ViewSwitcher(CalendarModel c, CalendarViewKind[] views, Action<Action<CalendarModel>> all, Func<string, Content> idOf)
    {
        var m = c.Timeline;
        var value = new Signal<string>(Key(c.View.Peek()));
        var select = new Signal<string?>(Key(c.View.Peek()));
        _ = new Effect(() =>
        {
            var v = Key(c.View.Value);
            if (value.Peek() != v)
            {
                value.Value = v;
            }

            if (select.Peek() != v)
            {
                select.Value = v;
            }
        });

        void Set(string? key)
        {
            if (views.FirstOrDefault(v => Key(v) == key) is var view && key is not null && Key(view) == key)
            {
                all(k => k.SetView(view));
            }
        }

        return Div(
            Class("bz-cal-views"),
            // A wide screen: joined segments (built again when the language changes, for their words).
            Div(
                Class("bz-cal-views-wide"),
                Each(
                    () => new[] { m.LocaleRevision.Value },
                    k => k,
                    _ => new BzSegmentedControl
                    {
                        Value = value,
                        Label = m.T(ChromeText.CalendarViewLabel),
                        OnValueChange = Set,
                        Options = [.. views.Select(v => new Segment(Key(v), m.T(Word(v))))],
                        Attributes = [idOf("views"), Attr("data-scheduler", "cal-views"), m.Dir()],
                    }.Render())),
            // A phone: a select.
            Div(
                Class("bz-cal-views-narrow"),
                new BzSelect
                {
                    Value = select,
                    OnValueChange = Set,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            Attributes = [idOf("views-select"), Class("bz-cal-views-select"), Attr("data-scheduler", "cal-views-select"), Attr("aria-label", () => m.T(ChromeText.CalendarViewLabel))],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent
                        {
                            Attributes = [m.Dir(), m.Lang()],
                            ChildContent = new Slot(() => views.Select(v => (Content)new BzSelectItem
                            {
                                Value = Key(v),
                                Attributes = [Attr("data-value", Key(v))],
                                ChildContent = new Slot(() => Text(() => m.T(Word(v)))),
                            }).ToArray()),
                        },
                    }),
                }));
    }

    // ---- hide weekends ------------------------------------------------------------------------------------------------

    private static Node HideWeekends(TimelineModel m, Func<string, Content> idOf)
    {
        static bool Hidden(TimelineModel m) => m.HiddenDays is { } d && d.Contains(DayOfWeek.Saturday) && d.Contains(DayOfWeek.Sunday);
        var on = new Signal<bool>(Hidden(m));
        _ = new Effect(() =>
        {
            _ = m.AxisRevision.Value;
            var h = Hidden(m);
            if (on.Peek() != h)
            {
                on.Value = h;
            }
        });
        var labelId = UseId("bz-cal-weekends");
        return Div(
            Class("bz-scheduler-switch bz-cal-weekends"),
            Span(Id(labelId), Text(() => m.T(ChromeText.HideWeekends))),
            new BzSwitch
            {
                Checked = on,
                Size = SwitchSize.Sm,
                AriaLabelledBy = labelId,
                OnCheckedChange = v => m.SetHiddenDays(v ? [DayOfWeek.Saturday, DayOfWeek.Sunday] : null),
                Attributes = [idOf("hide-weekends"), Attr("data-scheduler", "cal-hide-weekends")],
            });
    }

    /// <summary>A control with a Blaizio tooltip: what it does and, when it has one, its key.</summary>
    internal static Node KeyTip(TimelineModel m, BzButton button, Func<string> tip, string? keys)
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
                new BzTooltipContent
                {
                    Attributes = [Class("bz-scheduler-tip"), m.Dir()],
                    ChildContent = new Slot(() => new Content[]
                    {
                        Span(Text(tip)),
                        keys is null ? Spread() : Span(Class("bz-scheduler-keys"), Attr("dir", "ltr"), keys),
                    }),
                },
            }),
        }.Render();
    }
}

/// <summary>The date picker's names (months, days, the first day) from the timeline's locale, whatever the browser's culture.</summary>
internal static class SchedulerCalendarCulture
{
    private static readonly Dictionary<string, CultureInfo> Made = new(StringComparer.Ordinal);

    public static CultureInfo Of(TimelineLocale l)
    {
        var key = l.Name + "|" + l.FirstDayOfWeek;
        if (Made.TryGetValue(key, out var made))
        {
            return made;
        }

        var c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        var f = c.DateTimeFormat;
        f.MonthNames = [.. l.Months, ""];
        f.MonthGenitiveNames = [.. l.Months, ""];
        f.AbbreviatedMonthNames = [.. l.ShortMonths, ""];
        f.AbbreviatedMonthGenitiveNames = [.. l.ShortMonths, ""];
        f.DayNames = l.Days;
        f.AbbreviatedDayNames = l.ShortDays;
        f.ShortestDayNames = l.ShortDays;
        f.FirstDayOfWeek = l.FirstDayOfWeek;
        Made[key] = c;
        return c;
    }
}
