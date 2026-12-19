// Port of Blaizio.Ui's Sidebar family (Ui-only upstream): provider, shell, trigger, rail, inset and
// the header / content / footer / group / menu parts. Classes are upstream's verbatim.
// Left out or changed:
// - The provider's first readings (mobile breakpoint, persisted cookie) are taken while it builds,
//   through BrowserReadings, instead of after the first render; without a browser they fall back
//   to desktop and DefaultOpen.
// - BzSidebarInput wraps BzInputText; bind it with Value / OnValueChange.
// - EventCallback / @bind-Open become Signal<bool> Open + OnOpenChange.
using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a <see cref="BzSidebar"/> collapses when toggled off on desktop.</summary>
public enum SidebarCollapsible { Offcanvas, Icon, None }

/// <summary>The surface treatment of a <see cref="BzSidebar"/>.</summary>
public enum SidebarVariant { Sidebar, Floating, Inset }

/// <summary>Which inline edge a <see cref="BzSidebar"/> is anchored to (logical: mirrors under RTL).</summary>
public enum SidebarSide { Start, End }

public enum SidebarMenuButtonVariant { Default, Outline }

public enum SidebarMenuButtonSize { Default, Sm, Lg }

public enum SidebarMenuSubButtonSize { Sm, Default }

/// <summary>
/// The state a <see cref="BzSidebarProvider"/> shares with every part under it. All of it is
/// signals, so the shell, trigger, rail and menu buttons follow without rebuilding.
/// </summary>
public sealed class SidebarContext
{
    public static readonly Context<SidebarContext?> Context = new("BlaizioNw.Ui.Sidebar", null);

    private readonly Controllable<bool> _open;
    private readonly Action<bool>? _persist;

    internal SidebarContext(Controllable<bool> open, bool isMobile, string widthMobile, Action<bool>? persist)
    {
        _open = open;
        _persist = persist;
        IsMobile = new Signal<bool>(isMobile);
        WidthMobile = widthMobile;
    }

    /// <summary>Whether the sidebar is expanded on desktop (tracked).</summary>
    public bool Open => _open.Value;

    /// <summary><c>expanded</c> or <c>collapsed</c> (tracked).</summary>
    public string State => Open ? "expanded" : "collapsed";

    /// <summary>Whether the mobile sheet is open.</summary>
    public Signal<bool> OpenMobile { get; } = new(false);

    /// <summary>Whether the viewport is below the mobile breakpoint.</summary>
    public Signal<bool> IsMobile { get; }

    /// <summary>The mobile sheet's width, re-declared on the sheet (it is portalled out of the provider).</summary>
    public string WidthMobile { get; }

    public void SetOpen(bool open)
    {
        _open.Set(open);
        _persist?.Invoke(open);
    }

    public void SetOpenMobile(bool open) => OpenMobile.Value = open;

    /// <summary>The mobile sheet on mobile, the desktop state otherwise.</summary>
    public void Toggle()
    {
        if (IsMobile.Peek())
        {
            SetOpenMobile(!OpenMobile.Peek());
        }
        else
        {
            SetOpen(!_open.Signal.Peek());
        }
    }
}

/// <summary>
/// The stateful root every sidebar lives under: the open / collapsed state (controlled, or kept and
/// persisted to a cookie), the mobile breakpoint that swaps the panel for a sheet, and Ctrl/Cmd+B.
/// Wrap the whole layout (sidebar + inset) in one.
/// </summary>
public sealed class BzSidebarProvider : Component
{
    private const string CookieName = "sidebar_state";
    private const int CookieMaxAge = 60 * 60 * 24 * 7;

    /// <summary>Initial state when uncontrolled; a persisted cookie wins. Defaults to <see langword="true"/>.</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Controlled expanded state.</summary>
    public Signal<bool>? Open { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Viewport width (px) below which the sidebar is a sheet. Defaults to 768.</summary>
    public int MobileBreakpoint { get; set; } = 768;

    public string Width { get; set; } = "16rem";

    public string WidthIcon { get; set; } = "3rem";

    public string WidthMobile { get; set; } = "18rem";

    /// <summary>Persist the open state to a cookie (uncontrolled only). Defaults to <see langword="true"/>.</summary>
    public bool PersistState { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var scripts = BzScripts.Current;
        var persist = Open is null && PersistState;
        var initial = DefaultOpen;
        var cookie = persist ? BrowserReadings.Cookie?.Invoke(CookieName) : null;
        if (cookie is "true" or "false")
        {
            initial = cookie == "true";
        }

        var query = "(max-width: " + (MobileBreakpoint - 0.02).ToString(CultureInfo.InvariantCulture) + "px)";
        // Whether the viewport is a phone's is read on mount, not while building: a prerendered or
        // server-rendered page cannot know it, and the first render must match that page.
        var context = new SidebarContext(
            new Controllable<bool>(Open, initial, OnOpenChange),
            false,
            WidthMobile,
            persist
                ? open => scripts.Call("sidebar", "setCookie", new BzArgs().String(CookieName).String(open ? "true" : "false").Number(CookieMaxAge))
                : null);
        Provide(SidebarContext.Context, context);

        var breakpoint = MobileBreakpoint;
        IBzScriptHandle? watcher = null, hotkey = null;
        OnMount(() =>
        {
            context.IsMobile.Value = BrowserReadings.MatchMedia?.Invoke(query) ?? false;
            var callbacks = new BzCallbacks((method, args) =>
            {
                if (method == "OnMobileChanged")
                {
                    context.IsMobile.Value = args[0].AsBool();
                }
                else if (method == "OnHotkey")
                {
                    context.Toggle();
                }
            });
            watcher = scripts.Create("sidebar", "observeMobile", new BzArgs().Ref(callbacks).Number(breakpoint));
            hotkey = scripts.Create("hotkeys", "createHotkey", new BzArgs().String("mod+b").Ref(callbacks).Bool(true).Bool(true));
        });
        OnCleanup(() =>
        {
            watcher?.Dispose();
            hotkey?.Dispose();
        });

        return new BzTooltipProvider
        {
            ChildContent = new Slot(() => Div(
                Attr("data-slot", "sidebar-wrapper"),
                Style($"--sidebar-width:{Width};--sidebar-width-icon:{WidthIcon};--sidebar-width-mobile:{WidthMobile}"),
                Class("group/sidebar-wrapper flex min-h-svh w-full has-data-[variant=inset]:bg-sidebar"),
                Html.Splat(Attributes, "group/sidebar-wrapper flex min-h-svh w-full has-data-[variant=inset]:bg-sidebar",
                    $"--sidebar-width:{Width};--sidebar-width-icon:{WidthIcon};--sidebar-width-mobile:{WidthMobile}"),
                ChildContent is null ? Spread() : ChildContent)),
        }.Render();
    }
}

/// <summary>
/// The sidebar shell. With <see cref="SidebarCollapsible.None"/> (or no provider) a plain panel; on a
/// mobile viewport a sheet driven by the provider's mobile state; on desktop a fixed panel with a
/// gap element that reserves its width in flow.
/// </summary>
public sealed class BzSidebar : Component
{
    public SidebarSide Side { get; set; } = SidebarSide.Start;

    public SidebarVariant Variant { get; set; } = SidebarVariant.Sidebar;

    public SidebarCollapsible CollapseMode { get; set; } = SidebarCollapsible.Offcanvas;

    /// <summary>Label of the mobile sheet for screen readers.</summary>
    public string MobileTitle { get; set; } = "Sidebar";

    public string MobileDescription { get; set; } = "Displays the mobile sidebar.";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = Use(SidebarContext.Context);
        var child = ChildContent;
        if (context is null || CollapseMode == SidebarCollapsible.None)
        {
            return Div(
                Attr("data-slot", "sidebar"),
                Attr("data-sidebar", "sidebar"),
                Primitive.Splat(Attributes, "bz-sidebar flex h-full w-(--sidebar-width) flex-col bg-sidebar text-sidebar-foreground"),
                child is null ? Spread() : child);
        }

        var attributes = Attributes;
        var (side, variant, collapse) = (Side, Variant, CollapseMode);
        var (title, description) = (MobileTitle, MobileDescription);
        // A component's root is one node and the swap is a fragment, so it sits in a box-less span.
        // The span is also the `peer` the inset's variant styles key off (they are siblings), so it
        // repeats the panel's state.
        return Span(
            Attr("data-bz-sidebar-host", ""),
            Style("display:contents"),
            Class("peer"),
            Attr("data-state", () => context.IsMobile.Value ? null : context.State),
            Attr("data-variant", () => context.IsMobile.Value ? null : Kebab(variant)),
            Attr("data-collapsible", () => context.IsMobile.Value || context.Open ? null : Kebab(collapse)),
            When(() => context.IsMobile.Value, () => Mobile(context, side, attributes, child, title, description), () => Desktop(context, side, variant, collapse, attributes, child)));
    }

    private static Node Mobile(SidebarContext context, SidebarSide side, Content[] attributes, Slot? child, string title, string description)
    {
        // Without tailwind-merge the sheet's own w-3/4, gap-4 and background would stand beside the
        // sidebar's classes and the stylesheet's order would pick, so the overrides are inline.
        var width = $"--sidebar-width:{context.WidthMobile};--sidebar-width-mobile:{context.WidthMobile};" +
            "width:var(--sidebar-width-mobile);max-width:var(--sidebar-width-mobile);gap:0;padding:0;background-color:var(--sidebar)";
        return new BzSheet
        {
            Open = context.OpenMobile,
            ChildContent = new Slot(() => new BzSheetContent
            {
                Side = side == SidebarSide.End ? PanelSide.End : PanelSide.Start,
                ShowCloseButton = false,
                Attributes =
                [
                    Attr("data-slot", "sidebar"),
                    Attr("data-sidebar", "sidebar"),
                    Attr("data-mobile", "true"),
                    Class("bz-sidebar w-(--sidebar-width-mobile) gap-0 bg-sidebar p-0 text-sidebar-foreground sm:max-w-(--sidebar-width-mobile)"),
                    Style(width),
                    Html.Splat(attributes, "bz-sidebar w-(--sidebar-width-mobile) gap-0 bg-sidebar p-0 text-sidebar-foreground sm:max-w-(--sidebar-width-mobile)", width),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetHeader
                    {
                        Attributes = [Class("sr-only")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetTitle { ChildContent = new Slot(() => title) },
                            new BzSheetDescription { ChildContent = new Slot(() => description) },
                        }),
                    },
                    Div(Class("flex h-full w-full flex-col"), child is null ? Spread() : child),
                }),
            }),
        }.Render();
    }

    private static Node Desktop(SidebarContext context, SidebarSide side, SidebarVariant variant, SidebarCollapsible collapse, Content[] attributes, Slot? child)
    {
        var start = side == SidebarSide.Start;
        var floatingOrInset = variant is SidebarVariant.Floating or SidebarVariant.Inset;
        var gap =
            "relative w-(--sidebar-width) bg-transparent transition-[width] duration-200 ease-linear " +
            "group-data-[collapsible=offcanvas]:w-0" +
            (start ? "" : " rotate-180") +
            (floatingOrInset
                ? " group-data-[collapsible=icon]:w-[calc(var(--sidebar-width-icon)+1rem)]"
                : " group-data-[collapsible=icon]:w-(--sidebar-width-icon)");

        // visibility rides the transition so an offcanvas panel stays visible while it slides out,
        // then hides - and hidden keeps its links out of the tab order.
        var container =
            "bz-sidebar-container fixed inset-y-0 z-10 hidden h-svh w-(--sidebar-width) transition-[inset-inline-start,inset-inline-end,width,visibility] duration-200 ease-linear md:flex " +
            "group-data-[collapsible=offcanvas]:invisible " +
            (start
                ? "start-0 group-data-[collapsible=offcanvas]:start-[calc(var(--sidebar-width)*-1)] "
                : "end-0 group-data-[collapsible=offcanvas]:end-[calc(var(--sidebar-width)*-1)] ") +
            (floatingOrInset
                ? "p-2 group-data-[collapsible=icon]:w-[calc(var(--sidebar-width-icon)+1rem+2px)]"
                : "group-data-[collapsible=icon]:w-(--sidebar-width-icon) " + (start ? "border-e" : "border-s"));

        return Div(
            Class("group peer hidden text-sidebar-foreground md:block" + (start ? "" : " order-last")),
            Attr("data-state", () => context.State),
            Attr("data-collapsible", () => context.Open ? "" : Kebab(collapse)),
            Attr("data-variant", Kebab(variant)),
            Attr("data-side", Kebab(side)),
            Attr("data-slot", "sidebar"),
            Div(Attr("data-slot", "sidebar-gap"), Class(gap)),
            Div(
                Attr("data-slot", "sidebar-container"),
                Primitive.Splat(attributes, container),
                Div(
                    Attr("data-sidebar", "sidebar"),
                    Attr("data-slot", "sidebar-inner"),
                    Class("bz-sidebar flex h-full w-full flex-col bg-sidebar group-data-[variant=floating]:rounded-lg group-data-[variant=floating]:border group-data-[variant=floating]:border-sidebar-border group-data-[variant=floating]:shadow-sm"),
                    child is null ? Spread() : child)));
    }

    internal static string Kebab(Enum value) => value.ToString().ToLowerInvariant();
}

/// <summary>Toggles the sidebar: a ghost icon button unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzSidebarTrigger : Component
{
    /// <summary>Screen-reader label for the default content.</summary>
    public string Label { get; set; } = "Toggle Sidebar";

    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build()
    {
        var context = Use(SidebarContext.Context);
        var label = Label;
        return new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconSm,
            Attributes =
            [
                Attr("data-slot", "sidebar-trigger"),
                Attr("data-sidebar", "trigger"),
                Class("bz-sidebar-trigger size-7"),
                Html.Splat(Attributes, "bz-sidebar-trigger size-7"),
            ],
            OnClick = () => context?.Toggle(),
            RenderAs = RenderAs,
            // The glyph draws its panel on the left; under RTL the sidebar sits right, so mirror it.
            ChildContent = ChildContent ?? new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzGlyphs.LayoutSidebar, Attributes = [Class("rtl:-scale-x-100")] },
                Span(Class("sr-only"), Text(label)),
            }),
        }.Render();
    }
}

/// <summary>A thin hit-strip down the sidebar's outer edge that toggles it. Desktop only; place it last inside <see cref="BzSidebar"/>.</summary>
public sealed class BzSidebarRail : Component
{
    public string Label { get; set; } = "Toggle Sidebar";

    private const string BaseClasses =
        "bz-sidebar-rail absolute inset-y-0 z-20 hidden w-4 -translate-x-1/2 transition-all ease-linear sm:flex " +
        "after:absolute after:inset-y-0 after:start-1/2 after:w-[2px] hover:after:bg-sidebar-border " +
        "group-data-[side=start]:-end-4 group-data-[side=end]:start-0 " +
        "group-data-[side=start]:cursor-w-resize group-data-[side=end]:cursor-e-resize " +
        "[[data-side=start][data-state=collapsed]_&]:cursor-e-resize [[data-side=end][data-state=collapsed]_&]:cursor-w-resize " +
        "group-data-[collapsible=offcanvas]:translate-x-0 group-data-[collapsible=offcanvas]:after:start-full hover:group-data-[collapsible=offcanvas]:bg-sidebar " +
        "[[data-side=start][data-collapsible=offcanvas]_&]:-end-2 [[data-side=end][data-collapsible=offcanvas]_&]:-start-2";

    protected override Node Build()
    {
        var context = Use(SidebarContext.Context);
        return Button(
            Attr("type", "button"),
            Attr("data-slot", "sidebar-rail"),
            Attr("data-sidebar", "rail"),
            Attr("aria-label", Label),
            Attr("title", Label),
            Attr("tabindex", "-1"),
            On("click", () => context?.Toggle()),
            Primitive.Splat(Attributes, BaseClasses));
    }
}

/// <summary>The main content beside the sidebar: a <c>&lt;main&gt;</c>, placed after <see cref="BzSidebar"/>.</summary>
public sealed class BzSidebarInset : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("main", "sidebar-inset", null,
        "bz-sidebar-inset relative flex w-full flex-1 flex-col bg-background " +
        "md:peer-data-[variant=inset]:m-2 md:peer-data-[variant=inset]:ms-0 md:peer-data-[variant=inset]:rounded-xl " +
        "md:peer-data-[variant=inset]:shadow-sm md:peer-data-[variant=inset]:peer-data-[state=collapsed]:ms-2",
        Attributes, ChildContent);
}

/// <summary>A search / filter field tuned for the sidebar, usually in the header.</summary>
public sealed class BzSidebarInput : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    public string? Placeholder { get; set; }

    protected override Node Build() => new BzInputText
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Placeholder = Placeholder,
        Attributes =
        [
            Class("bz-sidebar-input h-8 w-full bg-background shadow-none"),
            Attr("data-slot", "sidebar-input"),
            Attr("data-sidebar", "input"),
            Splat(Attributes),
        ],
    }.Render();
}

public sealed class BzSidebarHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-header", "header", "bz-sidebar-header flex flex-col gap-2 p-2", Attributes, ChildContent);
}

public sealed class BzSidebarFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-footer", "footer", "bz-sidebar-footer flex flex-col gap-2 p-2", Attributes, ChildContent);
}

/// <summary>A hairline between sections.</summary>
public sealed class BzSidebarSeparator : Component
{
    // Upstream's classes plus data-[orientation=horizontal]:w-auto. Tw.Merge here only joins (no
    // tailwind-merge), so BzSeparator's data-horizontal:w-full stays on the element beside w-auto,
    // and with mx-2 the line overhung the sidebar by 8px. data-horizontal:w-auto would not do:
    // data-horizontal is :where() (no specificity), so its w-auto and w-full tie and w-full comes
    // later in the stylesheet. data-[orientation=horizontal] is a real attribute selector and wins.
    protected override Node Build() => new BzSeparator
    {
        Attributes =
        [
            Class("bz-sidebar-separator mx-2 w-auto data-[orientation=horizontal]:w-auto bg-sidebar-border"),
            Attr("data-slot", "sidebar-separator"),
            Attr("data-sidebar", "separator"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>The scrolling middle that holds the groups.</summary>
public sealed class BzSidebarContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-content", "content",
        "bz-sidebar-content scrollbar-thin flex min-h-0 flex-1 flex-col gap-2 overflow-auto group-data-[collapsible=icon]:overflow-hidden",
        Attributes, ChildContent);
}

public sealed class BzSidebarGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-group", "group", "bz-sidebar-group relative flex w-full min-w-0 flex-col p-2", Attributes, ChildContent);
}

/// <summary>A group's heading; fades out while collapsed to icons.</summary>
public sealed class BzSidebarGroupLabel : Component
{
    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-group-label", "group-label",
        "bz-sidebar-group-label flex h-8 shrink-0 items-center px-2 text-xs font-medium " +
        "text-sidebar-foreground/70 ring-sidebar-ring outline-hidden transition-[margin,opacity] duration-200 ease-linear " +
        "focus-visible:ring-2 [&>svg]:size-4 [&>svg]:shrink-0 " +
        "group-data-[collapsible=icon]:-mt-8 group-data-[collapsible=icon]:opacity-0",
        Attributes, ChildContent, RenderAs);
}

/// <summary>A small action in a group's top corner (e.g. "add"). Hidden while collapsed to icons.</summary>
public sealed class BzSidebarGroupAction : Component
{
    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build() => SidebarPart.Render("button", "sidebar-group-action", "group-action",
        "bz-sidebar-group-action absolute top-3.5 end-3 flex aspect-square w-5 items-center justify-center p-0 " +
        "text-sidebar-foreground ring-sidebar-ring outline-hidden transition-transform " +
        "hover:bg-sidebar-accent hover:text-sidebar-accent-foreground focus-visible:ring-2 [&>svg]:size-4 [&>svg]:shrink-0 " +
        "after:absolute after:-inset-2 md:after:hidden " +
        "group-data-[collapsible=icon]:hidden",
        Attributes, ChildContent, RenderAs, SidebarPart.Click(OnClick, RenderAs));
}

public sealed class BzSidebarGroupContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-group-content", "group-content", "bz-sidebar-group-content w-full text-sm", Attributes, ChildContent);
}

public sealed class BzSidebarMenu : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("ul", "sidebar-menu", "menu", "bz-sidebar-menu flex w-full min-w-0 flex-col gap-1", Attributes, ChildContent);
}

public sealed class BzSidebarMenuItem : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("li", "sidebar-menu-item", "menu-item", "bz-sidebar-menu-item group/menu-item relative", Attributes, ChildContent);
}

/// <summary>
/// The clickable row of a menu: a <c>&lt;button&gt;</c>, or your own element (a link) through
/// <see cref="RenderAs"/>. Collapsed to an icon rail it shrinks to a square and, with
/// <see cref="Tooltip"/>, shows that text beside it.
/// </summary>
public sealed class BzSidebarMenuButton : Component
{
    public SidebarMenuButtonVariant Variant { get; set; } = SidebarMenuButtonVariant.Default;

    public SidebarMenuButtonSize Size { get; set; } = SidebarMenuButtonSize.Default;

    /// <summary>The current page: tinted, with <c>aria-current="page"</c>.</summary>
    public Prop<bool> Active { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action? OnClick { get; set; }

    /// <summary>Shown only while collapsed to an icon rail on desktop.</summary>
    public string? Tooltip { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    private const string BaseClasses =
        "bz-sidebar-menu-button peer/menu-button flex w-full items-center gap-2 overflow-hidden p-2 text-start text-sm " +
        "ring-sidebar-ring outline-hidden transition-[width,height,padding] " +
        "group-has-data-[sidebar=menu-action]/menu-item:pe-8 group-data-[collapsible=icon]:size-8! group-data-[collapsible=icon]:p-2! " +
        "hover:bg-sidebar-accent hover:text-sidebar-accent-foreground focus-visible:ring-2 " +
        "active:bg-sidebar-accent active:text-sidebar-accent-foreground disabled:pointer-events-none disabled:opacity-50 " +
        "aria-disabled:pointer-events-none aria-disabled:opacity-50 " +
        "data-[active=true]:bg-sidebar-accent data-[active=true]:font-medium data-[active=true]:text-sidebar-accent-foreground " +
        "data-[state=open]:hover:bg-sidebar-accent data-[state=open]:hover:text-sidebar-accent-foreground " +
        "[&>span:last-child]:truncate [&>svg]:size-4 [&>svg]:shrink-0";

    protected override Node Build()
    {
        var context = Use(SidebarContext.Context);
        var (active, disabled, onClick, renderAs, child, attributes) = (Active, Disabled, OnClick, RenderAs, ChildContent, Attributes);
        var classes = BaseClasses + " " + (Variant == SidebarMenuButtonVariant.Outline
            ? "bg-background shadow-[0_0_0_1px_var(--sidebar-border)] hover:bg-sidebar-accent hover:text-sidebar-accent-foreground hover:shadow-[0_0_0_1px_var(--sidebar-accent)]"
            : "hover:bg-sidebar-accent hover:text-sidebar-accent-foreground") + " " + Size switch
        {
            SidebarMenuButtonSize.Sm => "h-7 text-xs",
            SidebarMenuButtonSize.Lg => "h-12 text-sm group-data-[collapsible=icon]:p-0!",
            _ => "h-8 text-sm",
        };
        var size = Size == SidebarMenuButtonSize.Default ? "default" : SidebarPart.Lower(Size);

        // The tooltip trigger's behaviour and the caller's attributes first, then the row's own
        // identity, so the trigger's data-slot cannot replace it.
        Node Row(Content[] trigger) => Primitive.Render("button",
        [
            Spread(trigger),
            renderAs is null ? Attr("type", "button") : Spread(),
            On("click", () =>
            {
                if (!disabled.Value)
                {
                    onClick?.Invoke();
                }
            }),
            Attr("aria-current", () => active.Value ? "page" : null),
            Primitive.Splat(attributes, classes),
            Attr("data-slot", "sidebar-menu-button"),
            Attr("data-sidebar", "menu-button"),
            Attr("data-size", size),
            Attr("data-active", () => active.Value ? "true" : "false"),
            renderAs is null
                ? Attr("disabled", () => disabled.Value ? "" : null)
                : Spread(Attr("aria-disabled", () => disabled.Value ? "true" : null), Attr("data-disabled", () => disabled.Value ? "" : null)),
        ], child is null ? null : child, renderAs);

        if (Tooltip is null)
        {
            return Row([]);
        }

        // The tooltip trigger puts the row in a box-less wrapper, so the row is no longer the
        // sibling a menu action or badge keys off (peer/menu-button). A second box-less wrapper
        // takes that role: it carries the row's size and active state, and :hover reaches it.
        var tooltip = Tooltip;
        return Span(
            Style("display:contents"),
            Class("peer/menu-button"),
            Attr("data-size", size),
            Attr("data-active", () => active.Value ? "true" : "false"),
            new BzTooltip
            {
                // No delay: on a collapsed rail the tooltip is the row's only label.
                DelayDuration = 0,
                Disabled = new Prop<bool>(() => context is null || context.Open || context.IsMobile.Value),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzTooltipTrigger { RenderAs = new Slot<BzRenderProps>(p => Row(p.Attributes)) },
                    new BzTooltipContent { Side = Side.Right, Align = Align.Center, ChildContent = new Slot(() => tooltip) },
                }),
            });
    }
}

/// <summary>A trailing action on a menu row; <see cref="ShowOnHover"/> shows it only on hover / focus.</summary>
public sealed class BzSidebarMenuAction : Component
{
    public bool ShowOnHover { get; set; }

    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    private const string BaseClasses =
        "bz-sidebar-menu-action absolute top-1.5 end-1 flex aspect-square w-5 items-center justify-center p-0 " +
        "text-sidebar-foreground ring-sidebar-ring outline-hidden transition-transform " +
        "peer-hover/menu-button:text-sidebar-accent-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground " +
        "focus-visible:ring-2 [&>svg]:size-4 [&>svg]:shrink-0 " +
        "after:absolute after:-inset-2 md:after:hidden " +
        "peer-data-[size=sm]/menu-button:top-1 peer-data-[size=default]/menu-button:top-1.5 peer-data-[size=lg]/menu-button:top-2.5 " +
        "group-data-[collapsible=icon]:hidden";

    private const string HoverClasses =
        " group-focus-within/menu-item:opacity-100 group-hover/menu-item:opacity-100 " +
        "peer-data-[active=true]/menu-button:text-sidebar-accent-foreground data-[state=open]:opacity-100 md:opacity-0";

    protected override Node Build() => SidebarPart.Render("button", "sidebar-menu-action", "menu-action",
        BaseClasses + (ShowOnHover ? HoverClasses : ""), Attributes, ChildContent, RenderAs, SidebarPart.Click(OnClick, RenderAs));
}

/// <summary>A count pinned to the trailing edge of a row; decorative.</summary>
public sealed class BzSidebarMenuBadge : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("div", "sidebar-menu-badge", "menu-badge",
        "bz-sidebar-menu-badge pointer-events-none absolute end-1 flex h-5 min-w-5 items-center justify-center px-1 " +
        "text-xs font-medium text-sidebar-foreground tabular-nums select-none " +
        "peer-hover/menu-button:text-sidebar-accent-foreground peer-data-[active=true]/menu-button:text-sidebar-accent-foreground " +
        "peer-data-[size=sm]/menu-button:top-1 peer-data-[size=default]/menu-button:top-1.5 peer-data-[size=lg]/menu-button:top-2.5 " +
        "group-data-[collapsible=icon]:hidden",
        Attributes, ChildContent);
}

/// <summary>A loading placeholder shaped like a row: an optional icon block and a bar of 50-90% width.</summary>
public sealed class BzSidebarMenuSkeleton : Component
{
#pragma warning disable CA5394 // A placeholder's width, not a secret.
    private static readonly System.Random Widths = new();
#pragma warning restore CA5394

    public bool ShowIcon { get; set; }

    protected override Node Build()
    {
        var width = Widths.Next(50, 91).ToString(CultureInfo.InvariantCulture) + "%";
        return Div(
            Attr("data-slot", "sidebar-menu-skeleton"),
            Attr("data-sidebar", "menu-skeleton"),
            Primitive.Splat(Attributes, "bz-sidebar-menu-skeleton flex h-8 items-center gap-2 px-2"),
            ShowIcon
                ? new BzSkeleton { Attributes = [Class("size-4 rounded-md"), Attr("data-sidebar", "menu-skeleton-icon")] }.Render()
                : Spread(),
            new BzSkeleton
            {
                Attributes =
                [
                    Class("h-4 max-w-(--skeleton-width) flex-1"),
                    Attr("data-sidebar", "menu-skeleton-text"),
                    Style("--skeleton-width:" + width),
                ],
            }.Render());
    }
}

/// <summary>A nested list under a row, drawn with a guide line. Hidden while collapsed to icons.</summary>
public sealed class BzSidebarMenuSub : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("ul", "sidebar-menu-sub", "menu-sub",
        "bz-sidebar-menu-sub mx-3.5 flex min-w-0 translate-x-px flex-col gap-1 border-s border-sidebar-border px-2.5 py-0.5 " +
        "group-data-[collapsible=icon]:hidden",
        Attributes, ChildContent);
}

public sealed class BzSidebarMenuSubItem : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SidebarPart.Render("li", "sidebar-menu-sub-item", "menu-sub-item", "bz-sidebar-menu-sub-item group/menu-sub-item relative", Attributes, ChildContent);
}

/// <summary>A row in a sub-menu: an <c>&lt;a&gt;</c> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzSidebarMenuSubButton : Component
{
    public SidebarMenuSubButtonSize Size { get; set; } = SidebarMenuSubButtonSize.Default;

    public Prop<bool> Active { get; set; }

    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    private const string BaseClasses =
        "bz-sidebar-menu-sub-button flex h-7 min-w-0 -translate-x-px items-center gap-2 overflow-hidden px-2 " +
        "text-sidebar-foreground ring-sidebar-ring outline-hidden " +
        "hover:bg-sidebar-accent hover:text-sidebar-accent-foreground focus-visible:ring-2 " +
        "active:bg-sidebar-accent active:text-sidebar-accent-foreground disabled:pointer-events-none disabled:opacity-50 " +
        "aria-disabled:pointer-events-none aria-disabled:opacity-50 " +
        "[&>span:last-child]:truncate [&>svg]:size-4 [&>svg]:shrink-0 [&>svg]:text-sidebar-accent-foreground " +
        "data-[active=true]:bg-sidebar-accent data-[active=true]:text-sidebar-accent-foreground " +
        "group-data-[collapsible=icon]:hidden";

    protected override Node Build()
    {
        var active = Active;
        return SidebarPart.Render("a", "sidebar-menu-sub-button", "menu-sub-button",
            BaseClasses + (Size == SidebarMenuSubButtonSize.Sm ? " text-xs" : " text-sm"),
            Attributes, ChildContent, RenderAs,
            Attr("data-size", Size == SidebarMenuSubButtonSize.Sm ? "sm" : "md"),
            Attr("data-active", () => active.Value ? "true" : "false"),
            Attr("aria-current", () => active.Value ? "page" : null),
            OnClick is { } click ? On("click", click) : Spread());
    }
}

internal static class SidebarPart
{
    /// <summary>An element with the part's <c>data-slot</c> / <c>data-sidebar</c> hooks and classes.</summary>
    public static Node Render(string tag, string slot, string? sidebar, string classes, Content[] attributes, Slot? child, Slot<BzRenderProps>? renderAs = null, params Content[] extra) =>
        Primitive.Render(tag,
        [
            Attr("data-slot", slot),
            sidebar is null ? Spread() : Attr("data-sidebar", sidebar),
            Spread(extra),
            Primitive.Splat(attributes, classes),
        ], child is null ? null : child, renderAs);

    /// <summary>A click handler, plus <c>type="button"</c> on the default element.</summary>
    public static Content Click(Action? onClick, Slot<BzRenderProps>? renderAs) => Spread(
        renderAs is null ? Attr("type", "button") : Spread(),
        onClick is null ? Spread() : On("click", onClick));

    public static string Lower(Enum value) => value.ToString().ToLowerInvariant();
}
