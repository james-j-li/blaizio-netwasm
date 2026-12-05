// Port of Blaizio's ToggleGroup (BaseToggleGroup, BaseToggleGroupItem). Single mode is controlled
// through Value / OnValueChange, multiple mode through Values / OnValuesChange. Left out: the
// Blazor-only RequiresInteractivity diagnostics.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseToggleGroup"/> shares with its items.</summary>
public sealed class ToggleGroupContext
{
    internal static readonly Context<ToggleGroupContext> Context = new("BlaizioNw.ToggleGroup");

    private readonly Controllable<string?>? _single;
    private readonly Controllable<IReadOnlyList<string>>? _multiple;
    private readonly Func<bool> _disabled;

    internal ToggleGroupContext(Controllable<string?>? single, Controllable<IReadOnlyList<string>>? multiple, Func<bool> disabled)
    {
        _single = single;
        _multiple = multiple;
        _disabled = disabled;
    }

    public SelectionMode SelectionMode => _single is not null ? SelectionMode.Single : SelectionMode.Multiple;

    /// <summary>Whether the whole group is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    /// <summary>The values that are on (tracked).</summary>
    public IReadOnlyList<string> OnValues =>
        _single is not null ? (_single.Value is { } v ? [v] : []) : _multiple!.Value;

    /// <summary>Whether <paramref name="itemValue"/> is on (tracked).</summary>
    public bool IsOn(string itemValue) =>
        _single is not null ? _single.Value == itemValue : _multiple!.Value.Contains(itemValue);

    /// <summary>A user action flips an item. In single mode the on item turns off again when pressed.</summary>
    public void Toggle(string itemValue)
    {
        if (_disabled())
        {
            return;
        }

        if (_single is not null)
        {
            _single.Set(_single.Signal.Peek() == itemValue ? null : itemValue);
            return;
        }

        var current = _multiple!.Signal.Peek();
        _multiple.Set(current.Contains(itemValue)
            ? current.Where(v => v != itemValue).ToArray()
            : [.. current, itemValue]);
    }

    public static ToggleGroupContext Current => Use(Context);
}

/// <summary>
/// A group of two-state buttons: <c>role="group"</c> with arrow-key navigation. Unlike a radio
/// group, selection does not follow focus: arrows move focus, Space/Enter toggles. Inside a
/// <see cref="BaseToolbar"/> it leaves keyboard navigation to the toolbar (one composite, one tab stop).
/// </summary>
public sealed class BaseToggleGroup : Component
{
    /// <summary>Selection mode. <see cref="SelectionMode.None"/> is treated as single.</summary>
    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    /// <summary>Called with the new value (single mode); <see langword="null"/> when the on item was turned off.</summary>
    public Action<string?>? OnValueChange { get; set; }

    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The form field name: hidden inputs post the values that are on.</summary>
    public string? Name { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Loop { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        var single = SelectionMode != SelectionMode.Multiple;
        var own = Disabled;
        bool IsDisabled() => own.Value || (toolbar?.Disabled ?? false);
        var context = new ToggleGroupContext(
            single ? new Controllable<string?>(Value, DefaultValue, OnValueChange) : null,
            single ? null : new Controllable<IReadOnlyList<string>>(Values, DefaultValues ?? [], OnValuesChange),
            IsDisabled);
        Provide(ToggleGroupContext.Context, context);
        var group = Div(
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("role", "group"),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent,
            HiddenInputs.Render(Name, () => context.OnValues, IsDisabled));
        if (toolbar is null)
        {
            BzScripts.Preload(["rovingFocus"]);
            RovingFocus.Attach(group, Orientation, Loop);
        }

        return group;
    }
}

/// <summary>
/// One toggle in a <see cref="BaseToggleGroup"/>: a native <c>button</c> with <c>aria-pressed</c>
/// and <c>data-state</c> on/off in both modes (single mode is not a radio group: the on item can be
/// turned off). It renders no <c>tabindex</c>: the roving-focus script owns it.
/// </summary>
public sealed class BaseToggleGroupItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = ToggleGroupContext.Current;
        var value = Value;
        var own = Disabled;
        bool IsDisabled() => own.Value || group.Disabled;
        bool On() => group.IsOn(value);
        var native = RenderAs is null;
        Content[] attrs =
        [
            Attr("data-bz-roving-item", ""),
            Attr("data-state", () => On() ? "on" : "off"),
            Attr("aria-pressed", () => Primitive.Aria(On())),
            Attr("data-roving-active", () => On() ? "" : null),
            native ? Attr("type", "button") : Spread(),
            native
                ? Attr("disabled", () => IsDisabled() ? "" : null)
                : Attr("aria-disabled", () => IsDisabled() ? "true" : null),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!IsDisabled())
                {
                    group.Toggle(value);
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}
