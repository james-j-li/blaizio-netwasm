using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled radio group (the style sheet supplies the grid and gap). Pair each item with a label.</summary>
public sealed class BzRadioGroup : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? Name { get; set; }

    public bool Required { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Vertical;

    public bool Loop { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseRadioGroup
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Disabled = Disabled,
        Name = Name,
        Required = Required,
        AriaLabel = AriaLabel,
        AriaLabelledBy = AriaLabelledBy,
        Orientation = Orientation,
        Loop = Loop,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "radio-group"), Class("bz-radio-group w-full"), Splat(Attributes)],
    }.Render();
}

/// <summary>Styled radio (the circle); its mark is rendered only while checked. Give it an <c>id</c> for a label.</summary>
public sealed class BzRadioGroupItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    private const string ItemClasses =
        "bz-radio-group-item group/radio-group-item peer relative aspect-square shrink-0 border outline-none " +
        "after:absolute after:-inset-x-3 after:-inset-y-2 disabled:cursor-not-allowed disabled:opacity-50";

    protected override Node Build() => new BaseRadioGroupItem
    {
        Value = Value,
        Disabled = Disabled,
        Attributes = [Attr("data-slot", "radio-group-item"), Class(ItemClasses), Splat(Attributes)],
        Indicator = new Slot(() => Span(
            Class("bz-radio-group-indicator"),
            Attr("data-slot", "radio-group-indicator"),
            Span(Class("bz-radio-group-indicator-icon")))),
    }.Render();
}
