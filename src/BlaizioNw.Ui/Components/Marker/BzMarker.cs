using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum MarkerVariant { Default, Border, Separator }

/// <summary>
/// A quiet inline row between conversation turns: a status update ("Explored 4 files"), a system
/// note, a labelled separator. Give an in-progress marker <c>role="status"</c>. With
/// <see cref="OnClick"/> it becomes a button (role, Tab stop, Enter and Space); or render your own
/// element through <see cref="RenderAs"/>.
/// </summary>
public sealed class BzMarker : Component
{
    public MarkerVariant Variant { get; set; } = MarkerVariant.Default;

    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal static string VariantClasses(MarkerVariant variant) => variant switch
    {
        MarkerVariant.Border => "bz-marker-variant-border",
        MarkerVariant.Separator => "bz-marker-variant-separator",
        _ => "bz-marker-variant-default",
    };

    protected override Node Build()
    {
        var onClick = OnClick;
        var pressable = RenderAs is null && onClick is not null;
        return SimplePart.Render("div", "marker", Tw.Merge("bz-marker group/marker relative flex min-h-4 w-full items-center gap-2 text-start", VariantClasses(Variant)),
            Attributes, ChildContent, RenderAs,
            Attr("data-variant", BzButton.Kebab(Variant)),
            pressable ? SimplePart.Pressable(onClick!) : onClick is not null ? Html.OnClick(onClick) : Spread());
    }
}

/// <summary>The marker's text; in the separator variant it centres between the lines.</summary>
public sealed class BzMarkerContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("span", "marker-content",
            "bz-marker-content min-w-0 break-words " +
            "group-data-[variant=separator]/marker:flex-none group-data-[variant=separator]/marker:text-center",
            Attributes, ChildContent);
}

/// <summary>The marker's decorative icon, hidden from assistive technology.</summary>
public sealed class BzMarkerIcon : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("span", "marker-icon",
            "bz-marker-icon flex size-4 shrink-0 items-center justify-center " +
            "[&_svg:not([class*='size-'])]:size-4",
            Attributes, ChildContent, null, Attr("aria-hidden", "true"));
}
