using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum BubbleVariant { Default, Secondary, Muted, Tinted, Outline, Ghost, Destructive }

public enum BubbleAlign { Start, End }

public enum BubbleTail { None, Bottom, Top }

public enum BubbleTailShape { Triangle, Curved }

public enum BubbleReactionAnchor { Bottom, Top }

/// <summary>
/// The framed surface of one conversational message. Wraps a <see cref="BzBubbleContent"/> (and
/// optionally <see cref="BzBubbleReactions"/>), coloured by <see cref="Variant"/>, on the sender's
/// side by <see cref="Align"/>. <see cref="Tail"/> adds a pointer on an outer corner. Stack
/// consecutive bubbles in a <see cref="BzBubbleGroup"/>.
/// </summary>
public sealed class BzBubble : Component
{
    public BubbleVariant Variant { get; set; } = BubbleVariant.Default;

    public BubbleAlign Align { get; set; } = BubbleAlign.Start;

    public BubbleTail Tail { get; set; } = BubbleTail.None;

    public BubbleTailShape TailShape { get; set; } = BubbleTailShape.Triangle;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-bubble group/bubble relative flex w-fit max-w-[80%] min-w-0 flex-col gap-1 " +
        "data-[align=end]:self-end group-data-[align=end]/message:self-end data-[variant=ghost]:max-w-full";

    // Both shapes are the bubble's ::after, drawn once for the top-start corner in LTR and flipped
    // for the other corners and for rtl.
    internal const string TriangleTail =
        "after:absolute after:size-3 after:[clip-path:polygon(0_0,100%_0,100%_100%)]";

    internal const string CurvedTail =
        "after:absolute after:h-3 after:w-2 after:[clip-path:path('M.61_2.75L8_12V0H2.07C.05_0_-.6_1.24_.61_2.75Z')]";

    internal static string TailClasses(BubbleTail tail, BubbleTailShape shape, BubbleAlign align)
    {
        if (tail == BubbleTail.None)
        {
            return "";
        }

        var curved = shape == BubbleTailShape.Curved;
        return Tw.Merge(
            curved ? CurvedTail : TriangleTail,
            tail == BubbleTail.Top ? "after:top-0" : "after:bottom-0 after:-scale-y-100",
            (align == BubbleAlign.End, curved) switch
            {
                (true, true) => "after:-end-2 after:-scale-x-100 rtl:after:scale-x-100",
                (true, false) => "after:-end-1.5 after:-scale-x-100 rtl:after:scale-x-100",
                (false, true) => "after:-start-2 rtl:after:-scale-x-100",
                (false, false) => "after:-start-1.5 rtl:after:-scale-x-100",
            });
    }

    protected override Node Build()
    {
        var hasTail = Tail != BubbleTail.None;
        return SimplePart.Render("div", "bubble", Tw.Merge(BaseClasses, TailClasses(Tail, TailShape, Align)), Attributes, ChildContent, null,
            Attr("data-variant", BzButton.Kebab(Variant)),
            Attr("data-align", BzButton.Kebab(Align)),
            hasTail ? Attr("data-tail", BzButton.Kebab(Tail)) : Spread(),
            hasTail ? Attr("data-tail-shape", BzButton.Kebab(TailShape)) : Spread());
    }
}

/// <summary>
/// The bubble's surface (padding, radius, fill). A <c>div</c>; render your own button or link with
/// <see cref="RenderAs"/> to make it interactive.
/// </summary>
public sealed class BzBubbleContent : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-bubble-content relative w-fit min-w-0 max-w-full overflow-hidden border break-words " +
        "group-data-[align=end]/bubble:self-end [button]:text-start " +
        "group-data-[tail=bottom]/bubble:group-data-[align=start]/bubble:rounded-es-none " +
        "group-data-[tail=bottom]/bubble:group-data-[align=end]/bubble:rounded-ee-none " +
        "group-data-[tail=top]/bubble:group-data-[align=start]/bubble:rounded-ss-none " +
        "group-data-[tail=top]/bubble:group-data-[align=end]/bubble:rounded-se-none";

    protected override Node Build() =>
        SimplePart.Render("div", "bubble-content", BaseClasses, Attributes, ChildContent, RenderAs);
}

/// <summary>
/// A vertical run of bubbles. <see cref="Connected"/> tightens consecutive same-side bubbles and
/// squares the corners between them, so a sender's run reads as one block.
/// </summary>
public sealed class BzBubbleGroup : Component
{
    public bool Connected { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string ConnectedClasses =
        "gap-0.5 " +
        "[&>[data-slot=bubble][data-align=start]:has(+[data-slot=bubble][data-align=start])>[data-slot=bubble-content]]:rounded-es-sm " +
        "[&>[data-slot=bubble][data-align=start]+[data-slot=bubble][data-align=start]>[data-slot=bubble-content]]:rounded-ss-sm " +
        "[&>[data-slot=bubble][data-align=end]:has(+[data-slot=bubble][data-align=end])>[data-slot=bubble-content]]:rounded-ee-sm " +
        "[&>[data-slot=bubble][data-align=end]+[data-slot=bubble][data-align=end]>[data-slot=bubble-content]]:rounded-se-sm";

    protected override Node Build() =>
        SimplePart.Render("div", "bubble-group", Tw.Merge("bz-bubble-group flex min-w-0 flex-col gap-2", Connected ? ConnectedClasses : null), Attributes, ChildContent, null,
            Connected ? Attr("data-connected", "true") : Spread());
}

/// <summary>
/// A pill of emoji reactions overlapping the bubble's edge. Give it <c>role="img"</c> and an
/// <c>aria-label</c> so the reactions are announced once, not emoji by emoji.
/// </summary>
public sealed class BzBubbleReactions : Component
{
    public BubbleReactionAnchor Side { get; set; } = BubbleReactionAnchor.Bottom;

    public BubbleAlign Align { get; set; } = BubbleAlign.End;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-bubble-reactions absolute z-10 flex w-fit shrink-0 items-center justify-center gap-1 " +
        "data-[side=bottom]:bottom-0 data-[side=bottom]:translate-y-3/4 " +
        "data-[side=top]:top-0 data-[side=top]:-translate-y-3/4 " +
        "data-[align=start]:start-3 data-[align=end]:end-3";

    protected override Node Build() =>
        SimplePart.Render("div", "bubble-reactions", BaseClasses, Attributes, ChildContent, null,
            Attr("data-side", BzButton.Kebab(Side)),
            Attr("data-align", BzButton.Kebab(Align)));
}
