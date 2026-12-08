using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Browser;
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
    private Element? _viewport;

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

    /// <summary>The link editor's request: set by the timeline's <c>OnDependencyRequest</c>, null while closed.</summary>
    public Signal<DependencyRequestArgs?> Link { get; } = new(null);

    /// <summary>
    /// <paramref name="options"/> (or the defaults) with <c>OnContextMenu</c>, <c>OnEditRequest</c> and
    /// <c>OnDependencyRequest</c> opening this chrome's menu, editor and link editor (each closes the others). A hook already set in <paramref name="options"/> still runs,
    /// after. Every other option is copied as it is.
    /// </summary>
    public TimelineOptions Options(TimelineOptions? options = null)
    {
        var o = options ?? new TimelineOptions();
        var hostMenu = o.OnContextMenu;
        var hostEdit = o.OnEditRequest;
        var hostLink = o.OnDependencyRequest;
        return new TimelineOptions
        {
            ColourOf = o.ColourOf,
            Now = o.Now,
            Animate = o.Animate,
            ReadOnly = o.ReadOnly,
            CanEdit = o.CanEdit,
            EditOnDoubleClick = o.EditOnDoubleClick,
            Density = o.Density,
            BarStyle = o.BarStyle,
            Zebra = o.Zebra,
            DependencyMode = o.DependencyMode,
            BarContent = o.BarContent,
            // The hooks run inside the timeline's event handler: set signals, nothing more.
            OnContextMenu = a =>
            {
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
    }

    /// <summary>The toolbar over <paramref name="model"/>. Set its <c>Show*</c> properties before rendering it to hide parts.</summary>
    public BzSchedulerToolbar Toolbar(TimelineModel model) => new()
    {
        Model = model,
        Viewport = () => _viewport,
    };

    /// <summary>
    /// The timeline itself (<c>new TimelineView(model)</c>), remembered so that the toolbar can page by
    /// what is on screen and the menu and editor can give the focus back to it. It fills its parent:
    /// give the parent a height and make it a flex column.
    /// </summary>
    public Node View(TimelineModel model)
    {
        var node = new TimelineView(model).Render();
        _viewport = node as Element;
        return node;
    }

    /// <summary>
    /// The context menu, the event editor, the link editor and (with <see cref="Toasts"/>) the toasts.
    /// Render them once, anywhere on the page.
    /// </summary>
    public Node Overlays(TimelineModel model) => Div(
        Style("display:contents"),
        new BzSchedulerMenu { Model = model, Args = Menu, ReturnFocus = FocusTimeline },
        new BzSchedulerEventEditor { Model = model, Args = Editor, ReturnFocus = FocusTimeline },
        new BzSchedulerLinkEditor { Model = model, Args = Link, ReturnFocus = FocusTimeline },
        Toasts ? new BzSchedulerToasts { Model = model, Service = ToastService, ReturnFocus = FocusTimeline } : Spread());

    /// <summary>Puts the keyboard focus back on the timeline (rendered with <see cref="View"/>).</summary>
    public void FocusTimeline() => _viewport?.Focus();

    /// <summary>The scroll box's scrollLeft and clientWidth, read now; null before it is on the page.</summary>
    internal static (double Left, double Width)? Measure(Element? viewport)
    {
        if (viewport is null)
        {
            return null;
        }

        try
        {
            using var handle = BrowserDom.GetHandle(viewport);
            return (handle.GetPropertyAsDouble("scrollLeft"), handle.GetPropertyAsDouble("clientWidth"));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
