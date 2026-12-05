// Port of Blaizio.Ui/Components/NavigationMenu. Nothing left out beyond what BaseNavigationMenu.cs lists.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The trigger's classes, for a top-level <see cref="BzNavigationMenuLink"/> that should look like one.
/// </summary>
public static class NavigationMenuTriggerStyle
{
    public const string Classes =
        "group inline-flex h-9 w-max items-center justify-center rounded-md border border-transparent bg-background px-4 py-2 text-sm font-medium " +
        "transition-[color,box-shadow] outline-none hover:bg-accent hover:text-accent-foreground " +
        "focus:bg-accent focus:text-accent-foreground focus-visible:ring-ring/50 focus-visible:ring-2 focus-visible:border-ring " +
        "disabled:pointer-events-none disabled:opacity-50 " +
        "data-[state=open]:bg-accent/50 data-[state=open]:text-accent-foreground " +
        "data-[state=open]:hover:bg-accent data-[state=open]:focus:bg-accent";
}

/// <summary>
/// Styled navigation menu root. Put a <see cref="BzNavigationMenuList"/> of items inside. With
/// <see cref="Viewport"/> on, every panel shows in one viewport under the start of the bar that morphs
/// from one panel's size to the next.
/// </summary>
public sealed class BzNavigationMenu : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public bool Viewport { get; set; }

    public int OpenDelay { get; set; } = 200;

    public int CloseDelay { get; set; } = 150;

    public Slot? ChildContent { get; set; }

    private const string ViewportClasses =
        "bz-navigation-menu-viewport origin-top relative mt-1.5 h-[var(--bz-nav-vh)] w-full overflow-hidden rounded-md " +
        "border bg-popover text-popover-foreground shadow transition-[width,height] duration-200 ease-out md:w-[var(--bz-nav-vw)] " +
        "data-[state=open]:animate-in data-[state=open]:zoom-in-90 data-[state=closed]:animate-out data-[state=closed]:zoom-out-95";

    protected override Node Build() => new BaseNavigationMenu
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Viewport = Viewport,
        OpenDelay = OpenDelay,
        CloseDelay = CloseDelay,
        ViewportWrapperClass = "absolute top-full left-0 isolate z-50 flex justify-center",
        ViewportClass = ViewportClasses,
        ChildContent = ChildContent,
        Attributes =
        [
            Primitive.Splat(
                Attributes,
                "bz-navigation-menu group/navigation-menu relative flex max-w-max flex-1 items-center justify-center self-start"),
        ],
    }.Render();
}

/// <summary>The row of items (<c>ul</c>).</summary>
public sealed class BzNavigationMenuList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Ul(
        Attr("data-slot", "navigation-menu-list"),
        Primitive.Splat(Attributes, "bz-navigation-menu-list group flex flex-1 list-none items-center justify-center gap-1"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>One entry: a trigger and its content, or a link.</summary>
public sealed class BzNavigationMenuItem : Component
{
    public string? Value { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseNavigationMenuItem
    {
        Value = Value,
        ChildContent = ChildContent,
        Attributes = [Primitive.Splat(Attributes, "bz-navigation-menu-item relative")],
    }.Render();
}

/// <summary>The button that opens its item's panel, with a chevron that turns over while open.</summary>
public sealed class BzNavigationMenuTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var child = ChildContent;
        return new BaseNavigationMenuTrigger
        {
            RenderAs = RenderAs,
            Attributes = [Primitive.Splat(Attributes, NavigationMenuTriggerStyle.Classes)],
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                new BzIcon
                {
                    Icon = BzGlyphs.ChevronDown,
                    Attributes = [Class("relative top-px ms-1 size-3 transition duration-300 group-data-[state=open]:rotate-180")],
                },
            }),
        }.Render();
    }
}

/// <summary>An item's panel: a bordered popover under its item, or the content of the shared viewport.</summary>
public sealed class BzNavigationMenuContent : Component
{
    public Slot? ChildContent { get; set; }

    private const string ContentClasses =
        "bz-navigation-menu-content top-0 start-0 w-full p-2 pe-2.5 md:absolute md:w-auto " +
        "data-[motion=from-end]:slide-in-from-right-52 data-[motion=from-start]:slide-in-from-left-52 " +
        "data-[motion=to-end]:slide-out-to-right-52 data-[motion=to-start]:slide-out-to-left-52 " +
        "data-[motion^=from-]:animate-in data-[motion^=from-]:fade-in data-[motion^=to-]:animate-out data-[motion^=to-]:fade-out " +
        "group-data-[viewport=false]/navigation-menu:top-full group-data-[viewport=false]/navigation-menu:mt-1.5 " +
        "group-data-[viewport=false]/navigation-menu:overflow-hidden group-data-[viewport=false]/navigation-menu:rounded-md " +
        "group-data-[viewport=false]/navigation-menu:border group-data-[viewport=false]/navigation-menu:bg-popover " +
        "group-data-[viewport=false]/navigation-menu:text-popover-foreground group-data-[viewport=false]/navigation-menu:shadow " +
        "group-data-[viewport=false]/navigation-menu:duration-200 " +
        "group-data-[viewport=false]/navigation-menu:data-[state=open]:animate-in group-data-[viewport=false]/navigation-menu:data-[state=open]:fade-in-0 " +
        "group-data-[viewport=false]/navigation-menu:data-[state=open]:zoom-in-95";

    protected override Node Build() => new BaseNavigationMenuContent
    {
        ChildContent = ChildContent,
        Attributes = [Primitive.Splat(Attributes, ContentClasses)],
    }.Render();
}

/// <summary>A link, at the top level or a row in a panel. Choosing it closes the menu.</summary>
public sealed class BzNavigationMenuLink : Component
{
    public bool Active { get; set; }

    /// <summary>Runs on click, after the menu's own close: selection in place, without an <c>href</c>.</summary>
    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    private const string LinkClasses =
        "bz-navigation-menu-link flex flex-col gap-1 rounded-sm border border-transparent p-2 text-sm transition-all outline-none " +
        "hover:bg-accent hover:text-accent-foreground focus:bg-accent focus:text-accent-foreground " +
        "focus-visible:ring-ring/50 focus-visible:ring-2 focus-visible:border-ring " +
        "data-[active=true]:bg-accent/50 data-[active=true]:text-accent-foreground " +
        "data-[active=true]:hover:bg-accent data-[active=true]:focus:bg-accent " +
        "[&_svg:not([class*='size-'])]:size-4 [&_svg:not([class*='text-'])]:text-muted-foreground";

    protected override Node Build()
    {
        var onClick = OnClick;
        return new BaseNavigationMenuLink
        {
            Active = Active,
            RenderAs = RenderAs,
            ChildContent = ChildContent,
            OnClick = onClick,
            Attributes = [Primitive.Splat(Attributes, LinkClasses)],
        }.Render();
    }
}

/// <summary>
/// The small arrow that slides under the open trigger. Put it last in the list; ts/navigationMenu.js
/// places it and shows it (<c>data-state</c>) while a panel is open.
/// </summary>
public sealed class BzNavigationMenuArrow : Component
{
    private const string BaseClasses =
        "bz-navigation-menu-arrow pointer-events-none absolute top-full start-0 z-[60] flex justify-center " +
        "transition-[opacity,transform,width] duration-200 ease-out data-[state=hidden]:opacity-0";

    protected override Node Build() => Div(
        Attr("data-slot", "navigation-menu-arrow"),
        // Decorative, and inside the list, whose children must all be list items.
        Attr("aria-hidden", "true"),
        Attr("data-state", "hidden"),
        Style("transform:translateX(var(--bz-nav-ind-left,0px));width:var(--bz-nav-ind-width,0px)"),
        Primitive.Splat(Attributes, BaseClasses),
        SvgEl("svg",
            Attr("viewBox", "0 0 12 12"),
            Attr("class", "block size-3"),
            SvgEl("path", Attr("d", "M0 7H12L6 0Z"), Attr("class", "fill-popover")),
            SvgEl("path",
                Attr("d", "M0 7L6 0L12 7"),
                Attr("class", "fill-none stroke-border"),
                Attr("stroke-width", "1"),
                Attr("stroke-linejoin", "round"),
                Attr("vector-effect", "non-scaling-stroke"))));
}
