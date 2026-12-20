using BlaizioNw.Ui;
using NetWasm.UI;
#if NETWASM
using NetWasm.UI.Browser;
#endif
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The calendar with Blaizio's chrome: <see cref="BzSchedulerCalendarToolbar"/> over the scheduler's <see cref="CalendarView"/>
/// (week, day and month of the timeline's own model), an empty state while the schedule has no events, and a loading state
/// while <see cref="Loading"/> says so. Its hooks are the chrome's (<see cref="SchedulerCalendarPart.Create"/>): the context
/// menu, the event editor (with the Repeat section when that part is added), the quick form on a drawn range, the conflict
/// and repeating-event dialogs, the toasts with Undo, the "+n more" list. Render the chrome's overlays once on the page
/// (<c>chrome.Overlays(timeline)</c>). It fills its parent: give the parent a height and make it a flex column.
/// </summary>
/// <remarks>
/// Named BzSchedulerCalendar, not BzCalendar: BlaizioNw.Ui's BzCalendar is the date picker (this one uses it for its date jump).
/// </remarks>
public sealed class BzSchedulerCalendar : Component
{
    private static readonly Icon EmptyIcon = new(
        "<path d=\"M4 7a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2z\" /><path d=\"M16 3v4\" /><path d=\"M8 3v4\" /><path d=\"M4 11h16\" /><path d=\"M12 14v4\" /><path d=\"M10 16h4\" />",
        IconKind.Outline);

    /// <summary>The part made by <c>chrome.UseCalendar()</c>, after its <see cref="SchedulerCalendarPart.Create"/>.</summary>
    public SchedulerCalendarPart Part { get; set; } = null!;

    /// <summary>The toolbar over the calendar (on by default).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>The toolbar's Undo and Redo.</summary>
    public bool ShowHistory { get; set; } = true;

    /// <summary>The phone's selection bar.</summary>
    public bool ShowSelection { get; set; } = true;

    /// <summary>The toolbar's resource picker.</summary>
    public bool ShowResources { get; set; }

    /// <summary>The toolbar's "Hide weekends".</summary>
    public bool ShowHideWeekends { get; set; }

    /// <summary>While true, a skeleton of the grid covers the calendar (its events are loading). Read reactively.</summary>
    public Func<bool>? Loading { get; set; }

    /// <summary>A prefix for the toolbar's ids.</summary>
    public string? IdPrefix { get; set; }

    /// <summary>Controls of the host's own at the end of the toolbar.</summary>
    public Slot? Trailing { get; set; }

    protected override Node Build()
    {
        var part = Part;
        var c = part.Calendar ?? throw new InvalidOperationException("Make the calendar with the part's Create first.");
        var m = c.Timeline;
        var loading = Loading;
        // Events that come in without an edit (a source loading them) move no revision: the schedule's own change does.
        var count = new Signal<int>(m.Schedule.EventCount);
        void Counted(Scheduling.ChangeSet _)
        {
            var n = m.Schedule.EventCount;
            if ((n == 0) != (count.Peek() == 0))
            {
                Timers.After(1, () => count.Value = m.Schedule.EventCount);
            }
        }

        m.Schedule.Changed += Counted;
        OnCleanup(() => m.Schedule.Changed -= Counted);

        var stage = Div(
            Class("bz-cal-stage"),
            Attr("data-slot", "scheduler-calendar-view"),
            new CalendarView(c).Render(),
            Div(
                Class("bz-cal-empty"),
                Attr("data-scheduler", "cal-empty"),
                Attr("hidden", () =>
                {
                    _ = m.Revision.Value;
                    _ = count.Value;
                    return m.Schedule.EventCount == 0 && loading?.Invoke() != true ? null : "";
                }),
                Div(
                    Class("bz-scheduler-empty-card"),
                    new BzIcon { Icon = EmptyIcon, Attributes = [Class("bz-scheduler-empty-icon")] },
                    P(Class("bz-scheduler-empty-text"), Text(() => m.T(ChromeText.CalendarEmpty))))),
            loading is null
                ? Spread()
                : Div(
                    Class("bz-cal-loading"),
                    Attr("data-scheduler", "cal-loading"),
                    Attr("role", "status"),
                    Attr("aria-busy", () => loading() ? "true" : "false"),
                    Attr("aria-label", () => m.T(ChromeText.LoadingCalendar)),
                    Attr("hidden", () => loading() ? null : ""),
                    Div([Class("bz-cal-loading-grid"), .. Enumerable.Range(0, 7).Select(i => (Content)Div(
                        Class("bz-cal-loading-col"),
                        new BzSkeleton { Attributes = [Class("bz-cal-loading-block"), Style("height:" + (3 + (i * 5 % 4)) + "rem;margin-top:" + (1 + (i * 3 % 5)) + "rem")] },
                        new BzSkeleton { Attributes = [Class("bz-cal-loading-block"), Style("height:" + (2 + (i % 3)) + "rem")] }))])));

        var root = Div(
            Attr("data-slot", "scheduler-calendar"),
            Attr("data-scheduler", "calendar"),
            m.Dir(),
            m.Lang(),
            Splat(Attributes, "bz-cal"),
            On("bz-cal-edit", () => TappedAgain(part)),
            ShowToolbar
                ? new BzSchedulerCalendarToolbar
                {
                    Calendar = c,
                    Views = part.Views,
                    IdPrefix = IdPrefix,
                    ShowHistory = ShowHistory,
                    ShowSelection = ShowSelection,
                    ShowResources = ShowResources,
                    ShowHideWeekends = ShowHideWeekends,
                    ShowByPerson = part.ByPerson,
                    Printer = part.Printer,
                    Trailing = SplitToggle(part, m, IdPrefix) is { } split
                        ? new Slot(() => Trailing is { } host ? new Content[] { split, host } : new Content[] { split })
                        : Trailing,
                }
                : Spread(),
            part.AllowSplit && part.Mode == SchedulerCalendarMode.Only
                ? Div(
                    Class("bz-cal-split"),
                    Attr("data-scheduler", "cal-split"),
                    Attr("data-split", () => part.Splitting.Value ? "true" : null),
                    // The timeline comes onto the page only while split (a page that never splits pays nothing for it).
                    Each(
                        () => part.Splitting.Value ? new[] { "timeline" } : Array.Empty<string>(),
                        k => k,
                        _ => Div(Class("bz-cal-split-timeline"), Attr("data-scheduler", "cal-split-timeline"), part.Chrome.View(m))),
                    stage)
                : stage);
        part.Root = root;

        // With the calendar alone on the page: "Split" brings its timeline beside it (under it on a phone).
        static Node? SplitToggle(SchedulerCalendarPart part, TimelineModel m, string? prefix) =>
            !part.AllowSplit || part.Mode != SchedulerCalendarMode.Only
                ? null
                : new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => part.Split(!part.Splitting.Peek()),
                    Attributes =
                    [
                        Attr("data-scheduler", "cal-split-toggle"),
                        prefix is null ? Spread() : Id(prefix + "-split"),
                        Attr("aria-pressed", () => part.Splitting.Value ? "true" : "false"),
                    ],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = CalendarIcons.Split }, Span(Text(() => m.T(ChromeText.SplitView))) }),
                }.Render();

        static void TappedAgain(SchedulerCalendarPart part)
        {
            if (part.Root is not { } r)
            {
                return;
            }

#if NETWASM
            try
            {
                using var handle = BrowserDom.GetHandle(r);
                var id = CalendarChromeJs.TakeEdit(handle);
                if (id >= 0)
                {
                    ((ISchedulerView)part).RequestEdit(id);
                }
            }
            catch (InvalidOperationException)
            {
            }
#endif
        }

        OnMount(() =>
        {
#if NETWASM
            try
            {
                using var handle = BrowserDom.GetHandle(root);
                CalendarChromeJs.Attach(handle);
            }
            catch (InvalidOperationException)
            {
            }
#endif
        });
        OnCleanup(() =>
        {
            if (ReferenceEquals(part.Root, root))
            {
                part.Root = null;
            }
        });
        return root;
    }
}
