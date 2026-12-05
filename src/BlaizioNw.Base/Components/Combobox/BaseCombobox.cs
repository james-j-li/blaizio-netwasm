// Port of Blaizio.Base/Components/Combobox.
// Left out: the module warm-up's JSDisconnectedException handling (Blazor Server) - the warm-up is a
// BzScripts.Preload; OnParametersSet state reconciliation (Controllable reads the signals you pass);
// OnExitComplete (no presence callback); RequiresInteractivity; the obsolete KeepMounted alias of
// BaseComboboxItemIndicator.KeepRendered. BaseHiddenInput is not ported: the hidden inputs are written
// here. Changed: the parts that render only in some states (the clear button, the value's placeholder,
// the empty state) sit in a display:contents span, since NetWasm.UI's When is not a node of its own.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What an item registers with its combobox: its searchable text and its group.</summary>
public sealed record ComboboxItemRegistration(string Id, string Value, IReadOnlyList<string>? Keywords, string? GroupId);

/// <summary>
/// What a <see cref="BaseCombobox"/> shares with its parts: a select's selection and open state fused
/// with a command's search and item filter.
/// </summary>
public sealed class ComboboxContext
{
    internal static readonly Context<ComboboxContext> Context = new("BlaizioNw.Combobox");

    private readonly Controllable<string?> _value;
    private readonly Controllable<IReadOnlyList<string>> _values;
    private readonly Controllable<bool> _open;
    private readonly Controllable<string?> _query;
    private readonly bool _queryControlled;
    private readonly bool _shouldFilter;
    private readonly Func<string, string, IReadOnlyList<string>?, bool> _match;
    private readonly IBzScripts _scripts;

    // Whether the input text is a search in progress (typed since the last open or pick) rather than an
    // echo of the chosen value. A controlled query is always a search.
    private readonly Signal<bool> _typed;

    private readonly Dictionary<string, ComboboxItemRegistration> _items = new(StringComparer.Ordinal);
    private readonly Signal<int> _version = new(0);
    private readonly HashSet<string> _visibleItems = new(StringComparer.Ordinal);
    private readonly HashSet<string> _visibleGroups = new(StringComparer.Ordinal);
    private int _computedVersion = -1;
    private string? _computedQuery;
    private bool _computedTyping;
    private bool _filtering;
    private int _count;

    internal ComboboxContext(
        string baseId,
        bool multiple,
        Controllable<string?> value,
        Controllable<IReadOnlyList<string>> values,
        Controllable<bool> open,
        Controllable<string?> query,
        bool queryControlled,
        bool typed,
        bool shouldFilter,
        Func<string, string, IReadOnlyList<string>?, bool>? filter,
        bool autoHighlight,
        bool loop,
        string? label,
        bool disabled,
        IBzScripts scripts)
    {
        AnchorId = baseId;
        ListId = baseId + "-list";
        InputId = baseId + "-input";
        Multiple = multiple;
        _value = value;
        _values = values;
        _open = open;
        _query = query;
        _queryControlled = queryControlled;
        _typed = new Signal<bool>(typed);
        _shouldFilter = shouldFilter;
        _match = filter ?? CommandFilter.Matches;
        AutoHighlight = autoHighlight;
        Loop = loop;
        Label = label;
        Disabled = disabled;
        _scripts = scripts;
    }

    public bool Multiple { get; }

    public bool AutoHighlight { get; }

    public bool Loop { get; }

    public string? Label { get; }

    public bool Disabled { get; }

    public string ListId { get; }

    public string InputId { get; }

    /// <summary>The value of the anchor's <c>data-bz-combobox-anchor</c>.</summary>
    public string AnchorId { get; }

    public string AnchorSelector => "[data-bz-combobox-anchor='" + AnchorId + "']";

    /// <summary>The single selected value (tracked); <see langword="null"/> when nothing is selected or when multiple.</summary>
    public string? Value => Multiple ? null : _value.Value;

    /// <summary>Every selected value in selection order (tracked).</summary>
    public IReadOnlyList<string> Selected => Multiple
        ? _values.Value
        : _value.Value is { } v ? new[] { v } : Array.Empty<string>();

    public bool HasSelection => Selected.Count > 0;

    public bool IsSelected(string value) => Multiple ? _values.Value.Contains(value) : _value.Value == value;

    /// <summary>Whether the popup is open (tracked).</summary>
    public bool Open => _open.Value;

    internal bool PeekOpen => _open.Signal.Peek();

    /// <summary>The input text (tracked).</summary>
    public string Search => _query.Value ?? "";

    /// <summary>Whether the input holds a search in progress rather than the chosen value (tracked).</summary>
    public bool Typed => _typed.Value || _queryControlled;

    /// <summary>Whether a search is narrowing the list (tracked).</summary>
    public bool IsFiltering => _shouldFilter && Typed && !string.IsNullOrWhiteSpace(Search);

    /// <summary>Single: picks and closes. Multiple: toggles, ends the search and stays open.</summary>
    public void Select(string value)
    {
        if (Multiple)
        {
            var current = _values.Signal.Peek();
            _values.Set(current.Contains(value) ? current.Where(v => v != value).ToList() : current.Concat(new[] { value }).ToList());
            _typed.Value = false;
            _query.Set("");
            return;
        }

        _value.Set(value);
        RequestClose();
    }

    /// <summary>Removes a value (a chip's remove button).</summary>
    public void Deselect(string value)
    {
        if (Multiple)
        {
            var current = _values.Signal.Peek();
            if (current.Contains(value))
            {
                _values.Set(current.Where(v => v != value).ToList());
            }

            return;
        }

        if (_value.Signal.Peek() == value)
        {
            _value.Set(null);
        }
    }

    /// <summary>The clear button: drops the whole selection and the query, then focuses the input.</summary>
    public void ClearSelection()
    {
        if (Multiple)
        {
            _values.Set(Array.Empty<string>());
        }
        else
        {
            _value.Set(null);
        }

        _typed.Value = false;
        _query.Set("");
        FocusInput();
    }

    /// <summary>Focuses the input and selects its text.</summary>
    public void FocusInput() => _scripts.Call("combobox", "focusInput", new BzArgs().String(InputId));

    /// <summary>
    /// Opens the popup. Any search in progress ends: the list shows every item, and a single-select keeps
    /// its value in the input, selected, so the first keystroke replaces it.
    /// </summary>
    public void RequestOpen()
    {
        if (_open.Signal.Peek() || Disabled)
        {
            return;
        }

        _typed.Value = false;
        if (!_queryControlled)
        {
            _query.Set("");
        }

        _open.Set(true);

        // Once the popup is in the DOM, unless the open came from typing (a live query to keep).
        Deferred.AfterFlush(() =>
        {
            if (_open.Signal.Peek() && !_typed.Peek() && !_queryControlled)
            {
                FocusInput();
            }
        });
    }

    /// <summary>Closes the popup; the abandoned query goes, so the input shows the chosen value again.</summary>
    public void RequestClose()
    {
        if (!_open.Signal.Peek())
        {
            return;
        }

        _typed.Value = false;
        _open.Set(false);
        if (!_queryControlled)
        {
            _query.Set("");
        }
    }

    public void SetOpen(bool open)
    {
        if (open)
        {
            RequestOpen();
        }
        else
        {
            RequestClose();
        }
    }

    /// <summary>The user typed: the text becomes a search. Emptying a single-select's field deselects.</summary>
    public void UserTyped(string? value)
    {
        _typed.Value = true;
        _query.Set(value);
        if (!Multiple && string.IsNullOrEmpty(value) && _value.Signal.Peek() is not null)
        {
            _value.Set(null);
        }
    }

    /// <summary>Whether the item matches the search (tracked).</summary>
    public bool IsItemVisible(string id)
    {
        Compute();
        return _visibleItems.Contains(id);
    }

    /// <summary>Whether the group has a matching item; every group shows while not filtering (tracked).</summary>
    public bool IsGroupVisible(string id)
    {
        Compute();
        return !_filtering || _visibleGroups.Contains(id);
    }

    public int ResultCount()
    {
        Compute();
        return _count;
    }

    internal void Register(ComboboxItemRegistration registration)
    {
        _items[registration.Id] = registration;
        _version.Value = _version.Peek() + 1;
    }

    internal void Unregister(string id)
    {
        if (_items.Remove(id))
        {
            _version.Value = _version.Peek() + 1;
        }
    }

    private void Compute()
    {
        // While closed (the exit animation included) the visible set stays as it was: dropping the query
        // on close must not un-filter the list as it fades. The next open recomputes.
        if (!_open.Value && _computedVersion >= 0)
        {
            return;
        }

        var version = _version.Value;
        var query = Search;
        var typing = Typed;
        if (_computedVersion == version && _computedQuery == query && _computedTyping == typing)
        {
            return;
        }

        _computedVersion = version;
        _computedQuery = query;
        _computedTyping = typing;
        _visibleItems.Clear();
        _visibleGroups.Clear();
        _filtering = _shouldFilter && typing && !string.IsNullOrWhiteSpace(query);
        _count = 0;
        foreach (var registration in _items.Values)
        {
            if (_filtering && !_match(query, registration.Value, registration.Keywords))
            {
                continue;
            }

            _visibleItems.Add(registration.Id);
            _count++;
            if (registration.GroupId is { } group)
            {
                _visibleGroups.Add(group);
            }
        }
    }

    /// <summary>The combobox this part is inside. Throws outside one. Call while building.</summary>
    public static ComboboxContext Current => Use(Context);
}

/// <summary>
/// An autocomplete input over a filtered listbox. Renders nothing of its own beyond the hidden form
/// inputs. Focus stays in the input; the highlighted option is virtual (<c>aria-activedescendant</c>,
/// owned by ts/combobox.js). Non-modal: Escape, Tab, an outside press or a single-select pick dismisses it.
/// </summary>
public sealed class BaseCombobox : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Controlled input text. A controlled search always filters (you own the text).</summary>
    public Signal<string?>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string?>? OnSearchChange { get; set; }

    /// <summary>Set <see langword="false"/> to decide the visible items yourself (a server search).</summary>
    public bool ShouldFilter { get; set; } = true;

    public Func<string, string, IReadOnlyList<string>?, bool>? FilterPredicate { get; set; }

    /// <summary>Highlight the first match as the user types, so Enter picks it.</summary>
    public bool AutoHighlight { get; set; }

    public bool Loop { get; set; }

    /// <summary>Accessible name for the input and the list.</summary>
    public string? Label { get; set; }

    public bool Disabled { get; set; }

    /// <summary>The form field name: hidden inputs post the selected value(s). Unset renders none.</summary>
    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = new ComboboxContext(
            UseId("bz-combobox"),
            SelectionMode == SelectionMode.Multiple,
            new Controllable<string?>(Value, DefaultValue, OnValueChange),
            new Controllable<IReadOnlyList<string>>(Values, DefaultValues ?? Array.Empty<string>(), OnValuesChange),
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange),
            new Controllable<string?>(Search, DefaultSearch, OnSearchChange),
            Search is not null,
            // A seeded search is a search in progress: the list starts filtered by it.
            !string.IsNullOrEmpty(DefaultSearch),
            ShouldFilter,
            FilterPredicate,
            AutoHighlight,
            Loop,
            Label,
            Disabled,
            BzScripts.Current);
        Provide(ComboboxContext.Context, combobox);
        BzScripts.Preload(["positioning", "dismissableLayer", "combobox"]);
        var child = ChildContent;
        var name = Name;
        var disabled = Disabled;
        return Contents.Of(Attributes, new Slot(() => new Content[]
        {
            child is null ? Spread() : child,
            name is null
                ? Spread()
                : Each(
                    () => combobox.Selected,
                    v => v,
                    v => Input(Attr("type", "hidden"), Attr("name", name), Attr("value", v), disabled ? Attr("disabled", "") : Spread())),
        }));
    }
}

internal static class ComboboxParts
{
    public static Content Dir() => BaseDirectionProvider.Current is { } d ? Attr("dir", d.ToAttribute()) : Spread();

    // Native disabled only exists on a real button; a RenderAs element gets the ARIA and data signal.
    public static Content Disabled(ComboboxContext combobox, bool asOther) =>
        !combobox.Disabled ? Spread()
        : asOther ? Spread(Attr("aria-disabled", "true"), Attr("data-disabled", ""))
        : Attr("disabled", "");
}

/// <summary>
/// The text box: <c>role="combobox"</c>, keeping focus while the user types. Clicking, typing or
/// ArrowDown opens the popup (a Tab that only focuses it does not); Escape and Tab close it; in a
/// multi-select, Backspace on an empty query removes the last chip. A single-select primary field echoes
/// the chosen value until a search is in progress.
/// </summary>
public sealed class BaseComboboxInput : Component
{
    public string? Placeholder { get; set; }

    /// <summary>Echo the chosen value while no search is in progress. Off for a search box inside the popup.</summary>
    public bool ShowsValue { get; set; } = true;

    /// <summary>Carry the anchor the popup positions against. Defaults to single-select only (chips anchor a multi-select).</summary>
    public bool? Anchor { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var showsValue = ShowsValue;
        var isAnchor = Anchor ?? !combobox.Multiple;
        return Input(
            Attr("type", "text"),
            Id(combobox.InputId),
            Attr("role", "combobox"),
            Value(() => showsValue && !combobox.Multiple && !combobox.Typed ? combobox.Value ?? "" : combobox.Search),
            Placeholder is { } placeholder ? Attr("placeholder", placeholder) : Spread(),
            Attr("autocomplete", "off"),
            Attr("autocorrect", "off"),
            Attr("autocapitalize", "none"),
            Attr("spellcheck", "false"),
            Attr("aria-expanded", () => Primitive.Aria(combobox.Open)),
            Attr("aria-controls", combobox.ListId),
            Attr("aria-autocomplete", "list"),
            combobox.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("data-bz-combobox-input", ""),
            ComboboxParts.Dir(),
            isAnchor ? Attr("data-bz-combobox-anchor", combobox.AnchorId) : Spread(),
            combobox.Disabled ? Attr("disabled", "disabled") : Spread(),
            Splat(Attributes),
            OnInput(e =>
            {
                combobox.RequestOpen();
                combobox.UserTyped(e.Value);
            }),
            OnClick(combobox.RequestOpen),
            OnKeyDown(e =>
            {
                var open = combobox.PeekOpen;
                if (e.Key is "ArrowDown" or "ArrowUp" && !open)
                {
                    combobox.RequestOpen();
                }
                else if (e.Key is "Escape" or "Tab" && open)
                {
                    combobox.RequestClose();
                }
                else if (e.Key == "Backspace" && combobox.Multiple && combobox.Search.Length == 0)
                {
                    var selected = combobox.Selected;
                    if (selected.Count > 0)
                    {
                        combobox.Deselect(selected[selected.Count - 1]);
                    }
                }
            }));
    }
}

/// <summary>
/// The floating popup holding the empty state and the list, anchored to the input (or the chips or a
/// trigger). It renders on open and is removed after its exit animation; focus never enters it.
/// </summary>
public sealed class BaseComboboxContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 6;

    public double AlignOffset { get; set; }

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var dir = BaseDirectionProvider.Current;
        var attributes = Attributes;
        var child = ChildContent;
        var placement = new FloatingOptions(Side, Align, SideOffset, AlignOffset);
        var inline = Inline;
        const string initialStyle = "position:fixed;top:0;left:0;visibility:hidden";

        Node Surface()
        {
            var side = new Signal<string>(placement.Side.ToAttribute());
            var align = new Signal<string>(placement.Align.ToAttribute());
            var el = Div(
                Id(combobox.AnchorId + "-content"),
                Attr("data-bz-combobox-content", ""),
                Attr("data-state", () => Primitive.OpenState(combobox.Open)),
                Attr("data-side", () => side.Value),
                Attr("data-align", () => align.Value),
                !inline && dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
                Style(initialStyle),
                Html.Splat(attributes, null, initialStyle),
                child is null ? Spread() : child);
            AnimatedFloating.Attach(
                combobox.AnchorSelector,
                el,
                placement,
                (s, a) =>
                {
                    side.Value = s;
                    align.Value = a;
                });
            // Escape and Tab are the input's keys; the layer reports outside presses.
            Surfaces.DismissableLayer(
                el,
                combobox.RequestClose,
                combobox.AnchorSelector,
                dismissOnEscape: false,
                dismissOnOutsidePress: true,
                dismissOnScroll: false);
            return el;
        }

        var surface = When(() => combobox.Open, Surface).AnimateExit();
        return inline
            ? Contents.Of([], new Slot(() => surface))
            : Contents.Of([], new Slot(() => Portal("body", surface)));
    }
}

/// <summary>The scrolling listbox in the popup; attaches ts/combobox.js (navigation, the virtual highlight).</summary>
public sealed class BaseComboboxList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var scripts = BzScripts.Current;
        var el = Div(
            Id(combobox.ListId),
            Attr("role", "listbox"),
            combobox.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("data-bz-combobox-list", ""),
            ComboboxParts.Dir(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("combobox", "createCombobox", new BzArgs()
            .Element(el)
            .Object(o => o
                .Name("inputId").String(combobox.InputId)
                .Name("loop").Bool(combobox.Loop)
                .Name("autoHighlight").Bool(combobox.AutoHighlight))));
        OnCleanup(() => handle?.Dispose());
        return el;
    }
}

/// <summary>An item's state, for a nested <see cref="BaseComboboxItemIndicator"/>.</summary>
public sealed class ComboboxItemContext
{
    internal static readonly Context<ComboboxItemContext?> Context = new("BlaizioNw.ComboboxItem", null);

    private readonly Func<bool> _selected;

    internal ComboboxItemContext(Func<bool> selected) => _selected = selected;

    /// <summary>Whether the item is chosen (tracked).</summary>
    public bool Selected => _selected();
}

/// <summary>
/// A selectable option (<c>role="option"</c>). It registers its value for filtering and is <c>hidden</c>
/// while it does not match. A click (or Enter on the highlighted option) picks it. The chosen state is
/// <c>aria-selected</c> and <c>data-selected</c>; the virtual highlight is ts/combobox.js's.
/// </summary>
public sealed class BaseComboboxItem : Component
{
    public string Value { get; set; } = "";

    public IReadOnlyList<string>? Keywords { get; set; }

    public bool Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    /// <summary>Renders the check from the chosen state. Without it, a nested <see cref="BaseComboboxItemIndicator"/> reads it.</summary>
    public Slot<bool>? SelectedIndicator { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var group = Use(BaseComboboxGroup.GroupContext);
        var id = UseId("bz-combobox-item");
        var value = Value;
        var disabled = Disabled;
        bool Chosen() => combobox.IsSelected(value);
        combobox.Register(new ComboboxItemRegistration(id, value, Keywords, group));
        OnCleanup(() => combobox.Unregister(id));
        var indicator = SelectedIndicator;
        if (indicator is null)
        {
            Provide(ComboboxItemContext.Context, new ComboboxItemContext(Chosen));
        }

        return Div(
            Id(id),
            Attr("role", "option"),
            Attr("data-bz-combobox-item", ""),
            Attr("data-value", value),
            ComboboxParts.Dir(),
            Attr("aria-selected", () => Primitive.Aria(Chosen())),
            Attr("data-selected", () => Chosen() ? "" : null),
            disabled ? Spread(Attr("data-disabled", ""), Attr("aria-disabled", "true")) : Spread(),
            Attr("hidden", () => combobox.IsItemVisible(id) ? null : ""),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled)
                {
                    combobox.Select(value);
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            indicator is null
                ? Spread()
                : Each(() => new[] { Chosen() }, s => s, s => Span(Style("display:contents"), indicator.With(s))));
    }
}

/// <summary>The check on a chosen item: renders only while its item is selected, unless <see cref="KeepRendered"/>.</summary>
public sealed class BaseComboboxItemIndicator : Component
{
    /// <summary>Stay in the DOM and let the style fade it through <c>data-selected</c>.</summary>
    public bool KeepRendered { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var item = Use(ComboboxItemContext.Context);
        var keep = KeepRendered;
        var attributes = Attributes;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => When(
            () => keep || item?.Selected == true,
            () => Span(
                Attr("aria-hidden", "true"),
                Attr("data-bz-combobox-item-indicator", ""),
                Attr("data-selected", () => item?.Selected == true ? "" : null),
                Splat(attributes),
                child is null ? Spread() : child))));
    }
}

/// <summary>
/// A button that toggles the popup: the chevron beside an input, or (with <see cref="Anchor"/>) a
/// standalone opener the popup positions against.
/// </summary>
public sealed class BaseComboboxTrigger : Component
{
    public bool Anchor { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var asOther = RenderAs is not null;
        Content[] attrs =
        [
            Attr("aria-haspopup", "listbox"),
            Attr("aria-expanded", () => Primitive.Aria(combobox.Open)),
            Attr("aria-controls", combobox.ListId),
            Attr("data-state", () => Primitive.OpenState(combobox.Open)),
            Anchor ? Attr("data-bz-combobox-anchor", combobox.AnchorId) : Spread(),
            ComboboxParts.Disabled(combobox, asOther),
            asOther ? Spread() : Attr("type", "button"),
            Splat(Attributes),
            OnClick(() => combobox.SetOpen(!combobox.PeekOpen)),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>Clears the whole selection and the query, then focuses the input. Shown only while something is selected.</summary>
public sealed class BaseComboboxClear : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var renderAs = RenderAs;
        var child = ChildContent;
        Content[] attrs =
        [
            Attr("aria-label", "Clear"),
            Attr("data-bz-combobox-clear", ""),
            ComboboxParts.Disabled(combobox, renderAs is not null),
            renderAs is null ? Attr("type", "button") : Spread(),
            Splat(Attributes),
            OnClick(combobox.ClearSelection),
        ];
        return Contents.Of([], new Slot(() => When(
            () => combobox.HasSelection,
            () => Primitive.Render("button", attrs, child, renderAs))));
    }
}

/// <summary>
/// The display of the selection. With <see cref="Selection"/> it hands you the selected values (a
/// multi-select maps them to chips); otherwise the selected text, or the placeholder.
/// </summary>
public sealed class BaseComboboxValue : Component
{
    public Slot<IReadOnlyList<string>>? Selection { get; set; }

    /// <summary>Shown instead of the selected text while something is selected.</summary>
    public Slot? ChildContent { get; set; }

    public string? Placeholder { get; set; }

    public Slot? PlaceholderContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var (selection, child, placeholder, placeholderContent) = (Selection, ChildContent, Placeholder, PlaceholderContent);
        if (selection is not null)
        {
            return Contents.Of(Attributes, new Slot(() => Each(
                () => new[] { combobox.Selected },
                values => string.Join("\n", values) + "\n" + values.Count,
                values => Span(Style("display:contents"), selection.With(values)))));
        }

        return Contents.Of(Attributes, new Slot(() => When(
            () => combobox.HasSelection,
            () => child is not null ? Contents.Of([], child) : Span(Style("display:contents"), Text(() => string.Join(", ", combobox.Selected))),
            () => Contents.Of([], placeholderContent ?? (placeholder is null ? null : new Slot(() => placeholder))))));
    }
}

/// <summary>
/// The box holding a multi-select's chips and its inline input, read as one field. It is the popup's
/// anchor in chips mode.
/// </summary>
public sealed class BaseComboboxChips : Component
{
    public bool Anchor { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        return Div(
            Attr("role", "group"),
            Attr("data-bz-combobox-chips", ""),
            ComboboxParts.Dir(),
            Anchor ? Attr("data-bz-combobox-anchor", combobox.AnchorId) : Spread(),
            combobox.Disabled ? Attr("data-disabled", "") : Spread(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>One token standing for a selected value; a nested <see cref="BaseComboboxChipRemove"/> drops it.</summary>
public sealed class BaseComboboxChip : Component
{
    internal static readonly Context<string?> ChipContext = new("BlaizioNw.ComboboxChip", null);

    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        Provide(ChipContext, Value);
        return Div(
            Attr("data-bz-combobox-chip", ""),
            Attr("data-value", Value),
            ComboboxParts.Dir(),
            combobox.Disabled ? Attr("data-disabled", "") : Spread(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>A chip's remove button: drops its value and focuses the input. Out of the tab order.</summary>
public sealed class BaseComboboxChipRemove : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var chip = Use(BaseComboboxChip.ChipContext);
        var asOther = RenderAs is not null;
        Content[] attrs =
        [
            Attr("aria-label", "Remove"),
            Attr("tabindex", "-1"),
            Attr("data-bz-combobox-chip-remove", ""),
            ComboboxParts.Disabled(combobox, asOther),
            asOther ? Spread() : Attr("type", "button"),
            Splat(Attributes),
            OnClick(() =>
            {
                if (chip is not null)
                {
                    combobox.Deselect(chip);
                    combobox.FocusInput();
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>A labelled group of options (<c>role="group"</c>), <c>hidden</c> while a search leaves it nothing to show.</summary>
public sealed class BaseComboboxGroup : Component
{
    internal static readonly Context<string?> GroupContext = new("BlaizioNw.ComboboxGroup", null);

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var id = UseId("bz-combobox-group");
        Provide(GroupContext, id);
        return Div(
            Attr("role", "group"),
            Attr("aria-labelledby", id + "-label"),
            Attr("data-bz-combobox-group", ""),
            ComboboxParts.Dir(),
            Attr("hidden", () => combobox.IsGroupVisible(id) ? null : ""),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>A group's heading: the id its group is labelled by; hidden from assistive technology.</summary>
public sealed class BaseComboboxGroupLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(BaseComboboxGroup.GroupContext);
        return Div(
            group is null ? Spread() : Id(group + "-label"),
            Attr("aria-hidden", "true"),
            Attr("data-bz-combobox-group-label", ""),
            ComboboxParts.Dir(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The empty state, shown only while a search is filtering and nothing matches.</summary>
public sealed class BaseComboboxEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        var attributes = Attributes;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => When(
            () => combobox.IsFiltering && combobox.ResultCount() == 0,
            () => Div(
                Attr("role", "presentation"),
                Attr("data-bz-combobox-empty", ""),
                ComboboxParts.Dir(),
                Splat(attributes),
                child is null ? Spread() : child))));
    }
}

/// <summary>A rule between groups (<c>role="separator"</c>), hidden while a search is filtering.</summary>
public sealed class BaseComboboxSeparator : Component
{
    protected override Node Build()
    {
        var combobox = ComboboxContext.Current;
        return Div(
            Attr("role", "separator"),
            Attr("data-bz-combobox-separator", ""),
            ComboboxParts.Dir(),
            Attr("hidden", () => combobox.IsFiltering ? "" : null),
            Splat(Attributes));
    }
}
