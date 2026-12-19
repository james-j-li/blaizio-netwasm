// Port of Blaizio.Ui/Components/Select.
// Left out: the OverlayLayer z-index cascade (BzSelectContent's popup style inside a dialog);
// JSDisconnectedException handling.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How a long list scrolls.</summary>
public enum SelectScrollMode
{
    /// <summary>A thin scrollbar. The default.</summary>
    Scrollbar,

    /// <summary>An up and a down chevron around a viewport without a scrollbar, scrolling on hover.</summary>
    Buttons,
}

/// <summary>What a multi-select's tokens do when they outgrow the trigger.</summary>
public enum SelectTokenOverflow
{
    /// <summary>A trailing "+N" counter keeps the trigger one line tall. The default.</summary>
    Count,

    /// <summary>The tokens wrap onto more lines and the trigger grows.</summary>
    Wrap,
}

/// <summary>The trigger's height (<c>data-size</c>).</summary>
public enum SelectTriggerSize
{
    Default,
    Sm,
}

/// <summary>Styled select root. Same state API as <see cref="BaseSelect"/>.</summary>
public sealed class BzSelect : Component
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

    public bool Disabled { get; set; }

    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSelect
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        SelectionMode = SelectionMode,
        Values = Values,
        DefaultValues = DefaultValues,
        OnValuesChange = OnValuesChange,
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Disabled = Disabled,
        Name = Name,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>
/// The bordered field that opens the listbox: the value and a trailing selector icon. The look is the
/// style's <c>.bz-select-trigger</c>; a multi-select grows with its tokens instead of a fixed height.
/// </summary>
public sealed class BzSelectTrigger : Component
{
    public SelectTriggerSize Size { get; set; } = SelectTriggerSize.Default;

    /// <summary>Replaces the trailing icon. <see cref="Chevron"/> wins over it.</summary>
    public Icon? Icon { get; set; }

    /// <summary>Your own trailing content in place of the icon.</summary>
    public Slot? Chevron { get; set; }

    /// <summary>Disables this button only (the root's <c>Disabled</c> covers the whole select).</summary>
    public bool Disabled { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        var (child, chevron, icon) = (ChildContent, Chevron, Icon);
        Content Trailing()
        {
            if (chevron is not null)
            {
                return chevron;
            }

            if (icon is { } own)
            {
                return new BzIcon { Icon = own, Attributes = [Class("size-4 shrink-0 opacity-50")] };
            }

            return Spread();
        }

        // Item-aligned: the native select's up/down selector (the open list covers the trigger).
        // Popper: a chevron-down that turns to point up while open. The listbox says which when it builds,
        // after this: added once it has (SelectContext.AddOnceBuilt), so the first render has the right one.
        Content Default() => When(
            () => select.Position == SelectPosition.ItemAligned,
            () => new BzIcon { Icon = BzGlyphs.Selector, Attributes = [Class("size-4 shrink-0 opacity-50")] }.Render(),
            () => new BzIcon
            {
                Icon = BzGlyphs.ChevronDown,
                Attributes =
                [
                    Class("size-4 shrink-0 opacity-50 transition-transform duration-200"),
                    Attr("style", () => select.Open ? "rotate: 180deg" : null),
                ],
            }.Render());

        var trigger = new BaseSelectTrigger
        {
            AriaLabel = AriaLabel,
            AriaLabelledBy = AriaLabelledBy,
            ChildContent = new Slot(() => new Content[] { child is null ? Spread() : child, Trailing() }),
            Attributes =
            [
                Attr("data-slot", "select-trigger"),
                select.Multiple ? Spread() : Attr("data-size", Size == SelectTriggerSize.Sm ? "sm" : "default"),
                Disabled ? Spread(Attr("data-disabled", ""), Attr("disabled", "")) : Spread(),
                Class(
                    "bz-select-trigger flex w-fit items-center justify-between gap-2 whitespace-nowrap text-sm " +
                    "outline-none transition-[color,box-shadow] disabled:cursor-not-allowed disabled:opacity-50 " +
                    "data-[placeholder]:text-muted-foreground " +
                    "data-[multiple]:h-auto data-[multiple]:min-h-9 data-[multiple]:py-1 " +
                    "[&_svg]:pointer-events-none [&_svg]:shrink-0"),
                Splat(Attributes),
            ],
        }.Render();
        if (chevron is null && icon is null && trigger is Element button)
        {
            select.AddOnceBuilt(button, () => [Default()]);
        }

        return trigger;
    }
}

/// <summary>
/// The trigger's display of the selection. Single: the chosen option's label, or the greyed
/// placeholder. Multiple: removable badges; past the trigger's width <see cref="Overflow"/> decides
/// between a "+N" counter and wrapping. <see cref="Tokens"/> renders your own badges instead.
/// </summary>
public sealed class BzSelectValue : Component
{
    public string? Placeholder { get; set; }

    public Slot? PlaceholderContent { get; set; }

    public SelectTokenOverflow Overflow { get; set; } = SelectTokenOverflow.Count;

    public Slot<SelectTokens>? Tokens { get; set; }

    protected override Node Build()
    {
        var select = SelectContext.Current;
        if (!select.Multiple)
        {
            return Span(
                Attr("data-slot", "select-value"),
                Primitive.Splat(Attributes, "line-clamp-1 flex items-center gap-2"),
                new BaseSelectValue { Placeholder = Placeholder, PlaceholderContent = PlaceholderContent });
        }

        var scripts = BzScripts.Current;
        var overflow = Overflow;
        var useCounter = overflow == SelectTokenOverflow.Count && Tokens is null;
        IBzScriptHandle? counter = null;
        var placeholder = Placeholder;
        var tokens = Tokens ?? new Slot<SelectTokens>(ctx =>
        {
            // The token set just rendered again: re-measure which tokens fit.
            OnMount(() => counter?.Invoke("update"));
            var list = new List<Content>();
            foreach (var option in ctx.Options)
            {
                var value = option.Value;
                list.Add(Span(
                    Attr("data-bz-token", ""),
                    Class("bz-select-token inline-flex min-w-0 max-w-full shrink-0 items-center gap-1 rounded-sm bg-secondary py-0.5 ps-2 pe-1 text-xs leading-none text-secondary-foreground"),
                    Span(Class("truncate"), option.Content),
                    // Pointer-only shortcut, hidden from assistive technology: nothing interactive may
                    // nest inside the trigger button. Backspace / Delete on the trigger, or deselecting in
                    // the list, are the accessible ways to remove a token.
                    Span(
                        Attr("aria-hidden", "true"),
                        Class("flex size-4 shrink-0 items-center justify-center rounded-xs opacity-60 transition-opacity hover:bg-foreground/10 hover:opacity-100"),
                        On("click", () => ctx.Deselect(value), ListenerFlags.StopPropagation),
                        On("pointerdown", () => { }, ListenerFlags.StopPropagation),
                        new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-3")] })));
            }

            if (useCounter)
            {
                list.Add(Span(
                    Attr("data-bz-token-more", ""),
                    Attr("hidden", ""),
                    Class("shrink-0 rounded-sm bg-secondary px-1.5 py-0.5 text-xs leading-none tabular-nums text-secondary-foreground")));
            }

            return list.ToArray();
        });

        Element el = Span(
            Attr("data-slot", "select-value"),
            Primitive.Splat(
                Attributes,
                overflow == SelectTokenOverflow.Wrap
                    ? "flex min-w-0 flex-1 flex-wrap items-center gap-1"
                    : "flex min-w-0 flex-1 flex-nowrap items-center gap-1 overflow-hidden"),
            new BaseSelectValue
            {
                Tokens = tokens,
                PlaceholderContent = PlaceholderContent ?? new Slot(() => Span(placeholder ?? "")),
            });
        if (useCounter)
        {
            OnMount(() => counter = scripts.Create("tokenOverflow", "createTokenOverflow", new BzArgs().Element(el)));
            OnCleanup(() => counter?.Dispose());
        }

        return el;
    }
}

/// <summary>
/// The floating listbox. It matches the trigger's width (with an 8rem floor), caps its height to the
/// room left on screen and scrolls; the look is the style's <c>.bz-select-content</c>. Item-aligned
/// lists appear and close without animation.
/// </summary>
public sealed class BzSelectContent : Component
{
    public Side Side { get; set; } = Side.Bottom;

    public Align Align { get; set; } = Align.Start;

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    public SelectPosition Position { get; set; } = SelectPosition.Popper;

    public SelectScrollMode Scroll { get; set; } = SelectScrollMode.Scrollbar;

    public bool Loop { get; set; } = true;

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseStructural =
        "bz-select-content fixed z-50 min-w-[var(--bz-anchor-width,8rem)] max-h-[var(--bz-available-height)] outline-none";

    private const string ScrollbarStructural = "overflow-x-hidden overflow-y-auto scrollbar-thin";

    // [&[hidden]]:hidden is not upstream: see BzCommandItem.HiddenWins (a closed list is hidden).
    private const string ButtonsStructural = "flex flex-col overflow-hidden " + BzCommandItem.HiddenWins;

    private const string ScrollButtonClasses =
        "text-muted-foreground flex h-6 shrink-0 cursor-default items-center justify-center [&_svg]:pointer-events-none";

    private const string AnimationClasses =
        "data-open:animate-in data-closed:animate-out data-open:fade-in-0 data-closed:fade-out-0 " +
        "data-open:zoom-in-95 data-closed:zoom-out-95 " +
        "data-[side=top]:slide-in-from-bottom-2 data-[side=bottom]:slide-in-from-top-2 " +
        "data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2";

    protected override Node Build()
    {
        var buttons = Scroll == SelectScrollMode.Buttons;
        var classes = BaseStructural + " " + (buttons ? ButtonsStructural : ScrollbarStructural)
            + (Position == SelectPosition.ItemAligned ? "" : " " + AnimationClasses);
        var child = ChildContent;
        Slot? body = child;
        if (buttons)
        {
            var scripts = BzScripts.Current;
            body = new Slot(() =>
            {
                var up = Div(
                    Attr("data-bz-select-scroll-up", ""),
                    Style("display:none"),
                    Class(ScrollButtonClasses),
                    new BzIcon { Icon = BzGlyphs.ChevronUp, Attributes = [Class("size-4")] });
                var viewport = Div(
                    Attr("data-bz-select-viewport", ""),
                    Class("flex-1 overflow-x-hidden overflow-y-auto scrollbar-none"),
                    child is null ? Spread() : child);
                var down = Div(
                    Attr("data-bz-select-scroll-down", ""),
                    Style("display:none"),
                    Class(ScrollButtonClasses),
                    new BzIcon { Icon = BzGlyphs.ChevronDown, Attributes = [Class("size-4")] });
                IBzScriptHandle? scroll = null;
                OnMount(() => scroll = scripts.Create("selectScroll", "createSelectScroll", new BzArgs().Element(viewport).Element(up).Element(down)));
                OnCleanup(() => scroll?.Dispose());
                return new Content[] { up, viewport, down };
            });
        }

        return new BaseSelectContent
        {
            Side = Side,
            Align = Align,
            SideOffset = SideOffset,
            AlignOffset = AlignOffset,
            Position = Position,
            Loop = Loop,
            Inline = Inline,
            ChildContent = body,
            Attributes = [Attr("data-slot", "select-content"), Class(classes), Splat(Attributes)],
        }.Render();
    }
}

/// <summary>An option, with a trailing check while it is the selected value.</summary>
public sealed class BzSelectItem : Component
{
    public string Value { get; set; } = "";

    public bool Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSelectItem
    {
        Value = Value,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Indicator = MenuClasses.Check(),
        Attributes =
        [
            Attr("data-slot", "select-item"),
            Class(
                "bz-select-item relative flex w-full cursor-default select-none items-center gap-2 rounded-sm " +
                "py-1.5 ps-2 pe-8 text-sm outline-none " +
                "focus:bg-accent focus:text-accent-foreground " +
                "data-disabled:pointer-events-none data-disabled:opacity-50 " +
                "[&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A labelled section of options (pair it with a <see cref="BzSelectLabel"/>).</summary>
public sealed class BzSelectGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSelectGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "select-group"), Splat(Attributes)],
    }.Render();
}

/// <summary>A small muted caption for a group of options.</summary>
public sealed class BzSelectLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseSelectLabel
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "select-label"),
            Class("bz-select-label px-2 py-1.5 text-xs text-muted-foreground"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A hairline between groups of options.</summary>
public sealed class BzSelectSeparator : Component
{
    protected override Node Build() => new BaseSelectSeparator
    {
        Attributes =
        [
            Attr("data-slot", "select-separator"),
            Class("bz-select-separator bg-border pointer-events-none -mx-1 my-1 h-px"),
            Splat(Attributes),
        ],
    }.Render();
}
