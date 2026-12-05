// Port of Blaizio.Base/Components/Tooltip. Left out: BlaizioOptions (app-wide defaults; here the
// defaults are 400 ms and 300 ms, overridable per provider and per tooltip). Changed: upstream asks
// ts/tooltip.ts whether the trigger matches :focus-visible before opening on focus; a script cannot
// answer synchronously here, so the trigger keeps the same rule in C# - focus opens the tooltip only
// when the last input was a key (Tab, or Escape closing an overlay), never after a pointer press or
// programmatic focus that followed one. The tab-return case (the browser restoring focus when the
// window regains it) is not detected.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseTooltipProvider"/> shares with the tooltips inside it: their default delay,
/// and the "skip delay" window - once one tooltip has opened, the next opens at once until
/// <c>SkipDelayDuration</c> ms after the last one closed.
/// </summary>
public sealed class TooltipProviderContext
{
    internal static readonly Context<TooltipProviderContext?> Context = new("BlaizioNw.TooltipProvider", null);

    private readonly int _skipDelayDuration;
    private int _openCount;
    private bool _inSkipWindow;
    private IDisposable? _skipTimer;

    public TooltipProviderContext(int delayDuration, int skipDelayDuration)
    {
        DelayDuration = delayDuration;
        _skipDelayDuration = skipDelayDuration;
    }

    /// <summary>The group's hover delay in milliseconds. A tooltip's own delay overrides it.</summary>
    public int DelayDuration { get; }

    /// <summary>A tooltip in the group is open, or one closed less than the skip duration ago.</summary>
    public bool ShouldSkipDelay => _openCount > 0 || _inSkipWindow;

    public void NotifyOpen()
    {
        _openCount++;
        _inSkipWindow = true;
        _skipTimer?.Dispose();
        _skipTimer = null;
    }

    public void NotifyClose()
    {
        if (_openCount > 0)
        {
            _openCount--;
        }

        if (_openCount > 0)
        {
            return;
        }

        _skipTimer?.Dispose();
        _skipTimer = Timers.After(_skipDelayDuration, () => _inSkipWindow = false);
    }

    internal void Dispose() => _skipTimer?.Dispose();
}

/// <summary>
/// Groups tooltips so they share a delay and the skip-delay window. Renders no box of its own, and is
/// optional: a tooltip without one always waits its own delay.
/// </summary>
public sealed class BaseTooltipProvider : Component
{
    /// <summary>Hover delay in milliseconds for the tooltips in this group.</summary>
    public int DelayDuration { get; set; } = BaseTooltip.DefaultDelay;

    /// <summary>How long after the last tooltip closes the next still opens at once.</summary>
    public int SkipDelayDuration { get; set; } = 300;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = new TooltipProviderContext(DelayDuration, SkipDelayDuration);
        Provide(TooltipProviderContext.Context, context);
        OnCleanup(context.Dispose);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>What a <see cref="BaseTooltip"/> shares with its trigger and content.</summary>
public sealed class TooltipContext
{
    internal static readonly Context<TooltipContext> Context = new("BlaizioNw.Tooltip");

    private readonly TooltipProviderContext? _provider;
    private readonly int _delay;
    private IDisposable? _pending;
    private bool _reportedOpen;

    internal TooltipContext(Controllable<bool> state, Prop<bool> disabled, int delay, TooltipProviderContext? provider, string baseId)
    {
        State = state;
        _disabled = disabled;
        _delay = delay;
        _provider = provider;
        AnchorId = baseId;
        ContentId = baseId + "-content";
    }

    public Controllable<bool> State { get; }

    /// <summary>Whether the tooltip is open (tracked).</summary>
    public bool Open => State.Value;

    /// <summary>The tooltip never opens (tracked when reactive).</summary>
    public bool Disabled => _disabled.Value;

    private readonly Prop<bool> _disabled;

    public string ContentId { get; }

    /// <summary>The value of the trigger's <c>data-bz-tooltip-anchor</c> hook.</summary>
    public string AnchorId { get; }

    public string AnchorSelector => "[data-bz-tooltip-anchor='" + AnchorId + "']";

    /// <summary>The pointer entered the trigger: opens after the delay, or at once inside the provider's skip window.</summary>
    public void OpenDelayed()
    {
        if (Disabled || State.Signal.Peek())
        {
            return;
        }

        if (_provider?.ShouldSkipDelay == true)
        {
            OpenNow();
            return;
        }

        CancelPending();
        _pending = Timers.After(_delay, OpenNow);
    }

    /// <summary>The trigger took keyboard focus: opens at once.</summary>
    public void OpenImmediate()
    {
        CancelPending();
        if (!Disabled && !State.Signal.Peek())
        {
            OpenNow();
        }
    }

    /// <summary>Leave, blur, press or Escape: closes, and cancels a pending open.</summary>
    public void Close()
    {
        CancelPending();
        State.Set(false);
        if (_reportedOpen)
        {
            _provider?.NotifyClose();
            _reportedOpen = false;
        }
    }

    private void OpenNow()
    {
        _pending = null;
        State.Set(true);
        if (!_reportedOpen)
        {
            _provider?.NotifyOpen();
            _reportedOpen = true;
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
        if (_reportedOpen)
        {
            _provider?.NotifyClose();
        }

        _reportedOpen = false;
    }

    /// <summary>The tooltip this part is inside. Throws outside a <see cref="BaseTooltip"/>.</summary>
    public static TooltipContext Current => Use(Context);
}

/// <summary>
/// A hover/focus hint. Renders no box of its own: it owns the open state (delayed while pointing,
/// immediate on keyboard focus) and shares it with <see cref="BaseTooltipTrigger"/> and
/// <see cref="BaseTooltipContent"/>. Inside a <see cref="BaseTooltipProvider"/> it shares that group's
/// delay and skip-delay window.
/// </summary>
public sealed class BaseTooltip : Component
{
    internal const int DefaultDelay = 400;

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Milliseconds the pointer must rest on the trigger. Unset: the provider's, or 400.</summary>
    public int? DelayDuration { get; set; }

    /// <summary>The tooltip never opens; one that is open closes when this turns on.</summary>
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var provider = Use(TooltipProviderContext.Context);
        var context = new TooltipContext(
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange),
            Disabled,
            DelayDuration ?? provider?.DelayDuration ?? DefaultDelay,
            provider,
            UseId("bz-tooltip"));
        Provide(TooltipContext.Context, context);
        OnCleanup(context.Dispose);
        if (Disabled.IsReactive)
        {
            _ = new Effect(() =>
            {
                if (context.Disabled && context.State.Signal.Peek())
                {
                    context.Close();
                }
            });
        }
        BzScripts.Preload(["positioning", "presence"]);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>
/// The element the tooltip describes: opens on hover (after the delay) and on keyboard focus, closes
/// on leave, blur, a press and Escape. A <c>button</c> unless <see cref="RenderAs"/> says otherwise.
/// It is described by the content while that is showing.
/// </summary>
public sealed class BaseTooltipTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tooltip = TooltipContext.Current;

        // From a press on the trigger until the pointer leaves it: the focus the press moves here, and
        // the leave/enter a pressed button's nudge fires, do not reopen the hint it just dismissed.
        var pressing = false;

        // The input modality, the C# side of :focus-visible: a key makes focus "visible", a pointer
        // press anywhere makes it not.
        var keyboard = false;
        OnDocument("keydown", e =>
        {
            if (!e.Alt && !e.Ctrl && !e.Meta)
            {
                keyboard = true;
            }
        }, NetWasm.UI.Dom.ListenerFlags.Capture);
        OnDocument("pointerdown", _ => keyboard = false, NetWasm.UI.Dom.ListenerFlags.Capture);

        Content[] attrs =
        [
            RenderAs is null ? Attr("type", "button") : Spread(),
            Attr("data-bz-tooltip-anchor", tooltip.AnchorId),
            Attr("data-state", () => Primitive.OpenState(tooltip.Open)),
            Attr("aria-describedby", () => tooltip.Open ? tooltip.ContentId : null),
            Splat(Attributes),
            On("pointerenter", _ =>
            {
                if (!pressing)
                {
                    tooltip.OpenDelayed();
                }
            }),
            On("pointerleave", _ =>
            {
                if (pressing)
                {
                    pressing = false;
                    return;
                }

                tooltip.Close();
            }),
            On("pointerdown", _ =>
            {
                pressing = true;
                tooltip.Close();
            }),
            On("focusin", _ =>
            {
                if (!pressing && keyboard)
                {
                    tooltip.OpenImmediate();
                }
            }),
            On("focusout", _ =>
            {
                pressing = false;
                tooltip.Close();
            }),
            OnKeyDown(e =>
            {
                if (e.Key == "Escape")
                {
                    tooltip.Close();
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The floating hint: <c>role="tooltip"</c>, anchored to the trigger (ts/positioning.ts), with
/// <c>data-side</c>/<c>data-align</c> following a flip. Plays its exit animation before it leaves.
/// </summary>
public sealed class BaseTooltipContent : Component
{
    public Side Side { get; set; } = Side.Top;

    public Align Align { get; set; } = Align.Center;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    /// <summary>Called after the exit animation has finished.</summary>
    public Action? OnExitComplete { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tooltip = TooltipContext.Current;
        var dir = BaseDirectionProvider.Current;
        var attributes = Attributes;
        var child = ChildContent;
        var inline = Inline;
        var options = new FloatingOptions(Side, Align, SideOffset, AlignOffset);
        var onExit = OnExitComplete;
        Content surface = When(
            () => tooltip.Open,
            () =>
            {
                var side = new Signal<string>(options.Side.ToAttribute());
                var align = new Signal<string>(options.Align.ToAttribute());
                var el = Div(
                    Attr("role", "tooltip"),
                    Id(tooltip.ContentId),
                    Attr("data-side", () => side.Value),
                    Attr("data-align", () => align.Value),
                    !inline && dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
                    // Fixed and hidden until the positioning script places it (a caller's style is joined to it).
                    Style(AnchoredSurface.HiddenUntilPlaced),
                    Splat(attributes, baseStyle: AnchoredSurface.HiddenUntilPlaced),
                    child is null ? Spread() : child);
                AnchoredSurface.Position(tooltip.AnchorSelector, el, options, (s, a) =>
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
public sealed class BaseTooltipArrow : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Span(Attr("data-bz-arrow", ""), Attr("aria-hidden", "true"), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
}
