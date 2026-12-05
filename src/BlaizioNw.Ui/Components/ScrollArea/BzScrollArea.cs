// Port of Blaizio.Ui's BzScrollArea and ScrollAreaOrientation. Left out: nothing.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Which scrollbars a <see cref="BzScrollArea"/> renders.</summary>
public enum ScrollAreaOrientation
{
    /// <summary>A vertical scrollbar only (the default).</summary>
    Vertical,

    Horizontal,

    /// <summary>Both scrollbars, with a corner where they meet.</summary>
    Both,
}

/// <summary>
/// A viewport with custom overlay scrollbars (the native bar is hidden). Size the root with a class
/// (e.g. <c>h-72 w-48</c>); <see cref="Orientation"/> picks the scrollbars, <see cref="Behavior"/>
/// when they show.
/// </summary>
public sealed class BzScrollArea : Component
{
    public ScrollAreaOrientation Orientation { get; set; } = ScrollAreaOrientation.Vertical;

    public ScrollAreaType Behavior { get; set; } = ScrollAreaType.Auto;

    /// <summary>Extra classes for the inner scrolling viewport.</summary>
    public string? ViewportClass { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var showVertical = Orientation is ScrollAreaOrientation.Vertical or ScrollAreaOrientation.Both;
        var showHorizontal = Orientation is ScrollAreaOrientation.Horizontal or ScrollAreaOrientation.Both;
        var viewportClasses = Tw.Merge(
            Orientation switch
            {
                ScrollAreaOrientation.Horizontal => "bz-scroll-area-viewport size-full rounded-[inherit] border border-transparent scrollbar-none outline-none transition-[color,box-shadow] focus-visible:ring-ring/50 focus-visible:border-ring focus-visible:ring-2 overflow-x-auto overflow-y-hidden",
                ScrollAreaOrientation.Both => "bz-scroll-area-viewport size-full rounded-[inherit] border border-transparent scrollbar-none outline-none transition-[color,box-shadow] focus-visible:ring-ring/50 focus-visible:border-ring focus-visible:ring-2 overflow-auto",
                _ => "bz-scroll-area-viewport size-full rounded-[inherit] border border-transparent scrollbar-none outline-none transition-[color,box-shadow] focus-visible:ring-ring/50 focus-visible:border-ring focus-visible:ring-2 overflow-y-auto overflow-x-hidden",
            },
            ViewportClass);
        var child = ChildContent;

        Content[] Body() =>
        [
            Div(
                Attr("data-slot", "scroll-area-viewport"),
                Class(viewportClasses),
                Attr("tabindex", "0"),
                // One measurable wrapper the engine observes: display:table + min-width keeps text
                // wrapping vertically while letting wide content grow for horizontal scrolling.
                Div(Attr("data-scroll-area-content", ""), Style("display:table;min-width:100%"), child is null ? Spread() : child)),
            // Logical insets: the vertical bar flips to the left under RTL, the corner follows.
            showVertical
                ? Div(
                    Attr("data-slot", "scroll-area-scrollbar"),
                    Attr("data-orientation", "vertical"),
                    Attr("data-state", "hidden"),
                    Class(showHorizontal
                        ? "bz-scroll-area-scrollbar absolute top-0 end-0 z-20 bottom-2.5"
                        : "bz-scroll-area-scrollbar absolute top-0 end-0 z-20 bottom-0"),
                    Div(Attr("data-slot", "scroll-area-thumb"), Class("bz-scroll-area-thumb")))
                : Spread(),
            showHorizontal
                ? Div(
                    Attr("data-slot", "scroll-area-scrollbar"),
                    Attr("data-orientation", "horizontal"),
                    Attr("data-state", "hidden"),
                    Class(showVertical
                        ? "bz-scroll-area-scrollbar absolute bottom-0 start-0 z-20 end-2.5"
                        : "bz-scroll-area-scrollbar absolute bottom-0 start-0 z-20 end-0"),
                    Div(Attr("data-slot", "scroll-area-thumb"), Class("bz-scroll-area-thumb")))
                : Spread(),
            showVertical && showHorizontal
                ? Div(Attr("data-slot", "scroll-area-corner"), Class("bg-border/30 absolute bottom-0 end-0 z-20 size-2.5"))
                : Spread(),
        ];

        return new BaseScrollArea
        {
            Behavior = Behavior,
            Attributes = [Class("bz-scroll-area relative overflow-hidden"), Splat(Attributes)],
            ChildContent = new Slot(Body),
        }.Render();
    }
}
