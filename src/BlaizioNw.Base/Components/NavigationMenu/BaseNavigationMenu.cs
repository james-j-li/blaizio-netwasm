// Port of Blaizio.Base/Components/NavigationMenu.
// Left out: BlaizioOptions.NavigationMenu (the delays default to upstream's 200 / 150 ms here);
// RequiresInteractivity; JSDisconnectedException handling. Changed: a touch is told apart by the
// touchstart before it (DomEvent has no pointerType), so the pointerleave a lifted finger sends does not
// close the panel; in viewport mode the root renders each panel through a small component that hands
// it its item's context again, since a relayed panel is built under the root, not under its item.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>The id a <see cref="BaseNavigationMenuItem"/> gives its trigger and content.</summary>
public sealed record NavigationMenuItemContext(string Id)
{
    internal static readonly Context<NavigationMenuItemContext?> Context = new("BlaizioNw.NavigationMenuItem", null);
}

/// <summary>
/// What a <see cref="BaseNavigationMenu"/> shares with its parts: which item is open ("" for none) and
/// the hover timing - the first open waits, switching between items is instant, and leaving the menu
/// closes after a short delay.
/// </summary>
public sealed class NavigationMenuContext
{
    internal static readonly Context<NavigationMenuContext?> Context = new("BlaizioNw.NavigationMenu", null);

    // Set on a panel's children, so a link inside a panel keeps it open on hover.
    internal static readonly Context<bool> InContent = new("BlaizioNw.NavigationMenuInContent", false);

    private readonly Controllable<string?> _value;
    private readonly int _openDelay;
    private readonly int _closeDelay;
    private readonly List<string> _order = new();
    private readonly Dictionary<string, Func<Node>> _panels = new(StringComparer.Ordinal);
    private readonly Signal<int> _panelVersion = new(0);
    private IDisposable? _pending;
    private string _previous = "";
    private bool _pointerOpened;

    internal NavigationMenuContext(Controllable<string?> value, bool viewport, int openDelay, int closeDelay)
    {
        _value = value;
        Viewport = viewport;
        _openDelay = openDelay;
        _closeDelay = closeDelay;
    }

    /// <summary>Whether panels are relayed into one shared viewport under the list.</summary>
    public bool Viewport { get; }

    /// <summary>The open item ("" for none; tracked).</summary>
    public string OpenValue => _value.Value ?? "";

    private string PeekValue => _value.Signal.Peek() ?? "";

    public bool IsOpen(string id) => id != "" && OpenValue == id;

    public bool IsAnyOpen => OpenValue != "";

    internal void RegisterItem(string id)
    {
        if (!_order.Contains(id))
        {
            _order.Add(id);
        }
    }

    internal void RegisterPanel(string id, Func<Node> panel)
    {
        _panels[id] = panel;
        _panelVersion.Value = _panelVersion.Peek() + 1;
    }

    internal void UnregisterPanel(string id)
    {
        if (_panels.Remove(id))
        {
            _panelVersion.Value = _panelVersion.Peek() + 1;
        }
    }

    /// <summary>The open item's relayed panel, if any (tracked).</summary>
    internal Func<Node>? ActivePanel
    {
        get
        {
            _ = _panelVersion.Value;
            var open = OpenValue;
            return open != "" && _panels.TryGetValue(open, out var panel) ? panel : null;
        }
    }

    /// <summary>
    /// The slide for a panel switching in: <c>from-end</c> when its item is after the one that was open,
    /// <c>from-start</c> when before, <see langword="null"/> on a fresh open.
    /// </summary>
    public string? MotionFor(string id)
    {
        var open = PeekValue;
        if (id != open || open == "" || _previous == "" || _previous == open)
        {
            return null;
        }

        var before = _order.IndexOf(_previous);
        var now = _order.IndexOf(open);
        if (before < 0 || now < 0)
        {
            return null;
        }

        return before < now ? "from-end" : "from-start";
    }

    /// <summary>Hover on a trigger: opens it after the delay when nothing is open, at once when something is.</summary>
    public void OpenSoon(string id)
    {
        CancelPending();
        if (PeekValue == id)
        {
            return;
        }

        if (PeekValue != "")
        {
            Set(id);
            _pointerOpened = true;
            return;
        }

        _pending = Deferred.After(_openDelay, () =>
        {
            _pending = null;
            Set(id);
            // It opened on hover: the click that follows must not close it again.
            _pointerOpened = true;
        });
    }

    /// <summary>
    /// A click on a trigger: opens a closed item at once; on the open item it closes, unless the item
    /// has just opened on hover, when the first click is swallowed.
    /// </summary>
    public void Toggle(string id)
    {
        CancelPending();
        if (PeekValue != id)
        {
            _pointerOpened = false;
            Set(id);
            return;
        }

        if (_pointerOpened)
        {
            _pointerOpened = false;
            return;
        }

        Set("");
    }

    /// <summary>The pointer left the menu: closes after the delay.</summary>
    public void CloseSoon()
    {
        CancelPending();
        if (PeekValue == "")
        {
            return;
        }

        _pending = Deferred.After(_closeDelay, () =>
        {
            _pending = null;
            Set("");
        });
    }

    /// <summary>Cancels a pending close: the pointer reached the panel across the gap below the bar.</summary>
    public void CancelClose() => CancelPending();

    /// <summary>Closes now: Escape, a chosen link, or a press outside.</summary>
    public void CloseNow()
    {
        CancelPending();
        if (PeekValue != "")
        {
            Set("");
        }
    }

    internal void CancelPending()
    {
        _pending?.Dispose();
        _pending = null;
    }

    private void Set(string value)
    {
        _previous = PeekValue;
        _value.Set(value);
    }

    /// <summary>The menu this part is inside, or <see langword="null"/>. Call while building.</summary>
    public static NavigationMenuContext? Current => Use(Context);
}

/// <summary>
/// A site navigation bar whose items open panels on hover or click. Each panel drops under its own
/// item; with <see cref="Viewport"/> on, the open one is shown in a shared viewport under the list that
/// morphs to its size (measured by ts/navigationMenu.js, which also owns the arrow keys and the arrow).
/// </summary>
public sealed class BaseNavigationMenu : Component
{
    /// <summary>The open item's id ("" or <see langword="null"/> for none).</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public bool Viewport { get; set; }

    /// <summary>How long the pointer rests on a trigger before the first open.</summary>
    public int OpenDelay { get; set; } = 200;

    /// <summary>How long after leaving the menu it closes.</summary>
    public int CloseDelay { get; set; } = 150;

    /// <summary>Classes for the shared viewport.</summary>
    public string? ViewportClass { get; set; }

    /// <summary>Classes for the wrapper that places the viewport under the list.</summary>
    public string? ViewportWrapperClass { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = new NavigationMenuContext(
            new Controllable<string?>(Value, DefaultValue, OnValueChange),
            Viewport,
            OpenDelay,
            CloseDelay);
        Provide(NavigationMenuContext.Context, menu);
        var scripts = BzScripts.Current;
        var (viewportClass, wrapperClass) = (ViewportClass, ViewportWrapperClass);
        var touched = false;

        // One viewport while anything is open, so it morphs between panels; inside it the panel is keyed
        // by the open item, so a switch builds the next one afresh (and it slides in).
        Node ViewportPanel() => Div(
            wrapperClass is null ? Spread() : Class(wrapperClass),
            Div(
                Attr("data-slot", "navigation-menu-viewport"),
                Attr("data-state", "open"),
                viewportClass is null ? Spread() : Class(viewportClass),
                Each(
                    () => menu.ActivePanel is { } p ? new[] { (menu.OpenValue, p) } : Array.Empty<(string, Func<Node>)>(),
                    v => v.Item1,
                    v => Div(v.Item2()))));

        var el = Div(
            Attr("data-slot", "navigation-menu"),
            Attr("data-viewport", Viewport ? "true" : "false"),
            Splat(Attributes),
            // A finger "leaves" the menu each time it lifts; leaving is a hover notion only.
            On("touchstart", () => touched = true),
            On("pointerleave", () =>
            {
                if (touched)
                {
                    touched = false;
                    return;
                }

                menu.CloseSoon();
            }),
            OnKeyDown(e =>
            {
                if (e.Key == "Escape")
                {
                    menu.CloseNow();
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            Viewport
                ? Contents.Of([], new Slot(() => When(() => menu.ActivePanel is not null, ViewportPanel)))
                : Spread());
        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("navigationMenu", "createNavMenu", new BzArgs()
            .Element(el)
            .Ref(new BzCallbacks((method, _) =>
            {
                if (method == "CloseFromOutside")
                {
                    menu.CloseNow();
                }
            }))));
        OnCleanup(() =>
        {
            menu.CancelPending();
            handle?.Dispose();
        });
        return el;
    }
}

/// <summary>One entry (<c>li</c>): a trigger and its content, or a link.</summary>
public sealed class BaseNavigationMenuItem : Component
{
    /// <summary>The item's id; generated when unset.</summary>
    public string? Value { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var id = Value ?? UseId("nav-item");
        NavigationMenuContext.Current?.RegisterItem(id);
        Provide(NavigationMenuItemContext.Context, new NavigationMenuItemContext(id));
        return Li(
            Attr("data-slot", "navigation-menu-item"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The button that opens its item's panel, on hover (after the menu's delay) or on click.</summary>
public sealed class BaseNavigationMenuTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = NavigationMenuContext.Current;
        var id = Use(NavigationMenuItemContext.Context)?.Id ?? "";
        bool Open() => menu?.IsOpen(id) == true;
        Content[] attrs =
        [
            Attr("data-slot", "navigation-menu-trigger"),
            Attr("data-state", () => Primitive.OpenState(Open())),
            Attr("aria-expanded", () => Primitive.Aria(Open())),
            On("pointerenter", () => menu?.OpenSoon(id)),
            OnClick(() => menu?.Toggle(id)),
            RenderAs is null ? Attr("type", "button") : Spread(),
            Splat(Attributes),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// An item's panel. Inline (the default), it drops under its item while open; in viewport mode it is
/// handed to the root, which shows it in the shared viewport, and renders nothing here.
/// </summary>
public sealed class BaseNavigationMenuContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = NavigationMenuContext.Current;
        var item = Use(NavigationMenuItemContext.Context);
        var id = item?.Id ?? "";
        var attributes = Attributes;
        var child = ChildContent;

        Node Panel() => Div(
            Attr("data-slot", "navigation-menu-content"),
            Attr("data-state", "open"),
            menu?.Viewport == true && menu.MotionFor(id) is { } motion ? Attr("data-motion", motion) : Spread(),
            // Hovering the panel cancels the close the bar's pointerleave scheduled across the gap.
            On("pointerenter", () => menu?.CancelClose()),
            Splat(attributes),
            child is null ? Spread() : new NavigationMenuPanelScope { Item = item, ChildContent = child });

        if (menu?.Viewport == true && id != "")
        {
            menu.RegisterPanel(id, Panel);
            OnCleanup(() => menu.UnregisterPanel(id));
            return Contents.Of([], null);
        }

        return Contents.Of([], new Slot(() => When(() => menu?.IsOpen(id) == true, Panel)));
    }
}

/// <summary>Gives a panel's children their item and the in-panel flag, wherever the panel is built.</summary>
internal sealed class NavigationMenuPanelScope : Component
{
    public NavigationMenuItemContext? Item { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Provide(NavigationMenuItemContext.Context, Item);
        Provide(NavigationMenuContext.InContent, true);
        return Contents.Of([], ChildContent);
    }
}

/// <summary>
/// A link in the menu, at the top level or in a panel. Choosing it closes the menu. Hovering a
/// top-level link closes an open panel (after the delay); hovering one inside a panel keeps it open.
/// </summary>
public sealed class BaseNavigationMenuLink : Component
{
    /// <summary>The current page (<c>data-active</c>).</summary>
    public bool Active { get; set; }

    /// <summary>
    /// Runs on click, after the menu closes. Not upstream (a splatted <c>@onclick</c> composes there): a
    /// second listener here would find its element already gone with the panel.
    /// </summary>
    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = NavigationMenuContext.Current;
        var inPanel = Use(NavigationMenuContext.InContent);
        var onClick = OnClick;
        Content[] attrs =
        [
            Attr("data-slot", "navigation-menu-link"),
            Attr("data-active", Active ? "true" : "false"),
            On("pointerenter", () =>
            {
                if (inPanel)
                {
                    menu?.CancelClose();
                }
                else
                {
                    menu?.CloseSoon();
                }
            }),
            Html.OnClick(() =>
            {
                menu?.CloseNow();
                onClick?.Invoke();
            }),
            Splat(Attributes),
        ];
        return Primitive.Render("a", attrs, ChildContent, RenderAs);
    }
}
