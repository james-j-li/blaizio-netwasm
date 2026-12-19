// Port of Blaizio.Base/Components/HoverCard. Left out: BlaizioOptions (app-wide defaults; here 100 ms
// to open and 200 ms to close, overridable per card). The coordinator (one open card at a time) is
// taken from the services when registered, else one is shared by the app.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// Keeps at most one hover card open at a time: when one opens, the one lingering in its close delay
/// is dismissed at once. Controlled cards opt out (the page owns their state). Register one per app
/// (<c>services.Add(new HoverCardCoordinator())</c>) or let the cards share a default one.
/// </summary>
public sealed class HoverCardCoordinator
{
    private static readonly RenderLocal<HoverCardCoordinator> SharedLocal = new(() => new HoverCardCoordinator());

    internal static HoverCardCoordinator Shared => SharedLocal.Value;

    private HoverCardContext? _current;

    internal void Opened(HoverCardContext card)
    {
        var previous = _current;
        _current = card;
        if (previous is not null && !ReferenceEquals(previous, card))
        {
            previous.DismissFromCoordinator();
        }
    }

    internal void Closed(HoverCardContext card)
    {
        if (ReferenceEquals(_current, card))
        {
            _current = null;
        }
    }
}

/// <summary>What a <see cref="BaseHoverCard"/> shares with its trigger and content.</summary>
public sealed class HoverCardContext
{
    internal static readonly Context<HoverCardContext> Context = new("BlaizioNw.HoverCard");

    private readonly int _openDelay;
    private readonly int _closeDelay;
    private readonly HoverCardCoordinator? _coordinator;
    private IDisposable? _pending;

    internal HoverCardContext(Controllable<bool> state, int openDelay, int closeDelay, HoverCardCoordinator? coordinator, string baseId)
    {
        State = state;
        _openDelay = openDelay;
        _closeDelay = closeDelay;
        _coordinator = coordinator;
        AnchorId = baseId;
        ContentId = baseId + "-content";
    }

    public Controllable<bool> State { get; }

    /// <summary>Whether the card is open (tracked).</summary>
    public bool Open => State.Value;

    public string ContentId { get; }

    /// <summary>The value of the trigger's <c>data-bz-hover-card-anchor</c> hook.</summary>
    public string AnchorId { get; }

    public string AnchorSelector => "[data-bz-hover-card-anchor='" + AnchorId + "']";

    /// <summary>Pointer or focus on the trigger or the card: opens after the delay, and cancels a pending close.</summary>
    public void OpenDelayed()
    {
        CancelPending();
        if (!State.Signal.Peek())
        {
            _pending = Timers.After(_openDelay, () => SetOpen(true));
        }
    }

    /// <summary>Pointer or focus left: closes after the delay, long enough to cross onto the card.</summary>
    public void CloseDelayed()
    {
        CancelPending();
        if (State.Signal.Peek())
        {
            _pending = Timers.After(_closeDelay, () => SetOpen(false));
        }
    }

    /// <summary>Escape or a press outside: closes at once.</summary>
    public void Dismiss()
    {
        CancelPending();
        SetOpen(false);
    }

    internal void DismissFromCoordinator()
    {
        CancelPending();
        State.Set(false);
    }

    private void SetOpen(bool open)
    {
        _pending = null;
        if (State.Signal.Peek() == open)
        {
            return;
        }

        State.Set(open);
        if (_coordinator is null)
        {
            return;
        }

        if (open)
        {
            _coordinator.Opened(this);
        }
        else
        {
            _coordinator.Closed(this);
        }
    }

    private void CancelPending()
    {
        _pending?.Dispose();
        _pending = null;
    }

    internal void Dispose()
    {
        CancelPending();
        _coordinator?.Closed(this);
    }

    /// <summary>The hover card this part is inside. Throws outside a <see cref="BaseHoverCard"/>.</summary>
    public static HoverCardContext Current => Use(Context);
}

/// <summary>
/// A card previewing what a link points at: opens after a short hover or focus, closes after a
/// leave delay so the pointer can cross onto it. Unlike a tooltip the card is interactive; unlike a
/// popover it is hover-driven. Non-modal; Escape or a press outside dismisses it.
/// </summary>
public sealed class BaseHoverCard : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Milliseconds the pointer must rest (or focus stay) on the trigger. Defaults to 100.</summary>
    public int OpenDelay { get; set; } = 100;

    /// <summary>Milliseconds after the pointer leaves before closing. Defaults to 200.</summary>
    public int CloseDelay { get; set; } = 200;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        // Only uncontrolled (hover-driven) cards coordinate.
        var coordinator = Open is not null ? null : TryInject<HoverCardCoordinator>(out var c) ? c : HoverCardCoordinator.Shared;
        var context = new HoverCardContext(
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange),
            OpenDelay,
            CloseDelay,
            coordinator,
            UseId("bz-hover-card"));
        Provide(HoverCardContext.Context, context);
        OnCleanup(context.Dispose);
        BzScripts.Preload(["positioning", "presence", "dismissableLayer"]);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// The element the card previews: an <c>a</c> by default (give it an <c>href</c>), or your own
/// focusable element through <see cref="RenderAs"/>.
/// </summary>
public sealed class BaseHoverCardTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var card = HoverCardContext.Current;
        // While pressed, a button's nudge fires a spurious leave; it must not start the close delay.
        var pressing = false;
        Content[] attrs =
        [
            Attr("data-bz-hover-card-anchor", card.AnchorId),
            Attr("data-state", () => Primitive.OpenState(card.Open)),
            Splat(Attributes),
            On("pointerenter", _ =>
            {
                if (!pressing)
                {
                    card.OpenDelayed();
                }
            }),
            On("pointerleave", _ =>
            {
                if (pressing)
                {
                    pressing = false;
                    return;
                }

                card.CloseDelayed();
            }),
            On("pointerdown", _ => pressing = true),
            On("pointerup", _ => pressing = false),
            On("focusin", _ => card.OpenDelayed()),
            On("focusout", _ => card.CloseDelayed()),
        ];
        return Primitive.Render("a", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The floating card, anchored to the trigger. Hovering or focusing it holds it open; leaving starts
/// the close delay. Escape and a press outside dismiss it (focus never moves into it, so Escape is
/// caught by the dismissable layer at the document).
/// </summary>
public sealed class BaseHoverCardContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Center;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public bool Inline { get; set; }

    public Action? OnExitComplete { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var card = HoverCardContext.Current;
        var dir = BaseDirectionProvider.Current;
        var attributes = Attributes;
        var child = ChildContent;
        var inline = Inline;
        var options = new FloatingOptions(Side, Align, SideOffset, AlignOffset);
        var onExit = OnExitComplete;
        Content surface = When(
            () => card.Open,
            () =>
            {
                var side = new Signal<string>(options.Side.ToAttribute());
                var align = new Signal<string>(options.Align.ToAttribute());
                var el = Div(
                    Id(card.ContentId),
                    Attr("data-side", () => side.Value),
                    Attr("data-align", () => align.Value),
                    !inline && dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
                    // Fixed and hidden until the positioning script places it (a caller's style is joined to it).
                    Style(AnchoredSurface.HiddenUntilPlaced),
                    Splat(attributes, baseStyle: AnchoredSurface.HiddenUntilPlaced),
                    On("pointerenter", _ => card.OpenDelayed()),
                    On("pointerleave", _ => card.CloseDelayed()),
                    On("focusin", _ => card.OpenDelayed()),
                    On("focusout", _ => card.CloseDelayed()),
                    child is null ? Spread() : child);
                Surfaces.DismissableLayer(el, card.Dismiss, anchorSelector: card.AnchorSelector);
                AnchoredSurface.Position(card.AnchorSelector, el, options, (s, a) =>
                {
                    side.Value = s;
                    align.Value = a;
                }, onExit);
                return el;
            })
            .AnimateExit();
        return Contents.Of([], new Slot(() => inline ? surface : Portal("body", surface)));
    }
}

/// <summary>The little arrow pointing back at the trigger (the <c>data-bz-arrow</c> hook). Decorative.</summary>
public sealed class BaseHoverCardArrow : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Span(Attr("data-bz-arrow", ""), Attr("aria-hidden", "true"), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
}
