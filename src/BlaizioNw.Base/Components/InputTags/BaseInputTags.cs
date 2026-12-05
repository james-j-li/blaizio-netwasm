// Port of Blaizio.Base/Components/InputTags/*.
// Left out: @bind-Values / @bind-Search plumbing (here Values / DefaultValues / OnValuesChange and
// Search / DefaultSearch / OnSearchChange) and ElementRefCaptured (here the input registers itself
// with the root, which focuses it directly instead of through inputTags.ts's focusInput).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseInputTags"/> shares with its chips, chip-remove buttons and input: the tags,
/// the text being typed, and the actions that change them.
/// </summary>
public sealed class InputTagsContext
{
    internal static readonly Context<InputTagsContext> Context = new("BlaizioNw.InputTags");

    private readonly BaseInputTags.TagsRoot _root;

    internal InputTagsContext(BaseInputTags.TagsRoot root, string inputId) => (_root, InputId) = (root, inputId);

    /// <summary>The committed tags, in entry order (tracked).</summary>
    public IReadOnlyList<string> Values => _root.Values.Value;

    /// <summary>The text in the input (tracked).</summary>
    public string Search => _root.Query.Value;

    /// <summary>Keys that commit the text in addition to Enter; also split out of pasted text.</summary>
    public IReadOnlyList<string> Delimiters => _root.Delimiters;

    /// <summary>Whether <c>MaxTags</c> is reached (tracked).</summary>
    public bool AtMax => _root.AtMax;

    public bool HasValues => Values.Count > 0;

    /// <summary>The input's id.</summary>
    public string InputId { get; }

    public string? Label => _root.Label;

    public bool Disabled => _root.Disabled;

    public bool ReadOnly => _root.ReadOnly;

    /// <summary>The input raised new text: pasted delimiters split it into tags.</summary>
    public void SearchChanged(string text) => _root.OnQueryChanged(text);

    /// <summary>Turns the text into a tag (Enter or a delimiter key).</summary>
    public void Commit() => _root.Commit();

    public void RemoveAt(int index) => _root.RemoveAt(index);

    /// <summary>Removes the newest tag (Backspace in an empty input).</summary>
    public void RemoveLast() => _root.RemoveAt(_root.Values.Signal.Peek().Count - 1);

    /// <summary>Moves focus to the input.</summary>
    public void FocusInput() => _root.FocusInput();

    internal void RegisterInput(Element input) => _root.Input = input;

    /// <summary>The tags field this part is inside. Call while building.</summary>
    public static InputTagsContext Current => Use(Context);
}

/// <summary>
/// Headless tags field: free-text tokens in a box that reads as one field, with no suggestion list.
/// Enter or a delimiter key commits the typed text as a tag (ts/inputTags.ts swallows the key's default,
/// so a form never submits and the delimiter never prints); pasted text is split on the delimiters;
/// Backspace in an empty input removes the newest tag. A press anywhere in the box focuses the input.
/// </summary>
public sealed class BaseInputTags : Component
{
    private static readonly IReadOnlyList<string> DefaultDelimiters = [","];

    /// <summary>Controlled tags. Leave unset for uncontrolled.</summary>
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Called with the new tags when one is added or removed.</summary>
    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    /// <summary>Controlled text being typed.</summary>
    public Signal<string>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string>? OnSearchChange { get; set; }

    /// <summary>Keys that commit the text in addition to Enter, and that pasted text splits on. Defaults to comma; empty for Enter only.</summary>
    public IReadOnlyList<string>? Delimiters { get; set; }

    /// <summary>Allow the same tag twice. Off by default: a duplicate commit only clears the text.</summary>
    public bool AllowDuplicates { get; set; }

    /// <summary>Most tags the field takes; further commits are ignored and the text stays.</summary>
    public int? MaxTags { get; set; }

    /// <summary>Accessible label for the input, when there is no visible one.</summary>
    public string? Label { get; set; }

    public bool Disabled { get; set; }

    /// <summary>The form field name: hidden inputs post the tags, one each (the text being typed is not posted).</summary>
    public string? Name { get; set; }

    /// <summary>Show the tags but block adding and removing.</summary>
    public bool ReadOnly { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var root = new TagsRoot(this, BzScripts.Current);
        var ctx = new InputTagsContext(root, UseId("bz-input-tags") + "-input");
        root.InputId = ctx.InputId;
        Provide(InputTagsContext.Context, ctx);
        var dir = BaseDirectionProvider.Current;
        var name = Name;
        var disabled = Disabled;
        return Div(
            Attr("role", "group"),
            Attr("data-bz-input-tags", ""),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            // The chips are text, not controls: aria-disabled on the group says they are inactive.
            disabled ? Attr("data-disabled", "") : Spread(),
            disabled ? Attr("aria-disabled", "true") : Spread(),
            Splat(Attributes),
            OnClick(root.FocusInput),
            ChildContent is null ? Spread() : ChildContent,
            name is null
                ? Spread()
                : Each(
                    () => root.Values.Value.Select((v, i) => (Index: i, Value: v)).ToArray(),
                    t => t.Index,
                    t => Input(Type("hidden"), Attr("name", name), Attr("value", t.Value), disabled ? Attr("disabled", "") : Spread())));
    }

    internal sealed class TagsRoot(BaseInputTags p, IBzScripts scripts)
    {
        public Controllable<IReadOnlyList<string>> Values { get; } = new(p.Values, p.DefaultValues ?? [], p.OnValuesChange);

        public Controllable<string> Query { get; } = new(p.Search, p.DefaultSearch, p.OnSearchChange);

        public IReadOnlyList<string> Delimiters { get; } = p.Delimiters ?? DefaultDelimiters;

        public string? Label { get; } = p.Label;

        public bool Disabled { get; } = p.Disabled;

        public bool ReadOnly { get; } = p.ReadOnly;

        public string InputId { get; set; } = "";

        public Element? Input { get; set; }

        private readonly bool _allowDuplicates = p.AllowDuplicates;
        private readonly int? _maxTags = p.MaxTags;

        public bool AtMax => _maxTags is { } max && Values.Value.Count >= max;

        // A named key ("Enter", "Tab"): matched against keystrokes, never split out of text, where it
        // would cut "Tablet" in two.
        private static bool IsKeyName(string delimiter) =>
            delimiter.Length > 1 && char.IsUpper(delimiter[0]) && delimiter.All(char.IsLetter);

        // Typing or a paste: every full segment before a delimiter commits as a tag, the tail stays.
        public void OnQueryChanged(string text)
        {
            if (Disabled || ReadOnly)
            {
                return;
            }

            var value = text;
            var delimiters = Delimiters.Where(d => !IsKeyName(d)).ToArray();
            var split = delimiters.Length > 0 && delimiters.Any(d => value.IndexOf(d, StringComparison.Ordinal) >= 0);
            if (split)
            {
                var parts = value.Split(delimiters, StringSplitOptions.None);
                var tags = Values.Signal.Peek();
                for (var i = 0; i < parts.Length - 1; i++)
                {
                    tags = Appended(tags, parts[i]);
                }

                Values.Set(tags);
                value = parts[parts.Length - 1];
            }

            Query.Set(value);
            if (split)
            {
                // The text left is often what was rendered before the paste, so the value binding sees
                // no change to send and the pasted text would stay in the box.
                scripts.Call("inputTags", "setInputText", new BzArgs().String(InputId).String(value));
            }
        }

        // At MaxTags the text stays (so the user sees why nothing happened); otherwise it always
        // clears, and a duplicate or blank is dropped.
        public void Commit()
        {
            if (Disabled || ReadOnly)
            {
                return;
            }

            var text = Query.Signal.Peek().Trim();
            if (text.Length > 0 && _maxTags is { } max && Values.Signal.Peek().Count >= max)
            {
                return;
            }

            Values.Set(Appended(Values.Signal.Peek(), text));
            Query.Set("");
        }

        // The list with the tag added, or the same list for a blank, a duplicate or one too many.
        private IReadOnlyList<string> Appended(IReadOnlyList<string> tags, string raw)
        {
            var value = raw.Trim();
            if (value.Length == 0 || (_maxTags is { } max && tags.Count >= max))
            {
                return tags;
            }

            if (!_allowDuplicates && tags.Contains(value))
            {
                return tags;
            }

            return [.. tags, value];
        }

        public void RemoveAt(int index)
        {
            var tags = Values.Signal.Peek();
            if (Disabled || ReadOnly || index < 0 || index >= tags.Count)
            {
                return;
            }

            var next = tags.ToList();
            next.RemoveAt(index);
            Values.Set(next);
        }

        public void FocusInput()
        {
            if (!Disabled)
            {
                Input?.Focus();
            }
        }
    }
}

/// <summary>One committed tag. Its <see cref="BaseInputTagsChipRemove"/> drops it.</summary>
public sealed class BaseInputTagsChip : Component
{
    internal static readonly Context<int> IndexContext = new("BlaizioNw.InputTagsChip", -1);

    /// <summary>The tag's position in the root's values.</summary>
    public int Index { get; set; }

    /// <summary>The tag's text.</summary>
    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var tags = InputTagsContext.Current;
        var dir = BaseDirectionProvider.Current;
        Provide(IndexContext, Index);
        return Div(
            Attr("data-bz-input-tags-chip", ""),
            Attr("data-value", Value),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            tags.Disabled ? Attr("data-disabled", "") : Spread(),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The remove button on a chip: drops the chip's tag and gives focus back to the input. Outside the tab
/// order (Backspace in an empty input removes the newest tag from the keyboard).
/// </summary>
public sealed class BaseInputTagsChipRemove : Component
{
    public Slot? ChildContent { get; set; }

    /// <summary>Render the behaviour onto your own element.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    protected override Node Build()
    {
        var tags = InputTagsContext.Current;
        var index = Use(BaseInputTagsChip.IndexContext);
        var inert = tags.Disabled || tags.ReadOnly;
        var own = RenderAs is null;
        Content[] attrs =
        [
            Attr("aria-label", "Remove"),
            Attr("tabindex", "-1"),
            Attr("data-bz-input-tags-chip-remove", ""),
            inert && own ? Attr("disabled", "") : Spread(),
            inert && !own ? Attr("aria-disabled", "true") : Spread(),
            inert && !own ? Attr("data-disabled", "") : Spread(),
            own ? Attr("type", "button") : Spread(),
            Splat(Attributes),
            OnClick(() =>
            {
                tags.RemoveAt(index);
                tags.FocusInput();
            }),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>
/// The text box after the chips. Typing goes to the root (which splits pasted delimiters); Enter or a
/// delimiter commits; Backspace in an empty input removes the newest tag.
/// </summary>
public sealed class BaseInputTagsInput : Component
{
    public string? Placeholder { get; set; }

    protected override Node Build()
    {
        var tags = InputTagsContext.Current;
        var dir = BaseDirectionProvider.Current;
        var scripts = BzScripts.Current;
        var input = Input(
            Type("text"),
            Id(tags.InputId),
            Html.Value(() => tags.Search),
            Placeholder is not null ? Attr("placeholder", Placeholder) : Spread(),
            Attr("autocomplete", "off"),
            Attr("autocorrect", "off"),
            Attr("autocapitalize", "none"),
            Attr("spellcheck", "false"),
            tags.Label is { } label ? Attr("aria-label", label) : Spread(),
            Attr("data-bz-input-tags-input", ""),
            dir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
            tags.Disabled ? Attr("disabled", "") : Spread(),
            tags.ReadOnly ? Attr("readonly", "") : Spread(),
            Splat(Attributes),
            OnInput(e => tags.SearchChanged(e.Value)),
            OnKeyDown(e =>
            {
                if (e.Key == "Enter" || tags.Delimiters.Contains(e.Key))
                {
                    tags.Commit();
                    return;
                }

                if (e.Key == "Backspace" && tags.Search.Length == 0 && tags.HasValues)
                {
                    tags.RemoveLast();
                }
            }));
        tags.RegisterInput(input);

        IBzScriptHandle? handle = null;
        var delimiters = tags.Delimiters;
        OnMount(() => handle = scripts.Create("inputTags", "createInputTags", new BzArgs()
            .Element(input)
            .Object(o =>
            {
                o.Name("delimiters").BeginArray();
                foreach (var dl in delimiters)
                {
                    o.String(dl);
                }

                o.EndArray();
            })));
        OnCleanup(() => handle?.Dispose());
        return input;
    }
}
