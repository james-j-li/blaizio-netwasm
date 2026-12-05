// Port of Blaizio.Ui/Components/InputTags/*.razor.
// Left out: @bind-Values / @bind-Search plumbing and FocusAsync options. Upstream puts a caller's
// Class on the box and every other attribute on the inner input; here Attributes (class included) go
// to the box, as on every component, and InputAttributes to the input.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled tags field: free-text tokens in one bordered field. Type and press Enter (or a delimiter,
/// comma by default) to commit a chip, Backspace in an empty input to remove the newest, a chip's X to
/// drop it; pasted <c>"a, b, c"</c> splits into three. The border and focus ring are the style's
/// <c>.bz-input-tags</c>.
/// </summary>
public sealed class BzInputTags : Component
{
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public Signal<string>? Search { get; set; }

    public string DefaultSearch { get; set; } = "";

    public Action<string>? OnSearchChange { get; set; }

    /// <inheritdoc cref="BaseInputTags.Delimiters"/>
    public IReadOnlyList<string>? Delimiters { get; set; }

    public bool AllowDuplicates { get; set; }

    public int? MaxTags { get; set; }

    public bool Disabled { get; set; }

    /// <inheritdoc cref="BaseInputTags.Name"/>
    public string? Name { get; set; }

    public bool ReadOnly { get; set; }

    /// <summary>Accessible label for the input, when there is no visible one.</summary>
    public string? Label { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>Show each chip's remove button. Defaults to <see langword="true"/>.</summary>
    public bool ShowRemove { get; set; } = true;

    /// <summary>Custom chip label, given the tag's text. Omit for the text itself.</summary>
    public Slot<string>? ChipContent { get; set; }

    /// <summary>Focus the field's input when it appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Attributes for the inner input (<c>id</c>, <c>aria-*</c>).</summary>
    public Content[] InputAttributes { get; set; } = [];

    internal const string BoxClasses =
        "bz-input-tags w-full data-disabled:pointer-events-none data-disabled:cursor-not-allowed data-disabled:opacity-50";

    protected override Node Build()
    {
        if (AutoFocus)
        {
            BzGuards.Install();
        }

        var (chipContent, showRemove, placeholder, inputAttributes) = (ChipContent, ShowRemove, Placeholder, InputAttributes);
        return new BaseInputTags
        {
            Values = Values,
            DefaultValues = DefaultValues,
            OnValuesChange = OnValuesChange,
            Search = Search,
            DefaultSearch = DefaultSearch,
            OnSearchChange = OnSearchChange,
            Delimiters = Delimiters,
            AllowDuplicates = AllowDuplicates,
            MaxTags = MaxTags,
            Disabled = Disabled,
            Name = Name,
            ReadOnly = ReadOnly,
            Label = Label,
            Attributes = [Attr("data-slot", "input-tags"), AutoFocus ? Attr("data-bz-autofocus", "") : Spread(), Class(BoxClasses), Splat(Attributes)],
            ChildContent = new Slot(() => new BzInputTagsChips
            {
                ChipContent = chipContent,
                ShowRemove = showRemove,
                Placeholder = placeholder,
                InputAttributes = inputAttributes,
            }),
        }.Render();
    }
}

/// <summary>
/// The chips and the inline input inside a <see cref="BzInputTags"/>, from the field's state: one chip
/// per tag (its label and a remove X), then the input filling the rest of the line.
/// </summary>
public sealed class BzInputTagsChips : Component
{
    public Slot<string>? ChipContent { get; set; }

    public bool ShowRemove { get; set; } = true;

    public string? Placeholder { get; set; }

    /// <summary>Extra classes for each chip.</summary>
    public string? ChipClass { get; set; }

    /// <summary>Extra classes for the inline input.</summary>
    public string? InputClass { get; set; }

    public Content[] InputAttributes { get; set; } = [];

    // The token look a multi-select trigger uses: one chip language across the library.
    internal const string ChipClasses =
        "bz-input-tags-chip inline-flex min-w-0 max-w-full shrink-0 items-center gap-1 rounded-sm " +
        "bg-secondary py-0.5 ps-2 pe-1 text-xs leading-none text-secondary-foreground " +
        "has-disabled:pointer-events-none has-disabled:cursor-not-allowed has-disabled:opacity-50";

    internal const string InputClasses =
        "bz-input-tags-input placeholder:text-muted-foreground min-w-16 flex-1 bg-transparent outline-none " +
        "disabled:cursor-not-allowed";

    protected override Node Build()
    {
        var tags = InputTagsContext.Current;
        var (chipContent, showRemove, chipClass) = (ChipContent, ShowRemove, ChipClass);
        return Contents.Of([], new Slot(() => new Content[]
        {
            // Keyed by position: a row whose tag changed is rebuilt for the new one.
            Each(
                () => tags.Values.Select((v, i) => (Index: i, Value: v)).ToArray(),
                t => t.Index,
                t => new BaseInputTagsChip
                {
                    Index = t.Index,
                    Value = t.Value,
                    Attributes = [Attr("data-slot", "input-tags-chip"), Class(Tw.Merge(ChipClasses, chipClass))],
                    ChildContent = new Slot(() => new Content[]
                    {
                        chipContent is not null ? chipContent.With(t.Value) : Span(Class("truncate"), t.Value),
                        showRemove ? new BzInputTagsChipRemove() : Spread(),
                    }),
                }.Render()),
            new BaseInputTagsInput
            {
                Placeholder = Placeholder,
                Attributes = [Attr("data-slot", "input-tags-input"), Class(Tw.Merge(InputClasses, InputClass)), Splat(InputAttributes)],
            },
        }));
    }
}

/// <summary>The X on a chip: a faint icon that brightens on hover (the style's <c>.bz-input-tags-chip-remove</c>).</summary>
public sealed class BzInputTagsChipRemove : Component
{
    // Mirrors the remove affordance on a multi-select trigger's token.
    internal const string BaseClasses =
        "bz-input-tags-chip-remove flex size-4 shrink-0 items-center justify-center rounded-xs outline-none " +
        "opacity-60 transition-opacity hover:bg-foreground/10 hover:opacity-100 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0";

    protected override Node Build() => new BaseInputTagsChipRemove
    {
        Attributes = [Attr("data-slot", "input-tags-chip-remove"), Class(BaseClasses), Splat(Attributes)],
        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-3")] }),
    }.Render();
}
