using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// "+n more" in the calendar: the day's events in a Blaizio popover by the day (a bottom sheet on a phone), each with its
/// colour, its time and its name. Picking one selects it (in both views); Escape, a press outside or a swipe down closes the
/// list. Opened by <see cref="SchedulerCalendarPart.More"/> (the calendar's <c>OnMoreClick</c>).
/// </summary>
public sealed class BzSchedulerCalendarMore : Component
{
    public SchedulerCalendarPart Part { get; set; } = null!;

    public TimelineModel Model { get; set; } = null!;

    protected override Node Build()
    {
        var part = Part;
        var m = Model;
        var shown = new Signal<Shown?>(null);
        _ = new Effect(() =>
        {
            var a = part.More.Value;
            if (a is null)
            {
                shown.Peek()?.Close(false);
            }
            else
            {
                shown.Peek()?.Close(false);
                shown.Value = new Shown(a);
            }
        });

        return Div(
            Style("display:contents"),
            Each(() => shown.Value is { } h ? [h] : Array.Empty<Shown>(), h => h, h => Surface(part, m, h, shown)));
    }

    private sealed class Shown(MoreClickArgs args)
    {
        public MoreClickArgs Args { get; } = args;

        public Signal<bool> Open { get; } = new(false);

        public Action<bool> Close { get; set; } = _ => { };
    }

    private static Node Surface(SchedulerCalendarPart part, TimelineModel m, Shown h, Signal<Shown?> shown)
    {
        var a = h.Args;
        var c = part.Calendar!;
        var sheet = a.Touch || SchedulerSurface.UseSheet();
        var closed = false;
        Timers.After(1, () => h.Open.Value = ReferenceEquals(shown.Peek(), h) && !closed);

        void Close(bool focus)
        {
            if (closed)
            {
                return;
            }

            closed = true;
            h.Open.Value = false;
            if (ReferenceEquals(part.More.Peek(), a))
            {
                part.More.Value = null;
            }

            if (focus)
            {
                BzSchedulerMenu.AfterKey(() => part.Chrome.FocusTimeline());
            }

            Timers.After(300, () =>
            {
                if (ReferenceEquals(shown.Peek(), h))
                {
                    shown.Value = null;
                }
            });
        }

        h.Close = Close;

        void Pick(int id)
        {
            Close(focus: true);
            m.Select(id.ToString(CultureInfo.InvariantCulture));
        }

        string Title() => m.Locale.LongDay(a.Date);

        // The day's name opens the day (on a phone a month day's tap lists it, so this is the way to its day view).
        void OpenDay()
        {
            Close(focus: true);
            c.GoTo(a.Date);
            c.SetView(CalendarViewKind.Day);
        }

        Node DayLink() => new BzButton
        {
            Variant = ButtonVariant.Link,
            OnClick = OpenDay,
            Attributes =
            [
                Class("bz-cal-more-day"),
                Attr("data-scheduler", "cal-more-day"),
                Attr("title", () => m.T(ChromeText.ViewDay)),
            ],
            ChildContent = new Slot(() => Title()),
        }.Render();

        Node Body() => Div(
            Class("bz-cal-more-body tl-tokens"),
            a.Events.Count == 0
                ? P(Class("bz-scheduler-hint"), Text(() => m.T(ChromeText.NoEventsDay)))
                : Ul([
                    Class("bz-cal-more-list"),
                    Attr("role", "list"),
                    Attr("data-scheduler", "cal-more-list"),
                    .. a.Events.Select(e => (Content)Li(new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        OnClick = () => Pick(e.Id),
                        Attributes =
                        [
                            Class("bz-cal-more-item"),
                            Attr("data-scheduler", "cal-more-item"),
                            Attr("data-id", e.Id.ToString(CultureInfo.InvariantCulture)),
                            Attr("aria-current", () => m.Selected.Value == e.Id ? "true" : null),
                        ],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Span(Class("bz-cal-more-dot"), Attr("aria-hidden", "true"),
                                Style("background:var(--tl-step-" + (m.Options.ColourOf(e) & 7).ToString(CultureInfo.InvariantCulture) + ", var(--primary))")),
                            Span(Class("bz-cal-more-time"), c.TimeOf(e)),
                            Span(Class("bz-cal-more-name"), e.Name),
                        }),
                    })),
                ]));

        void Changed(bool isOpen)
        {
            if (!isOpen)
            {
                BzSchedulerMenu.Dismissed(m, () => Close(focus: true));
            }
        }

        if (sheet)
        {
            return new BzSchedulerSheet
            {
                Open = h.Open,
                Model = m,
                OnOpenChange = Changed,
                Part = "cal-more-surface",
                Attributes = [Class("bz-cal-more-sheet"), Attr("aria-label", () => m.F(ChromeText.EventsOnDay, Title()))],
                Title = new Slot(() => Span(Class("bz-scheduler-sheet-title-text"), DayLink())),
                ChildContent = new Slot(() => Body()),
            }.Render();
        }

        return new BzPopover
        {
            Open = h.Open,
            OnOpenChange = Changed,
            ChildContent = new Slot(() => new Content[]
            {
                // The day's cell, where it was when "+n more" was pressed.
                new BzPopoverAnchor
                {
                    Attributes = [Attr("aria-hidden", "true"), Style(string.Create(CultureInfo.InvariantCulture,
                        $"position:fixed;left:{a.Left:0.#}px;top:{a.Top:0.#}px;width:{Math.Max(1, a.Width):0.#}px;height:{Math.Max(1, a.Height):0.#}px;pointer-events:none"))],
                },
                new BzPopoverContent
                {
                    Side = Side.Bottom,
                    Align = Align.Start,
                    SideOffset = 4,
                    Attributes =
                    [
                        Class("bz-cal-more-popover"),
                        Attr("data-scheduler", "cal-more-surface"),
                        Attr("aria-label", () => m.F(ChromeText.EventsOnDay, Title())),
                        m.Dir(),
                        m.Lang(),
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader
                        {
                            Attributes = [Class("bz-cal-more-header")],
                            ChildContent = new Slot(() => new BzPopoverTitle { Attributes = [Class("bz-cal-more-title")], ChildContent = new Slot(() => DayLink()) }),
                        },
                        Body(),
                    }),
                },
            }),
        }.Render();
    }
}
