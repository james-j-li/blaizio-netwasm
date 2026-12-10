using BlaizioNw.Scheduler;
using NetWasm.UI;
using BlaizioNw.Ui;
using Scheduling.Calendar;
using Scheduling.Demos;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>How much of BlaizioNw.Scheduler's chrome a demo shows around its timeline.</summary>
internal enum DemoChromeMode
{
    /// <summary>The toolbar over the timeline, and the context menu, the event and link editors and the toasts.</summary>
    Full,

    /// <summary>No toolbar (it would hide what the demo is about), but the menu, the editors and the toasts.</summary>
    Overlays,

    /// <summary>The bare timeline: the demo is about its raw hooks, its own popup or its raw tokens.</summary>
    None,
}

/// <summary>
/// What surrounds a scheduler demo's timeline on its page: BlaizioNw.Scheduler's chrome, as much of it
/// as suits the demo (<see cref="Modes"/>). <see cref="Wrap"/> is the demo's
/// <see cref="DemoContext.WrapOptions"/>: it runs the demo's options through <see cref="BzSchedulerChrome.Options"/>,
/// whose hooks open the Blaizio menu and editors (and still run the demo's own).
/// </summary>
internal sealed class SchedulerDemoChrome
{
    /// <summary>
    /// Each demo's chrome. Full unless the chrome would cover the feature: the demos about the raw hooks
    /// and their own popups (the chrome's menu and editors would open over them), raw --tl-* theming
    /// (the toolbar's own controls are themed by Blaizio tokens, the point is the timeline's own), and
    /// read-only (the toolbar hides Undo, Redo and Level while read-only, which is the state to see).
    /// A demo not listed here (a new one in the catalog) gets Full.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, DemoChromeMode> Modes = new Dictionary<string, DemoChromeMode>
    {
        // Editing
        ["create-delete"] = DemoChromeMode.Full,
        ["rename"] = DemoChromeMode.Full,
        ["move-resize"] = DemoChromeMode.Full,
        ["keyboard"] = DemoChromeMode.Full,
        ["undo-redo"] = DemoChromeMode.Full,
        ["read-only-veto"] = DemoChromeMode.Overlays, // the refusal shows as the chrome's error toast; no toolbar to hide itself
        ["hooks"] = DemoChromeMode.None,              // the demo draws its own menu and editor from the hooks
        // Look
        ["bar-styles"] = DemoChromeMode.Full,
        ["density"] = DemoChromeMode.Full,
        ["dependency-modes"] = DemoChromeMode.Full,
        ["theming"] = DemoChromeMode.None,            // raw --tl-* tokens and a dark box
        ["bar-content"] = DemoChromeMode.Full,
        // Links
        ["link-drag"] = DemoChromeMode.Full,
        ["link-types"] = DemoChromeMode.Full,         // the link editor names the type and changes it
        ["link-select"] = DemoChromeMode.None,        // its own lag editor (OnDependencyRequest and Popup)
        ["loop-refusal"] = DemoChromeMode.Full,
        ["critical-path"] = DemoChromeMode.Full,
        // Rules: the event editor's Schedule tab sets the same rules the demos' buttons do
        ["constraints"] = DemoChromeMode.Full,
        ["deadlines"] = DemoChromeMode.Full,
        ["pinned"] = DemoChromeMode.Full,             // the bar menu's Unpin, and one undo for move and pin
        ["backward"] = DemoChromeMode.Full,
        ["alap"] = DemoChromeMode.Full,
        ["conflict-prompts"] = DemoChromeMode.None,   // its steps tick from its own chooser (Popup), so the conflict dialog stays out
        // Rich events
        ["time-ranges"] = DemoChromeMode.Full,
        ["progress"] = DemoChromeMode.Full,
        ["milestones"] = DemoChromeMode.Full,
        ["multi-select"] = DemoChromeMode.Full,
        ["clipboard"] = DemoChromeMode.Full,
        // Work: the editor's Resources tab shows the assignments, units and effort-driven switch
        ["assignments"] = DemoChromeMode.Full,
        ["effort-driven"] = DemoChromeMode.Full,
        ["split-events"] = DemoChromeMode.Full,       // the bar menu's Split here
        ["buffers"] = DemoChromeMode.Full,
        // Engine
        ["calendars"] = DemoChromeMode.Full,
        ["work-hours"] = DemoChromeMode.Full,
        ["holidays"] = DemoChromeMode.Full,
        ["levelling"] = DemoChromeMode.Full,
        ["level-options"] = DemoChromeMode.Full,      // the toolbar's Level options beside the demo's own
        ["change-log"] = DemoChromeMode.Full,
        ["server"] = DemoChromeMode.Full,
        // Grid
        ["columns"] = DemoChromeMode.Full,
        ["filter"] = DemoChromeMode.Full,
        ["groups"] = DemoChromeMode.Full,
        ["tree"] = DemoChromeMode.Full,
        ["row-menu"] = DemoChromeMode.None,           // its third step ticks only from its own row menu (Popup)
        ["layouts"] = DemoChromeMode.Full,
        // Navigation
        ["zoom"] = DemoChromeMode.Full,
        ["minimap"] = DemoChromeMode.Full,
        ["summary"] = DemoChromeMode.Full,
        ["histograms"] = DemoChromeMode.Full,
        ["find"] = DemoChromeMode.Full,
        ["big-data"] = DemoChromeMode.None,           // no timeline of its own (HasTimeline is false)
        // Touch: the chrome's menu offers the touch actions, and its selection bar shows selection mode
        ["touch-gestures"] = DemoChromeMode.Full,     // the chrome's menu stands in for the demo's own (OwnMenuReplaced)
        ["long-press-settings"] = DemoChromeMode.Full,
        ["compact-grid"] = DemoChromeMode.Full,
        ["multi-select-mode"] = DemoChromeMode.Full,  // the chrome's "N selected · Done" bar beside the demo's own controls
        // Callbacks: the log is the feature, so the chrome stays out of its way
        ["click-hover"] = DemoChromeMode.None,        // a tap on the selected bar would open the editor over the log of OnEventDoubleClick
        ["date-click"] = DemoChromeMode.Overlays,     // a long press still gets the menu; no toolbar between the box and its log
        ["range-select"] = DemoChromeMode.None,       // SelectMode.Report and its own form by the range (Popup)
        ["drag-lifecycle"] = DemoChromeMode.Overlays, // the log of OnDrag*/OnResize*; Revert is the demo's own button
        ["selection-range"] = DemoChromeMode.None,    // a long press would open the menu over the log of OnSelectionChanged
        ["resources"] = DemoChromeMode.Full,          // the toolbar's Undo brings a removed row back, as the demo's own does
        // Limits: the editor's Locks and "Only between", the View sheet's Hide weekends and Working hours only
        ["edit-flags"] = DemoChromeMode.Full,
        ["no-overlap"] = DemoChromeMode.Full,
        ["constrain-to"] = DemoChromeMode.Full,
        ["valid-range"] = DemoChromeMode.Full,
        ["hidden-days"] = DemoChromeMode.Full,
        ["visible-hours"] = DemoChromeMode.Full,
        // Sources: each demo makes its own SourceLoader; its controls (Refetch, Delay, Server down, Retry, the sources' switches,
        // Save) are Blaizio controls on the page, and the toolbar's Undo and View work on what is loaded
        ["function-source"] = DemoChromeMode.Full,
        ["lazy-loading"] = DemoChromeMode.Full,
        ["load-retry"] = DemoChromeMode.Full,
        ["several-sources"] = DemoChromeMode.Full,    // the editor's title says Locked on a read-only delivery
        ["load-edit-save"] = DemoChromeMode.Full,
        // Drag in: the list is drawn as the chrome's unplanned items (BzSchedulerBacklog's look), with the demo's own selector
        ["drag-from-list"] = DemoChromeMode.Full,     // the toolbar's Undo takes the last drop back, as the step asks
        ["accept-drop"] = DemoChromeMode.Full,
        ["two-timelines"] = DemoChromeMode.Full,      // the chrome on Requests; Plan is the bare second timeline
        // Import and export: the demos' own buttons, file picker and pasted text, and the preview box they draw into
        ["import-ics"] = DemoChromeMode.Full,
        ["export-ics"] = DemoChromeMode.Full,
        ["export-csv"] = DemoChromeMode.Full,
        ["export-png"] = DemoChromeMode.Full,
        ["print-pdf"] = DemoChromeMode.Full,
        // Repeating
        ["weekly-pattern"] = DemoChromeMode.Full,
        ["rules-and-exclusions"] = DemoChromeMode.Full,
        ["edit-one-or-all"] = DemoChromeMode.Full,    // its chooser is the demo's Popup (it ticks the steps), drawn in Blaizio's menu style
        ["ics-repeats"] = DemoChromeMode.Full,
        // Time and language: the chrome's words follow the demo's SetLocale, and in right to left the toolbar mirrors
        ["display-time-zone"] = DemoChromeMode.Full,
        ["two-zones"] = DemoChromeMode.Full,
        ["dst-day"] = DemoChromeMode.Full,
        ["languages"] = DemoChromeMode.Full,
        ["first-day-and-clock"] = DemoChromeMode.Full,
        ["right-to-left"] = DemoChromeMode.Full,
        // Assistant (0.9.0): the toolbar's Undo takes an accepted proposal back in one step, as the preview demo asks
        ["assistant-ask"] = DemoChromeMode.Full,
        ["assistant-load"] = DemoChromeMode.Full,
        ["assistant-free"] = DemoChromeMode.Full,
        ["assistant-explain"] = DemoChromeMode.Full,
        ["assistant-preview"] = DemoChromeMode.Full,
        ["assistant-tools"] = DemoChromeMode.Full,
        // My schedule (0.9.0): the box is one person's phone screen (MyScheduleView), not the timeline: no toolbar over it
        ["my-day"] = DemoChromeMode.None,
        ["my-week"] = DemoChromeMode.None,
        ["my-progress"] = DemoChromeMode.None,
        ["my-swap"] = DemoChromeMode.None,
        ["my-time-off"] = DemoChromeMode.None,
        ["my-changes"] = DemoChromeMode.None,
    };

    /// <summary>
    /// Demos with the chrome whose own popup is a menu of the touch actions (<c>Kit.ActionsMenu</c>): the chrome's
    /// menu offers the same actions, so the page leaves the demo's popup out rather than show two menus at once.
    /// </summary>
    public static readonly IReadOnlySet<string> OwnMenuReplaced = new HashSet<string> { "touch-gestures", "milestones", "clipboard" };

    /// <summary>The demos whose editor shows the 0.7.0 Locks and "Only between" (<see cref="BzSchedulerChrome.EditRules"/>).</summary>
    public static readonly IReadOnlySet<string> EditRulesIn = new HashSet<string> { "edit-flags", "no-overlap", "constrain-to", "valid-range" };

    private readonly BzSchedulerChrome? _chrome;
    private readonly string _id;

    private SchedulerDemoChrome(DemoChromeMode mode, string id)
    {
        Mode = mode;
        _id = id;
        // Below the site's sticky header (h-14 and its border), as on /scheduler. No conflict dialog: a
        // demo's edits behave as the demo describes them (a loop refused, a broken rule shown).
        _chrome = mode == DemoChromeMode.None ? null : new BzSchedulerChrome { TopInset = 57, ConflictPrompts = false, EditRules = EditRulesIn.Contains(id) };
    }

    public static DemoChromeMode ModeOf(FeatureDemo demo) =>
        !demo.HasTimeline ? DemoChromeMode.None
        : Modes.TryGetValue(demo.Id, out var mode) ? mode
        : DemoChromeMode.Full;

    /// <summary>A new chrome for one run of <paramref name="demo"/> (Reset makes another).</summary>
    public static SchedulerDemoChrome For(FeatureDemo demo) => new(ModeOf(demo), demo.Id);

    public DemoChromeMode Mode { get; }

    /// <summary>Whether the page shows the demo's own popup (its menu or form): not when the chrome's menu replaces it.</summary>
    public bool ShowsOwnPopup(FeatureDemo demo) => Mode == DemoChromeMode.None || !OwnMenuReplaced.Contains(demo.Id);

    /// <summary>"full", "overlays" or "none": the page's <c>data-chrome</c>.</summary>
    public string ModeName => Mode switch
    {
        DemoChromeMode.Full => "full",
        DemoChromeMode.Overlays => "overlays",
        _ => "none",
    };

    /// <summary>The demo's options through the chrome's (<see cref="DemoContext.WrapOptions"/>).</summary>
    public TimelineOptions Wrap(TimelineOptions options) => _chrome is { } c ? c.Options(options) : options;

    /// <summary>The toolbar (Full only).</summary>
    public Content Toolbar(TimelineModel model)
    {
        if (_chrome is null || Mode != DemoChromeMode.Full)
        {
            return Spread();
        }

        var toolbar = _chrome.Toolbar(model);
        toolbar.IdPrefix = "demo-tl";
        toolbar.Attributes = [Id("demo-toolbar")];
        // The time axis demos: View's own switches for what they show.
        toolbar.ShowHideWeekends = _id == "hidden-days";
        toolbar.ShowWorkingHours = _id == "visible-hours";
        return toolbar;
    }

    /// <summary>
    /// 0.8.0: a Calendar demo's toolbar (Full only): Blaizio's calendar toolbar (title, arrows, date jump, views) driving every
    /// calendar of the demo. With the chrome, a demo's calendar alone on the page is the view the chrome's menu and editors act
    /// in (beside a timeline, the timeline stays that view).
    /// </summary>
    public Content CalendarToolbar(DemoInstance run)
    {
        if (_chrome is null || run.Calendars.Count == 0)
        {
            return Spread();
        }

        if (!run.CalendarWithTimeline && _chrome.Part<SchedulerCalendarPart>() is null)
        {
            _chrome.UseCalendar().Adopt(run.Calendars[0]);
        }

        if (Mode != DemoChromeMode.Full)
        {
            return Spread();
        }

        return new BzSchedulerCalendarToolbar
        {
            Calendar = run.Calendars[0],
            Others = [.. run.Calendars.Skip(1)],
            // 0.8.0 part 2: the views the demo offers (list, year, days, weeks), the list's and year's settings, By person
            // where the demo has resource columns, and Print in the print demo.
            Views = run.CalendarViews ?? [CalendarViewKind.Month, CalendarViewKind.Week, CalendarViewKind.Day],
            ShowByPerson = _id == "calendar-resources",
            Printer = _id == "calendar-print" ? SchedulerCalendarPrint.Create("Team calendar") : null,
            IdPrefix = "demo-cal",
            ShowHistory = true,
            Attributes = [Id("demo-toolbar")],
        };
    }

    /// <summary>The timeline: the chrome's view (with its empty state), or the bare <see cref="TimelineView"/>.</summary>
    public Node View(TimelineModel model) =>
        _chrome is { } c ? c.View(model) : new TimelineView(model).Render();

    /// <summary>The menu, the editors and the toasts (none without the chrome).</summary>
    public Content Overlays(TimelineModel model) => _chrome is { } c ? c.Overlays(model) : Spread();
}
