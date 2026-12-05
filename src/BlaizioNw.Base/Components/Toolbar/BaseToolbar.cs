// Port of Blaizio's Toolbar (BaseToolbar, BaseToolbarButton, BaseToolbarGroup, BaseToolbarInput,
// BaseToolbarLink). Keyboard navigation is ts/rovingFocus.ts on the bar, as upstream.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseToolbar"/> shares with everything inside it: the bar-wide (or group-wide)
/// disabled state and the axis. A <see cref="BaseToggleGroup"/> that finds it leaves its keyboard
/// navigation to the toolbar.
/// </summary>
public sealed class ToolbarContext
{
    internal static readonly Context<ToolbarContext?> Context = new("BlaizioNw.Toolbar", null);

    private readonly Func<bool> _disabled;

    internal ToolbarContext(Func<bool> disabled, Orientation orientation)
    {
        _disabled = disabled;
        Orientation = orientation;
    }

    /// <summary>Whether the bar (or the enclosing group) is disabled (tracked).</summary>
    public bool Disabled => _disabled();

    public Orientation Orientation { get; }

    /// <summary>The toolbar this part is inside, or <see langword="null"/>. Call while building.</summary>
    public static ToolbarContext? Current => Use(Context);
}

/// <summary>
/// A toolbar: <c>role="toolbar"</c> where the whole bar is one tab stop and arrow keys travel its
/// controls. Give it a name (<c>aria-label</c>) through its attributes.
/// </summary>
public sealed class BaseToolbar : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>Wrap arrow navigation at the ends. Defaults to true.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Disables every control in the bar.</summary>
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var disabled = Disabled;
        Provide(ToolbarContext.Context, new ToolbarContext(() => disabled.Value, Orientation));
        BzScripts.Preload(["rovingFocus"]);
        var bar = Div(
            Attr("data-orientation", Orientation.ToAttribute()),
            Attr("role", "toolbar"),
            // aria-orientation defaults to horizontal on role="toolbar"; only the override is stated.
            Orientation == Orientation.Vertical ? Attr("aria-orientation", "vertical") : Spread(),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        RovingFocus.Attach(bar, Orientation, Loop);
        return bar;
    }
}

/// <summary>
/// An action button in a toolbar. Disabled is the native attribute by default; with
/// <see cref="FocusableWhenDisabled"/> it stays in the arrow order instead (<c>aria-disabled</c>),
/// so keyboard and screen-reader users can still find it.
/// </summary>
public sealed class BaseToolbarButton : Component
{
    public Prop<bool> Disabled { get; set; }

    public bool FocusableWhenDisabled { get; set; }

    /// <summary>The action. Never raised while disabled.</summary>
    public Action? OnClick { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        var own = Disabled;
        bool IsDisabled() => own.Value || (toolbar?.Disabled ?? false);
        var native = RenderAs is null;
        var focusable = FocusableWhenDisabled;
        var onClick = OnClick;
        // The focusable route is the only one for an arbitrary element, which cannot take `disabled`.
        var ariaRoute = focusable || !native;
        Content[] attrs =
        [
            Attr("data-bz-roving-item", ""),
            native ? Attr("type", "button") : Spread(),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            ariaRoute ? Attr("aria-disabled", () => IsDisabled() ? "true" : null) : Attr("disabled", () => IsDisabled() ? "" : null),
            focusable ? Attr("data-focusable", () => IsDisabled() ? "" : null) : Spread(),
            Splat(Attributes),
            Html.OnClick(() =>
            {
                if (!IsDisabled())
                {
                    onClick?.Invoke();
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// A semantic group inside a toolbar (<c>role="group"</c>). Its <see cref="Disabled"/> disables
/// exactly its own controls.
/// </summary>
public sealed class BaseToolbarGroup : Component
{
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        var own = Disabled;
        bool IsDisabled() => own.Value || (toolbar?.Disabled ?? false);
        var orientation = toolbar?.Orientation ?? Orientation.Horizontal;
        Provide(ToolbarContext.Context, new ToolbarContext(IsDisabled, orientation));
        return Div(
            Attr("role", "group"),
            Attr("data-orientation", orientation.ToAttribute()),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// A text input inside a toolbar. The caret and the bar share the arrows: once the caret sits at
/// an edge, the same key walks out to the neighbouring control.
/// </summary>
public sealed class BaseToolbarInput : Component
{
    /// <summary>The value; written as the user types.</summary>
    public Signal<string>? Value { get; set; }

    /// <summary>Called on every keystroke with the new value.</summary>
    public Action<string>? OnValueChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>Keep a disabled input focusable (<c>aria-disabled</c> + <c>readonly</c>) instead of dropping it.</summary>
    public bool FocusableWhenDisabled { get; set; }

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        var own = Disabled;
        bool IsDisabled() => own.Value || (toolbar?.Disabled ?? false);
        var value = Value ?? new Signal<string>("");
        var onChange = OnValueChange;
        var focusable = FocusableWhenDisabled;
        return Input(
            Attr("data-bz-roving-item", ""),
            Value(() => value.Value),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            focusable
                ? Spread(
                    Attr("aria-disabled", () => IsDisabled() ? "true" : null),
                    Attr("data-focusable", () => IsDisabled() ? "" : null),
                    Attr("readonly", () => IsDisabled() ? "" : null))
                : Attr("disabled", () => IsDisabled() ? "" : null),
            Splat(Attributes),
            OnInput(e =>
            {
                if (IsDisabled())
                {
                    return;
                }

                var next = e.Value ?? "";
                value.Value = next;
                onChange?.Invoke(next);
            }));
    }
}

/// <summary>
/// A link in a toolbar, in the same arrow order as its buttons. When the bar is disabled the
/// <c>href</c> is withheld, so the link goes inert with everything else.
/// </summary>
public sealed class BaseToolbarLink : Component
{
    public string? Href { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var toolbar = ToolbarContext.Current;
        bool IsDisabled() => toolbar?.Disabled ?? false;
        var href = Href;
        Content[] attrs =
        [
            Attr("data-bz-roving-item", ""),
            Attr("data-disabled", () => IsDisabled() ? "" : null),
            Attr("aria-disabled", () => IsDisabled() ? "true" : null),
            Attr("href", () => IsDisabled() ? null : href),
            Splat(Attributes),
        ];
        return Primitive.Render("a", attrs, ChildContent, RenderAs);
    }
}
