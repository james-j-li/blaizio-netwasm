// Port of Blaizio.Base/Components/Select.
// Left out: the module warm-up's JSDisconnectedException handling (Blazor Server) - the warm-up is a
// BzScripts.Preload; OnParametersSet state reconciliation (Controllable reads the signals you pass);
// OnExitComplete (no presence callback); RequiresInteractivity (no static rendering here); the
// OverlayLayer z-index cascade. BaseHiddenInput is not ported: the hidden inputs are written here.
// Changed: SelectionMode has no None (upstream treats it as Single). A selected value is shown in the
// trigger inside a display:contents span (an option's content is a Slot, rendered where inserted).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>How a select's listbox is placed relative to its trigger.</summary>
public enum SelectPosition
{
    /// <summary>Below (or above, when it would overflow) the trigger, like a popover. The default.</summary>
    Popper,

    /// <summary>Over the trigger, with the selected option lined up on it (the native select feel).</summary>
    ItemAligned,
}

/// <summary>A selected option: its value and the content its option registered (its label).</summary>
public sealed record SelectedOption(string Value, Slot Content);

/// <summary>What a multi-select's token template receives: the selected options, and a way to remove one.</summary>
public sealed record SelectTokens(IReadOnlyList<SelectedOption> Options, Action<string> Deselect);

/// <summary>
/// What a <see cref="BaseSelect"/> shares with its parts: the selection, the open state, the ids wiring
/// the trigger to the listbox, and the option registry the trigger reads the chosen label from.
/// </summary>
public sealed class SelectContext
{
    internal static readonly Context<SelectContext> Context = new("BlaizioNw.Select");

    private readonly Controllable<string?> _value;
    private readonly Controllable<IReadOnlyList<string>> _values;
    private readonly Controllable<bool> _open;
    private readonly Dictionary<string, Slot> _items = new();
    private readonly Signal<int> _registry = new(0);
    private readonly Signal<SelectPosition> _position = new(SelectPosition.Popper);

    // Parts waiting for the rest of the select to be built (see AddOnceBuilt); null once it has been.
    private List<Action>? _waiting = new();

    internal SelectContext(
        string baseId,
        bool multiple,
        bool disabled,
        Controllable<string?> value,
        Controllable<IReadOnlyList<string>> values,
        Controllable<bool> open)
    {
        AnchorId = baseId;
        ContentId = baseId + "-content";
        TriggerId = baseId + "-trigger";
        Multiple = multiple;
        Disabled = disabled;
        _value = value;
        _values = values;
        _open = open;
    }

    public bool Multiple { get; }

    /// <summary>The whole select is disabled: the trigger is inert and the listbox cannot open.</summary>
    public bool Disabled { get; }

    public string ContentId { get; }

    public string TriggerId { get; }

    /// <summary>The value of the trigger's <c>data-bz-select-anchor</c>.</summary>
    public string AnchorId { get; }

    public string AnchorSelector => "[data-bz-select-anchor='" + AnchorId + "']";

    /// <summary>Whether the listbox is open (tracked).</summary>
    public bool Open => _open.Value;

    internal bool PeekOpen => _open.Signal.Peek();

    /// <summary>The single selected value; <see langword="null"/> when nothing is selected or when multiple.</summary>
    public string? Value => Multiple ? null : _value.Value;

    /// <summary>Every selected value in selection order (tracked).</summary>
    public IReadOnlyList<string> Selected => Multiple
        ? _values.Value
        : _value.Value is { } v ? new[] { v } : Array.Empty<string>();

    public bool HasSelection => Selected.Count > 0;

    /// <summary>How the content places itself, reported by it so the trigger can match its chevron.</summary>
    public SelectPosition Position => _position.Value;

    public bool IsSelected(string value) => Multiple ? _values.Value.Contains(value) : _value.Value == value;

    /// <summary>The selected options whose option has registered, in selection order (tracked).</summary>
    public IReadOnlyList<SelectedOption> SelectedOptions()
    {
        _ = _registry.Value;
        return Selected.Where(_items.ContainsKey).Select(v => new SelectedOption(v, _items[v])).ToList();
    }

    public void RequestOpen()
    {
        if (!Disabled)
        {
            _open.Set(true);
        }
    }

    public void RequestClose() => _open.Set(false);

    /// <summary>Single: sets the value and closes. Multiple: toggles it and stays open.</summary>
    public void Select(string value)
    {
        if (Multiple)
        {
            var current = _values.Signal.Peek();
            _values.Set(current.Contains(value) ? current.Where(v => v != value).ToList() : current.Concat(new[] { value }).ToList());
            return;
        }

        _value.Set(value);
        _open.Set(false);
    }

    /// <summary>Removes a value from the selection (a token's remove button).</summary>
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

    internal void Register(string value, Slot content)
    {
        _items[value] = content;
        _registry.Value = _registry.Peek() + 1;
    }

    internal void Unregister(string value, Slot content)
    {
        if (_items.TryGetValue(value, out var current) && ReferenceEquals(current, content))
        {
            _items.Remove(value);
            _registry.Value = _registry.Peek() + 1;
        }
    }

    internal void SetPosition(SelectPosition position) => _position.Value = position;

    /// <summary>
    /// Adds <paramref name="content"/> at the end of <paramref name="parent"/> once every part of the select has
    /// been built (at once when they already have). For a part that shows what later parts report: the trigger
    /// comes before the listbox, so while it builds no option has registered its label and the listbox has not
    /// said how it is placed. Shown reactively, those would fill in one update after the first render, and a
    /// prerendered or server-rendered page (which is written after that update) would no longer match the
    /// browser's first render when it hydrates: the trigger's label would be thrown away and built again. Built
    /// here, the first render already has them. Call while building; the content belongs to the calling
    /// component (it is disposed with it and sees its contexts).
    /// </summary>
    public void AddOnceBuilt(Element parent, Func<Content[]> content)
    {
        var owner = new Scope();
        void Add()
        {
            if (!owner.IsDisposed)
            {
                owner.Run(() => parent.Add(content()));
            }
        }

        if (_waiting is { } waiting)
        {
            waiting.Add(Add);
        }
        else
        {
            Add();
        }
    }

    /// <summary>Every part has been built: adds what <see cref="AddOnceBuilt"/> held back.</summary>
    internal void Built()
    {
        var waiting = _waiting;
        _waiting = null;
        if (waiting is not null)
        {
            foreach (var add in waiting)
            {
                add();
            }
        }
    }

    /// <summary>The select this part is inside. Throws outside one. Call while building.</summary>
    public static SelectContext Current => Use(Context);
}

/// <summary>
/// A value-picking listbox (the WAI-ARIA select-only combobox). Renders nothing of its own beyond the
/// hidden form inputs: it owns the selection and the open state. Non-modal: Escape, an outside press,
/// Tab or (single) picking an option dismisses it; a multi-select stays open while options toggle.
/// </summary>
public sealed class BaseSelect : Component
{
    /// <summary>Controlled value (single). Leave unset for uncontrolled.</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    /// <summary>Controlled values (multiple).</summary>
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Disables the whole select.</summary>
    public bool Disabled { get; set; }

    /// <summary>The form field name: hidden inputs post the selected value(s). Unset renders none.</summary>
    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var id = UseId("bz-select");
        var select = new SelectContext(
            id,
            SelectionMode == SelectionMode.Multiple,
            Disabled,
            new Controllable<string?>(Value, DefaultValue, OnValueChange),
            new Controllable<IReadOnlyList<string>>(Values, DefaultValues ?? Array.Empty<string>(), OnValuesChange),
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange));
        Provide(SelectContext.Context, select);
        BzScripts.Preload(["positioning", "dismissableLayer", "focusScope", "menu"]);
        MenuTriggerGuard.Attach(select.AnchorSelector);

        var child = ChildContent;
        var name = Name;
        var disabled = Disabled;
        return Contents.Of(Attributes, new Slot(() => new Content[]
        {
            child is null ? Spread() : child,
            // Built after the parts above: the trigger's label and chevron go in now (AddOnceBuilt).
            new Slot(() =>
            {
                select.Built();
                return Array.Empty<Content>();
            }),
            name is null
                ? Spread()
                : Each(
                    () => select.Selected,
                    v => v,
                    v => Input(
                        Attr("type", "hidden"),
                        Attr("name", name),
                        Attr("value", v),
                        disabled ? Attr("disabled", "") : Spread())),
        }));
    }
}

/// <summary>
/// The button that opens the listbox: <c>role="combobox"</c>. A click toggles it; ArrowDown / ArrowUp
/// open it. However it opens, focus lands on the selected option (or the first). In a multi-select,
/// Backspace / Delete removes the last token. <c>data-placeholder</c> marks it while nothing is selected.
/// </summary>
public sealed class BaseSelectTrigger : Component
{
    /// <summary>The trigger's accessible name (what is being chosen). A combobox takes none from its value.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Id of the element naming the trigger (takes precedence over <see cref="AriaLabel"/>).</summary>
    public string? AriaLabelledBy { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        var asOther = RenderAs is not null;
        Content[] attrs =
        [
            Id(select.TriggerId),
            Attr("data-bz-select-anchor", select.AnchorId),
            Attr("role", "combobox"),
            AriaLabel is { } label ? Attr("aria-label", label) : Spread(),
            AriaLabelledBy is { } labelledBy ? Attr("aria-labelledby", labelledBy) : Spread(),
            Attr("aria-haspopup", "listbox"),
            Attr("aria-expanded", () => Primitive.Aria(select.Open)),
            Attr("aria-controls", select.ContentId),
            Attr("data-state", () => Primitive.OpenState(select.Open)),
            Attr("data-placeholder", () => select.HasSelection ? null : ""),
            select.Multiple ? Attr("data-multiple", "") : Spread(),
            select.Disabled ? Attr("data-disabled", "") : Spread(),
            select.Disabled ? (asOther ? Attr("aria-disabled", "true") : Attr("disabled", "")) : Spread(),
            asOther ? Spread() : Attr("type", "button"),
            Splat(Attributes),
            OnClick(() =>
            {
                if (select.PeekOpen)
                {
                    select.RequestClose();
                }
                else
                {
                    select.RequestOpen();
                }
            }),
            OnKeyDown(e =>
            {
                if (select.PeekOpen)
                {
                    return;
                }

                if (e.Key is "ArrowDown" or "ArrowUp")
                {
                    select.RequestOpen();
                }
                else if (e.Key is "Backspace" or "Delete" && select.Multiple)
                {
                    var selected = select.Selected;
                    if (selected.Count > 0)
                    {
                        select.Deselect(selected[selected.Count - 1]);
                    }
                }
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The trigger's display of the selection: the selected option's label, or the placeholder while nothing
/// is selected. A multi-select renders <see cref="Tokens"/> (or every selected label inline).
/// </summary>
public sealed class BaseSelectValue : Component
{
    /// <summary>Text shown while nothing is selected. Ignored when <see cref="PlaceholderContent"/> is set.</summary>
    public string? Placeholder { get; set; }

    public Slot? PlaceholderContent { get; set; }

    /// <summary>Multiple only: renders the selected options as tokens.</summary>
    public Slot<SelectTokens>? Tokens { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        var placeholderContent = PlaceholderContent;
        var placeholder = Placeholder;
        var tokens = Tokens;
        Content ShowPlaceholder() => When(
            () => !select.HasSelection,
            () => Contents.Of([], placeholderContent ?? (placeholder is null ? null : new Slot(() => placeholder))));

        if (select.Multiple && tokens is not null)
        {
            // One render of the template per selection (and registry) change.
            var tokenEl = Contents.Of(Attributes, null);
            select.AddOnceBuilt(tokenEl, () => new Content[]
            {
                Each(
                    () =>
                    {
                        var options = select.SelectedOptions();
                        return options.Count == 0 ? Array.Empty<IReadOnlyList<SelectedOption>>() : new[] { options };
                    },
                    options => string.Join("\n", options.Select(o => o.Value)) + "\n" + options.Count,
                    options => Span(Style("display:contents"), tokens.With(new SelectTokens(options, select.Deselect)))),
                ShowPlaceholder(),
            });
            return tokenEl;
        }

        // The labels come from the options, built after this (in the listbox): added once they are, so the
        // first render shows the selected label (SelectContext.AddOnceBuilt).
        var el = Contents.Of(Attributes, null);
        select.AddOnceBuilt(el, () => new Content[]
        {
            Each(() => select.SelectedOptions(), o => o.Value, o => Contents.Of([], o.Content)),
            ShowPlaceholder(),
        });
        return el;
    }
}

/// <summary>
/// The listbox: <c>role="listbox"</c>, navigated by ts/menu.js (it opens on the selected option). Unlike
/// a menu, it stays rendered (and <c>hidden</c>) while closed, so every option keeps its label registered
/// for the trigger; positioning, navigation and dismissal attach only while it is open.
/// </summary>
public sealed class BaseSelectContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public SelectPosition Position { get; set; } = SelectPosition.Popper;

    /// <summary>Arrow navigation wraps at the ends. Defaults to <see langword="true"/>.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        var dir = BaseDirectionProvider.Current;
        var scripts = BzScripts.Current;
        select.SetPosition(Position);
        var side = new Signal<string>(Side.ToAttribute());
        var align = new Signal<string>(Align.ToAttribute());
        var closing = new Signal<bool>(false);
        IDisposable? hideTimer = null;
        var placement = new FloatingOptions(Side, Align, SideOffset, AlignOffset);
        var factory = Position == SelectPosition.ItemAligned ? "createItemAlignedPositioning" : "createPositioning";
        var loop = Loop;
        var inline = Inline;
        const string initialStyle = "position:fixed;top:0;left:0;visibility:hidden";

        Element el = null!;

        // A select open from its first render (DefaultOpen) attaches its behaviour once the listbox
        // exists: the behaviour needs the element, which is still being built when When first runs.
        var mounted = new Signal<bool>(false);
        OnMount(() => mounted.Value = true);

        // The open behaviour, attached while open and released on close.
        Node Behaviour()
        {
            hideTimer?.Dispose();
            Surfaces.FocusScope(el, trapped: false, loop: false, passive: true);
            AnimatedFloating.Attach(
                select.AnchorSelector,
                el,
                placement,
                (s, a) =>
                {
                    side.Value = s;
                    align.Value = a;
                },
                factory);
            Surfaces.DismissableLayer(
                el,
                select.RequestClose,
                select.AnchorSelector,
                dismissOnEscape: false,
                dismissOnOutsidePress: true,
                dismissOnScroll: false);
            IBzScriptHandle? menu = null;
            OnMount(() => menu = scripts.Create("menu", "createMenu", new BzArgs()
                .Element(el)
                .Object(o => o
                    .Name("initialFocus").String("selected")
                    .Name("typeaheadTimeout").Number(1000)
                    .Name("loop").Bool(loop)
                    .Name("isSubmenu").Bool(false)
                    .Name("triggerSelector").String(select.AnchorSelector))
                .Ref(new BzCallbacks((_, _) => { }))));
            OnCleanup(() =>
            {
                menu?.Dispose();

                // Hidden once the exit animation has played (the options stay rendered).
                closing.Value = true;
                hideTimer = Deferred.After(AnimatedFloating.ExitMilliseconds, () => closing.Value = false);

                // Stranded-only, scoped to this surface: a keyboard close gives focus back to the
                // trigger; a click that focused something else keeps it there.
                Deferred.AfterFlush(() =>
                {
                    if (!select.PeekOpen)
                    {
                        scripts.Call("menu", "focusTrigger", new BzArgs().String(select.AnchorSelector).Bool(true).Element(el));
                    }
                });
            });
            return Text("");
        }

        el = Div(
            Attr("role", "listbox"),
            // Focusable: ts/menu.js clears the hover highlight by focusing the container.
            Attr("tabindex", "-1"),
            Id(select.ContentId),
            Attr("aria-labelledby", select.TriggerId),
            select.Multiple ? Attr("aria-multiselectable", "true") : Spread(),
            Attr("data-bz-menu-content", ""),
            Style(initialStyle),
            Attr("data-state", () => Primitive.OpenState(select.Open)),
            Attr("data-side", () => side.Value),
            Attr("data-align", () => align.Value),
            !inline && dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            Attr("hidden", () => select.Open || closing.Value ? null : "hidden"),
            Html.Splat(Attributes, null, initialStyle),
            OnKeyDown(e =>
            {
                if (e.Key is "Escape" or "Tab")
                {
                    select.RequestClose();
                }
            }),
            ChildContent is null ? Spread() : ChildContent,
            When(() => select.Open && mounted.Value, Behaviour));
        return inline ? el : Portal("body", el).Render();
    }
}

/// <summary>
/// One option: <c>role="option"</c> with <c>aria-selected</c>. A click (or Enter / Space) picks it. The
/// <see cref="Indicator"/> shows only while it is selected. Its content is registered for the trigger.
/// </summary>
public sealed class BaseSelectItem : Component
{
    /// <summary>The value this option stands for. Unique within the select.</summary>
    public string Value { get; set; } = "";

    public bool Disabled { get; set; }

    /// <summary>The label: shown here and, when selected, in the trigger.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>The selection mark, shown only while selected.</summary>
    public Slot? Indicator { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        var value = Value;
        var disabled = Disabled;
        var child = ChildContent;
        var indicator = Indicator;
        if (child is not null)
        {
            select.Register(value, child);
            OnCleanup(() => select.Unregister(value, child));
        }

        return Div(
            Attr("role", "option"),
            Attr("tabindex", "-1"),
            Attr("data-bz-menu-item", ""),
            Attr("aria-selected", () => Primitive.Aria(select.IsSelected(value))),
            Attr("data-state", () => select.IsSelected(value) ? "checked" : "unchecked"),
            disabled ? Spread(Attr("aria-disabled", "true"), Attr("data-disabled", "")) : Spread(),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled)
                {
                    select.Select(value);
                }
            }),
            child is null ? Spread() : child,
            indicator is null ? Spread() : When(() => select.IsSelected(value), () => Contents.Of([], indicator)));
    }
}

/// <summary>A labelled section of options: <c>role="group"</c>, named by a <see cref="BaseSelectLabel"/> inside it.</summary>
public sealed class BaseSelectGroup : Component
{
    internal static readonly Context<string?> GroupContext = new("BlaizioNw.SelectGroup", null);

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var id = UseId("bz-select-group");
        Provide(GroupContext, id);
        return Div(
            Attr("role", "group"),
            Attr("aria-labelledby", id + "-label"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// A caption for a group of options; navigation skips it. Inside a group it takes the id the group is
/// labelled by and hides itself from assistive technology (the group already carries the name).
/// </summary>
public sealed class BaseSelectLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(BaseSelectGroup.GroupContext);
        return Div(
            group is null ? Spread() : Spread(Id(group + "-label"), Attr("aria-hidden", "true")),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>A decorative divider between groups of options.</summary>
public sealed class BaseSelectSeparator : Component
{
    protected override Node Build() => Div(Attr("aria-hidden", "true"), Splat(Attributes));
}
