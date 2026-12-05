using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MessageSection
{
    public const string Title = "Message";

    public static Node Build() =>
        Div(Style("max-width:32rem"),
            new BzMessageGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzMessage
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzMessageAvatar { ChildContent = new Slot(() => new BzAvatar { Size = AvatarSize.Sm, ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => "AL") }) }) },
                            new BzMessageContent
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzMessageHeader { ChildContent = new Slot(() => "Ada") },
                                    new BzBubble { Tail = BubbleTail.Bottom, ChildContent = new Slot(() => new BzBubbleContent { ChildContent = new Slot(() => "Can you look at the build?") }) },
                                }),
                            },
                        }),
                    },
                    new BzMessage
                    {
                        Align = MessageAlign.End,
                        ChildContent = new Slot(() => new BzMessageContent
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzBubble { Variant = BubbleVariant.Secondary, Tail = BubbleTail.Bottom, ChildContent = new Slot(() => new BzBubbleContent { ChildContent = new Slot(() => "On it.") }) },
                                new BzMessageFooter { ChildContent = new Slot(() => "Read 10:42") },
                            }),
                        }),
                    },
                }),
            });
}
