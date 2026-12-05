// Port of Blaizio's Checkbox (BaseCheckbox, BaseCheckboxIndicator). Left out: the Blazor-only
// RequiresInteractivity diagnostics. As upstream, Enter is not suppressed (a native button activates
// on Enter as well as Space).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseCheckbox"/> shares with its indicator.</summary>
public sealed class CheckboxContext
{
    internal static readonly Context<CheckboxContext> Context = new("BlaizioNw.Checkbox");

    private readonly Func<CheckedState> _state;
    private readonly Func<bool> _disabled;

    internal CheckboxContext(Func<CheckedState> state, Func<bool> disabled)
    {
        _state = state;
        _disabled = disabled;
    }

    /// <summary>The tri-state value (tracked).</summary>
    public CheckedState State => _state();

    /// <summary>Whether the checkbox is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    public static CheckboxContext Current => Use(Context);
}

/// <summary>
/// A tri-state checkbox: a native <c>button role="checkbox"</c> with <c>aria-checked</c>
/// true/false/mixed and <c>data-state</c> checked/unchecked/indeterminate. A click resolves
/// indeterminate to checked, otherwise it flips.
/// </summary>
public sealed class BaseCheckbox : Component
{
    /// <summary>Controlled state. Leave unset for uncontrolled.</summary>
    public Signal<CheckedState>? Checked { get; set; }

    public CheckedState DefaultChecked { get; set; } = CheckedState.Unchecked;

    /// <summary>Called when the user changes it.</summary>
    public Action<CheckedState>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The form field name: a hidden input posts <c>true</c> while checked.</summary>
    public string? Name { get; set; }

    /// <summary>Inner content: a <see cref="BaseCheckboxIndicator"/>, or nothing when <see cref="Indicator"/> is set.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>The mark, rendered by this checkbox after <see cref="ChildContent"/> with its context.</summary>
    public Slot<CheckboxContext>? Indicator { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build()
    {
        var state = new Controllable<CheckedState>(Checked, DefaultChecked, OnCheckedChange);
        var disabled = Disabled;
        var context = new CheckboxContext(() => state.Value, () => disabled.Value);
        Provide(CheckboxContext.Context, context);
        var native = RenderAs is null;
        Content[] attrs =
        [
            Attr("role", "checkbox"),
            Attr("aria-checked", () => state.Value switch
            {
                CheckedState.Indeterminate => "mixed",
                CheckedState.Checked => "true",
                _ => "false",
            }),
            Attr("data-state", () => state.Value.ToAttribute()),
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
                    state.Set(state.Signal.Peek() == CheckedState.Checked ? CheckedState.Unchecked : CheckedState.Checked);
                }
            }),
        ];
        var (child, indicator) = (ChildContent, Indicator);
        Content content = new Slot(() => new Content[]
        {
            child is null ? Spread() : child,
            indicator is null ? Spread() : indicator.With(context),
        });
        var box = Primitive.Render("button", attrs, content, RenderAs);
        return Name is null
            ? box
            : Contents.Of([], new Slot(() => new Content[]
            {
                box,
                HiddenInputs.Render(Name, () => state.Value == CheckedState.Checked ? "true" : null, () => disabled.Value),
            }));
    }
}

/// <summary>
/// The tick or dash inside a <see cref="BaseCheckbox"/>: a <c>span</c> present only while checked or
/// indeterminate, mirroring the state. Pointer events pass through to the checkbox.
/// </summary>
public sealed class BaseCheckboxIndicator : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var checkbox = CheckboxContext.Current;
        var (attributes, child) = (Attributes, ChildContent);
        return Contents.Of([], new Slot(() => When(
            () => checkbox.State is CheckedState.Checked or CheckedState.Indeterminate,
            () => Span(
                Attr("data-state", () => checkbox.State.ToAttribute()),
                Style("pointer-events:none"),
                Attr("data-disabled", () => checkbox.Disabled ? "" : null),
                Splat(attributes),
                child is null ? Spread() : child))));
    }
}
