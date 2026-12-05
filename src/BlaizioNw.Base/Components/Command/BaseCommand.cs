// Port of Blaizio.Base/Components/Command.
// Left out: the JSDisconnectedException handling (Blazor Server); OnParametersSet state reconciliation
// (Controllable reads the signal you pass); RequiresInteractivity (no static rendering here).
// Changed: CommandFilter folds case for ASCII letters only (upstream: char.ToLowerInvariant and
// OrdinalIgnoreCase, whose culture tables are a large share of a WebAssembly download); other letters
// match exactly.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>The default command filter: a substring, else an in-order subsequence, of the value or a keyword.</summary>
public static class CommandFilter
{
    public static bool Matches(string search, string value, IReadOnlyList<string>? keywords)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        var needle = search.Trim();
        if (MatchesTerm(value, needle))
        {
            return true;
        }

        if (keywords is not null)
        {
            foreach (var keyword in keywords)
            {
                if (MatchesTerm(keyword, needle))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // A strong substring hit first, then a looser in-order subsequence so typos and abbreviations land.
    private static bool MatchesTerm(string haystack, string needle) =>
        ContainsFolded(haystack, needle) || IsSubsequence(needle, haystack);

    private static bool ContainsFolded(string haystack, string needle)
    {
        for (var start = 0; start + needle.Length <= haystack.Length; start++)
        {
            var i = 0;
            while (i < needle.Length && Fold(haystack[start + i]) == Fold(needle[i]))
            {
                i++;
            }

            if (i == needle.Length)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSubsequence(string needle, string haystack)
    {
        var i = 0;
        foreach (var c in haystack)
        {
            if (i < needle.Length && Fold(c) == Fold(needle[i]))
            {
                i++;
            }
        }

        return i == needle.Length;
    }

    private static char Fold(char c) => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
}

/// <summary>What an item registers with its command: its searchable text and its group.</summary>
public sealed record CommandItemRegistration(string Id, string Value, IReadOnlyList<string>? Keywords, string? GroupId);

/// <summary>
/// What a <see cref="BaseCommand"/> shares with its parts: the search, whether it is filtering, the ids
/// wiring the input to the list, and which items and groups currently match.
/// </summary>
public sealed class CommandContext
{
    internal static readonly Context<CommandContext> Context = new("BlaizioNw.Command");

    private readonly Controllable<string?> _search;
    private readonly bool _shouldFilter;
    private readonly Func<string, string, IReadOnlyList<string>?, bool> _match;
    private readonly Dictionary<string, CommandItemRegistration> _items = new(StringComparer.Ordinal);
    private readonly Signal<int> _version = new(0);
    private readonly HashSet<string> _visibleItems = new(StringComparer.Ordinal);
    private readonly HashSet<string> _visibleGroups = new(StringComparer.Ordinal);
    private int _computedVersion = -1;
    private string? _computedSearch;
    private bool _filtering;
    private int _count;

    internal CommandContext(
        string baseId,
        Controllable<string?> search,
        bool shouldFilter,
        Func<string, string, IReadOnlyList<string>?, bool>? filter,
        bool loop,
        string? label)
    {
        ListId = baseId + "-list";
        InputId = baseId + "-input";
        _search = search;
        _shouldFilter = shouldFilter;
        _match = filter ?? CommandFilter.Matches;
        Loop = loop;
        Label = label;
    }

    /// <summary>The search text (tracked).</summary>
    public string Search => _search.Value ?? "";

    /// <summary>Whether a search is narrowing the list (tracked).</summary>
    public bool IsFiltering => _shouldFilter && !string.IsNullOrWhiteSpace(Search);

    public bool Loop { get; }

    public string? Label { get; }

    public string ListId { get; }

    public string InputId { get; }

    public void SetSearch(string? value) => _search.Set(value);

    /// <summary>Whether the item with this id matches the search (tracked).</summary>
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

    /// <summary>How many items match (tracked).</summary>
    public int ResultCount()
    {
        Compute();
        return _count;
    }

    internal void Register(CommandItemRegistration registration)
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

    // Memoised: recomputed only when an item (un)registers or the search changes. Reading both signals
    // first makes every caller depend on them.
    private void Compute()
    {
        var version = _version.Value;
        var search = Search;
        if (_computedVersion == version && _computedSearch == search)
        {
            return;
        }

        _computedVersion = version;
        _computedSearch = search;
        _visibleItems.Clear();
        _visibleGroups.Clear();
        _filtering = _shouldFilter && !string.IsNullOrWhiteSpace(search);
        _count = 0;
        foreach (var registration in _items.Values)
        {
            if (_filtering && !_match(search, registration.Value, registration.Keywords))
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

    /// <summary>The command this part is inside. Throws outside one. Call while building.</summary>
    public static CommandContext Current => Use(Context);
}

/// <summary>
/// The command palette (the combobox + listbox filtering pattern): the box, the search and the filtering.
/// Focus stays in the input; the highlighted option is virtual (<c>aria-activedescendant</c>, owned by
/// ts/command.js). Items and groups that stop matching stay rendered with <c>hidden</c>, so they keep
/// their registration and come back when the search clears.
/// </summary>
public sealed class BaseCommand : Component
{
    /// <summary>Controlled search text. Leave unset for uncontrolled.</summary>
    public Signal<string?>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string?>? OnSearchChange { get; set; }

    /// <summary>Set <see langword="false"/> to decide the visible items yourself (a server search).</summary>
    public bool ShouldFilter { get; set; } = true;

    /// <summary>Your own match: (search, value, keywords) to whether the item shows.</summary>
    public Func<string, string, IReadOnlyList<string>?, bool>? Filter { get; set; }

    /// <summary>Accessible name for the input and the list.</summary>
    public string? Label { get; set; }

    /// <summary>Arrow navigation wraps at the ends.</summary>
    public bool Loop { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var command = new CommandContext(
            UseId("bz-command"),
            new Controllable<string?>(Search, DefaultSearch, OnSearchChange),
            ShouldFilter,
            Filter,
            Loop,
            Label);
        Provide(CommandContext.Context, command);
        BzScripts.Preload(["command"]);
        return Div(
            Attr("data-bz-command", ""),
            CommandParts.Dir(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

internal static class CommandParts
{
    public static Content Dir() => BaseDirectionProvider.Current is { } d ? Attr("dir", d.ToAttribute()) : Spread();
}

/// <summary>
/// The search box: an <c>&lt;input role="combobox"&gt;</c> that keeps focus while the user types; every
/// keystroke re-filters.
/// </summary>
public sealed class BaseCommandInput : Component
{
    public string? Placeholder { get; set; }

    protected override Node Build()
    {
        var command = CommandContext.Current;
        return Input(
            Attr("type", "text"),
            Id(command.InputId),
            Attr("role", "combobox"),
            Value(() => command.Search),
            Placeholder is { } placeholder ? Attr("placeholder", placeholder) : Spread(),
            Attr("autocomplete", "off"),
            Attr("autocorrect", "off"),
            Attr("autocapitalize", "none"),
            Attr("spellcheck", "false"),
            Attr("aria-expanded", "true"),
            Attr("aria-controls", command.ListId),
            Attr("aria-autocomplete", "list"),
            command.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("data-bz-command-input", ""),
            CommandParts.Dir(),
            Splat(Attributes),
            OnInput(e => command.SetSearch(e.Value)));
    }
}

/// <summary>The scrolling listbox; attaches ts/command.js (keyboard navigation, the virtual highlight).</summary>
public sealed class BaseCommandList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var command = CommandContext.Current;
        var scripts = BzScripts.Current;
        var el = Div(
            Id(command.ListId),
            Attr("role", "listbox"),
            command.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("data-bz-command-list", ""),
            CommandParts.Dir(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("command", "createCommand", new BzArgs()
            .Element(el)
            .Object(o => o.Name("inputId").String(command.InputId).Name("loop").Bool(command.Loop))));
        OnCleanup(() => handle?.Dispose());
        return el;
    }
}

/// <summary>
/// A selectable option (<c>role="option"</c>). It registers its <see cref="Value"/> and
/// <see cref="Keywords"/> for filtering and is <c>hidden</c> while it does not match. A click (or Enter,
/// which ts/command.js turns into a click on the highlighted option) calls <see cref="OnSelect"/>.
/// </summary>
public sealed class BaseCommandItem : Component
{
    /// <summary>The searchable text, and what <see cref="OnSelect"/> receives.</summary>
    public string Value { get; set; } = "";

    /// <summary>More words that find this item.</summary>
    public IReadOnlyList<string>? Keywords { get; set; }

    public bool Disabled { get; set; }

    public Action<string>? OnSelect { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var command = CommandContext.Current;
        var group = Use(BaseCommandGroup.GroupContext);
        var id = UseId("bz-command-item");
        var value = Value;
        var disabled = Disabled;
        var onSelect = OnSelect;
        command.Register(new CommandItemRegistration(id, value, Keywords, group));
        OnCleanup(() => command.Unregister(id));
        return Div(
            Id(id),
            Attr("role", "option"),
            Attr("data-bz-command-item", ""),
            Attr("data-value", value),
            CommandParts.Dir(),
            disabled ? Spread(Attr("data-disabled", ""), Attr("aria-disabled", "true")) : Spread(),
            Attr("hidden", () => command.IsItemVisible(id) ? null : ""),
            Splat(Attributes),
            OnClick(() =>
            {
                if (!disabled)
                {
                    onSelect?.Invoke(value);
                }
            }),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// A labelled group of options, <c>hidden</c> while a search leaves it nothing to show. The optional
/// <see cref="Heading"/> names the inner <c>role="group"</c>.
/// </summary>
public sealed class BaseCommandGroup : Component
{
    internal static readonly Context<string?> GroupContext = new("BlaizioNw.CommandGroup", null);

    public string? Heading { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var command = CommandContext.Current;
        var id = UseId("bz-command-group");
        var headingId = id + "-heading";
        Provide(GroupContext, id);
        var heading = Heading;
        // role=presentation: this wrapper sits between the listbox and the inner group.
        return Div(
            Attr("role", "presentation"),
            Attr("data-bz-command-group", ""),
            CommandParts.Dir(),
            Attr("hidden", () => command.IsGroupVisible(id) ? null : ""),
            Splat(Attributes),
            heading is null
                ? Spread()
                : Div(Id(headingId), Attr("data-bz-command-group-heading", ""), Attr("aria-hidden", "true"), heading),
            Div(
                Attr("role", "group"),
                heading is null ? Spread() : Attr("aria-labelledby", headingId),
                ChildContent is null ? Spread() : ChildContent));
    }
}

/// <summary>A decorative rule between groups, hidden while a search is filtering.</summary>
public sealed class BaseCommandSeparator : Component
{
    protected override Node Build()
    {
        var command = CommandContext.Current;
        return Div(
            Attr("aria-hidden", "true"),
            Attr("data-bz-command-separator", ""),
            CommandParts.Dir(),
            Attr("hidden", () => command.IsFiltering ? "" : null),
            Splat(Attributes));
    }
}

/// <summary>
/// The empty state, shown only while a search is filtering and nothing matches (never on the first
/// frame, before the items have registered).
/// </summary>
public sealed class BaseCommandEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var command = CommandContext.Current;
        var attributes = Attributes;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => When(
            () => command.IsFiltering && command.ResultCount() == 0,
            () => Div(
                Attr("role", "presentation"),
                Attr("data-bz-command-empty", ""),
                CommandParts.Dir(),
                Splat(attributes),
                child is null ? Spread() : child))));
    }
}
