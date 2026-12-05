using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The look a <see cref="BzToggleGroup"/> shares with its items. A <see langword="null"/> member is
/// "not set on the group": the item uses its own.
/// </summary>
public sealed record ToggleGroupStyle(ToggleVariant? Variant, ToggleSize? Size, int Spacing)
{
    internal static readonly Context<ToggleGroupStyle?> Context = new("BlaizioNw.Ui.ToggleGroupStyle", null);
}

/// <summary>
/// Styled toggle group. <see cref="Spacing"/> sets the gap between items (the <c>--gap</c>
/// property); 0 joins them into one segmented control.
/// </summary>
public sealed class BzToggleGroup : Component
{
    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? Name { get; set; }

    /// <summary>Visual style of every item. Leave unset to style items one by one.</summary>
    public ToggleVariant? Variant { get; set; }

    /// <summary>Size of every item. Leave unset to size items one by one.</summary>
    public ToggleSize? Size { get; set; }

    /// <summary>Gap between items in spacing units; 0 joins them. Defaults to 2.</summary>
    public int Spacing { get; set; } = 2;

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Loop { get; set; } = true;

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-toggle-group group/toggle-group flex w-fit flex-row items-center gap-[--spacing(var(--gap))] " +
        "data-vertical:flex-col data-vertical:items-stretch";

    protected override Node Build()
    {
        Provide(ToggleGroupStyle.Context, new ToggleGroupStyle(Variant, Size, Spacing));
        var spacing = Spacing.ToString(CultureInfo.InvariantCulture);
        return new BaseToggleGroup
        {
            SelectionMode = SelectionMode,
            Value = Value,
            DefaultValue = DefaultValue,
            OnValueChange = OnValueChange,
            Values = Values,
            DefaultValues = DefaultValues,
            OnValuesChange = OnValuesChange,
            Disabled = Disabled,
            Name = Name,
            Orientation = Orientation,
            Loop = Loop,
            ChildContent = ChildContent,
            Attributes =
            [
                Attr("data-slot", "toggle-group"),
                Attr("data-spacing", spacing),
                Style("--gap: " + spacing),
                Variant is { } v ? Attr("data-variant", BzToggle.VariantName(v)) : Spread(),
                Size is { } s ? Attr("data-size", BzToggle.SizeName(s)) : Spread(),
                Class(BaseClasses),
                Splat(Attributes),
            ],
        }.Render();
    }
}

/// <summary>A toggle dressed for a group: the group's variant and size win over the item's own.</summary>
public sealed class BzToggleGroupItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public ToggleVariant? Variant { get; set; }

    public ToggleSize? Size { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    // Adjacent outline borders collapse by overlap (-ms-px/-mt-px), not by removing a side, so the
    // focused item (lifted by z-10) shows its ring on all four sides.
    private const string ItemClasses =
        "bz-toggle-group-item shrink-0 focus:z-10 focus-visible:z-10 " +
        "group-data-horizontal/toggle-group:data-[spacing=0]:data-[variant=outline]:-ms-px " +
        "group-data-vertical/toggle-group:data-[spacing=0]:data-[variant=outline]:-mt-px " +
        "group-data-horizontal/toggle-group:data-[spacing=0]:data-[variant=outline]:first:ms-0 " +
        "group-data-vertical/toggle-group:data-[spacing=0]:data-[variant=outline]:first:mt-0";

    protected override Node Build()
    {
        var style = Use(ToggleGroupStyle.Context);
        var variant = style?.Variant ?? Variant ?? ToggleVariant.Default;
        var size = style?.Size ?? Size ?? ToggleSize.Default;
        return new BaseToggleGroupItem
        {
            Value = Value,
            Disabled = Disabled,
            RenderAs = RenderAs,
            ChildContent = ChildContent,
            Attributes =
            [
                Attr("data-slot", "toggle-group-item"),
                Attr("data-variant", BzToggle.VariantName(variant)),
                Attr("data-size", BzToggle.SizeName(size)),
                Attr("data-spacing", (style?.Spacing ?? 2).ToString(CultureInfo.InvariantCulture)),
                Class(Tw.Merge(ItemClasses, BzToggle.BaseClasses, BzToggle.VariantClasses(variant), BzToggle.SizeClasses(size))),
                Splat(Attributes),
            ],
        }.Render();
    }
}
