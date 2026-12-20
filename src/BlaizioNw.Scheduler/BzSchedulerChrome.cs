using BlaizioNw.Ui;
using NetWasm.UI;
#if NETWASM
using NetWasm.UI.Browser;
#endif
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The scheduler's chrome in a few lines: it makes the timeline's hooks, which only set two signals
/// (<see cref="Menu"/> and <see cref="Editor"/>), and renders the toolbar, the timeline and the
/// overlays that read them.
/// </summary>
/// <example>
/// <code>
/// var chrome = new BzSchedulerChrome();
/// var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions { ColourOf = e => e.Id % 4 }));
/// Div(chrome.Toolbar(model),
///     Div(Class("flex h-[34rem] flex-col"), chrome.View(model)),
///     chrome.Overlays(model));
/// </code>
/// </example>
public sealed class BzSchedulerChrome
{
    private static readonly Icon EmptyIcon = new(
        "<path d=\"M4 7a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2z\" /><path d=\"M16 3v4\" /><path d=\"M8 3v4\" /><path d=\"M4 11h16\" /><path d=\"M12 14v4\" /><path d=\"M10 16h4\" />",
        IconKind.Outline);

    private Element? _viewport;
    private TimelineModel? _model;

    /// <summary>The context menu's request: set by the timeline's <c>OnContextMenu</c>, null while closed.</summary>
    public Signal<ContextMenuArgs?> Menu { get; } = new(null);

    /// <summary>The editor's request: set by the timeline's <c>OnEditRequest</c>, null while closed.</summary>
    public Signal<EditRequestArgs?> Editor { get; } = new(null);

    /// <summary>
    /// Whether <see cref="Overlays"/> includes <see cref="BzSchedulerToasts"/>: a toast with Undo after a
    /// delete, Level, a paste or a removed link, and one for a refused edit. On by default; the page needs
    /// a <see cref="BzToastProvider"/>.
    /// </summary>
    public bool Toasts { get; set; } = true;

    /// <summary>Where the toasts go (<see cref="ToastService.Shared"/> when null).</summary>
    public IToastService? ToastService { get; set; }

    /// <summary>
    /// Pixels at the top of the screen that the page's sticky header covers (0 by default): the event and
    /// link editors open below it, or above their bar when there is more room there, and are never taller
    /// than the room they have (they scroll inside).
    /// </summary>
    public double TopInset { get; set; }

    /// <summary>
    /// Named calendars the event editor's Schedule tab offers for an event of its own (a night shift on a
    /// day crew's row), after "Its resource's calendar". None (the default): no calendar select.
    /// </summary>
    public IReadOnlyList<(string Name, Scheduling.WorkCalendar Calendar)>? Calendars { get; set; }

    /// <summary>The link editor's request: set by the timeline's <c>OnDependencyRequest</c>, null while closed.</summary>
    public Signal<DependencyRequestArgs?> Link { get; } = new(null);

    /// <summary>The row menu's request: set by the timeline's <c>OnRowContextMenu</c>, null while closed.</summary>
    public Signal<RowContextMenuArgs?> RowMenu { get; } = new(null);

    /// <summary>The conflict dialog's request: set by the timeline's <c>OnConflict</c>, null while closed.</summary>
    public Signal<ConflictArgs?> Conflict { get; } = new(null);

    /// <summary>
    /// Whether an edit that runs into a rule (a date rule it can no longer meet, a pinned event's broken
    /// link, a link that would close a loop, an overlap) asks what to do, in <see cref="BzSchedulerConflictDialog"/>.
    /// On by default; off, such edits behave as without the chrome (a loop is refused, the rest is shown).
    /// Read by <see cref="Options"/>: set it before.
    /// </summary>
    public bool ConflictPrompts { get; set; } = true;

    /// <summary>
    /// 0.7.0: the event editor's Schedule tab shows Locks (can move, can resize, can change row, may overlap:
    /// <see cref="TimelineModel.SetEditFlags"/>) and "Only between" dates (<see cref="TimelineModel.SetConstrainTo"/>).
    /// Off by default.
    /// </summary>
    public bool EditRules { get; set; }

    /// <summary>
    /// 0.7.0: what a drag on empty space does (<see cref="TimelineOptions.SelectMode"/>). <see cref="Scheduling.Timeline.SelectMode.Create"/>
    /// (the default) keeps the options' own; <see cref="Scheduling.Timeline.SelectMode.Report"/> draws the range and
    /// <see cref="Overlays"/> asks for a name and a resource in a short "New event" form. Read by <see cref="Options"/>: set it before.
    /// </summary>
    public SelectMode SelectMode { get; set; } = SelectMode.Create;

    /// <summary>The range drawn in <see cref="Scheduling.Timeline.SelectMode.Report"/>: set by <c>OnSelect</c>, null once cleared.</summary>
    public Signal<SelectArgs?> Range { get; } = new(null);

    private readonly List<SchedulerChromePart> _parts = [];

    /// <summary>
    /// The parts added with <see cref="Use"/> (the sources, the unplanned list, export and import, repeating events, time zones
    /// and languages), in the order added.
    /// </summary>
    public IReadOnlyList<SchedulerChromePart> Parts => _parts;

    /// <summary>
    /// Adds a part of the chrome: its toolbar controls, View settings, menu items, editor section and overlays join the chrome's
    /// own. Add parts before <see cref="Options"/> and <see cref="Toolbar"/>. Each project's helpers call it
    /// (<c>chrome.UseSources(loader)</c>, <c>chrome.UseExport()</c>, <c>chrome.UseRepeats()</c>, <c>chrome.UseZones()</c>,
    /// <c>chrome.UseLanguages()</c>).
    /// </summary>
    public T Use<T>(T part)
        where T : SchedulerChromePart
    {
        part.Chrome = this;
        _parts.Add(part);
        return part;
    }

    /// <summary>The first part of type <typeparamref name="T"/> added with <see cref="Use"/>, or null.</summary>
    public T? Part<T>()
        where T : SchedulerChromePart => _parts.OfType<T>().FirstOrDefault();

    /// <summary>The timeline the chrome was last given (by <see cref="Toolbar"/>, <see cref="View"/> or <see cref="Overlays"/>).</summary>
    public TimelineModel? Model => _model;

    /// <summary>
    /// <paramref name="options"/> (or the defaults) with <c>OnContextMenu</c>, <c>OnEditRequest</c> and
    /// <c>OnDependencyRequest</c> opening this chrome's menu, editor and link editor (each closes the others),
    /// <c>OnRowContextMenu</c> its row menu,
    /// and (with <see cref="ConflictPrompts"/>) <c>OnConflict</c> opening its conflict dialog. A hook already set
    /// in <paramref name="options"/> still runs, after. Every other option is copied as it is, the 0.6.1 touch
    /// settings, the 0.7.0 callbacks, edit rules and time axis, and the 0.9.3 <c>InitialViewport</c> included, with its
    /// 0.10.0 <c>Start</c>, <c>Today</c> and <c>At</c> (the time the first render opens on) (a callback left null stays null).
    /// </summary>
    public TimelineOptions Options(TimelineOptions? options = null)
    {
        var o = options ?? new TimelineOptions();
        var hostMenu = o.OnContextMenu;
        var hostEdit = o.OnEditRequest;
        var hostLink = o.OnDependencyRequest;
        var hostConflict = o.OnConflict;
        var hostRow = o.OnRowContextMenu;
        // The quick form: only when asked for (the callbacks stay null otherwise, so the timeline builds none of their code).
        var report = SelectMode == SelectMode.Report || o.SelectMode == SelectMode.Report;
        var hostSelect = o.OnSelect;
        var hostUnselect = o.OnUnselect;
        var made = new TimelineOptions
        {
            ColourOf = o.ColourOf,
            Now = o.Now,
            // 0.7.0 part 3: the language (the chrome's own words follow it).
            Locale = o.Locale,
            Animate = o.Animate,
            ReadOnly = o.ReadOnly,
            CanEdit = o.CanEdit,
            EditOnDoubleClick = o.EditOnDoubleClick,
            Density = o.Density,
            BarStyle = o.BarStyle,
            Zebra = o.Zebra,
            DependencyMode = o.DependencyMode,
            BarContent = o.BarContent,
            Columns = o.Columns,
            GroupBy = o.GroupBy,
            ParentOf = o.ParentOf,
            Layout = o.Layout,
            Minimap = o.Minimap,
            Summary = o.Summary,
            // 0.6.1: touch.
            LongPressDelay = o.LongPressDelay,
            EventLongPressDelay = o.EventLongPressDelay,
            SelectLongPressDelay = o.SelectLongPressDelay,
            CompactBelow = o.CompactBelow,
            // 0.9.3: the size of the first render, before the page has measured the timeline (a prerendered page
            // shows rows and bars only with it); 0.10.0: and the time it opens on (Start, Today, At), copied with it.
            InitialViewport = o.InitialViewport,
            // 0.7.0: edit rules and the time axis (each setter only builds its part when it is not the default).
            Editable = o.Editable,
            StartEditable = o.StartEditable,
            DurationEditable = o.DurationEditable,
            ResourceEditable = o.ResourceEditable,
            AllowOverlap = o.AllowOverlap,
            ValidRange = o.ValidRange,
            HiddenDays = o.HiddenDays,
            VisibleHours = o.VisibleHours,
            // 0.7.0: the callbacks, as the host set them (a null one stays null, so the timeline builds none of
            // their code).
            OnEventClick = o.OnEventClick,
            OnEventDoubleClick = o.OnEventDoubleClick,
            OnEventHover = o.OnEventHover,
            OnDateClick = o.OnDateClick,
            SelectMode = SelectMode == SelectMode.Create ? o.SelectMode : SelectMode,
            CanSelect = o.CanSelect,
            // The chrome's own first, then the host's.
            OnSelect = report
                ? a =>
                {
                    Menu.Value = null;
                    Editor.Value = null;
                    Link.Value = null;
                    Range.Value = a;
                    hostSelect?.Invoke(a);
                }
                : hostSelect,
            OnUnselect = report
                ? a =>
                {
                    Range.Value = null;
                    hostUnselect?.Invoke(a);
                }
                : hostUnselect,
            OnDragStart = o.OnDragStart,
            OnDragMove = o.OnDragMove,
            OnDragEnd = o.OnDragEnd,
            OnResizeStart = o.OnResizeStart,
            OnResizeMove = o.OnResizeMove,
            OnResizeEnd = o.OnResizeEnd,
            OnSelectionChanged = o.OnSelectionChanged,
            OnVisibleRangeChanged = o.OnVisibleRangeChanged,
            OnResourceAdded = o.OnResourceAdded,
            OnResourceChanged = o.OnResourceChanged,
            OnResourceRemoved = o.OnResourceRemoved,
            // 0.7.0 part 2: moving bars between timelines and hearing of every file exported (null stays null).
            AllowEventTransfer = o.AllowEventTransfer,
            OnEventLeave = o.OnEventLeave,
            OnEventReceive = o.OnEventReceive,
            OnExport = o.OnExport,
            OnRowContextMenu = a =>
            {
                Menu.Value = null;
                Editor.Value = null;
                Link.Value = null;
                RowMenu.Value = a;
                hostRow?.Invoke(a);
            },
            OnConflict = ConflictPrompts ? Conflicted(hostConflict) : hostConflict,
            // The hooks run inside the timeline's event handler: set signals, nothing more.
            OnContextMenu = a =>
            {
                RowMenu.Value = null;
                Editor.Value = null;
                Link.Value = null;
                Menu.Value = a;
                hostMenu?.Invoke(a);
            },
            OnEditRequest = a =>
            {
                Menu.Value = null;
                Link.Value = null;
                Editor.Value = a;
                hostEdit?.Invoke(a);
            },
            OnDependencyRequest = a =>
            {
                Menu.Value = null;
                Editor.Value = null;
                Link.Value = a;
                hostLink?.Invoke(a);
            },
        };

        // Each part may add the hooks it needs (keeping the host's).
        foreach (var part in _parts)
        {
            made = part.Options(made);
        }

        return made;
    }

    // A conflict raised by a history batch (the event editor's Save) is not asked about: its fixes
    // would do nothing until the batch ends, and the editor has shown what its rules say already.
    private Action<ConflictArgs> Conflicted(Action<ConflictArgs>? host) => a =>
    {
        // (0.7.0 checks a batch's edits once it ends, still inside the editor's Save: SchedulerEditorSave says so.)
        if (_model?.History.IsBatching == true || SchedulerEditorSave.Running)
        {
            return;
        }

        // A part asking about this edit first (a repeating event's "which ones?"): one question at a time.
        foreach (var part in _parts)
        {
            if (part.Asking)
            {
                host?.Invoke(a);
                return;
            }
        }

        Menu.Value = null;
        Editor.Value = null;
        Link.Value = null;
        Conflict.Value = a;
        host?.Invoke(a);
    };

    /// <summary>The toolbar over <paramref name="model"/>. Set its <c>Show*</c> properties before rendering it to hide parts.</summary>
    public BzSchedulerToolbar Toolbar(TimelineModel model) => new()
    {
        Model = _model = model,
        Parts = _parts,
        Toasts = Toasts ? ToastService ?? BlaizioNw.ToastService.Shared : null,
        Viewport = () => _viewport,
    };

    /// <summary>
    /// The timeline itself (<c>new TimelineView(model)</c>), remembered so that the toolbar can page by
    /// what is on screen and the menu and editor can give the focus back to it, in a wrapper that also
    /// holds the empty state: while the schedule has no events, "Drag on a row to add the first event."
    /// over the rows (it lets the drag through, and is gone once there is one). It fills its parent:
    /// give the parent a height and make it a flex column.
    /// </summary>
    public Node View(TimelineModel model)
    {
        _model = model;
        var node = new TimelineView(model).Render();
        _viewport = node as Element;
        // Grouped another way, the rows are in another order: where the rows were scrolled to means nothing now, so they
        // start again from the top (the first group).
        var grouping = model.GroupBy.Peek();
        _ = new Effect(() =>
        {
            var by = model.GroupBy.Value;
            if (!ReferenceEquals(by, grouping))
            {
                grouping = by;
                Timers.After(1, ScrollRowsToTop);
            }
        });
        // Events that come in without an edit (a source loading them) move no revision: the schedule's own change does.
        var count = new Signal<int>(model.Schedule.EventCount);
        model.Schedule.Changed += _ =>
        {
            var n = model.Schedule.EventCount;
            if ((n == 0) != (count.Peek() == 0))
            {
                Timers.After(1, () => count.Value = model.Schedule.EventCount);
            }
        };
        Node stage = Div(
            Class("bz-scheduler-stage"),
            Attr("data-slot", "scheduler-view"),
            // The grid's width, for the empty state to sit clear of it; the page's sticky header, for a phone's drawer to leave
            // the chart the room above it.
            Style(() => "--bz-scheduler-grid:" + model.GridWidth.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px;--bz-scheduler-top:"
                + TopInset.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px"),
            node,
            Div(
                Class("bz-scheduler-empty"),
                Attr("data-scheduler", "empty"),
                Attr("hidden", () =>
                {
                    _ = model.Revision.Value;
                    _ = count.Value;
                    return model.Schedule.EventCount == 0 ? null : "";
                }),
                Div(
                    Class("bz-scheduler-empty-card"),
                    new BzIcon { Icon = EmptyIcon, Attributes = [Class("bz-scheduler-empty-icon")] },
                    P(Class("bz-scheduler-empty-text"), Text(() => model.T(ChromeText.EmptyState))))));
        // A part may put another view beside it (the calendar's Timeline / Calendar switch).
        foreach (var part in _parts)
        {
            stage = part.WrapView(model, stage);
        }

        return stage;
    }

    /// <summary>
    /// The context menu, the row menu, the event editor, the link editor, the conflict dialog and (with
    /// <see cref="Toasts"/>) the toasts.
    /// Render them once, anywhere on the page.
    /// </summary>
    public Node Overlays(TimelineModel model) => Div(
        Style("display:contents"),
        Remember(model),
        new BzSchedulerMenu { Model = model, Args = Menu, ReturnFocus = FocusTimeline, Parts = _parts },
        new BzSchedulerRowMenu { Model = model, Args = RowMenu, ReturnFocus = FocusTimeline, Toasts = Toasts ? ToastService ?? BlaizioNw.ToastService.Shared : null },
        new BzSchedulerEventEditor { Model = model, Args = Editor, ReturnFocus = FocusTimeline, TopInset = TopInset, ScreenHeight = ScreenHeight, Calendars = Calendars, EditRules = EditRules, Parts = _parts },
        new BzSchedulerLinkEditor { Model = model, Args = Link, ReturnFocus = FocusTimeline, TopInset = TopInset, ScreenHeight = ScreenHeight },
        new BzSchedulerConflictDialog
        {
            Model = model,
            Args = Conflict,
            ReturnFocus = FocusTimeline,
            Toasts = Toasts ? ToastService ?? BlaizioNw.ToastService.Shared : null,
            TopInset = TopInset,
            ScreenHeight = ScreenHeight,
        },
        SelectMode == SelectMode.Report || model.Options.SelectMode == SelectMode.Report
            ? new BzSchedulerQuickCreate { Model = model, Args = Range, ReturnFocus = FocusTimeline, View = () => ActiveView, Toasts = ToastsOrNull }
            : Spread(),
        Toasts ? new BzSchedulerToasts { Model = model, Service = ToastService, ReturnFocus = FocusTimeline } : Spread(),
        // The parts' own dialogs and sheets.
        Div([Style("display:contents"), .. _parts.Select(p => p.Overlay(model)).Where(n => n is not null).Select(n => (Content)n!)]));

    private Content Remember(TimelineModel model)
    {
        _model = model;
        return Spread();
    }

    /// <summary>The toast service the chrome's toasts use (<see cref="ToastService"/>, else the shared one); null with <see cref="Toasts"/> off.</summary>
    public IToastService? ToastsOrNull => Toasts ? ToastService ?? BlaizioNw.ToastService.Shared : null;

    /// <summary>
    /// Puts the keyboard focus back on the timeline (rendered with <see cref="View"/>), or on the view a part shows in its
    /// place (<see cref="ActiveView"/>).
    /// </summary>
    public void FocusTimeline()
    {
        if (ActiveView is { } view)
        {
            view.Focus();
            return;
        }

        _viewport?.Focus();
    }

    /// <summary>The view a part shows in the timeline's place right now (a calendar), or null while the timeline shows. Reactive.</summary>
    public ISchedulerView? ActiveView
    {
        get
        {
            foreach (var part in _parts)
            {
                if (part.ActiveView is { } view)
                {
                    return view;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Scrolls the page so that the timeline's top sits just under <see cref="TopInset"/> (a phone's drawer over the bottom of
    /// the screen leaves its first rows in view).
    /// </summary>
    internal void RevealTimeline()
    {
        if (_viewport is null)
        {
            return;
        }

#if NETWASM
        try
        {
            using var handle = BrowserDom.GetHandle(_viewport);
            SchedulerJs.RevealTop(handle, TopInset);
        }
        catch (InvalidOperationException)
        {
        }
#endif
    }

    /// <summary>Scrolls the timeline's rows back to the top (the time stays where it is).</summary>
    private void ScrollRowsToTop()
    {
        if (_viewport is null)
        {
            return;
        }

#if NETWASM
        try
        {
            using var handle = BrowserDom.GetHandle(_viewport);
            SchedulerJs.ScrollRowsTop(handle);
        }
        catch (InvalidOperationException)
        {
        }
#endif
    }

    /// <summary>The page's visible height (the document element's clientHeight), read now; null before the timeline is on the page.</summary>
    internal double? ScreenHeight()
    {
        if (_viewport is null)
        {
            return null;
        }

#if NETWASM
        try
        {
            using var handle = BrowserDom.GetHandle(_viewport);
            using var document = handle.GetPropertyAsJSObject("ownerDocument");
            using var root = document?.GetPropertyAsJSObject("documentElement");
            return root?.GetPropertyAsDouble("clientHeight");
        }
        catch (InvalidOperationException)
        {
            return null;
        }
#else
        return null;
#endif
    }

    /// <summary>The scroll box's scrollLeft and clientWidth, read now; null before it is on the page.</summary>
    internal static (double Left, double Width)? Measure(Element? viewport)
    {
        if (viewport is null)
        {
            return null;
        }

#if NETWASM
        try
        {
            using var handle = BrowserDom.GetHandle(viewport);
            return (handle.GetPropertyAsDouble("scrollLeft"), handle.GetPropertyAsDouble("clientWidth"));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
#else
        return null;
#endif
    }
}
