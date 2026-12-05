using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum ItemVariant { Default, Outline, Muted }

public enum ItemSize { Default, Sm }

public enum ItemMediaVariant { Default, Icon, Image }

/// <summary>
/// A row for a piece of content: media, then title and description, then actions. For lists of
/// things (files, people, settings). With <see cref="OnClick"/> it becomes a button (role, Tab
/// stop, Enter and Space); render a whole item as a link through <see cref="RenderAs"/>.
/// </summary>
public sealed class BzItem : Component
{
    public ItemVariant Variant { get; set; } = ItemVariant.Default;

    public ItemSize Size { get; set; } = ItemSize.Default;

    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-item group/item flex flex-wrap items-center border outline-none transition-colors " +
        "[&_svg]:pointer-events-none";

    internal static string VariantClasses(ItemVariant variant) => variant switch
    {
        ItemVariant.Outline => "bz-item-variant-outline",
        ItemVariant.Muted => "bz-item-variant-muted",
        _ => "bz-item-variant-default",
    };

    internal static string SizeClasses(ItemSize size) => size switch
    {
        ItemSize.Sm => "bz-item-size-sm",
        _ => "bz-item-size-default",
    };

    protected override Node Build()
    {
        var onClick = OnClick;
        var pressable = RenderAs is null && onClick is not null;
        return SimplePart.Render("div", "item", Tw.Merge(BaseClasses, VariantClasses(Variant), SizeClasses(Size)), Attributes, ChildContent, RenderAs,
            Attr("data-variant", BzButton.Kebab(Variant)),
            Attr("data-size", BzButton.Kebab(Size)),
            pressable ? SimplePart.Pressable(onClick!) : onClick is not null ? Html.OnClick(onClick) : Spread());
    }
}

/// <summary>
/// The item's leading visual: <see cref="ItemMediaVariant.Icon"/> puts a lone icon in a muted tile,
/// <see cref="ItemMediaVariant.Image"/> crops a thumbnail.
/// </summary>
public sealed class BzItemMedia : Component
{
    public ItemMediaVariant Variant { get; set; } = ItemMediaVariant.Default;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-item-media flex shrink-0 items-center justify-center gap-2 [&_svg]:pointer-events-none " +
        "group-has-[[data-slot=item-description]]/item:translate-y-0.5 " +
        "group-has-[[data-slot=item-description]]/item:self-start";

    internal static string VariantClasses(ItemMediaVariant variant) => variant switch
    {
        ItemMediaVariant.Icon => "bz-item-media-variant-icon",
        ItemMediaVariant.Image => "bz-item-media-variant-image overflow-hidden",
        _ => "bz-item-media-variant-default",
    };

    protected override Node Build() =>
        SimplePart.Render("div", "item-media", Tw.Merge(BaseClasses, VariantClasses(Variant)), Attributes, ChildContent, null,
            Attr("data-variant", BzButton.Kebab(Variant)));
}

/// <summary>The flexible middle: title over description.</summary>
public sealed class BzItemContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-content", "bz-item-content flex flex-1 flex-col gap-1 [&+[data-slot=item-content]]:flex-none", Attributes, ChildContent);
}

/// <summary>Names the thing the row is about.</summary>
public sealed class BzItemTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-title", "bz-item-title flex w-fit items-center gap-2", Attributes, ChildContent);
}

/// <summary>Supporting copy, clamped to two lines.</summary>
public sealed class BzItemDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("p", "item-description",
            "bz-item-description line-clamp-2 text-balance " +
            "[&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-primary",
            Attributes, ChildContent);
}

/// <summary>Trailing controls: buttons, switches, menus.</summary>
public sealed class BzItemActions : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-actions", "bz-item-actions flex items-center gap-2", Attributes, ChildContent);
}

/// <summary>A full-width band above the row.</summary>
public sealed class BzItemHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-header", "bz-item-header flex basis-full items-center justify-between gap-2", Attributes, ChildContent);
}

/// <summary>A full-width band below the row.</summary>
public sealed class BzItemFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-footer", "bz-item-footer flex basis-full items-center justify-between gap-2", Attributes, ChildContent);
}

/// <summary>A list of items; put a <see cref="BzItemSeparator"/> between rows for the divided look.</summary>
public sealed class BzItemGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "item-group", "bz-item-group group/item-group flex flex-col", Attributes, ChildContent);
}

/// <summary>A horizontal divider between rows.</summary>
public sealed class BzItemSeparator : Component
{
    protected override Node Build() => new BzSeparator
    {
        Orientation = Orientation.Horizontal,
        Attributes = [Class("bz-item-separator my-0"), Attr("data-slot", "item-separator"), Splat(Attributes)],
    }.Render();
}
