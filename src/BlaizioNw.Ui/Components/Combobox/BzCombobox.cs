// Port of Blaizio.Ui/Components/Combobox.
// Left out: the OverlayLayer z-index cascade (BzComboboxContent's popup style inside a dialog);
// @bind's EventCallback plumbing (a Signal<TItem?> is the binding here). Changed: Items is a
// Prop<IReadOnlyList<TItem>> (as Tree's and Chart's are); hand it a signal and the list re-renders
// with each new list, as Blazor's does when the parent hands it a new Items (a server-side search
// sets the signal). An array converts implicitly; an IReadOnlyList-typed value needs
// new Prop<IReadOnlyList<TItem>>(list). The InputGroup shell is written out in BzComboboxInput,
// with upstream's InputGroup and InputGroupAddon classes, since InputGroup is not ported yet.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// What a <see cref="BzCombobox{TItem}"/> hands its typed parts: the items, and the two functions that
/// bridge an item to the string key the headless engine filters and selects on, and back.
/// </summary>
public sealed record ComboboxData<TItem>(
    Prop<IReadOnlyList<TItem>> ItemsSource,
    Func<TItem, string> ItemToStringValue,
    Func<string, TItem?> FindItem)
{
    /// <summary>The current items (tracked when the source is reactive).</summary>
    public IReadOnlyList<TItem> Items => ItemsSource.Value ?? Array.Empty<TItem>();

    /// <summary>
    /// The items through <paramref name="template"/>, rebuilt whenever the list itself changes: one
    /// <c>display:contents</c> span, keyed on the list, as before the items were reactive.
    /// </summary>
    internal static Node Render(Func<IReadOnlyList<TItem>> items, Slot<TItem> template) =>
        Contents.Of([], new Slot(() => Each(
            () => new[] { new ListKey(items() ?? Array.Empty<TItem>()) },
            k => k,
            k => Contents.Of([], new Slot(() => k.List.Select(i => (Content)template.With(i)).ToArray())))));

    // A list compared by reference, so a new list (even an equal one) rebuilds and the same one does not.
    private sealed class ListKey(IReadOnlyList<TItem> list)
    {
        public IReadOnlyList<TItem> List { get; } = list;

        public override bool Equals(object? obj) => obj is ListKey other && ReferenceEquals(other.List, List);

        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(List);
    }

    internal static readonly Context<ComboboxData<TItem>?> Context = new("BlaizioNw.ComboboxData", null);

    internal static string Key(ComboboxData<TItem>? data, TItem item) =>
        data is not null ? data.ItemToStringValue(item) : item?.ToString() ?? "";
}

/// <summary>
/// Styled, data-driven combobox over <see cref="BaseCombobox"/>, which works in strings. Give it
/// <see cref="Items"/> and an <see cref="ItemToStringValue"/> (default <c>ToString</c>); the typed parts
/// (list, item, collection, value, chip) map items to keys and back. Renders no element of its own.
/// </summary>
public sealed class BzCombobox<TItem> : Component
{
    /// <summary>The items; a signal (or <c>new Prop&lt;...&gt;(() =&gt; ...)</c>) re-renders the list when it changes.</summary>
    public Prop<IReadOnlyList<TItem>> Items { get; set; } = new(Array.Empty<TItem>());

    public Func<TItem, string>? ItemToStringValue { get; set; }

    /// <summary>Controlled selected item (single-select).</summary>
    public Signal<TItem?>? Value { get; set; }

    public TItem? DefaultValue { get; set; }

    public Action<TItem?>? OnValueChange { get; set; }

    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    /// <summary>Controlled selected items (multi-select).</summary>
    public Signal<IReadOnlyList<TItem>>? Values { get; set; }

    public IReadOnlyList<TItem>? DefaultValues { get; set; }

    public Action<IReadOnlyList<TItem>>? OnValuesChange { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Signal<string?>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string?>? OnSearchChange { get; set; }

    public bool ShouldFilter { get; set; } = true;

    public Func<string, string, IReadOnlyList<string>?, bool>? FilterPredicate { get; set; }

    public bool AutoHighlight { get; set; }

    public bool Loop { get; set; }

    public string? Label { get; set; }

    public bool Disabled { get; set; }

    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var itemsSource = Items;
        var toString = ItemToStringValue ?? (i => i?.ToString() ?? "");
        var (value, onValueChange, values, onValuesChange) = (Value, OnValueChange, Values, OnValuesChange);

        // Selected items by key: an earlier pick stays recoverable when it is no longer in Items.
        var picked = new Dictionary<string, TItem>(StringComparer.Ordinal);
        bool IsSet(TItem? item) => item is not null && !EqualityComparer<TItem?>.Default.Equals(item, default);
        string? Key(TItem? item)
        {
            if (!IsSet(item))
            {
                return null;
            }

            var key = toString(item!);
            picked[key] = item!;
            return key;
        }

        bool TryFind(string key, out TItem item)
        {
            foreach (var candidate in itemsSource.Value ?? Array.Empty<TItem>())
            {
                if (string.Equals(toString(candidate), key, StringComparison.Ordinal))
                {
                    item = candidate;
                    return true;
                }
            }

            return picked.TryGetValue(key, out item!);
        }

        TItem? Find(string key) => TryFind(key, out var item) ? item : default;

        // The engine always gets string signals it owns through these bridges; a typed signal the
        // caller holds is mirrored into them, and each pick is mirrored back.
        var baseValue = new Signal<string?>(Key(value is not null ? value.Peek() : DefaultValue));
        var baseValues = new Signal<IReadOnlyList<string>>(
            ((values is not null ? values.Peek() : DefaultValues) ?? Array.Empty<TItem>())
                .Select(Key).Where(k => k is not null).Select(k => k!).ToList());
        if (value is not null)
        {
            _ = new Effect(() =>
            {
                var key = Key(value.Value);
                if (baseValue.Peek() != key)
                {
                    baseValue.Value = key;
                }
            });
        }

        if (values is not null)
        {
            _ = new Effect(() =>
            {
                var keys = values.Value.Select(Key).Where(k => k is not null).Select(k => k!).ToList();
                if (!baseValues.Peek().SequenceEqual(keys))
                {
                    baseValues.Value = keys;
                }
            });
        }

        void BaseValueChanged(string? key)
        {
            var item = key is not null && TryFind(key, out var found) ? found : default;
            if (value is not null)
            {
                value.Value = item;
            }

            onValueChange?.Invoke(item);
        }

        void BaseValuesChanged(IReadOnlyList<string> keys)
        {
            // Found, not "not null": for a value-type TItem a miss is dropped, not sent as default.
            var list = new List<TItem>(keys.Count);
            foreach (var key in keys)
            {
                if (TryFind(key, out var item))
                {
                    list.Add(item);
                }
            }

            if (values is not null)
            {
                values.Value = list;
            }

            onValuesChange?.Invoke(list);
        }

        Provide(ComboboxData<TItem>.Context, new ComboboxData<TItem>(itemsSource, toString, Find));
        return new BaseCombobox
        {
            Value = baseValue,
            OnValueChange = BaseValueChanged,
            SelectionMode = SelectionMode,
            Values = baseValues,
            OnValuesChange = BaseValuesChanged,
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OnOpenChange,
            Search = Search,
            DefaultSearch = DefaultSearch,
            OnSearchChange = OnSearchChange,
            ShouldFilter = ShouldFilter,
            FilterPredicate = FilterPredicate,
            AutoHighlight = AutoHighlight,
            Loop = Loop,
            Label = Label,
            Disabled = Disabled,
            Name = Name,
            ChildContent = ChildContent,
        }.Render();
    }
}

/// <summary>
/// The autocomplete field: the headless input in an InputGroup shell with a trailing addon holding the
/// chevron trigger and, optionally, a clear button. The shell is the popup's anchor unless
/// <see cref="Anchor"/> is off (an input inside a popup opened from a trigger).
/// </summary>
public sealed class BzComboboxInput : Component
{
    public string? Placeholder { get; set; }

    public bool ShowTrigger { get; set; } = true;

    public bool ShowClear { get; set; }

    public bool Anchor { get; set; } = true;

    /// <summary>Classes for the InputGroup shell.</summary>
    public string? Class { get; set; }

    /// <summary>Extra addons inside the group (a leading icon).</summary>
    public Slot? ChildContent { get; set; }

    // The styled Input's classes plus the input-group-input overrides; the shell owns the box.
    private const string InputClasses =
        "bz-input bz-input-group-input flex-1 w-full min-w-0 outline-none " +
        "file:inline-flex file:border-0 file:bg-transparent file:text-foreground " +
        "placeholder:text-muted-foreground disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50";

    private const string GroupClasses =
        "bz-input-group group/input-group relative flex w-full min-w-0 items-center outline-none has-[>textarea]:h-auto";

    private const string AddonClasses =
        "bz-input-group-addon flex cursor-text items-center justify-center select-none " +
        "bz-input-group-addon-align-inline-end order-last";

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        return Div(
            Attr("role", "group"),
            Attr("data-slot", "input-group"),
            Class(Tw.Merge(GroupClasses, "bz-combobox-input w-auto", Class)),
            Anchor ? Attr("data-bz-combobox-anchor", combobox.AnchorId) : Spread(),
            new BaseComboboxInput
            {
                ShowsValue = Anchor,
                Anchor = false,
                Placeholder = Placeholder,
                Attributes = [Attr("data-slot", "input-group-control"), Class(InputClasses), Splat(Attributes)],
            },
            Div(
                Attr("role", "group"),
                Attr("data-slot", "input-group-addon"),
                Attr("data-align", "inline-end"),
                Class(AddonClasses),
                ShowTrigger ? new BzComboboxTrigger { Attributes = [Class("group-has-data-[slot=combobox-clear]/input-group:hidden")] } : Spread(),
                ShowClear ? new BzComboboxClear() : Spread()),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The bare input among a multi-select's chips; borderless, and not the anchor (the chips box is).</summary>
public sealed class BzComboboxChipsInput : Component
{
    public string? Placeholder { get; set; }

    protected override Node Build() => new BaseComboboxInput
    {
        Anchor = false,
        Placeholder = Placeholder,
        Attributes =
        [
            Attr("data-slot", "combobox-chip-input"),
            Class("bz-combobox-chip-input placeholder:text-muted-foreground min-w-16 flex-1 bg-transparent outline-none"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>
/// The floating popup: as wide as its anchor (a little wider for the check), capped to the room left
/// to the viewport edge. <c>data-chips</c> lets the style pin it to the chips box.
/// </summary>
public sealed class BzComboboxContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 6;

    public double AlignOffset { get; set; }

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-combobox-content group/combobox-content fixed z-50 overflow-hidden outline-none " +
        "w-[var(--bz-anchor-width)] min-w-[calc(var(--bz-anchor-width)+1.75rem)] max-w-[var(--bz-available-width)] " +
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        return new BaseComboboxContent
        {
            Side = Side,
            Align = Align,
            SideOffset = SideOffset,
            AlignOffset = AlignOffset,
            Inline = Inline,
            ChildContent = ChildContent,
            Attributes =
            [
                Attr("data-slot", "combobox-content"),
                Attr("data-chips", combobox.Multiple ? "true" : "false"),
                Primitive.Splat(Attributes, BaseClasses),
            ],
        }.Render();
    }
}

/// <summary>The scrolling listbox, templated over the root's items: one item template maps across the data.</summary>
public sealed class BzComboboxList<TItem> : Component
{
    /// <summary>The template for one item.</summary>
    public Slot<TItem>? ChildContent { get; set; }

    /// <summary>Static children instead of a template (groups of <see cref="BzComboboxCollection{TItem}"/>).</summary>
    public Slot? Content { get; set; }

    protected override Node Build()
    {
        var data = Use(ComboboxData<TItem>.Context);
        var template = ChildContent;
        var content = Content;
        return new BaseComboboxList
        {
            Attributes = [Attr("data-slot", "combobox-list"), Primitive.Splat(Attributes, "bz-combobox-list")],
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Spread() : content,
                template is null || data is null ? Spread() : ComboboxData<TItem>.Render(() => data.Items, template),
            }),
        }.Render();
    }
}

/// <summary>
/// The items within a group: iterates the group's own <see cref="Items"/> and provides their own
/// key function, so a grouped combobox can nest one item type under another.
/// </summary>
public sealed class BzComboboxCollection<TItem> : Component
{
    /// <summary>The group's items; a signal re-renders them when it changes.</summary>
    public Prop<IReadOnlyList<TItem>> Items { get; set; } = new(Array.Empty<TItem>());

    public Func<TItem, string>? ItemToStringValue { get; set; }

    public Slot<TItem>? ChildContent { get; set; }

    protected override Node Build()
    {
        var items = Items;
        var toString = ItemToStringValue ?? (i => i?.ToString() ?? "");
        TItem? Find(string key)
        {
            foreach (var item in items.Value ?? Array.Empty<TItem>())
            {
                if (string.Equals(toString(item), key, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return default;
        }

        var data = new ComboboxData<TItem>(items, toString, Find);
        Provide(ComboboxData<TItem>.Context, data);
        var template = ChildContent;
        return template is null ? Contents.Of([], null) : ComboboxData<TItem>.Render(() => data.Items, template);
    }
}

/// <summary>One option; its typed value maps to the engine's key. A trailing check shows while it is chosen.</summary>
public sealed class BzComboboxItem<TItem> : Component
{
    public TItem Value { get; set; } = default!;

    public IReadOnlyList<string>? Keywords { get; set; }

    public bool Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-combobox-item relative flex w-full cursor-default select-none items-center outline-none " +
        "data-disabled:pointer-events-none data-disabled:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0 " + BzCommandItem.HiddenWins;

    protected override Node Build()
    {
        var data = Use(ComboboxData<TItem>.Context);
        return new BaseComboboxItem
        {
            Value = ComboboxData<TItem>.Key(data, Value),
            Keywords = Keywords,
            Disabled = Disabled,
            ChildContent = ChildContent,
            // The parent owns the check: the same markup a BaseComboboxItemIndicator renders, without a
            // component per item.
            SelectedIndicator = new Slot<bool>(selected => selected
                ? Span(
                    Attr("aria-hidden", "true"),
                    Attr("data-bz-combobox-item-indicator", ""),
                    Attr("data-selected", ""),
                    Class("bz-combobox-item-indicator"),
                    new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-4")] })
                : Spread()),
            Attributes = [Attr("data-slot", "combobox-item"), Primitive.Splat(Attributes, BaseClasses)],
        }.Render();
    }
}

/// <summary>
/// The display of the selection. Without a template, the selected text; with <see cref="Selection"/>,
/// the selected items (a multi-select maps them to chips).
/// </summary>
public sealed class BzComboboxValue<TItem> : Component
{
    public Slot<IReadOnlyList<TItem>>? Selection { get; set; }

    public Slot? ChildContent { get; set; }

    public string? Placeholder { get; set; }

    public Slot? PlaceholderContent { get; set; }

    protected override Node Build()
    {
        var data = Use(ComboboxData<TItem>.Context);
        var selection = Selection;
        return new BaseComboboxValue
        {
            ChildContent = ChildContent,
            Placeholder = Placeholder,
            PlaceholderContent = PlaceholderContent,
            Selection = selection is null
                ? null
                : new Slot<IReadOnlyList<string>>(values => selection.With(
                    data is null
                        ? Array.Empty<TItem>()
                        : values.Select(data.FindItem).Where(i => i is not null).Select(i => i!).ToList())),
        }.Render();
    }
}

/// <summary>The bordered box holding a multi-select's chips and its input; the popup's anchor.</summary>
public sealed class BzComboboxChips : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseComboboxChips
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-chips"), Primitive.Splat(Attributes, "bz-combobox-chips")],
    }.Render();
}

/// <summary>One token for a selected item, with a trailing remove button unless <see cref="ShowRemove"/> is off.</summary>
public sealed class BzComboboxChip<TItem> : Component
{
    public TItem Value { get; set; } = default!;

    public bool ShowRemove { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var data = Use(ComboboxData<TItem>.Context);
        var child = ChildContent;
        var showRemove = ShowRemove;
        return new BaseComboboxChip
        {
            Value = ComboboxData<TItem>.Key(data, Value),
            Attributes =
            [
                Attr("data-slot", "combobox-chip"),
                Primitive.Splat(
                    Attributes,
                    "bz-combobox-chip has-disabled:pointer-events-none has-disabled:cursor-not-allowed has-disabled:opacity-50"),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                showRemove ? new BzComboboxChipRemove() : Spread(),
            }),
        }.Render();
    }
}

/// <summary>The X on a chip: drops its value and focuses the input.</summary>
public sealed class BzComboboxChipRemove : Component
{
    protected override Node Build() => new BaseComboboxChipRemove
    {
        Attributes =
        [
            Attr("data-slot", "combobox-chip-remove"),
            Primitive.Splat(
                Attributes,
                "bz-combobox-chip-remove inline-flex items-center justify-center rounded-sm outline-none " +
                "[&_svg]:pointer-events-none [&_svg]:shrink-0"),
        ],
        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-3.5")] }),
    }.Render();
}

/// <summary>The X that clears the whole selection, shown while something is selected.</summary>
public sealed class BzComboboxClear : Component
{
    protected override Node Build() => new BaseComboboxClear
    {
        Attributes =
        [
            Attr("data-slot", "combobox-clear"),
            Primitive.Splat(
                Attributes,
                "bz-combobox-clear inline-flex size-6 shrink-0 items-center justify-center rounded-md " +
                "text-muted-foreground outline-none transition-colors hover:bg-accent hover:text-accent-foreground " +
                "disabled:pointer-events-none disabled:opacity-50"),
        ],
        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("bz-combobox-clear-icon pointer-events-none size-4")] }),
    }.Render();
}

/// <summary>
/// The button that toggles the popup: the chevron beside an input, or (with <see cref="Anchor"/> and a
/// <see cref="BzComboboxValue{TItem}"/> inside) a standalone opener. Always ends with a chevron.
/// </summary>
public sealed class BzComboboxTrigger : Component
{
    public bool Anchor { get; set; }

    /// <summary>The name of a chevron-only trigger. Ignored when there is content.</summary>
    public string AriaLabel { get; set; } = "Show options";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var child = ChildContent;
        return new BaseComboboxTrigger
        {
            Anchor = Anchor,
            Attributes =
            [
                Attr("data-slot", "combobox-trigger"),
                child is null ? Attr("aria-label", AriaLabel) : Spread(),
                Primitive.Splat(
                    Attributes,
                    "bz-combobox-trigger inline-flex size-6 shrink-0 items-center justify-center rounded-md " +
                    "text-muted-foreground outline-none transition-colors hover:bg-accent hover:text-accent-foreground " +
                    "disabled:pointer-events-none disabled:opacity-50"),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                new BzIcon { Icon = BzGlyphs.ChevronDown, Attributes = [Class("bz-combobox-trigger-icon pointer-events-none")] },
            }),
        }.Render();
    }
}

/// <summary>The "no results" message, shown while a search matches nothing.</summary>
public sealed class BzComboboxEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseComboboxEmpty
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "combobox-empty"),
            Primitive.Splat(Attributes, "bz-combobox-empty text-muted-foreground flex w-full justify-center py-3 text-center text-sm"),
        ],
    }.Render();
}

/// <summary>A labelled section of options, hidden while a search leaves it empty.</summary>
public sealed class BzComboboxGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseComboboxGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-group"), Primitive.Splat(Attributes, "bz-combobox-group " + BzCommandItem.HiddenWins)],
    }.Render();
}

/// <summary>A group's small muted heading.</summary>
public sealed class BzComboboxLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseComboboxGroupLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-label"), Primitive.Splat(Attributes, "bz-combobox-label")],
    }.Render();
}

/// <summary>A thin rule between groups, hidden while a search is filtering.</summary>
public sealed class BzComboboxSeparator : Component
{
    protected override Node Build() => new BaseComboboxSeparator
    {
        Attributes = [Attr("data-slot", "combobox-separator"), Primitive.Splat(Attributes, "bz-combobox-separator " + BzCommandItem.HiddenWins)],
    }.Render();
}
