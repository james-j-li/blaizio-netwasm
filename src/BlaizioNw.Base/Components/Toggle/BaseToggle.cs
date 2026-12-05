// Port of Blaizio's BaseToggle. Left out: the Blazor-only RequiresInteractivity diagnostics.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// A two-state button: a native <c>button type="button"</c> with <c>aria-pressed</c> and
/// <c>data-state</c> on/off, flipping on click unless disabled.
/// </summary>
public sealed class BaseToggle : Component
{
    /// <summary>Controlled pressed state. Leave unset for uncontrolled.</summary>
    public Signal<bool>? Pressed { get; set; }

    /// <summary>Initial pressed state when uncontrolled.</summary>
    public bool DefaultPressed { get; set; }

    /// <summary>Called when the user presses it.</summary>
    public Action<bool>? OnPressedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>Render the behaviour onto your own element instead of a <c>button</c>.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<bool>(Pressed, DefaultPressed, OnPressedChange);
        var disabled = Disabled;
        var native = RenderAs is null;
        Content[] attrs =
        [
            Attr("data-state", () => state.Value ? "on" : "off"),
            Attr("aria-pressed", () => Primitive.Aria(state.Value)),
            native ? Attr("type", "button") : Spread(),
            native
                ? Attr("disabled", () => disabled.Value ? "" : null)
                : Attr("aria-disabled", () => disabled.Value ? "true" : null),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled.Value)
                {
                    state.Set(!state.Signal.Peek());
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}
