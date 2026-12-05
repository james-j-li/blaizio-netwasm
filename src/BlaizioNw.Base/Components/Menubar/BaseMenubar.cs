// Port of Blaizio.Base/Components/Menubar.
// Left out: the module warm-up's JSDisconnectedException handling (Blazor Server) - the warm-up is a
// BzScripts.Preload; the console warning for an unnamed bar (AriaDiagnostics); OnParametersSet state
// reconciliation; OnExitComplete (no presence callback in NetWasm.UI's AnimateExit); the OverlayLayer
// z-index cascade. BaseRovingFocusGroup is not ported in this group: the bar runs ts/rovingFocus.js
// itself. Changed: the content renders inside the bar by default (see BaseMenubarContent.Inline).
// NetWasm.UI's events carry no pointerType, so the touch guard (a tap's pointerenter
// switching to a menu that its click then toggled shut) keys on the tap's touchstart instead.
// Items, checkbox/radio items, groups, labels and submenus are the BaseDropdownMenu* parts, as upstream.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseMenubar"/> shares with its menus: which one is open (one at a time) and how
/// focus lands when it opens.
/// </summary>
public sealed class MenubarContext
{
    internal static readonly Context<MenubarContext> Context = new("BlaizioNw.Menubar");

    private readonly Controllable<string?> _state;

    internal MenubarContext(Controllable<string?> state) => _state = state;

    /// <summary>The key of the open menu, or <see langword="null"/> when the bar is closed (tracked).</summary>
    public string? Value => _state.Value;

    /// <summary>The open menu's key without tracking it.</summary>
    public string? PeekValue => _state.Signal.Peek();

    /// <summary>Where the opening menu places focus.</summary>
    public MenuFocusIntent FocusIntent { get; private set; }

    /// <summary>Opens the menu with this key (closing any other).</summary>
    public void OpenMenu(string key, MenuFocusIntent intent)
    {
        FocusIntent = intent;
        _state.Set(key);
    }

    /// <summary>Closes the menu with this key; a no-op when another one holds the bar.</summary>
    public void CloseMenu(string key)
    {
        // A stale close (from a menu that already lost the slot to a switch) must not empty the bar.
        if (_state.Signal.Peek() != key)
        {
            return;
        }

        FocusIntent = MenuFocusIntent.None;
        _state.Set(null);
    }

    /// <summary>The bar this part is inside. Throws outside one. Call while building.</summary>
    public static MenubarContext Current => Use(Context);
}

/// <summary>
/// A horizontal bar of menus (<c>role="menubar"</c>): File, Edit, View... The inline arrows (and
/// Home / End) move between the triggers with a single tab stop. Clicking a trigger opens its menu and,
/// once one is open, hovering a sibling trigger switches to it. Non-modal.
/// </summary>
public sealed class BaseMenubar : Component
{
    /// <summary>Controlled key of the open menu (<see langword="null"/> = all closed).</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    /// <summary>Called with the new open menu's key (or <see langword="null"/>).</summary>
    public Action<string?>? OnValueChange { get; set; }

    /// <summary>Arrow keys wrap at the ends of the bar. Defaults to <see langword="true"/>.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Accessible name for the bar ("Application").</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Id of the element naming the bar (takes precedence over <see cref="AriaLabel"/>).</summary>
    public string? AriaLabelledBy { get; set; }

    /// <summary>The menus (<see cref="BaseMenubarMenu"/>).</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<string?>(Value, DefaultValue, OnValueChange);
        Provide(MenubarContext.Context, new MenubarContext(state));
        BzScripts.Preload(["positioning", "dismissableLayer", "focusScope", "menu", "rovingFocus"]);
        var dir = BaseDirectionProvider.Current;
        var loop = Loop;

        // data-bz-menubar is ts/menu.js's closest() target for stepping between menus from any level;
        // data-bz-menubar-loop says whether that stepping wraps.
        Element el = null!;
        el = Div(
            Attr("role", "menubar"),
            AriaLabel is { } label ? Attr("aria-label", label) : Spread(),
            AriaLabelledBy is { } labelledBy ? Attr("aria-labelledby", labelledBy) : Spread(),
            Attr("data-bz-menubar", ""),
            Attr("data-bz-menubar-loop", loop ? "true" : "false"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        var scripts = BzScripts.Current;
        IBzScriptHandle? roving = null;
        OnMount(() => roving = scripts.Create("rovingFocus", "createRovingFocus", new BzArgs()
            .Element(el)
            .Object(o => o
                .Name("orientation").String("horizontal")
                .Name("dir").String(dir is { } d ? d.ToAttribute() : "ltr")
                .Name("loop").Bool(loop)
                .Name("selectOnFocus").Bool(false))));
        OnCleanup(() => roving?.Dispose());
        return el;
    }
}

/// <summary>
/// One menu of a <see cref="BaseMenubar"/>. Renders nothing of its own: it is open while the bar's
/// value is its key, and shares the dropdown's context, so its content and every
/// <c>BaseDropdownMenu*</c> item and submenu behave as in a dropdown.
/// </summary>
public sealed class BaseMenubarMenu : Component
{
    /// <summary>
    /// A stable key for this menu, the bar's value while it is open ("file"). Leave unset for a
    /// generated one. The DOM ids are always generated.
    /// </summary>
    public string? Value { get; set; }

    /// <summary>The trigger and content.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var bar = MenubarContext.Current;
        var id = UseId("bz-menubar-menu");
        var key = Value ?? id;
        var selector = DropdownMenuContext.DropdownAnchor(id);
        Provide(DropdownMenuContext.Context, new DropdownMenuContext(
            id,
            selector,
            () => bar.Value == key,
            () => bar.PeekValue == key,
            () => bar.FocusIntent,
            intent => bar.OpenMenu(key, intent),
            () => bar.CloseMenu(key)));
        MenuTriggerGuard.Attach(selector);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// A top-level trigger of a <see cref="BaseMenubar"/>: <c>role="menuitem"</c> and a roving item.
/// Clicking toggles its menu; once any menu of the bar is open, hovering it switches to its menu;
/// ArrowDown / ArrowUp open it on the first / last item.
/// </summary>
public sealed class BaseMenubarTrigger : Component
{
    /// <summary>Render your own element with the trigger's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var bar = MenubarContext.Current;
        var asOther = RenderAs is not null;
        var hoverOpened = false;
        var swallowClick = false;
        Content[] attrs =
        [
            Id(menu.TriggerId),
            Attr("role", "menuitem"),
            Attr("data-bz-roving-item", ""),
            Attr("data-bz-dropdown-menu-anchor", menu.AnchorId),
            Attr("aria-haspopup", "menu"),
            Attr("aria-expanded", () => Primitive.Aria(menu.Open)),
            Attr("aria-controls", menu.ContentId),
            Attr("data-state", () => Primitive.OpenState(menu.Open)),
            asOther ? Spread() : Attr("type", "button"),
            Splat(Attributes),
            OnClick(e =>
            {
                if (swallowClick)
                {
                    swallowClick = false;
                    return;
                }

                if (menu.PeekOpen)
                {
                    menu.RequestClose();
                    return;
                }

                menu.RequestOpen(MenuTriggerGuard.IsKeyboardClick(e) ? MenuFocusIntent.First : MenuFocusIntent.None);
            }),
            // Once a menu of the bar is open, moving the pointer onto another trigger switches to it.
            On("pointerenter", () =>
            {
                hoverOpened = false;
                if (bar.PeekValue is not null && !menu.PeekOpen)
                {
                    hoverOpened = true;
                    menu.RequestOpen(MenuFocusIntent.None);
                }
            }),
            On("pointerleave", () => hoverOpened = false),
            // A finger does not hover: a tap's pointerenter switched to this menu and the click that
            // follows would toggle it shut. Only a touch sends touchstart between the two.
            On("touchstart", () =>
            {
                if (hoverOpened)
                {
                    hoverOpened = false;
                    swallowClick = true;
                }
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
/// The floating surface of a <see cref="BaseMenubarMenu"/>: the dropdown's surface. Escape gives focus
/// back to the trigger at once (its highlight runs on from "open" to "focused"); on any other close it
/// returns focus only if it was stranded, so switching to a sibling menu does not pull it back here.
/// </summary>
public sealed class BaseMenubarContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    /// <summary>
    /// Render in place, inside the bar. Defaults to <see langword="true"/>, unlike upstream: ts/menu.js
    /// finds the bar the inline arrows step along with <c>closest('[data-bz-menubar]')</c>, which a
    /// surface moved to the end of the body cannot reach. Set <see langword="false"/> to portal it when
    /// the bar sits in a stacking context or an overflow clip; ArrowLeft / ArrowRight then stay in the menu.
    /// </summary>
    public bool Inline { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var menu = DropdownMenuContext.Current;
        var bar = MenubarContext.Current;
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
                Inline = Inline,
                RefocusTriggerOnEscape = true,
                RestoreOnlyIfStranded = true,
                // The bar went on to another menu, which takes focus when its scripts arrive.
                FocusWentToSibling = () => !menu.PeekOpen && !string.IsNullOrEmpty(bar.PeekValue),
            },
            Attributes,
            ChildContent);
    }
}
