// Port of Blaizio.Ui/Components/MessageScroller (BzMessageScroller, BzMessageScrollerViewport,
// BzMessageScrollerContent, BzMessageScrollerItem, BzMessageScrollerButton). The commands are
// synchronous (ScrollToEnd, ...), like BaseMessageScroller's.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled MessageScroller - a chat transcript scroller built for streaming conversations: opens at the
/// newest message, follows streamed responses while the reader is at the bottom, anchors new turns near
/// the viewport top, keeps the reader's place when history is prepended, and shows scroll buttons when
/// there is content beyond an edge. Give the root a height (a class such as <c>h-96</c>, or a flex parent).
/// </summary>
public sealed class BzMessageScroller : Component
{
    private const string BaseClasses =
        "bz-message-scroller group/message-scroller relative flex size-full min-h-0 flex-col overflow-hidden";

    private BaseMessageScroller? _base;

    public bool AutoScroll { get; set; } = true;

    public int FollowMargin { get; set; } = 48;

    public MessageScrollerEdge DefaultPosition { get; set; } = MessageScrollerEdge.End;

    public int AnchorPeek { get; set; } = 16;

    /// <summary>The viewport (with content and items) and optional scroll buttons.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>Smooth-scroll to the live end of the transcript.</summary>
    public void ScrollToEnd() => _base?.ScrollToEnd();

    /// <summary>Smooth-scroll to the top of the transcript.</summary>
    public void ScrollToStart() => _base?.ScrollToStart();

    /// <summary>Smooth-scroll the item with the given <see cref="BzMessageScrollerItem.MessageId"/> near the viewport top.</summary>
    public void ScrollToMessage(string messageId) => _base?.ScrollToMessage(messageId);

    /// <summary>Hand back what is left of the space reserved under the anchored turn.</summary>
    public void ReleaseReservedSpace() => _base?.ReleaseReservedSpace();

    protected override Node Build()
    {
        _base = new BaseMessageScroller
        {
            AutoScroll = AutoScroll,
            DefaultPosition = DefaultPosition,
            AnchorPeek = AnchorPeek,
            FollowMargin = FollowMargin,
            Attributes = [Class(BaseClasses), Splat(Attributes)],
            ChildContent = ChildContent,
        };
        return _base.Render();
    }
}

/// <summary>The scrollable element. Keyboard-focusable so arrow keys scroll the transcript; pass an aria-label.</summary>
public sealed class BzMessageScrollerViewport : Component
{
    // overflow-anchor:none - the engine preserves position on prepend itself; the browser's native
    // scroll anchoring doing it too would double-compensate.
    private const string BaseClasses =
        "bz-message-scroller-viewport size-full min-h-0 min-w-0 overflow-y-auto overscroll-contain " +
        "[overflow-anchor:none] scrollbar-thin " +
        "border border-transparent outline-none transition-[color,box-shadow] " +
        "focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/50";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "message-scroller-viewport"),
        Attr("role", "region"),
        Attr("tabindex", "0"),
        Primitive.Splat(Attributes, BaseClasses),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The transcript column. <c>role="log"</c> makes appended messages announce politely.</summary>
public sealed class BzMessageScrollerContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "message-scroller-content"),
        Attr("role", "log"),
        Primitive.Splat(Attributes, "bz-message-scroller-content flex h-max min-h-full flex-col gap-8"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// One transcript row. <see cref="MessageId"/> makes it targetable by ScrollToMessage;
/// <see cref="ScrollAnchor"/> marks a turn boundary that scrolls near the top when it arrives.
/// </summary>
public sealed class BzMessageScrollerItem : Component
{
    public string? MessageId { get; set; }

    public bool ScrollAnchor { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "message-scroller-item"),
        MessageId is null ? Spread() : Attr("data-message-id", MessageId),
        ScrollAnchor ? Attr("data-scroll-anchor", "true") : Spread(),
        Primitive.Splat(Attributes, "bz-message-scroller-item min-w-0 shrink-0 [contain-intrinsic-size:auto_10rem] [content-visibility:auto]"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// A floating round button centred over the edge it scrolls toward, hidden until there is content in its
/// direction. The engine drives <c>data-active</c> and handles the click.
/// </summary>
public sealed class BzMessageScrollerButton : Component
{
    // Logical start-1/2 + the rtl: translate pair keep the button centred in both directions; the
    // inactive state slides it off the edge it lives on.
    private const string BaseClasses =
        "bz-message-scroller-button absolute start-1/2 z-10 -translate-x-1/2 rtl:translate-x-1/2 rounded-full shadow-sm " +
        "transition-[translate,scale,opacity] duration-200 " +
        "data-[active=false]:pointer-events-none data-[active=false]:scale-95 data-[active=false]:opacity-0 " +
        "data-[active=true]:scale-100 data-[active=true]:opacity-100 " +
        "data-[direction=end]:bottom-4 data-[direction=start]:top-4 " +
        "data-[direction=end]:data-[active=false]:translate-y-1/2 " +
        "data-[direction=start]:data-[active=false]:-translate-y-1/2 " +
        "data-[direction=start]:[&_svg]:rotate-180";

    /// <summary>Edge the button scrolls toward. Defaults to <see cref="MessageScrollerEdge.End"/>.</summary>
    public MessageScrollerEdge Direction { get; set; } = MessageScrollerEdge.End;

    /// <summary>Accessible name. Defaults to "Scroll to latest" / "Scroll to top" per Direction.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>The button content. Defaults to an arrow icon (flipped for Direction Start).</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var start = Direction == MessageScrollerEdge.Start;
        return new BzButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ButtonSize.IconSm,
            Attributes =
            [
                Class(BaseClasses),
                Attr("data-slot", "message-scroller-button"),
                Attr("data-direction", start ? "start" : "end"),
                Attr("data-active", "false"),
                Attr("aria-label", AriaLabel ?? (start ? "Scroll to top" : "Scroll to latest")),
                Splat(Attributes),
            ],
            ChildContent = ChildContent ?? new Slot(() => new BzIcon { Icon = BzGlyphs.ArrowDown }),
        }.Render();
    }
}
