using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MessageScrollerSection
{
    public const string Title = "Message scroller";

    private sealed record Message(string Id, bool Mine, string Text);

    private static Message Make(int i) => new("m" + i, i % 2 == 0, i % 2 == 0
        ? "Question " + i + ": how does the scroller keep my place?"
        : "Answer " + i + ": it follows the live edge while you are at the bottom, and stops following as soon as you scroll up to read.");

    public static Node Build()
    {
        var messages = new Signal<IReadOnlyList<Message>>(Enumerable.Range(10, 20).Select(Make).ToArray());
        var next = 30;
        var earliest = 10;

        Node Bubble(Message m) => new BzMessageScrollerItem
        {
            MessageId = m.Id,
            ScrollAnchor = m.Mine,
            ChildContent = new Slot(() => Div(
                Style(m.Mine
                    ? "margin-inline-start:auto;max-width:75%;padding:.5rem .75rem;border-radius:.75rem;background:var(--primary);color:var(--primary-foreground);font-size:.875rem"
                    : "max-width:85%;font-size:.875rem;line-height:1.5"),
                m.Text)),
        }.Render();

        return Div(Style("display:flex;flex-direction:column;gap:.75rem;width:28rem;max-width:100%"),
            Div(Style("height:18rem;border:1px solid var(--border);border-radius:.75rem"),
                new BzMessageScroller
                {
                    Attributes = [Id("message-scroller")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzMessageScrollerViewport
                        {
                            Attributes = [Attr("aria-label", "Messages")],
                            ChildContent = new Slot(() => new BzMessageScrollerContent
                            {
                                Attributes = [Style("padding:1rem")],
                                ChildContent = new Slot(() => Each(() => messages.Value, m => m.Id, Bubble)),
                            }),
                        },
                        new BzMessageScrollerButton { Direction = MessageScrollerEdge.Start },
                        new BzMessageScrollerButton(),
                    }),
                }),
            Div(Style("display:flex;gap:.5rem"),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("message-send")],
                    OnClick = () =>
                    {
                        var turn = next;
                        next += 2;
                        messages.Value = messages.Peek().Concat([Make(turn), Make(turn + 1)]).ToArray();
                    },
                    ChildContent = new Slot(() => "Send a message"),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("message-earlier")],
                    OnClick = () =>
                    {
                        earliest -= 2;
                        messages.Value = new[] { Make(earliest), Make(earliest + 1) }.Concat(messages.Peek()).ToArray();
                    },
                    ChildContent = new Slot(() => "Load earlier"),
                }));
    }
}
