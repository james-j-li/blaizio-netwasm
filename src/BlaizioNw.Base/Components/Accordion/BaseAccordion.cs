// Port of Blaizio's Accordion (BaseAccordion, BaseAccordionItem, BaseAccordionTrigger,
// BaseAccordionContent). Single mode is controlled through Value / OnValueChange, multiple mode
// through Values / OnValuesChange. Left out: the Blazor-only RequiresInteractivity diagnostics.
// As upstream, triggers stay in the natural tab order (no arrow keys between headers).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a <see cref="BaseAccordion"/> shares with its items.</summary>
public sealed class AccordionContext
{
    internal static readonly Context<AccordionContext> Context = new("BlaizioNw.Accordion");

    private readonly Controllable<string?>? _single;
    private readonly Controllable<IReadOnlyList<string>>? _multiple;
    private readonly bool _collapsible;
    private readonly Prop<bool> _disabled;

    internal AccordionContext(
        Controllable<string?>? single,
        Controllable<IReadOnlyList<string>>? multiple,
        bool collapsible,
        Prop<bool> disabled,
        string baseId,
        int headingLevel,
        bool region)
    {
        _single = single;
        _multiple = multiple;
        _collapsible = collapsible;
        _disabled = disabled;
        BaseId = baseId;
        HeadingLevel = headingLevel;
        Region = region;
    }

    public SelectionMode SelectionMode => _single is not null ? SelectionMode.Single : SelectionMode.Multiple;

    public string BaseId { get; }

    /// <summary>The heading rank (1-6) the triggers render.</summary>
    public int HeadingLevel { get; }

    /// <summary>Whether panels carry <c>role="region"</c>.</summary>
    public bool Region { get; }

    /// <summary>Whether the whole accordion is disabled (tracked).</summary>
    public bool Disabled => _disabled.Value;

    /// <summary>Whether the item with <paramref name="itemValue"/> is open (tracked).</summary>
    public bool IsOpen(string itemValue) =>
        _single is not null ? _single.Value == itemValue : _multiple!.Value.Contains(itemValue);

    public string TriggerId(string itemValue) => BaseId + "-trigger-" + itemValue;

    public string ContentId(string itemValue) => BaseId + "-content-" + itemValue;

    /// <summary>A user action toggles the item (single mode closes the open one only when collapsible).</summary>
    public void Toggle(string itemValue)
    {
        if (_disabled.Value)
        {
            return;
        }

        if (_single is not null)
        {
            var open = _single.Signal.Peek() == itemValue;
            if (open && !_collapsible)
            {
                return;
            }

            _single.Set(open ? null : itemValue);
            return;
        }

        var current = _multiple!.Signal.Peek();
        _multiple.Set(current.Contains(itemValue)
            ? current.Where(v => v != itemValue).ToArray()
            : [.. current, itemValue]);
    }

    public static AccordionContext Current => Use(Context);
}

/// <summary>Per-item state a <see cref="BaseAccordionItem"/> shares with its trigger and content.</summary>
public sealed class AccordionItemContext
{
    internal static readonly Context<AccordionItemContext> Context = new("BlaizioNw.AccordionItem");

    private readonly AccordionContext _accordion;
    private readonly Prop<bool> _disabled;

    internal AccordionItemContext(AccordionContext accordion, string value, Prop<bool> disabled)
    {
        _accordion = accordion;
        Value = value;
        _disabled = disabled;
    }

    public string Value { get; }

    /// <summary>Whether this item is expanded (tracked).</summary>
    public bool Open => _accordion.IsOpen(Value);

    /// <summary>Whether this item, or the whole accordion, is disabled (tracked).</summary>
    public bool Disabled => _disabled.Value || _accordion.Disabled;

    public static AccordionItemContext Current => Use(Context);
}

/// <summary>
/// A vertically stacked set of expandable sections. Single mode keeps at most one open (closable
/// again only when <see cref="Collapsible"/>); multiple keeps any number.
/// </summary>
public sealed class BaseAccordion : Component
{
    /// <summary>Expansion mode. <see cref="SelectionMode.None"/> is treated as single.</summary>
    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    /// <summary>Controlled open value (single mode).</summary>
    public Signal<string?>? Value { get; set; }

    /// <summary>Initial open value when uncontrolled (single mode).</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Called with the new value (single mode); <see langword="null"/> when closed.</summary>
    public Action<string?>? OnValueChange { get; set; }

    /// <summary>Controlled open values (multiple mode).</summary>
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    /// <summary>Initial open values when uncontrolled (multiple mode).</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Called with the new values (multiple mode).</summary>
    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    /// <summary>Single mode: pressing the open item again closes it.</summary>
    public bool Collapsible { get; set; }

    /// <summary>Disables the whole accordion.</summary>
    public Prop<bool> Disabled { get; set; }

    /// <summary>The heading rank (1-6) the triggers render. Defaults to 3.</summary>
    public int HeadingLevel { get; set; } = 3;

    /// <summary>Whether each panel is a <c>role="region"</c> landmark named by its trigger. Defaults to true.</summary>
    public bool Region { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var single = SelectionMode != SelectionMode.Multiple;
        var disabled = Disabled;
        var context = new AccordionContext(
            single ? new Controllable<string?>(Value, DefaultValue, OnValueChange) : null,
            single ? null : new Controllable<IReadOnlyList<string>>(Values, DefaultValues ?? [], OnValuesChange),
            Collapsible,
            disabled,
            UseId("bz-accordion"),
            Math.Max(1, Math.Min(6, HeadingLevel)),
            Region);
        Provide(AccordionContext.Context, context);
        BzScripts.Preload(["collapse"]);
        return Div(
            Attr("data-orientation", "vertical"),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>One expandable section: a <c>div</c> with <c>data-state</c> open/closed.</summary>
public sealed class BaseAccordionItem : Component
{
    /// <summary>The value identifying this item. Required; it ends up in element ids, so keep it id-safe.</summary>
    public string Value { get; set; } = "";

    /// <summary>Disables just this item.</summary>
    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var item = new AccordionItemContext(AccordionContext.Current, Value, Disabled);
        Provide(AccordionItemContext.Context, item);
        return Div(
            Attr("data-state", () => Primitive.OpenState(item.Open)),
            Attr("data-disabled", () => item.Disabled ? "" : null),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The button that toggles an item, inside a heading of the accordion's
/// <see cref="BaseAccordion.HeadingLevel"/> (the ARIA accordion pattern).
/// </summary>
public sealed class BaseAccordionTrigger : Component
{
    /// <summary>Classes for the wrapping heading.</summary>
    public string? HeaderClass { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var accordion = AccordionContext.Current;
        var item = AccordionItemContext.Current;
        var button = Button(
            Attr("type", "button"),
            Id(accordion.TriggerId(item.Value)),
            Attr("aria-expanded", () => Primitive.Aria(item.Open)),
            Attr("aria-controls", accordion.ContentId(item.Value)),
            Attr("data-state", () => Primitive.OpenState(item.Open)),
            Attr("disabled", () => item.Disabled ? "" : null),
            Attr("data-disabled", () => item.Disabled ? "" : null),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!item.Disabled)
                {
                    accordion.Toggle(item.Value);
                }
            }),
            ChildContent is null ? Spread() : ChildContent);
        return El(
            "h" + accordion.HeadingLevel.ToString(System.Globalization.CultureInfo.InvariantCulture),
            HeaderClass is null ? Spread() : Class(HeaderClass),
            Attr("data-state", () => Primitive.OpenState(item.Open)),
            Attr("data-slot", "accordion-header"),
            button);
    }
}

/// <summary>
/// The panel of an accordion item: a <c>role="region"</c> named by its trigger (unless the
/// accordion's <see cref="BaseAccordion.Region"/> is off) that plays the style's exit animation
/// before it leaves.
/// </summary>
public sealed class BaseAccordionContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var accordion = AccordionContext.Current;
        var item = AccordionItemContext.Current;
        Content[] attrs =
        [
            accordion.Region ? Attr("role", "region") : Spread(),
            Id(accordion.ContentId(item.Value)),
            accordion.Region ? Attr("aria-labelledby", accordion.TriggerId(item.Value)) : Spread(),
            Splat(Attributes),
        ];
        return Contents.Of([], new Slot(() => CollapsePanel.Render(() => item.Open, false, attrs, ChildContent)));
    }
}
