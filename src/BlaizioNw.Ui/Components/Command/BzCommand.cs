// Port of Blaizio.Ui/Components/Command. Nothing left out beyond what BaseCommand.cs lists.
// Added: [&[hidden]]:hidden on the item (see BzCommandItem.HiddenWins).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The palette box: input, list and items in a column. The look is the style's <c>.bz-command</c>. Put
/// it in a bordered container or a popover, or use <see cref="BzCommandDialog"/>.
/// </summary>
public sealed class BzCommand : Component
{
    public Signal<string?>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string?>? OnSearchChange { get; set; }

    public bool ShouldFilter { get; set; } = true;

    public Func<string, string, IReadOnlyList<string>?, bool>? Filter { get; set; }

    public string? Label { get; set; }

    public bool Loop { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCommand
    {
        Search = Search,
        DefaultSearch = DefaultSearch,
        OnSearchChange = OnSearchChange,
        ShouldFilter = ShouldFilter,
        Filter = Filter,
        Label = Label,
        Loop = Loop,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command"),
            Class("bz-command flex h-full w-full flex-col overflow-hidden"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>
/// The modal palette: a <see cref="BzCommand"/> filling a dialog edge to edge, with a visually hidden
/// title (and description) for the dialog's name. The input takes focus as the dialog opens.
/// </summary>
public sealed class BzCommandDialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public string Title { get; set; } = "Command Palette";

    public string? Description { get; set; }

    public Signal<string?>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string?>? OnSearchChange { get; set; }

    public bool ShouldFilter { get; set; } = true;

    public Func<string, string, IReadOnlyList<string>?, bool>? Filter { get; set; }

    public bool Loop { get; set; }

    public Slot? ChildContent { get; set; }

    // The dialog enlarges the input and lets the list grow; a row keeps its height.
    private const string InnerCommandClasses =
        "[&_[data-slot=command-input-wrapper]]:h-12 [&_[data-slot=command-input-wrapper]_svg]:size-5 " +
        "[&_[data-slot=command-input]]:h-12 [&_[data-slot=command-list]]:max-h-100 " +
        "[&_[data-slot=command-group]]:p-2";

    protected override Node Build()
    {
        var (title, description, child) = (Title, Description, ChildContent);
        var (search, defaultSearch, onSearchChange, shouldFilter, filter, loop) =
            (Search, DefaultSearch, OnSearchChange, ShouldFilter, Filter, Loop);
        var attributes = Attributes;
        return new BzDialog
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OnOpenChange,
            ChildContent = new Slot(() => new BzDialogContent
            {
                ShowCloseButton = false,
                Attributes = [Class("overflow-hidden !gap-0 !p-0"), Splat(attributes)],
                ChildContent = new Slot(() => new Content[]
                {
                    Div(
                        Class("sr-only"),
                        new BzDialogTitle { ChildContent = new Slot(() => title) },
                        description is null ? Spread() : new BzDialogDescription { ChildContent = new Slot(() => description) }),
                    new BzCommand
                    {
                        Label = title,
                        Search = search,
                        DefaultSearch = defaultSearch,
                        OnSearchChange = onSearchChange,
                        ShouldFilter = shouldFilter,
                        Filter = filter,
                        Loop = loop,
                        Attributes = [Class(InnerCommandClasses)],
                        ChildContent = child,
                    },
                }),
            }),
        }.Render();
    }
}

/// <summary>The search row: a leading magnifier and the borderless input. The wrapper draws the divider.</summary>
public sealed class BzCommandInput : Component
{
    public string? Placeholder { get; set; }

    protected override Node Build() => Div(
        Class("bz-command-input-wrapper flex h-9 items-center gap-2 border-b px-3"),
        Attr("data-slot", "command-input-wrapper"),
        new BzIcon { Icon = BzGlyphs.Search, Attributes = [Class("size-4 shrink-0 opacity-50")] },
        new BaseCommandInput
        {
            Placeholder = Placeholder,
            Attributes =
            [
                Attr("data-slot", "command-input"),
                Class(
                    "bz-command-input placeholder:text-muted-foreground flex h-10 w-full bg-transparent py-3 text-sm " +
                    "outline-none disabled:cursor-not-allowed disabled:opacity-50"),
                Splat(Attributes),
            ],
        });
}

/// <summary>The scrolling results region: caps its height and scrolls.</summary>
public sealed class BzCommandList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCommandList
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-list"),
            Class("bz-command-list scrollbar-thin max-h-[300px] scroll-py-1 overflow-x-hidden overflow-y-auto"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>The centred message shown while a search matches nothing.</summary>
public sealed class BzCommandEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCommandEmpty
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-empty"),
            Class("bz-command-empty py-6 text-center text-sm"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A labelled cluster of items with a small muted heading.</summary>
public sealed class BzCommandGroup : Component
{
    public string? Heading { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCommandGroup
    {
        Heading = Heading,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-group"),
            Class(
                "bz-command-group text-foreground overflow-hidden p-1 " +
                "[&_[data-bz-command-group-heading]]:text-muted-foreground [&_[data-bz-command-group-heading]]:px-2 " +
                "[&_[data-bz-command-group-heading]]:py-1.5 [&_[data-bz-command-group-heading]]:text-xs " +
                "[&_[data-bz-command-group-heading]]:font-medium"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A selectable row; the highlighted one (<c>data-selected</c>) is tinted with the accent.</summary>
public sealed class BzCommandItem : Component
{
    /// <summary>
    /// Not upstream: a filtered-out item is <c>hidden</c>, and <c>flex</c> overrides the browser's
    /// <c>[hidden]</c> rule. Upstream leaned on the host page's Tailwind preflight, which restores it;
    /// this stylesheet ships without preflight.
    /// </summary>
    internal const string HiddenWins = "[&[hidden]]:hidden";

    public string Value { get; set; } = "";

    public IReadOnlyList<string>? Keywords { get; set; }

    public bool Disabled { get; set; }

    public Action<string>? OnSelect { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCommandItem
    {
        Value = Value,
        Keywords = Keywords,
        Disabled = Disabled,
        OnSelect = OnSelect,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-item"),
            Class(
                "bz-command-item relative flex cursor-default select-none items-center gap-2 " +
                "text-sm outline-none data-selected:bg-accent data-selected:text-accent-foreground " +
                "data-disabled:pointer-events-none data-disabled:opacity-50 " +
                "[&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0 [&_svg:not([class*='text-'])]:text-muted-foreground " +
                HiddenWins),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>A thin rule between groups, hidden while a search is filtering.</summary>
public sealed class BzCommandSeparator : Component
{
    protected override Node Build() => new BaseCommandSeparator
    {
        Attributes =
        [
            Attr("data-slot", "command-separator"),
            Class("bz-command-separator bg-border -mx-1 h-px"),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>The muted keyboard hint at the end of an item ("Ctrl K"). Decorative.</summary>
public sealed class BzCommandShortcut : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "command-shortcut"),
        Primitive.Splat(Attributes, "bz-command-shortcut text-muted-foreground ms-auto text-xs tracking-widest"),
        ChildContent is null ? Spread() : ChildContent);
}
