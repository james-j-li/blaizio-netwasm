// Port of Blaizio's RadioGroup (BaseRadioGroup, BaseRadioGroupItem). Left out: the Blazor-only
// RequiresInteractivity and the unnamed-group console warning (AriaDiagnostics).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseRadioGroup"/> shares with its items.</summary>
public sealed class RadioGroupContext
{
    internal static readonly Context<RadioGroupContext> Context = new("BlaizioNw.RadioGroup");

    private readonly Func<bool> _disabled;

    internal RadioGroupContext(Controllable<string?> state, Func<bool> disabled)
    {
        State = state;
        _disabled = disabled;
    }

    public Controllable<string?> State { get; }

    /// <summary>Whether the whole group is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    /// <summary>Whether <paramref name="itemValue"/> is the selected one (tracked).</summary>
    public bool IsChecked(string itemValue) => State.Value == itemValue;

    public void Select(string itemValue)
    {
        if (!_disabled())
        {
            State.Set(itemValue);
        }
    }

    public static RadioGroupContext Current => Use(Context);
}

/// <summary>
/// A single-select group of radios: <c>role="radiogroup"</c> with arrow-key navigation where
/// selection follows focus (the ARIA radio pattern).
/// </summary>
public sealed class BaseRadioGroup : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The form field name: a hidden input posts the selected value.</summary>
    public string? Name { get; set; }

    /// <summary>Marks the group required (<c>aria-required</c>).</summary>
    public bool Required { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    /// <summary>Navigation axis. Defaults to vertical.</summary>
    public Orientation Orientation { get; set; } = Orientation.Vertical;

    public bool Loop { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var disabled = Disabled;
        var context = new RadioGroupContext(new Controllable<string?>(Value, DefaultValue, OnValueChange), () => disabled.Value);
        Provide(RadioGroupContext.Context, context);
        BzScripts.Preload(["rovingFocus"]);
        var group = Div(
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("role", "radiogroup"),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            Required ? Attr("aria-required", "true") : Spread(),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent,
            HiddenInputs.Render(Name, () => context.State.Value, () => disabled.Value));
        RovingFocus.Attach(group, Orientation, Loop, selectOnFocus: true);
        return group;
    }
}

/// <summary>
/// One radio: a native <c>button role="radio"</c> with <c>aria-checked</c> and <c>data-state</c>
/// checked/unchecked. <see cref="Indicator"/> is rendered only while checked. It renders no
/// <c>tabindex</c>: the roving-focus script owns it.
/// </summary>
public sealed class BaseRadioGroupItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    /// <summary>Inner content, always rendered.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>The selection mark, rendered only while checked.</summary>
    public Slot? Indicator { get; set; }

    protected override Node Build()
    {
        var group = RadioGroupContext.Current;
        var value = Value;
        var own = Disabled;
        bool IsDisabled() => own.Value || group.Disabled;
        bool IsChecked() => group.IsChecked(value);
        var indicator = Indicator;
        return Button(
            Attr("type", "button"),
            Attr("role", "radio"),
            Attr("data-bz-roving-item", ""),
            Attr("aria-checked", () => Primitive.Aria(IsChecked())),
            Attr("data-state", () => IsChecked() ? "checked" : "unchecked"),
            Attr("data-roving-active", () => IsChecked() ? "" : null),
            Attr("disabled", () => IsDisabled() ? "" : null),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!IsDisabled())
                {
                    group.Select(value);
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            indicator is null ? Spread() : When(IsChecked, () => Span(Style("display:contents"), indicator)));
    }
}
