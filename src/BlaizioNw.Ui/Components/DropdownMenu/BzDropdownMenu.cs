// Port of Blaizio.Ui/Components/DropdownMenu. Upstream's ContextMenu and Menubar repeat the dropdown's
// item, label, separator, shortcut and submenu parts with their own data-slot and bz- hook class, the
// utilities being identical; here those parts are written once (the BzMenu*Base classes) and each family
// names its own (BzDropdownMenuItem, BzContextMenuItem, BzMenubarItem...).
// Left out: the OverlayLayer z-index cascade (no dialog/sheet port provides one yet). The three
// upstream item-variant enums are one, MenuItemVariant.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a menu item is tinted.</summary>
public enum MenuItemVariant
{
    Default,

    /// <summary>The destructive colour, for an action that deletes.</summary>
    Destructive,
}

/// <summary>The class strings the menu families share. The bz- hook in front names the family.</summary>
internal static class MenuClasses
{
    public const string Content =
        "fixed z-50 max-h-[var(--bz-available-height)] overflow-x-hidden overflow-y-auto " +
        "scrollbar-thin outline-none " +
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    public const string Item =
        "relative flex cursor-default select-none items-center gap-2 rounded-sm " +
        "px-2 py-1.5 text-sm outline-none " +
        "focus:bg-accent focus:text-accent-foreground " +
        "data-disabled:pointer-events-none data-disabled:opacity-50 data-[inset]:ps-8 " +
        "data-[variant=destructive]:text-destructive data-[variant=destructive]:focus:bg-destructive/10 " +
        "[&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0 " +
        "data-[variant=destructive]:[&_svg]:text-destructive";

    public const string CheckItem =
        "relative flex cursor-default select-none items-center gap-2 rounded-sm " +
        "py-1.5 ps-2 pe-8 text-sm outline-none " +
        "focus:bg-accent focus:text-accent-foreground " +
        "data-disabled:pointer-events-none data-disabled:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0";

    public const string Label = "px-2 py-1.5 text-xs font-medium text-muted-foreground data-[inset]:ps-8";

    public const string Separator = "bg-border -mx-1 my-1 h-px";

    public const string Shortcut = "text-muted-foreground ms-auto text-xs tracking-widest";

    public const string SubTrigger =
        "flex cursor-default select-none items-center gap-2 rounded-sm " +
        "px-2 py-1.5 text-sm outline-none " +
        "focus:bg-accent focus:text-accent-foreground " +
        "data-open:bg-accent data-open:text-accent-foreground " +
        "data-disabled:pointer-events-none data-disabled:opacity-50 data-[inset]:ps-8 " +
        "[&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0";

    public static string Hook(string family, string part) => "bz-" + family + "-" + part;

    /// <summary>The trailing check of a checkbox or radio item.</summary>
    public static Slot Check() => new(() => Span(
        Class("absolute end-2 flex size-3.5 items-center justify-center"),
        new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-4")] }));
}

/// <summary>An item: a row laying out a leading icon, the label and a trailing shortcut.</summary>
public abstract class BzMenuItemBase : Component
{
    private protected abstract string Family { get; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>Indents the label to line up with items that have a leading icon.</summary>
    public bool Inset { get; set; }

    public MenuItemVariant Variant { get; set; }

    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    /// <summary>Render your own element (an <c>&lt;a&gt;</c>) with the item's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuItem
    {
        Disabled = Disabled,
        OnSelect = OnSelect,
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", Family + "-item"),
            Inset ? Attr("data-inset", "") : Spread(),
            Variant == MenuItemVariant.Destructive ? Attr("data-variant", "destructive") : Spread(),
            Class(MenuClasses.Hook(Family, "item") + " " + MenuClasses.Item),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A checkable item with a trailing check, shown while checked.</summary>
public abstract class BzMenuCheckboxItemBase : Component
{
    private protected abstract string Family { get; }

    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuCheckboxItem
    {
        Checked = Checked,
        DefaultChecked = DefaultChecked,
        OnCheckedChange = OnCheckedChange,
        Disabled = Disabled,
        OnSelect = OnSelect,
        ChildContent = ChildContent,
        Indicator = MenuClasses.Check(),
        Attributes =
        [
            Attr("data-slot", Family + "-checkbox-item"),
            Class(MenuClasses.Hook(Family, "checkbox-item") + " " + MenuClasses.CheckItem),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A single-select set of radio items.</summary>
public abstract class BzMenuRadioGroupBase : Component
{
    private protected abstract string Family { get; }

    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuRadioGroup
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", Family + "-radio-group"), Splat(Attributes)],
    }.Render();
}

/// <summary>One option of a radio group, with a trailing check while it is the selected one.</summary>
public abstract class BzMenuRadioItemBase : Component
{
    private protected abstract string Family { get; }

    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Action<MenuSelectEventArgs>? OnSelect { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuRadioItem
    {
        Value = Value,
        Disabled = Disabled,
        OnSelect = OnSelect,
        ChildContent = ChildContent,
        Indicator = MenuClasses.Check(),
        Attributes =
        [
            Attr("data-slot", Family + "-radio-item"),
            Class(MenuClasses.Hook(Family, "radio-item") + " " + MenuClasses.CheckItem),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>Groups related items (<c>role="group"</c>).</summary>
public abstract class BzMenuGroupBase : Component
{
    private protected abstract string Family { get; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", Family + "-group"), Splat(Attributes)],
    }.Render();
}

/// <summary>A muted caption for a section of the menu.</summary>
public abstract class BzMenuLabelBase : Component
{
    private protected abstract string Family { get; }

    public bool Inset { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuLabel
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", Family + "-label"),
            Inset ? Attr("data-inset", "") : Spread(),
            Class(MenuClasses.Hook(Family, "label") + " " + MenuClasses.Label),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A hairline between groups of items.</summary>
public abstract class BzMenuSeparatorBase : Component
{
    private protected abstract string Family { get; }

    protected sealed override Node Build() => new BaseDropdownMenuSeparator
    {
        Attributes =
        [
            Attr("data-slot", Family + "-separator"),
            Class(MenuClasses.Hook(Family, "separator") + " " + MenuClasses.Separator),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>The muted keyboard hint at the end of an item ("⌘K"). Decorative.</summary>
public abstract class BzMenuShortcutBase : Component
{
    private protected abstract string Family { get; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => Span(
        Attr("data-slot", Family + "-shortcut"),
        Primitive.Splat(Attributes, MenuClasses.Hook(Family, "shortcut") + " " + MenuClasses.Shortcut),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A nested submenu: a sub-trigger and a sub-content inside.</summary>
public abstract class BzMenuSubBase : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuSub
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>An item that opens a submenu, with a chevron towards where it appears (mirrored in RTL).</summary>
public abstract class BzMenuSubTriggerBase : Component
{
    private protected abstract string Family { get; }

    public Prop<bool> Disabled { get; set; }

    public bool Inset { get; set; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build()
    {
        var child = ChildContent;
        return new BaseDropdownMenuSubTrigger
        {
            Disabled = Disabled,
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("ms-auto size-4 rtl:rotate-180")] },
            }),
            Attributes =
            [
                Attr("data-slot", Family + "-sub-trigger"),
                Inset ? Attr("data-inset", "") : Spread(),
                Class(MenuClasses.Hook(Family, "sub-trigger") + " " + MenuClasses.SubTrigger),
                Splat(Attributes),
            ],
        }.Render();
    }
}

/// <summary>A submenu's panel, with the same look as the menu's.</summary>
public abstract class BzMenuSubContentBase : Component
{
    private protected abstract string Family { get; }

    public Slot? ChildContent { get; set; }

    protected sealed override Node Build() => new BaseDropdownMenuSubContent
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", Family + "-sub-content"),
            Class(MenuClasses.Hook(Family, "content") + " " + MenuClasses.Content),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>Styled dropdown menu root. Same state API as <see cref="BaseDropdownMenu"/>.</summary>
public sealed class BzDropdownMenu : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDropdownMenu
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>
/// Opens the menu. Usually <see cref="RenderAs"/> over your own button:
/// <c>RenderAs = new(p =&gt; new BzButton { Attributes = p.Attributes, ... })</c>.
/// </summary>
public sealed class BzDropdownMenuTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDropdownMenuTrigger
    {
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dropdown-menu-trigger"), Splat(Attributes)],
    }.Render();
}

/// <summary>
/// The menu's floating surface. It caps its height to the room left on screen and scrolls; the look
/// is the style's <c>.bz-dropdown-menu-content</c>.
/// </summary>
public sealed class BzDropdownMenuContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public bool Loop { get; set; } = true;

    public bool Inline { get; set; }

    public bool RestoreFocusOnPointerDismiss { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDropdownMenuContent
    {
        Side = Side,
        Align = Align,
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        Loop = Loop,
        Inline = Inline,
        RestoreFocusOnPointerDismiss = RestoreFocusOnPointerDismiss,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "dropdown-menu-content"),
            Class("bz-dropdown-menu-content " + MenuClasses.Content),
            Splat(Attributes),
        ],
    }.Render();
}

public sealed class BzDropdownMenuItem : BzMenuItemBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuCheckboxItem : BzMenuCheckboxItemBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuRadioGroup : BzMenuRadioGroupBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuRadioItem : BzMenuRadioItemBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuGroup : BzMenuGroupBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuLabel : BzMenuLabelBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuSeparator : BzMenuSeparatorBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuShortcut : BzMenuShortcutBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuSub : BzMenuSubBase
{
}

public sealed class BzDropdownMenuSubTrigger : BzMenuSubTriggerBase
{
    private protected override string Family => "dropdown-menu";
}

public sealed class BzDropdownMenuSubContent : BzMenuSubContentBase
{
    private protected override string Family => "dropdown-menu";
}
