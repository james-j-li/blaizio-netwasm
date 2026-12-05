// Port of Blaizio.Base/Components/DropdownMenu. The menu machinery every menu shares (upstream's
// MenuContentBase, MenuLevel, the contexts and MenuSelectEventArgs) lives here too, as upstream keeps
// it in this folder: ContextMenu and Menubar build on it.
//
// Left out, being Blazor-only: the module warm-up and JSDisconnectedException handling, the
// OnParametersSet reconciliation of controlled state, OverlayLayer's z-index cascade (no dialog/sheet
// port provides one yet) and OnExitComplete (the framework removes the node; nothing reports when).
// The "server circuit" races upstream's script guards against cannot happen here (callbacks are
// synchronous in the page), so the script's guards stay but C# needs none of its own.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// Where a menu places keyboard focus the instant it opens: a pointer click focuses the surface
/// (<see cref="None"/>) and the first Arrow press steps onto an item; the keyboard lands on an item.
/// </summary>
public enum MenuFocusIntent
{
    /// <summary>Focus the surface; the first Arrow key moves onto an item (pointer-opened menus).</summary>
    None,

    /// <summary>Focus the first item (opened with Enter / Space / ArrowDown).</summary>
    First,

    /// <summary>Focus the last item (opened with ArrowUp).</summary>
    Last,
}

/// <summary>
/// A cancelable selection of a menu item. The menu closes after a selection unless
/// <see cref="PreventDefault"/> is called, so a checkbox item can be toggled several times.
/// </summary>
public sealed class MenuSelectEventArgs
{
    public bool DefaultPrevented { get; private set; }

    /// <summary>Keeps the menu open after this selection.</summary>
    public void PreventDefault() => DefaultPrevented = true;
}

/// <summary>
/// The state a menu shares with its trigger, content and every item: whether it is open, how focus
/// lands on open, the ids that wire ARIA, and the anchor the content positions against. A
/// <see cref="BaseDropdownMenu"/>, a <see cref="BaseContextMenu"/> and each <see cref="BaseMenubarMenu"/>
/// provide one, which is why every <c>BaseDropdownMenu*</c> item works inside all three.
/// </summary>
public sealed class DropdownMenuContext
{
    internal static readonly Context<DropdownMenuContext> Context = new("BlaizioNw.DropdownMenu");

    private readonly Func<bool> _open;
    private readonly Func<bool> _peekOpen;
    private readonly Func<MenuFocusIntent> _intent;
    private readonly Action<MenuFocusIntent> _requestOpen;
    private readonly Action _requestClose;

    internal DropdownMenuContext(
        string baseId,
        string anchorSelector,
        Func<bool> open,
        Func<bool> peekOpen,
        Func<MenuFocusIntent> intent,
        Action<MenuFocusIntent> requestOpen,
        Action requestClose)
    {
        AnchorId = baseId;
        ContentId = baseId + "-content";
        TriggerId = baseId + "-trigger";
        AnchorSelector = anchorSelector;
        _open = open;
        _peekOpen = peekOpen;
        _intent = intent;
        _requestOpen = requestOpen;
        _requestClose = requestClose;
    }

    /// <summary>Whether the menu is open (tracked).</summary>
    public bool Open => _open();

    /// <summary>Whether the menu is open, without tracking it.</summary>
    public bool PeekOpen => _peekOpen();

    /// <summary>Where the content places focus when it opens.</summary>
    public MenuFocusIntent FocusIntent => _intent();

    public string ContentId { get; }

    public string TriggerId { get; }

    /// <summary>The value of the trigger's <c>data-bz-dropdown-menu-anchor</c>.</summary>
    public string AnchorId { get; }

    /// <summary>The selector the content positions against and returns focus to.</summary>
    public string AnchorSelector { get; }

    public void RequestOpen(MenuFocusIntent intent) => _requestOpen(intent);

    /// <summary>Closes the whole menu (an item selected, Escape, Tab, an outside press).</summary>
    public void RequestClose() => _requestClose();

    /// <summary>The menu this part is inside. Throws outside one. Call while building.</summary>
    public static DropdownMenuContext Current => Use(Context);

    internal static string DropdownAnchor(string id) => "[data-bz-dropdown-menu-anchor='" + id + "']";
}

/// <summary>
/// One submenu level: its open state, ids and anchor, the hover-open timer, and the requests its
/// trigger and content make. Items keep reading the root <see cref="DropdownMenuContext"/>, so selecting
/// one closes the whole menu.
/// </summary>
public sealed class DropdownMenuSubContext
{
    internal static readonly Context<DropdownMenuSubContext> Context = new("BlaizioNw.DropdownMenuSub");

    private readonly int _openDelay;
    private IDisposable? _pendingOpen;
    private bool _disposed;

    internal DropdownMenuSubContext(string baseId, Controllable<bool> state, int openDelay)
    {
        AnchorId = baseId;
        ContentId = baseId + "-content";
        TriggerId = baseId + "-trigger";
        AnchorSelector = "[data-bz-dropdown-menu-sub-anchor='" + baseId + "']";
        State = state;
        _openDelay = openDelay;
    }

    public Controllable<bool> State { get; }

    /// <summary>Whether this submenu is open (tracked).</summary>
    public bool Open => State.Value;

    public MenuFocusIntent FocusIntent { get; private set; }

    public string AnchorId { get; }

    public string ContentId { get; }

    public string TriggerId { get; }

    public string AnchorSelector { get; }

    /// <summary>Opens now (click, the inline-end arrow, Enter), dropping a pending hover-open.</summary>
    public void RequestOpen(MenuFocusIntent intent)
    {
        if (_disposed)
        {
            return;
        }

        CancelOpen();
        FocusIntent = intent;
        State.Set(true);
    }

    /// <summary>Closes just this submenu (the inline-start arrow, or focus leaving it).</summary>
    public void RequestClose()
    {
        if (_disposed)
        {
            return;
        }

        CancelOpen();
        FocusIntent = MenuFocusIntent.None;
        State.Set(false);
    }

    /// <summary>The pointer settled on the trigger (reported by the surface's script): open after the delay.</summary>
    internal void Hovered()
    {
        if (_disposed || State.Signal.Peek())
        {
            return;
        }

        CancelOpen();
        _pendingOpen = Deferred.After(_openDelay, () =>
        {
            _pendingOpen = null;
            if (_disposed)
            {
                return;
            }

            // A hover-open lands focus on the surface, not an item: the panel just appears alongside.
            FocusIntent = MenuFocusIntent.None;
            State.Set(true);
        });
    }

    /// <summary>The highlight moved on within the trigger's menu: a pending open is dropped, an open submenu closes.</summary>
    internal void Left()
    {
        if (_disposed)
        {
            return;
        }

        CancelOpen();
        if (State.Signal.Peek())
        {
            RequestClose();
        }
    }

    internal bool IsOpenNow => !_disposed && State.Signal.Peek();

    internal void CancelOpen()
    {
        _pendingOpen?.Dispose();
        _pendingOpen = null;
    }

    internal void Dispose()
    {
        CancelOpen();
        _disposed = true;
    }
}

/// <summary>
/// The submenus directly inside one menu surface, by their trigger's anchor id, so the surface's
/// script can name a submenu to C#: the surface decides when the pointer settled on a sub-trigger
/// and when the highlight moved on from it.
/// </summary>
internal sealed class MenuLevel
{
    internal static readonly Context<MenuLevel?> Context = new("BlaizioNw.MenuLevel", null);

    private readonly Dictionary<string, DropdownMenuSubContext> _subs = new();

    public void Add(DropdownMenuSubContext sub) => _subs[sub.AnchorId] = sub;

    public void Remove(DropdownMenuSubContext sub) => _subs.Remove(sub.AnchorId);

    public DropdownMenuSubContext? Find(string anchorId) => _subs.TryGetValue(anchorId, out var sub) ? sub : null;

    /// <summary>Every submenu but the one named. A copy: closing one may remove it.</summary>
    public DropdownMenuSubContext[] AllBut(string? anchorId) =>
        _subs.Where(pair => pair.Key != anchorId).Select(pair => pair.Value).ToArray();
}

/// <summary>A group's id, so a label inside names the group (<c>{GroupId}-label</c>).</summary>
internal static class MenuGroup
{
    internal static readonly Context<string?> Context = new("BlaizioNw.MenuGroup", null);
}

/// <summary>What makes one menu surface different from another (dropdown, submenu, context menu, menubar menu).</summary>
internal sealed class MenuSurfaceSpec
{
    public Func<bool> Open { get; init; } = null!;

    public Func<bool> PeekOpen { get; init; } = null!;

    public Func<MenuFocusIntent> Intent { get; init; } = null!;

    public string ContentId { get; init; } = null!;

    public string? LabelledBy { get; init; }

    public string AnchorSelector { get; init; } = null!;

    public Action RequestClose { get; init; } = null!;

    public FloatingOptions Placement { get; init; } = null!;

    /// <summary>An outside press closes it (root surfaces; a submenu goes with its root).</summary>
    public bool Dismissable { get; init; } = true;

    public bool DismissOnScroll { get; init; }

    public bool IsSubmenu { get; init; }

    public bool Loop { get; init; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; init; }

    /// <summary>Escape and Tab close the menu. Off for a submenu: the keys bubble to the root's surface.</summary>
    public bool HandlesDismissKeys { get; init; } = true;

    /// <summary>Escape refocuses the trigger at once (a menubar's trigger keeps its highlight unbroken).</summary>
    public bool RefocusTriggerOnEscape { get; init; }

    /// <summary>On close, return focus to the trigger only when it was stranded (submenus, menubar menus).</summary>
    public bool RestoreOnlyIfStranded { get; init; }

    public bool RestoreFocusOnPointerDismiss { get; init; } = true;

    /// <summary>The surface closed because its owner opened a sibling in its place (a menubar switching menus).</summary>
    public Func<bool>? FocusWentToSibling { get; init; }

    /// <summary>Close without the exit animation (a submenu whose root is closing).</summary>
    public Func<bool>? ReleaseAtOnce { get; init; }
}

/// <summary>
/// The surface every menu shares (upstream <c>MenuContentBase</c>): a <c>role="menu"</c> panel that
/// is positioned against its anchor, navigated by ts/menu.js (arrows, Home/End, typeahead, Enter/Space,
/// the submenu safe triangle), dismissed by Escape, Tab and an outside press, and that gives focus back
/// to its trigger when it closes. It plays the style's exit animation before it leaves.
/// </summary>
internal static class MenuSurface
{
    public static Element Render(MenuSurfaceSpec spec, Content[] attributes, Slot? child)
    {
        var dir = BaseDirectionProvider.Current;
        var surface = When(spec.Open, () => Build(spec, attributes, child, dir)).AnimateExit();
        return spec.Inline || spec.IsSubmenu
            ? Contents.Of([], new Slot(() => surface))
            : Contents.Of([], new Slot(() => Portal("body", surface)));
    }

    private static Element Build(MenuSurfaceSpec spec, Content[] attributes, Slot? child, Direction? dir)
    {
        var scripts = BzScripts.Current;
        var level = new MenuLevel();
        Provide(MenuLevel.Context, level);
        var side = new Signal<string>(spec.Placement.Side.ToAttribute());
        var align = new Signal<string>(spec.Placement.Align.ToAttribute());
        var intent = spec.Intent();
        var dismissedByPointer = false;
        const string initialStyle = "position:fixed;top:0;left:0;visibility:hidden";

        Element el = null!;
        el = Div(
            Attr("role", "menu"),
            Id(spec.ContentId),
            Attr("tabindex", "-1"),
            spec.LabelledBy is { } labelledBy ? Attr("aria-labelledby", labelledBy) : Spread(),
            Attr("aria-orientation", "vertical"),
            Attr("data-bz-menu-content", ""),
            Attr("data-side", () => side.Value),
            Attr("data-align", () => align.Value),
            // A portalled surface leaves a direction provider's DOM ancestry: stamp the direction on it.
            !spec.Inline && !spec.IsSubmenu && dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            // Fixed and hidden from the first paint, so it never shows in flow before it is placed.
            Style(initialStyle),
            Html.Splat(attributes, null, initialStyle),
            spec.HandlesDismissKeys
                ? OnKeyDown(e =>
                {
                    if (e.Key is not ("Escape" or "Tab"))
                    {
                        return;
                    }

                    if (e.Key == "Escape" && spec.RefocusTriggerOnEscape)
                    {
                        scripts.Call("menu", "focusTrigger", new BzArgs().String(spec.AnchorSelector).Bool(false));
                    }

                    spec.RequestClose();
                })
                : Spread(),
            child is null ? Spread() : child);

        // Claims the stack of focus scopes (an enclosing dialog's trap stands down) and nothing else:
        // ts/menu.js places focus on open, and the close below gives it back.
        Surfaces.FocusScope(el, trapped: false, loop: false, passive: true);
        AnimatedFloating.Attach(
            spec.AnchorSelector,
            el,
            spec.Placement,
            (s, a) =>
            {
                side.Value = s;
                align.Value = a;
            },
            releaseAtOnce: spec.ReleaseAtOnce);
        if (spec.Dismissable)
        {
            // Escape and Tab are the surface's own keys; the layer reports outside presses (and scrolls).
            Surfaces.DismissableLayer(
                el,
                () =>
                {
                    dismissedByPointer = true;
                    spec.RequestClose();
                },
                spec.AnchorSelector,
                dismissOnEscape: false,
                dismissOnOutsidePress: true,
                dismissOnScroll: spec.DismissOnScroll);
        }

        IBzScriptHandle? menu = null;
        OnMount(() => menu = scripts.Create("menu", "createMenu", new BzArgs()
            .Element(el)
            .Object(o => o
                .Name("initialFocus").String(intent switch
                {
                    MenuFocusIntent.First => "first",
                    MenuFocusIntent.Last => "last",
                    _ => "none",
                })
                .Name("typeaheadTimeout").Number(1000)
                .Name("loop").Bool(spec.Loop)
                .Name("isSubmenu").Bool(spec.IsSubmenu)
                .Name("triggerSelector").String(spec.AnchorSelector))
            .Ref(BzCallbacks.WithResult((method, args) =>
            {
                switch (method)
                {
                    case "OnSubCloseRequested":
                        spec.RequestClose();
                        return null;
                    case "OnSubHovered":
                        level.Find(args[0].AsString() ?? "")?.Hovered();
                        return null;
                    case "OnSubsLeft":
                        var stillOpen = new List<string>();
                        foreach (var sub in level.AllBut(args[0].AsString()))
                        {
                            sub.Left();
                            if (sub.IsOpenNow)
                            {
                                stillOpen.Add(sub.AnchorId);
                            }
                        }

                        return new BzJsonWriter().String(string.Join(",", stillOpen)).ToString();
                    default:
                        return null;
                }
            }))));

        OnCleanup(() =>
        {
            menu?.Dispose();
            var byPointer = dismissedByPointer;
            // Opened again (a new surface takes the focus), or closed for a sibling that takes it.
            if (spec.PeekOpen() || spec.FocusWentToSibling?.Invoke() == true)
            {
                return;
            }

            // A press outside leaves focus where it landed: pulling it back would light a trigger the
            // user just clicked away from.
            if (byPointer && (spec.RestoreOnlyIfStranded || !spec.RestoreFocusOnPointerDismiss))
            {
                return;
            }

            // Stranded-only, scoped to this closing surface: a keyboard or item close returns focus to
            // the trigger; a click that already focused something else (a text field) keeps it there.
            // After the flush, so the script sees this surface marked closed.
            Deferred.AfterFlush(() =>
            {
                if (!spec.PeekOpen())
                {
                    try
                    {
                        scripts.Call("menu", "focusTrigger", new BzArgs().String(spec.AnchorSelector).Bool(true).Element(el));
                    }
                    catch (InvalidOperationException)
                    {
                        // The surface is already gone (removed without an exit animation): focus that was
                        // in it fell to the body, which is what "stranded" checks for anyway.
                        scripts.Call("menu", "focusTrigger", new BzArgs().String(spec.AnchorSelector).Bool(true));
                    }
                }
            });
        });
        return el;
    }
}

/// <summary>
/// A click-triggered menu. Renders no box of its own: it owns the open state (and how focus lands
/// when it opens) and shares it with <see cref="BaseDropdownMenuTrigger"/>, <see cref="BaseDropdownMenuContent"/>
/// and the items. Non-modal: no overlay, no scroll lock; Escape, an outside press, Tab or selecting
/// an item dismisses it.
/// </summary>
public sealed class BaseDropdownMenu : Component
{
    /// <summary>Controlled open state. Leave unset for uncontrolled.</summary>
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    /// <summary>Called when the user opens or closes the menu.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<bool>(Open, DefaultOpen, OnOpenChange);
        var intent = MenuFocusIntent.None;
        var id = UseId("bz-dropdown-menu");
        var selector = DropdownMenuContext.DropdownAnchor(id);
        Provide(DropdownMenuContext.Context, new DropdownMenuContext(
            id,
            selector,
            () => state.Value,
            () => state.Signal.Peek(),
            () => intent,
            i =>
            {
                intent = i;
                state.Set(true);
            },
            () =>
            {
                intent = MenuFocusIntent.None;
                state.Set(false);
            }));
        BzScripts.Preload(["positioning", "dismissableLayer", "focusScope", "menu"]);
        MenuTriggerGuard.Attach(selector);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// Stops ArrowDown / ArrowUp on a closed trigger from scrolling the page as they open the menu
/// (ts/menu.js <c>guardTrigger</c>): a C# keydown handler cannot prevent the default in time.
/// </summary>
internal static class MenuTriggerGuard
{
    public static void Attach(string selector)
    {
        var scripts = BzScripts.Current;
        IBzScriptHandle? guard = null;
        OnMount(() => guard = scripts.Create("menu", "guardTrigger", new BzArgs().String(selector)));
        OnCleanup(() => guard?.Dispose());
    }

    /// <summary>
    /// Whether a click came from the keyboard (Enter / Space) or a script (<c>element.click()</c>)
    /// rather than a pointer. Upstream reads <c>MouseEvent.detail == 0</c>; NetWasm.UI's event carries
    /// no detail, but such a click reports no coordinates either.
    /// </summary>
    public static bool IsKeyboardClick(DomEvent e) => e.ClientX == 0 && e.ClientY == 0;
}

/// <summary>
/// The button that opens a <see cref="BaseDropdownMenu"/>. Its click toggles the menu: from the keyboard
/// (Enter, Space) it opens on the first item, from the pointer on the surface; ArrowDown opens on the
/// first item and ArrowUp on the last.
/// </summary>
public sealed class BaseDropdownMenuTrigger : Component
{
    /// <summary>Render your own element with the trigger's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var asOther = RenderAs is not null;
        Content[] attrs =
        [
            Id(menu.TriggerId),
            Attr("data-bz-dropdown-menu-anchor", menu.AnchorId),
            Attr("aria-haspopup", "menu"),
            Attr("aria-expanded", () => Primitive.Aria(menu.Open)),
            Attr("aria-controls", menu.ContentId),
            Attr("data-state", () => Primitive.OpenState(menu.Open)),
            asOther ? Spread() : Attr("type", "button"),
            Splat(Attributes),
            OnClick(e =>
            {
                if (menu.PeekOpen)
                {
                    menu.RequestClose();
                    return;
                }

                menu.RequestOpen(MenuTriggerGuard.IsKeyboardClick(e) ? MenuFocusIntent.First : MenuFocusIntent.None);
            }),
            OnKeyDown(e =>
            {
                if (menu.PeekOpen)
                {
                    return;
                }

                if (e.Key == "ArrowDown")
                {
                    menu.RequestOpen(MenuFocusIntent.First);
                }
                else if (e.Key == "ArrowUp")
                {
                    menu.RequestOpen(MenuFocusIntent.Last);
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The floating surface of a <see cref="BaseDropdownMenu"/>: anchored to the trigger, navigated by the
/// keyboard and the pointer, dismissed by Escape, Tab, an outside press or selecting an item.
/// </summary>
public sealed class BaseDropdownMenuContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    /// <summary>Arrow navigation wraps at the ends. Defaults to <see langword="true"/>.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    /// <summary>
    /// Whether an outside press may give focus back to the trigger (only when it was stranded on the
    /// page). Turn off when the trigger sits in a host that reacts to focus landing in it.
    /// </summary>
    public bool RestoreFocusOnPointerDismiss { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        return MenuSurface.Render(
            new MenuSurfaceSpec
            {
                Open = () => menu.Open,
                PeekOpen = () => menu.PeekOpen,
                Intent = () => menu.FocusIntent,
                ContentId = menu.ContentId,
                LabelledBy = menu.TriggerId,
                AnchorSelector = menu.AnchorSelector,
                RequestClose = menu.RequestClose,
                Placement = new FloatingOptions(Side, Align, SideOffset, AlignOffset),
                Loop = Loop,
                Inline = Inline,
                RestoreFocusOnPointerDismiss = RestoreFocusOnPointerDismiss,
            },
            Attributes,
            ChildContent);
    }
}

/// <summary>
/// A menu item: <c>role="menuitem"</c>, focused by the menu's navigation. A click (or Enter / Space)
/// calls <see cref="OnSelect"/> and then closes the whole menu unless the handler prevents it.
/// </summary>
public sealed class BaseDropdownMenuItem : Component
{
    public Prop<bool> Disabled { get; set; }

    /// <summary>Called when the item is selected. <see cref="MenuSelectEventArgs.PreventDefault"/> keeps the menu open.</summary>
    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    /// <summary>Render your own element (an <c>&lt;a&gt;</c>) with the item's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var disabled = Disabled;
        var onSelect = OnSelect;
        Content[] attrs =
        [
            Attr("role", "menuitem"),
            Attr("tabindex", "-1"),
            Attr("data-bz-menu-item", ""),
            MenuItemParts.DisabledAttrs(disabled),
            Splat(Attributes),
            OnClick(() =>
            {
                if (disabled.Value)
                {
                    return;
                }

                var args = new MenuSelectEventArgs();
                onSelect?.Invoke(args);
                if (!args.DefaultPrevented)
                {
                    menu.RequestClose();
                }
            }),
        ];
        return Primitive.Render("div", attrs, ChildContent, RenderAs);
    }
}

internal static class MenuItemParts
{
    public static Content DisabledAttrs(Prop<bool> disabled) => Spread(
        Attr("aria-disabled", () => disabled.Value ? "true" : null),
        Attr("data-disabled", () => disabled.Value ? "" : null));

    public static string CheckedState(bool on) => on ? "checked" : "unchecked";
}

/// <summary>
/// A checkable item: <c>role="menuitemcheckbox"</c> with <c>aria-checked</c> and <c>data-state</c>.
/// Selecting it toggles the state and, unless <see cref="OnSelect"/> prevents it, closes the menu.
/// <see cref="Indicator"/> renders only while it is checked.
/// </summary>
public sealed class BaseDropdownMenuCheckboxItem : Component
{
    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    /// <summary>The check mark, rendered only while checked.</summary>
    public Slot? Indicator { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var state = new Controllable<bool>(Checked, DefaultChecked, OnCheckedChange);
        var disabled = Disabled;
        var onSelect = OnSelect;
        var indicator = Indicator;
        return Div(
            Attr("role", "menuitemcheckbox"),
            Attr("tabindex", "-1"),
            Attr("data-bz-menu-item", ""),
            Attr("aria-checked", () => Primitive.Aria(state.Value)),
            Attr("data-state", () => MenuItemParts.CheckedState(state.Value)),
            MenuItemParts.DisabledAttrs(disabled),
            Splat(Attributes),
            OnClick(() =>
            {
                if (disabled.Value)
                {
                    return;
                }

                state.Set(!state.Signal.Peek());
                var args = new MenuSelectEventArgs();
                onSelect?.Invoke(args);
                if (!args.DefaultPrevented)
                {
                    menu.RequestClose();
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            indicator is null ? Spread() : When(() => state.Value, () => Span(Style("display:contents"), indicator)));
    }
}

/// <summary>The selection a <see cref="BaseDropdownMenuRadioGroup"/> shares with its items.</summary>
public sealed class DropdownMenuRadioContext
{
    internal static readonly Context<DropdownMenuRadioContext?> Context = new("BlaizioNw.DropdownMenuRadio", null);

    internal DropdownMenuRadioContext(Controllable<string?> state) => State = state;

    public Controllable<string?> State { get; }

    /// <summary>Whether <paramref name="value"/> is the selected one (tracked).</summary>
    public bool IsChecked(string value) => State.Value == value;
}

/// <summary>
/// A single-select set of items: <c>role="group"</c>, named by a <see cref="BaseDropdownMenuLabel"/>
/// inside it. The menu's navigation already reaches every item, so it brings no roving focus of its own.
/// </summary>
public sealed class BaseDropdownMenuRadioGroup : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var groupId = UseId("bz-menu-radio-group");
        Provide(DropdownMenuRadioContext.Context, new DropdownMenuRadioContext(new Controllable<string?>(Value, DefaultValue, OnValueChange)));
        Provide(MenuGroup.Context, groupId);
        return Div(
            Attr("role", "group"),
            Attr("aria-labelledby", groupId + "-label"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// One option of a <see cref="BaseDropdownMenuRadioGroup"/>: <c>role="menuitemradio"</c>. Selecting it
/// becomes the group's value and, unless <see cref="OnSelect"/> prevents it, closes the menu.
/// </summary>
public sealed class BaseDropdownMenuRadioItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    /// <summary>The selection mark, rendered only while this item is the selected one.</summary>
    public Slot? Indicator { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var group = Use(DropdownMenuRadioContext.Context);
        var value = Value;
        var disabled = Disabled;
        var onSelect = OnSelect;
        var indicator = Indicator;
        bool On() => group?.IsChecked(value) ?? false;
        return Div(
            Attr("role", "menuitemradio"),
            Attr("tabindex", "-1"),
            Attr("data-bz-menu-item", ""),
            Attr("aria-checked", () => Primitive.Aria(On())),
            Attr("data-state", () => MenuItemParts.CheckedState(On())),
            MenuItemParts.DisabledAttrs(disabled),
            Splat(Attributes),
            OnClick(() =>
            {
                if (disabled.Value || group is null)
                {
                    return;
                }

                group.State.Set(value);
                var args = new MenuSelectEventArgs();
                onSelect?.Invoke(args);
                if (!args.DefaultPrevented)
                {
                    menu.RequestClose();
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            indicator is null ? Spread() : When(On, () => Span(Style("display:contents"), indicator)));
    }
}

/// <summary>Groups related items as <c>role="group"</c>, named by a <see cref="BaseDropdownMenuLabel"/> inside it.</summary>
public sealed class BaseDropdownMenuGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var groupId = UseId("bz-menu-group");
        Provide(MenuGroup.Context, groupId);
        return Div(
            Attr("role", "group"),
            Attr("aria-labelledby", groupId + "-label"),
            Attr("data-bz-menu-group", ""),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>A caption for a section of the menu. Not an item; inside a group it names the group.</summary>
public sealed class BaseDropdownMenuLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(MenuGroup.Context);
        return Div(
            group is null ? Spread() : Id(group + "-label"),
            Attr("data-bz-menu-label", ""),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>A divider between groups of items: <c>role="separator"</c>, skipped by navigation.</summary>
public sealed class BaseDropdownMenuSeparator : Component
{
    protected override Node Build() => Div(
        Attr("role", "separator"),
        Attr("aria-orientation", "horizontal"),
        Attr("data-bz-menu-separator", ""),
        Splat(Attributes));
}

/// <summary>
/// A nested submenu. Renders no box of its own: it owns this level's open state and shares it with
/// <see cref="BaseDropdownMenuSubTrigger"/> and <see cref="BaseDropdownMenuSubContent"/>. Opens on hover
/// after <see cref="OpenDelay"/>, on the inline-end arrow and on activation; closes on the inline-start
/// arrow or when focus moves to a sibling (ts/menu.js, which holds it open while the pointer crosses
/// the safe triangle towards it).
/// </summary>
public sealed class BaseDropdownMenuSub : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Hover delay before the submenu opens, in milliseconds. Defaults to 100.</summary>
    public int OpenDelay { get; set; } = 100;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var root = DropdownMenuContext.Current;
        var level = Use(MenuLevel.Context);
        var sub = new DropdownMenuSubContext(UseId("bz-dropdown-menu-sub"), new Controllable<bool>(Open, DefaultOpen, OnOpenChange), OpenDelay);
        Provide(DropdownMenuSubContext.Context, sub);
        level?.Add(sub);
        OnCleanup(() =>
        {
            level?.Remove(sub);
            // A submenu does not outlive its menu: left open, a controlled one came back unasked
            // with the menu's next opening.
            if (sub.State.Signal.Peek() && !root.PeekOpen)
            {
                sub.State.Set(false);
            }

            sub.Dispose();
        });
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// The item that opens a submenu: a <c>role="menuitem"</c> in the parent menu with
/// <c>aria-haspopup="menu"</c>. Opens on hover (reported by the parent surface's script), on the
/// inline-end arrow and on activation. It never closes the menu.
/// </summary>
public sealed class BaseDropdownMenuSubTrigger : Component
{
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var sub = Use(DropdownMenuSubContext.Context);
        var disabled = Disabled;
        var openKey = BaseDirectionProvider.Current == Direction.Rtl ? "ArrowLeft" : "ArrowRight";
        return Div(
            Attr("role", "menuitem"),
            Id(sub.TriggerId),
            Attr("tabindex", "-1"),
            Attr("data-bz-menu-item", ""),
            Attr("data-bz-dropdown-menu-sub-anchor", sub.AnchorId),
            Attr("aria-haspopup", "menu"),
            Attr("aria-expanded", () => Primitive.Aria(sub.Open)),
            Attr("aria-controls", sub.ContentId),
            Attr("data-state", () => Primitive.OpenState(sub.Open)),
            MenuItemParts.DisabledAttrs(disabled),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled.Value)
                {
                    sub.RequestOpen(MenuFocusIntent.First);
                }
            }),
            OnKeyDown(e =>
            {
                if (!disabled.Value && e.Key == openKey)
                {
                    sub.RequestOpen(MenuFocusIntent.First);
                }
            }),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// A submenu's panel: the same surface as the root's, opening to the inline-end of its trigger, with
/// no dismissal of its own (the root's covers it, and it leaves with the root).
/// </summary>
public sealed class BaseDropdownMenuSubContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var root = DropdownMenuContext.Current;
        var sub = Use(DropdownMenuSubContext.Context);
        var rtl = BaseDirectionProvider.Current == Direction.Rtl;
        return MenuSurface.Render(
            new MenuSurfaceSpec
            {
                Open = () => sub.Open,
                PeekOpen = () => sub.State.Signal.Peek(),
                Intent = () => sub.FocusIntent,
                ContentId = sub.ContentId,
                LabelledBy = sub.TriggerId,
                AnchorSelector = sub.AnchorSelector,
                RequestClose = sub.RequestClose,
                Placement = new FloatingOptions(rtl ? Side.Left : Side.Right, Align.Start, 0, -4),
                Dismissable = false,
                IsSubmenu = true,
                Inline = true,
                HandlesDismissKeys = false,
                RestoreOnlyIfStranded = true,
                ReleaseAtOnce = () => !root.PeekOpen,
            },
            Attributes,
            ChildContent);
    }
}
