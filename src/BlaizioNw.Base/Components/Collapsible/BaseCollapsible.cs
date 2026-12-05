// Port of Blaizio's Collapsible (BaseCollapsible, BaseCollapsibleTrigger, BaseCollapsibleContent).
// Left out: the Blazor-only RequiresInteractivity diagnostics. The panel's presence handshake is
// NetWasm.UI's AnimateExit (see CollapsePanel).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseCollapsible"/> shares with its trigger and content.</summary>
public sealed class CollapsibleContext
{
    internal static readonly Context<CollapsibleContext> Context = new("BlaizioNw.Collapsible");

    internal CollapsibleContext(Controllable<bool> state, Prop<bool> disabled, string contentId)
    {
        State = state;
        DisabledProp = disabled;
        ContentId = contentId;
    }

    public Controllable<bool> State { get; }

    private Prop<bool> DisabledProp { get; }

    /// <summary>Whether the content is expanded (tracked).</summary>
    public bool Open => State.Value;

    /// <summary>Whether toggling is blocked (tracked).</summary>
    public bool Disabled => DisabledProp.Value;

    public string ContentId { get; }

    /// <summary>A user action flips the state, unless disabled.</summary>
    public void Toggle()
    {
        if (!DisabledProp.Value)
        {
            State.Set(!State.Signal.Peek());
        }
    }

    /// <summary>The collapsible this part is inside. Throws outside a <see cref="BaseCollapsible"/>.</summary>
    public static CollapsibleContext Current => Use(Context);
}

/// <summary>
/// An expandable section: a <c>div</c> owning the open state (<c>data-state</c> open/closed),
/// shared with <see cref="BaseCollapsibleTrigger"/> and <see cref="BaseCollapsibleContent"/>.
/// </summary>
public sealed class BaseCollapsible : Component
{
    /// <summary>Controlled open state. Leave unset for uncontrolled.</summary>
    public Signal<bool>? Open { get; set; }

    /// <summary>Initial state when uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Called when the user opens or closes it.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Blocks toggling (and says so on the trigger).</summary>
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var disabled = Disabled;
        var context = new CollapsibleContext(
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange),
            disabled,
            UseId("bz-collapsible") + "-content");
        Provide(CollapsibleContext.Context, context);
        BzScripts.Preload(["collapse"]);
        return Div(
            Attr("data-state", () => Primitive.OpenState(context.Open)),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The button that flips a <see cref="BaseCollapsible"/>: a native <c>button</c> with
/// <c>aria-expanded</c>, <c>aria-controls</c> and <c>data-state</c>.
/// </summary>
public sealed class BaseCollapsibleTrigger : Component
{
    /// <summary>Render the behaviour onto your own element instead of a <c>button</c>.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var c = CollapsibleContext.Current;
        var native = RenderAs is null;
        Content[] attrs =
        [
            Attr("aria-expanded", () => Primitive.Aria(c.Open)),
            Attr("aria-controls", c.ContentId),
            Attr("data-state", () => Primitive.OpenState(c.Open)),
            native ? Attr("type", "button") : Spread(),
            native
                ? Attr("disabled", () => c.Disabled ? "" : null)
                : Attr("aria-disabled", () => c.Disabled ? "true" : null),
            Attr("data-disabled", () => c.Disabled ? "" : null),
            Splat(Attributes),
            OnClick(c.Toggle),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The expandable region of a <see cref="BaseCollapsible"/>. It plays the style's exit animation
/// (<c>data-state="closed"</c>) before it leaves; a style with no animation closes at once.
/// </summary>
public sealed class BaseCollapsibleContent : Component
{
    /// <summary>
    /// Keep the content in the page while closed, hidden (<c>hidden="until-found"</c>), instead of
    /// removing it: the components inside keep their state between openings, and find-in-page can
    /// reach the closed text (a match opens the collapsible).
    /// </summary>
    public bool KeepRendered { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var c = CollapsibleContext.Current;
        return Contents.Of([], new Slot(() => CollapsePanel.Render(
            () => c.Open,
            KeepRendered,
            [Id(c.ContentId), Splat(Attributes)],
            ChildContent,
            onBeforeMatch: () =>
            {
                if (!c.State.Signal.Peek())
                {
                    c.Toggle();
                }
            })));
    }
}
