using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class MessageScrollerTests
{
    [Fact]
    public void The_parts_carry_the_hooks_the_engine_finds_them_by()
    {
        var scripts = new FakeScripts();
        var scroller = new BzMessageScroller
        {
            DefaultPosition = MessageScrollerEdge.Start,
            ChildContent = new Slot(() => new Content[]
            {
                new BzMessageScrollerViewport
                {
                    Attributes = [Html.Attr("aria-label", "Messages")],
                    ChildContent = new Slot(() => new BzMessageScrollerContent
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzMessageScrollerItem { MessageId = "m1", ScrollAnchor = true, ChildContent = new Slot(() => "Hi") },
                            new BzMessageScrollerItem { MessageId = "m2", ChildContent = new Slot(() => "Hello") },
                        }),
                    }),
                },
                new BzMessageScrollerButton(),
                new BzMessageScrollerButton { Direction = MessageScrollerEdge.Start },
            }),
        };
        using var r = TestRenderer.Render(scroller, new Services().Add<IBzScripts>(scripts));

        Assert.Contains("bz-message-scroller", r.Find("[data-slot=message-scroller]").GetAttribute("class"));
        var viewport = r.Find("[data-slot=message-scroller-viewport]");
        Assert.Equal("region", viewport.GetAttribute("role"));
        Assert.Equal("0", viewport.GetAttribute("tabindex"));
        Assert.Equal("Messages", viewport.GetAttribute("aria-label"));
        Assert.Equal("log", r.Find("[data-slot=message-scroller-content]").GetAttribute("role"));
        var items = r.FindAll("[data-slot=message-scroller-item]");
        Assert.Equal(["m1", "m2"], items.Select(i => i.GetAttribute("data-message-id")));
        Assert.Equal("true", items[0].GetAttribute("data-scroll-anchor"));
        Assert.Null(items[1].GetAttribute("data-scroll-anchor"));
        var buttons = r.FindAll("button[data-slot=message-scroller-button]");
        Assert.Equal(["end", "start"], buttons.Select(b => b.GetAttribute("data-direction")));
        Assert.Equal(["Scroll to latest", "Scroll to top"], buttons.Select(b => b.GetAttribute("aria-label")));
        Assert.All(buttons, b => Assert.Equal("false", b.GetAttribute("data-active")));

        var engine = scripts.Find("messageScroller.createMessageScroller");
        scroller.ScrollToMessage("m2");
        scroller.ScrollToEnd();
        Assert.Equal(["scrollToMessage", "scrollToEnd"], engine.Invoked);
    }
}
