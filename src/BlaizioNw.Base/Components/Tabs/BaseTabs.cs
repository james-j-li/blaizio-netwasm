// Port of Blaizio's Tabs (BaseTabs, BaseTabsList, BaseTabsTrigger, BaseTabsContent).
// Left out: the Blazor-only RequiresInteractivity and the unnamed-tablist console warning
// (AriaDiagnostics). Keyboard navigation is ts/rovingFocus.ts on the list, as upstream.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>How a tab activates during keyboard navigation.</summary>
public enum TabsActivationMode
{
    /// <summary>Arrowing to a tab also activates it: selection follows focus.</summary>
    Automatic,

    /// <summary>Arrowing only moves focus; Enter/Space activates (the default).</summary>
    Manual,
}

/// <summary>What a <see cref="BaseTabs"/> shares with its list, triggers and contents.</summary>
public sealed class TabsContext
{
    internal static readonly Context<TabsContext> Context = new("BlaizioNw.Tabs");

    internal TabsContext(string baseId, Controllable<string?> state, Orientation orientation, TabsActivationMode activationMode, bool panelFocusable)
    {
        BaseId = baseId;
        State = state;
        Orientation = orientation;
        ActivationMode = activationMode;
        PanelFocusable = panelFocusable;
    }

    public string BaseId { get; }

    public Controllable<string?> State { get; }

    public Orientation Orientation { get; }

    public TabsActivationMode ActivationMode { get; }

    public bool PanelFocusable { get; }

    /// <summary>Whether <paramref name="tabValue"/> is the selected tab (tracked).</summary>
    public bool IsSelected(string tabValue) => State.Value == tabValue;

    public string TriggerId(string tabValue) => BaseId + "-trigger-" + tabValue;

    public string ContentId(string tabValue) => BaseId + "-content-" + tabValue;

    public void Select(string tabValue) => State.Set(tabValue);

    public static TabsContext Current => Use(Context);
}

/// <summary>
/// A set of layered panels, one shown at a time: a <c>div</c> owning the selected value. With
/// <see cref="TabsActivationMode.Manual"/> (the default) arrows only move focus; Automatic makes
/// selection follow focus.
/// </summary>
public sealed class BaseTabs : Component
{
    /// <summary>Controlled selected value.</summary>
    public Signal<string?>? Value { get; set; }

    /// <summary>Initial selection when uncontrolled.</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Called when the user selects a tab.</summary>
    public Action<string?>? OnValueChange { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public TabsActivationMode ActivationMode { get; set; } = TabsActivationMode.Manual;

    /// <summary>Whether each panel carries <c>tabindex="0"</c> (the APG tabs pattern). Defaults to true.</summary>
    public bool PanelFocusable { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = new TabsContext(
            UseId("bz-tabs"),
            new Controllable<string?>(Value, DefaultValue, OnValueChange),
            Orientation,
            ActivationMode,
            PanelFocusable);
        Provide(TabsContext.Context, context);
        BzScripts.Preload(["rovingFocus"]);
        return Div(
            Attr("data-orientation", Orientation.ToAttribute()),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The strip of tab triggers: <c>role="tablist"</c> with arrow-key navigation and a roving tab stop.</summary>
public sealed class BaseTabsList : Component
{
    /// <summary>Wrap navigation at the ends. Defaults to true.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Accessible name for the strip.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Id of the element that names the strip.</summary>
    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tabs = TabsContext.Current;
        var list = Div(
            Attr("data-orientation", tabs.Orientation.ToAttribute()),
            Attr("role", "tablist"),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            Attr("aria-orientation", tabs.Orientation.ToAttribute()),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        RovingFocus.Attach(list, tabs.Orientation, Loop, selectOnFocus: tabs.ActivationMode == TabsActivationMode.Automatic);
        return list;
    }
}

/// <summary>
/// One tab: a <c>button role="tab"</c> with <c>aria-selected</c>, <c>aria-controls</c> and
/// <c>data-state</c> active/inactive. It renders no <c>tabindex</c>: the roving-focus script owns it.
/// </summary>
public sealed class BaseTabsTrigger : Component
{
    /// <summary>The value identifying this tab. Required; it ends up in element ids, so keep it id-safe.</summary>
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tabs = TabsContext.Current;
        var value = Value;
        var disabled = Disabled;
        return Button(
            Attr("type", "button"),
            Attr("role", "tab"),
            Id(tabs.TriggerId(value)),
            Attr("aria-selected", () => Primitive.Aria(tabs.IsSelected(value))),
            Attr("aria-controls", tabs.ContentId(value)),
            Attr("data-bz-roving-item", ""),
            Attr("data-state", () => Primitive.ActiveState(tabs.IsSelected(value))),
            Attr("data-roving-active", () => tabs.IsSelected(value) ? "" : null),
            Attr("disabled", () => disabled.Value ? "" : null),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled.Value)
                {
                    tabs.Select(value);
                }
            }),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The panel of one tab: <c>role="tabpanel"</c>, rendered only while its tab is selected.</summary>
public sealed class BaseTabsContent : Component
{
    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tabs = TabsContext.Current;
        var value = Value;
        var attributes = Attributes;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => When(
            () => tabs.IsSelected(value),
            () => Div(
                Attr("role", "tabpanel"),
                Id(tabs.ContentId(value)),
                Attr("aria-labelledby", tabs.TriggerId(value)),
                tabs.PanelFocusable ? Attr("tabindex", "0") : Spread(),
                Attr("data-state", "active"),
                Attr("data-orientation", tabs.Orientation.ToAttribute()),
                Splat(attributes),
                child is null ? Spread() : child))));
    }
}
