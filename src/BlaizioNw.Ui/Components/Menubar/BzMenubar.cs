// Port of Blaizio.Ui/Components/Menubar. The item, label, separator, shortcut and submenu parts are
// the shared BzMenu*Base classes of BzDropdownMenu.cs, named for this family.
// Left out: the OverlayLayer z-index cascade.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>The bordered horizontal bar. Put <see cref="BzMenubarMenu"/>s inside.</summary>
public sealed class BzMenubar : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public bool Loop { get; set; } = true;

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseMenubar
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Loop = Loop,
        AriaLabel = AriaLabel,
        AriaLabelledBy = AriaLabelledBy,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "menubar"),
            Class("bz-menubar flex h-9 items-center gap-1 rounded-md border bg-background p-1 shadow-xs"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>One menu of the bar: a <see cref="BzMenubarTrigger"/> and a <see cref="BzMenubarContent"/>.</summary>
public sealed class BzMenubarMenu : Component
{
    /// <summary>A stable key ("file"), the bar's value while this menu is open. Optional.</summary>
    public string? Value { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseMenubarMenu
    {
        Value = Value,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>
/// A top-level label of the bar. The keyboard highlight is <c>focus-visible</c>, so a mouse pick that
/// returns focus here leaves the bar idle.
/// </summary>
public sealed class BzMenubarTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseMenubarTrigger
    {
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "menubar-trigger"),
            Class(
                "bz-menubar-trigger flex cursor-default select-none items-center rounded-sm px-2 py-1 text-sm " +
                "font-medium outline-none hover:bg-accent hover:text-accent-foreground " +
                "focus-visible:bg-accent focus-visible:text-accent-foreground " +
                "data-[state=open]:bg-accent data-[state=open]:text-accent-foreground"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A menu's floating surface. The look is <c>.bz-menubar-content</c>.</summary>
public sealed class BzMenubarContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 8;

    public double AlignOffset { get; set; }

    /// <summary>Render inside the bar (the default; see <see cref="BaseMenubarContent.Inline"/>).</summary>
    public bool Inline { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseMenubarContent
    {
        Side = Side,
        Align = Align,
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        Inline = Inline,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "menubar-content"),
            Class("bz-menubar-content " + MenuClasses.Content),
            Splat(Attributes),
        ],
    }.Render();
}

public sealed class BzMenubarItem : BzMenuItemBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarCheckboxItem : BzMenuCheckboxItemBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarRadioGroup : BzMenuRadioGroupBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarRadioItem : BzMenuRadioItemBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarGroup : BzMenuGroupBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarLabel : BzMenuLabelBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarSeparator : BzMenuSeparatorBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarShortcut : BzMenuShortcutBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarSub : BzMenuSubBase
{
}

public sealed class BzMenubarSubTrigger : BzMenuSubTriggerBase
{
    private protected override string Family => "menubar";
}

public sealed class BzMenubarSubContent : BzMenuSubContentBase
{
    private protected override string Family => "menubar";
}
