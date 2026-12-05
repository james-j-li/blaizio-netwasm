using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class BubbleSection
{
    public const string Title = "Bubble";

    public static Node Build() =>
        Div(Style("max-width:28rem"),
            new BzBubbleGroup
            {
                Connected = true,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzBubble { ChildContent = new Slot(() => new BzBubbleContent { ChildContent = new Slot(() => "Hey, did the deploy go out?") }) },
                    new BzBubble { Tail = BubbleTail.Bottom, ChildContent = new Slot(() => new BzBubbleContent { ChildContent = new Slot(() => "The dashboard still shows the old build.") }) },
                    new BzBubble
                    {
                        Align = BubbleAlign.End,
                        Variant = BubbleVariant.Secondary,
                        Tail = BubbleTail.Bottom,
                        TailShape = BubbleTailShape.Curved,
                        Attributes = [Style("margin-bottom:1rem")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzBubbleContent { ChildContent = new Slot(() => "It is rolling out now, give it five minutes.") },
                            new BzBubbleReactions
                            {
                                Align = BubbleAlign.Start,
                                Attributes = [Attr("role", "img"), Attr("aria-label", "1 reaction: thumbs up")],
                                ChildContent = new Slot(() => Span("\U0001F44D")),
                            },
                        }),
                    },
                    new BzBubble { Variant = BubbleVariant.Muted, ChildContent = new Slot(() => new BzBubbleContent { ChildContent = new Slot(() => "Muted bubble") }) },
                }),
            });
}
