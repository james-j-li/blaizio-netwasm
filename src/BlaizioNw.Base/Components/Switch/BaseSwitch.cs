// Port of Blaizio's Switch (BaseSwitch, BaseSwitchThumb). Left out: the Blazor-only
// RequiresInteractivity diagnostics.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseSwitch"/> shares with its thumb.</summary>
public sealed class SwitchContext
{
    internal static readonly Context<SwitchContext> Context = new("BlaizioNw.Switch");

    private readonly Func<bool> _checked;
    private readonly Func<bool> _disabled;

    internal SwitchContext(Func<bool> isChecked, Func<bool> disabled)
    {
        _checked = isChecked;
        _disabled = disabled;
    }

    /// <summary>Whether the switch is on (tracked).</summary>
    public bool Checked => _checked();

    /// <summary>Whether the switch is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    public static SwitchContext Current => Use(Context);
}

/// <summary>
/// An on/off switch: a native <c>button role="switch"</c> with <c>aria-checked</c> and
/// <c>data-state</c> checked/unchecked, flipping on click unless disabled.
/// </summary>
public sealed class BaseSwitch : Component
{
    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The form field name: a hidden input posts <c>true</c> while on.</summary>
    public string? Name { get; set; }

    /// <summary>Accessible name, when the switch stands alone.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Id of the element that names the switch.</summary>
    public string? AriaLabelledBy { get; set; }

    /// <summary>Inner content (track icons), before the <see cref="Thumb"/>; or a <see cref="BaseSwitchThumb"/>.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>The knob, rendered by this switch after <see cref="ChildContent"/> with its context.</summary>
    public Slot<SwitchContext>? Thumb { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<bool>(Checked, DefaultChecked, OnCheckedChange);
        var disabled = Disabled;
        var context = new SwitchContext(() => state.Value, () => disabled.Value);
        Provide(SwitchContext.Context, context);
        var native = RenderAs is null;
        Content[] attrs =
        [
            Attr("role", "switch"),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            Attr("aria-checked", () => Primitive.Aria(state.Value)),
            Attr("data-state", () => state.Value ? "checked" : "unchecked"),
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
        var (child, thumb) = (ChildContent, Thumb);
        Content content = new Slot(() => new Content[]
        {
            child is null ? Spread() : child,
            thumb is null ? Spread() : thumb.With(context),
        });
        var track = Primitive.Render("button", attrs, content, RenderAs);
        return Name is null
            ? track
            : Contents.Of([], new Slot(() => new Content[]
            {
                track,
                HiddenInputs.Render(Name, () => state.Value ? "true" : null, () => disabled.Value),
            }));
    }
}

/// <summary>The knob inside a <see cref="BaseSwitch"/>: a <c>span</c> mirroring its <c>data-state</c>.</summary>
public sealed class BaseSwitchThumb : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var s = SwitchContext.Current;
        return Span(
            Attr("data-state", () => s.Checked ? "checked" : "unchecked"),
            Attr("data-disabled", () => s.Disabled ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}
