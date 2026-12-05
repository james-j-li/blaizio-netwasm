// Port of Blaizio.Ui/Components/InputGroup/*.razor. Pure styling, as upstream: nothing left out but
// the Blazor binding plumbing of BzInputGroupInput (here the BzInputText value API).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Which edge of a <see cref="BzInputGroup"/> a <see cref="BzInputGroupAddon"/> sits on.</summary>
public enum InputGroupAddonAlign
{
    /// <summary>Leading edge, inline before the control.</summary>
    InlineStart,

    /// <summary>Trailing edge, inline after the control.</summary>
    InlineEnd,

    /// <summary>Full-width row stacked above the control.</summary>
    BlockStart,

    /// <summary>Full-width row stacked below the control.</summary>
    BlockEnd,
}

/// <summary>Size of a <see cref="BzInputGroupButton"/>. The <c>Icon*</c> sizes are square.</summary>
public enum InputGroupButtonSize
{
    Xs,
    Sm,
    IconXs,
    IconSm,
}

/// <summary>
/// A flex shell that lines a control (<see cref="BzInputGroupInput"/>) up with addons (icons, text,
/// buttons) on its edges, sharing one bordered, focusable box: a <c>&lt;div role="group"&gt;</c>. The
/// border, height, radius and focus ring come from the style's <c>.bz-input-group</c>, which reacts to
/// the control's focus and <c>aria-invalid</c> through <c>:has</c>.
/// </summary>
public sealed class BzInputGroup : Component
{
    public Slot? ChildContent { get; set; }

    // group/input-group lets the addons react to the group's state; the box look is .bz-input-group.
    internal const string BaseClasses =
        "bz-input-group group/input-group relative flex w-full min-w-0 items-center outline-none has-[>textarea]:h-auto";

    protected override Node Build() => Div(
        Attr("role", "group"),
        Attr("data-slot", "input-group"),
        Primitive.Splat(Attributes, BaseClasses),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// Icons, text or buttons pinned to one edge of a <see cref="BzInputGroup"/>. <see cref="Align"/> picks
/// the edge: inline-start / inline-end sit beside the control; block-start / block-end span the full
/// width above / below it.
/// </summary>
public sealed class BzInputGroupAddon : Component
{
    public InputGroupAddonAlign Align { get; set; } = InputGroupAddonAlign.InlineStart;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-input-group-addon flex cursor-text items-center justify-center select-none";

    // The style class carries the per-preset look; order / width / justify are structural.
    internal static string AlignClasses(InputGroupAddonAlign align) => align switch
    {
        InputGroupAddonAlign.InlineEnd => "bz-input-group-addon-align-inline-end order-last",
        InputGroupAddonAlign.BlockStart => "bz-input-group-addon-align-block-start order-first w-full justify-start",
        InputGroupAddonAlign.BlockEnd => "bz-input-group-addon-align-block-end order-last w-full justify-start",
        _ => "bz-input-group-addon-align-inline-start order-first",
    };

    internal static string AlignName(InputGroupAddonAlign align) => align switch
    {
        InputGroupAddonAlign.InlineEnd => "inline-end",
        InputGroupAddonAlign.BlockStart => "block-start",
        InputGroupAddonAlign.BlockEnd => "block-end",
        _ => "inline-start",
    };

    protected override Node Build() => Div(
        Attr("role", "group"),
        Attr("data-slot", "input-group-addon"),
        Attr("data-align", AlignName(Align)),
        Primitive.Splat(Attributes, Tw.Merge(BaseClasses, AlignClasses(Align))),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A button sized to sit inside a <see cref="BzInputGroupAddon"/>: a ghost <see cref="BzButton"/> with the in-group look.</summary>
public sealed class BzInputGroupButton : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Ghost;

    public InputGroupButtonSize Size { get; set; } = InputGroupButtonSize.Xs;

    public Prop<bool> Disabled { get; set; }

    /// <summary>Raised on click; not while disabled.</summary>
    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-input-group-button flex items-center shadow-none";

    // One literal per value: the CSS build scans for whole class names.
    internal static string SizeClass(InputGroupButtonSize size) => size switch
    {
        InputGroupButtonSize.Sm => "bz-input-group-button-size-sm",
        InputGroupButtonSize.IconXs => "bz-input-group-button-size-icon-xs",
        InputGroupButtonSize.IconSm => "bz-input-group-button-size-icon-sm",
        _ => "bz-input-group-button-size-xs",
    };

    // The base dimensions come from the matching Button size; the in-group size class refines them.
    internal static ButtonSize MappedSize(InputGroupButtonSize size) => size switch
    {
        InputGroupButtonSize.Sm => ButtonSize.Sm,
        InputGroupButtonSize.IconXs => ButtonSize.IconXs,
        InputGroupButtonSize.IconSm => ButtonSize.IconSm,
        _ => ButtonSize.Xs,
    };

    protected override Node Build() => new BzButton
    {
        Variant = Variant,
        Size = MappedSize(Size),
        Disabled = Disabled,
        OnClick = OnClick,
        Attributes = [Class(Tw.Merge(BaseClasses, SizeClass(Size))), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>
/// The text control of a <see cref="BzInputGroup"/>: a <see cref="BzInputText"/> with its own box
/// stripped (the group owns it), marked <c>data-slot="input-group-control"</c> so the group's style
/// reacts to its focus and invalid state. Single-line unless <see cref="Rows"/> is given.
/// </summary>
public sealed class BzInputGroupInput : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    /// <inheritdoc cref="BzInputText.DebounceDelay"/>
    public int DebounceDelay { get; set; }

    public string? Type { get; set; }

    /// <inheritdoc cref="BzInputText.Rows"/>
    public int? Rows { get; set; }

    public string? Placeholder { get; set; }

    public int? MaxLength { get; set; }

    public Prop<bool> Disabled { get; set; }

    public bool ReadOnly { get; set; }

    public bool Required { get; set; }

    public Action? OnFocus { get; set; }

    public Action? OnBlur { get; set; }

    public Action<DomEvent>? OnKeyDown { get; set; }

    /// <inheritdoc cref="BzInputText.PreventKeys"/>
    public string? PreventKeys { get; set; }

    public bool AutoFocus { get; set; }

    public bool AutoSelect { get; set; }

    internal const string InputClasses = "bz-input-group-input flex-1";

    // min-h-0 lets Rows govern the starting height: a Rows=1 composer starts one line tall.
    internal const string TextareaClasses = "bz-input-group-textarea flex-1 min-h-0 resize-none";

    private BzInputText? _input;

    /// <summary>Focuses the control.</summary>
    public void Focus() => _input?.Focus();

    protected override Node Build()
    {
        _input = new BzInputText
        {
            Value = Value,
            DefaultValue = DefaultValue,
            OnValueChange = OnValueChange,
            DebounceDelay = DebounceDelay,
            Type = Type,
            Rows = Rows,
            Placeholder = Placeholder,
            MaxLength = MaxLength,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Required = Required,
            OnFocus = OnFocus,
            OnBlur = OnBlur,
            OnKeyDown = OnKeyDown,
            PreventKeys = PreventKeys,
            AutoFocus = AutoFocus,
            AutoSelect = AutoSelect,
            // data-slot after the input's own, so the group's :has() rules key off this control.
            Attributes = [Attr("data-slot", "input-group-control"), Class(Rows is > 0 ? TextareaClasses : InputClasses), Splat(Attributes)],
        };
        return _input.Render();
    }
}

/// <summary>Muted inline text (or an icon) inside a <see cref="BzInputGroupAddon"/>: a currency symbol, a unit, a hint.</summary>
public sealed class BzInputGroupText : Component
{
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-input-group-text flex items-center [&_svg]:pointer-events-none";

    protected override Node Build() =>
        Span(Primitive.Splat(Attributes, BaseClasses), ChildContent is null ? Spread() : ChildContent);
}
