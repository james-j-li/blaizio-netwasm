using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled checkbox: the headless <see cref="BaseCheckbox"/> with its mark. The mark is a group, so
/// the check and the minus show purely off its <c>data-state</c>.
/// </summary>
public sealed class BzCheckbox : Component
{
    public Signal<CheckedState>? Checked { get; set; }

    public CheckedState DefaultChecked { get; set; } = CheckedState.Unchecked;

    public Action<CheckedState>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? Name { get; set; }

    /// <summary>Semantic checked fill. Defaults to the primary accent.</summary>
    public StatusColor Color { get; set; } = StatusColor.Default;

    private const string BoxClasses =
        "bz-checkbox peer relative shrink-0 outline-none after:absolute after:-inset-x-3 after:-inset-y-2 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    private const string IndicatorClasses =
        "bz-checkbox-indicator group grid place-content-center text-current transition-none";

    protected override Node Build() => new BaseCheckbox
    {
        Checked = Checked,
        DefaultChecked = DefaultChecked,
        OnCheckedChange = OnCheckedChange,
        Disabled = Disabled,
        Name = Name,
        Attributes =
        [
            Attr("data-slot", "checkbox"),
            Color.ToAttribute() is { } color ? Attr("data-color", color) : Spread(),
            Class(BoxClasses),
            Splat(Attributes),
        ],
        Indicator = new Slot<CheckboxContext>(ctx => When(
            () => ctx.State is CheckedState.Checked or CheckedState.Indeterminate,
            () => Span(
                Attr("data-slot", "checkbox-indicator"),
                Attr("data-state", () => ctx.State == CheckedState.Indeterminate ? "indeterminate" : "checked"),
                Attr("data-disabled", () => ctx.Disabled ? "" : null),
                Style("pointer-events:none"),
                Class(IndicatorClasses),
                new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("hidden group-data-[state=checked]:block")] },
                new BzIcon { Icon = BzGlyphs.Minus, Attributes = [Class("hidden group-data-[state=indeterminate]:block")] }))),
    }.Render();
}
