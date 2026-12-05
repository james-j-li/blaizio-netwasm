// Port of Blaizio.Base/Components/MessageScroller (BaseMessageScroller, MessageScrollerEdge). The
// commands are synchronous here (the bridge queues them until the engine exists).
// Left out: JSDisconnectedException handling (no circuit).
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>An edge of a message-scroller transcript.</summary>
public enum MessageScrollerEdge
{
    /// <summary>The live end of the transcript - the newest message (the default).</summary>
    End,

    /// <summary>The top of the transcript - the oldest loaded message.</summary>
    Start,
}

/// <summary>
/// Headless MessageScroller root: a positioning context (<c>data-slot="message-scroller"</c>) that, once
/// mounted, wires the transcript-scroller engine (ts/messageScroller.ts) onto its subtree. The engine
/// opens at <see cref="DefaultPosition"/>, follows streamed content while the reader is at the bottom,
/// anchors appended turns marked <c>data-scroll-anchor</c>, preserves the reader's position when history
/// is prepended, and drives the scroll buttons - all pure DOM. The parts are found by their data-slot hooks.
/// </summary>
public sealed class BaseMessageScroller : Component
{
    private IBzScriptHandle? _engine;

    /// <summary>Follow the live edge while the reader is within <see cref="FollowMargin"/> of it. Defaults to true.</summary>
    public bool AutoScroll { get; set; } = true;

    /// <summary>Pixels above the end of content that still count as "at the end". Defaults to 48.</summary>
    public int FollowMargin { get; set; } = 48;

    /// <summary>Edge the transcript opens at. Defaults to <see cref="MessageScrollerEdge.End"/>.</summary>
    public MessageScrollerEdge DefaultPosition { get; set; } = MessageScrollerEdge.End;

    /// <summary>Pixels of the previous turn kept visible above an anchored one. Defaults to 16.</summary>
    public int AnchorPeek { get; set; } = 16;

    /// <summary>The viewport, content, items and buttons (supplied by the styled layer).</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>Smooth-scroll to the live end of the transcript.</summary>
    public void ScrollToEnd() => _engine?.Invoke("scrollToEnd");

    /// <summary>Smooth-scroll to the top of the transcript.</summary>
    public void ScrollToStart() => _engine?.Invoke("scrollToStart");

    /// <summary>Smooth-scroll the item with the given <c>data-message-id</c> near the viewport top.</summary>
    public void ScrollToMessage(string messageId) => _engine?.Invoke("scrollToMessage", new BzArgs().String(messageId));

    /// <summary>Hand back what is left of the space reserved under the anchored turn - call it when a reply ends short of the bottom.</summary>
    public void ReleaseReservedSpace() => _engine?.Invoke("releaseReservedSpace");

    protected override Node Build()
    {
        var root = Div(
            Attr("data-slot", "message-scroller"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        var scripts = BzScripts.Current;
        OnMount(() => _engine = scripts.Create("messageScroller", "createMessageScroller", new BzArgs()
            .Element(root)
            .Object(o => o
                .Name("autoScroll").Bool(AutoScroll)
                .Name("defaultPosition").String(DefaultPosition == MessageScrollerEdge.Start ? "start" : "end")
                .Name("anchorPeek").Number(AnchorPeek)
                .Name("followMargin").Number(FollowMargin))));
        OnCleanup(() =>
        {
            _engine?.Dispose();
            _engine = null;
        });
        return root;
    }
}
