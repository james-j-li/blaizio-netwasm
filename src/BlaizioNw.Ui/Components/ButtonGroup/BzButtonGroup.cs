using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Joins related buttons into one segmented control: inner corners square off, adjacent borders
/// collapse. Put a <see cref="BzButtonGroupSeparator"/> between segments that share a filled
/// variant and use <see cref="BzButtonGroupText"/> for a static label. For on/off state use a
/// toggle group instead.
/// </summary>
public sealed class BzButtonGroup : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-button-group flex w-fit items-stretch has-[>[data-slot=button-group]]:gap-2 " +
        "[&>*]:focus-visible:relative [&>*]:focus-visible:z-10 [&>input]:flex-1";

    internal static string OrientationClasses(Orientation orientation) => orientation switch
    {
        Orientation.Vertical =>
            "flex-col [&>*:not(:first-child)]:rounded-t-none [&>*:not(:first-child)]:-mt-px " +
            "[&>*:not(:last-child)]:rounded-b-none",
        _ =>
            "[&>*:not(:first-child)]:rounded-s-none [&>*:not(:first-child)]:-ms-px " +
            "[&>*:not(:last-child)]:rounded-e-none",
    };

    protected override Node Build() =>
        SimplePart.Render("div", "button-group", Tw.Merge(BaseClasses, OrientationClasses(Orientation)), Attributes, ChildContent, null,
            Attr("role", "group"), Attr("data-orientation", Orientation.ToAttribute()));
}

/// <summary>A thin divider between segments: vertical by default, horizontal inside a vertical group.</summary>
public sealed class BzButtonGroupSeparator : Component
{
    public Orientation Orientation { get; set; } = Orientation.Vertical;

    protected override Node Build() => new BzSeparator
    {
        Orientation = Orientation,
        Attributes =
        [
            Class("bz-button-group-separator bg-input relative !m-0 self-stretch data-vertical:h-auto"),
            Attr("data-slot", "button-group-separator"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A static text segment (a label, a unit) flush with the buttons.</summary>
public sealed class BzButtonGroupText : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "button-group-text",
            "bz-button-group-text flex items-center border " +
            "[&_svg]:pointer-events-none [&_svg:not([class*='size-'])]:size-4",
            Attributes, ChildContent, RenderAs);
}
