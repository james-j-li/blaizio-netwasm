// Port of Blaizio.Ui/Components/InputNumber/BzInputNumber.razor.
// Left out: @bind-Value (here Value / DefaultValue / OnValueChange) and FocusAsync's options (here
// Focus()). Upstream routes a caller's Class to the group and every other attribute to the input;
// here Attributes (class included) go to the group, as on every component, and InputAttributes to the
// input (id, aria-*, the things a label or a field description must reach).
using System;
using System.Globalization;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled number field over <see cref="BaseInputNumber{TValue}"/>: a bordered group with a step-down
/// button on the leading edge, the field in the middle and a step-up button on the trailing edge. Type
/// a value, use the arrow keys (Shift for the large step, Home / End for the bounds), or press and hold
/// a button. <see cref="Format"/> (<c>"N2"</c>, <c>"C"</c>, <c>"P0"</c>) formats the value at rest.
/// </summary>
public sealed class BzInputNumber<TValue> : Component
{
    public Signal<TValue>? Value { get; set; }

    public TValue DefaultValue { get; set; } = default!;

    public Action<TValue>? OnValueChange { get; set; }

    public double? Min { get; set; }

    public double? Max { get; set; }

    public double Step { get; set; } = 1;

    public double LargeStep { get; set; } = 10;

    public string? Format { get; set; }

    public CultureInfo? Culture { get; set; }

    public bool Disabled { get; set; }

    /// <inheritdoc cref="BaseInputNumber{TValue}.Name"/>
    public string? Name { get; set; }

    public bool ReadOnly { get; set; }

    /// <summary>Accessible label for the input, when there is no visible one.</summary>
    public string? Label { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>Show the step buttons. Defaults to <see langword="true"/>.</summary>
    public bool Buttons { get; set; } = true;

    /// <summary>Focus the field when it appears. See <see cref="BzInputText.AutoFocus"/>.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Select the whole value whenever the field gains focus.</summary>
    public bool AutoSelect { get; set; }

    /// <summary>Extra classes for the inner field.</summary>
    public string? FieldClass { get; set; }

    /// <summary>Attributes for the input element itself (<c>id</c>, <c>aria-describedby</c>, <c>aria-invalid</c>).</summary>
    public Content[] InputAttributes { get; set; } = [];

    private BaseInputNumberInput? _input;

    /// <summary>Focuses the numeric field.</summary>
    public void Focus() => _input?.Focus();

    // Mirrors .bz-input's focus and aria-invalid treatment, driven off the inner input through has-[...]
    // so the group lights up as one field. rtl:flex-row-reverse keeps minus on the left and plus on the
    // right under RTL: +/- are spatial, not reading order.
    internal const string GroupClasses =
        "bz-input-number inline-flex h-9 w-full items-center overflow-hidden rounded-md border border-input rtl:flex-row-reverse " +
        "bg-transparent shadow-xs transition-[color,box-shadow] focus-within:border-ring focus-within:ring-ring/50 focus-within:ring-2 " +
        "has-[[aria-invalid=true]]:border-destructive dark:has-[[aria-invalid=true]]:border-destructive/50 " +
        "has-[[aria-invalid=true]]:ring-destructive/20 dark:has-[[aria-invalid=true]]:ring-destructive/40 has-[[aria-invalid=true]]:ring-2 " +
        "data-disabled:cursor-not-allowed data-disabled:opacity-50";

    internal const string FieldBase =
        "h-full min-w-0 flex-1 bg-transparent text-sm tabular-nums text-foreground outline-none " +
        "placeholder:text-muted-foreground disabled:cursor-not-allowed ";

    internal const string FieldWithButtons = "px-2 text-center";

    internal const string FieldAlone = "px-3 text-start";

    internal const string ButtonClasses =
        "bz-input-number-button flex h-full w-9 shrink-0 items-center justify-center " +
        "text-muted-foreground transition-colors hover:bg-accent hover:text-foreground " +
        "disabled:pointer-events-none disabled:opacity-40";

    protected override Node Build()
    {
        var buttons = Buttons;
        var groupAttributes = Attributes;
        var fieldClasses = Tw.Merge(FieldBase + (buttons ? FieldWithButtons : FieldAlone), FieldClass);
        if (AutoFocus || AutoSelect)
        {
            BzGuards.Install();
        }

        _input = new BaseInputNumberInput
        {
            Attributes =
            [
                Class(fieldClasses),
                Placeholder is not null ? Attr("placeholder", Placeholder) : Spread(),
                AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
                AutoSelect ? Attr("data-bz-autoselect", "") : Spread(),
                Splat(InputAttributes),
            ],
        };
        var input = _input;

        return new BaseInputNumber<TValue>
        {
            Value = Value,
            DefaultValue = DefaultValue,
            OnValueChange = OnValueChange,
            Min = Min,
            Max = Max,
            Step = Step,
            LargeStep = LargeStep,
            Format = Format,
            Culture = Culture,
            Disabled = Disabled,
            Name = Name,
            ReadOnly = ReadOnly,
            Label = Label,
            ChildContent = new Slot(() => new BaseInputNumberGroup
            {
                Attributes = [Class(GroupClasses), Splat(groupAttributes)],
                ChildContent = new Slot(() => new Content[]
                {
                    buttons ? StepButton(InputNumberStepDirection.Decrement, BzGlyphs.Minus) : Spread(),
                    input,
                    buttons ? StepButton(InputNumberStepDirection.Increment, BzGlyphs.Plus) : Spread(),
                }),
            }),
        }.Render();
    }

    private static Content StepButton(InputNumberStepDirection direction, Icon icon) => new BaseInputNumberStep
    {
        StepDirection = direction,
        Attributes = [Class(ButtonClasses)],
        ChildContent = new Slot(() => new BzIcon { Icon = icon, Attributes = [Class("size-4")] }),
    };
}
