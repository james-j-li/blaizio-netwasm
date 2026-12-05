// Port of Blaizio.Ui/Components/ContextMenu. The item, label, separator, shortcut and submenu parts are
// the shared BzMenu*Base classes of BzDropdownMenu.cs, named for this family.
// Left out: the OverlayLayer z-index cascade.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled context menu root: renders only the invisible point marker. Non-modal.</summary>
public sealed class BzContextMenu : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseContextMenu
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>
/// The region you right-click. Style it (or its child) as the area should look; <c>select-none</c>
/// stops the selection a right-click drag would start.
/// </summary>
public sealed class BzContextMenuTrigger : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseContextMenuTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "context-menu-trigger"), Class("select-none"), Splat(Attributes)],
    }.Render();
}

/// <summary>The menu's floating surface, opening at the cursor. The look is <c>.bz-context-menu-content</c>.</summary>
public sealed class BzContextMenuContent : Component
{
    /// <summary>Gap in pixels between the click point and the content. Defaults to 0.</summary>
    public double SideOffset { get; set; }

    public bool Loop { get; set; } = true;

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseContextMenuContent
    {
        SideOffset = SideOffset,
        Loop = Loop,
        Inline = Inline,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "context-menu-content"),
            Class("bz-context-menu-content " + MenuClasses.Content),
            Splat(Attributes),
        ],
    }.Render();
}

public sealed class BzContextMenuItem : BzMenuItemBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuCheckboxItem : BzMenuCheckboxItemBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuRadioGroup : BzMenuRadioGroupBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuRadioItem : BzMenuRadioItemBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuGroup : BzMenuGroupBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuLabel : BzMenuLabelBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuSeparator : BzMenuSeparatorBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuShortcut : BzMenuShortcutBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuSub : BzMenuSubBase
{
}

public sealed class BzContextMenuSubTrigger : BzMenuSubTriggerBase
{
    private protected override string Family => "context-menu";
}

public sealed class BzContextMenuSubContent : BzMenuSubContentBase
{
    private protected override string Family => "context-menu";
}
