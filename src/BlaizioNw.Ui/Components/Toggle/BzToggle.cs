using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Visual style of a <see cref="BzToggle"/>.</summary>
public enum ToggleVariant
{
    /// <summary>Transparent background; tints when pressed.</summary>
    Default,

    /// <summary>Bordered, transparent background.</summary>
    Outline,
}

/// <summary>Size of a <see cref="BzToggle"/>.</summary>
public enum ToggleSize
{
    Default,
    Sm,
    Lg,
}

/// <summary>Styled toggle: the headless <see cref="BaseToggle"/>; the style sheet dresses its <c>data-state</c>.</summary>
public sealed class BzToggle : Component
{
    public Signal<bool>? Pressed { get; set; }

    public bool DefaultPressed { get; set; }

    public Action<bool>? OnPressedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public ToggleVariant Variant { get; set; } = ToggleVariant.Default;

    public ToggleSize Size { get; set; } = ToggleSize.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-toggle group/toggle inline-flex items-center justify-center whitespace-nowrap outline-none " +
        "hover:bg-muted focus-visible:ring-2 disabled:pointer-events-none disabled:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0";

    internal static string VariantClasses(ToggleVariant variant) => variant switch
    {
        ToggleVariant.Outline => "bz-toggle-variant-outline",
        _ => "bz-toggle-variant-default",
    };

    internal static string SizeClasses(ToggleSize size) => size switch
    {
        ToggleSize.Sm => "bz-toggle-size-sm",
        ToggleSize.Lg => "bz-toggle-size-lg",
        _ => "bz-toggle-size-default",
    };

    internal static string VariantName(ToggleVariant variant) => variant == ToggleVariant.Outline ? "outline" : "default";

    internal static string SizeName(ToggleSize size) => size switch
    {
        ToggleSize.Sm => "sm",
        ToggleSize.Lg => "lg",
        _ => "default",
    };

    protected override Node Build() => new BaseToggle
    {
        Pressed = Pressed,
        DefaultPressed = DefaultPressed,
        OnPressedChange = OnPressedChange,
        Disabled = Disabled,
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "toggle"), Class(Tw.Merge(BaseClasses, VariantClasses(Variant), SizeClasses(Size))), Splat(Attributes)],
    }.Render();
}
