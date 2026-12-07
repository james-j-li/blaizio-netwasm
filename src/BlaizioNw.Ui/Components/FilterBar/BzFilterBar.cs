// Not in upstream Blaizio: Linear-style filters above a list or table. Each applied filter is a
// chip ("Status is Done") you can remove; "Filter" opens a menu of fields, each with its values.
// The app owns the list of filters (a signal) and filters its own data from it.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>A field a <see cref="BzFilterBar"/> can filter on, with the values it offers.</summary>
public sealed record FilterField(string Key, string Label, string[] Options, Icon? Icon = null);

/// <summary>A filter in effect: <see cref="FilterField.Key"/> equals <see cref="Value"/>.</summary>
public sealed record AppliedFilter(string Field, string Value);

/// <summary>
/// The filter row: an optional search box, the applied filters as removable chips, an "add filter"
/// menu (field, then value) and "Clear". Filters on the same field are alternatives (Status is Todo
/// or Done); the app reads <see cref="Filters"/> and applies them.
/// </summary>
public sealed class BzFilterBar : Component
{
    public FilterField[] Fields { get; set; } = [];

    public Signal<IReadOnlyList<AppliedFilter>>? Filters { get; set; }

    /// <summary>With a signal, a search box at the start of the row.</summary>
    public Signal<string>? Search { get; set; }

    public string SearchPlaceholder { get; set; } = "Search...";

    public Slot? End { get; set; }

    protected override Node Build()
    {
        var fields = Fields;
        var filters = Filters ?? new Signal<IReadOnlyList<AppliedFilter>>(Array.Empty<AppliedFilter>());
        var (search, placeholder, end) = (Search, SearchPlaceholder, End);

        void Toggle(string field, string option)
        {
            var list = filters.Peek().ToList();
            var existing = list.FindIndex(f => f.Field == field && f.Value == option);
            if (existing >= 0)
            {
                list.RemoveAt(existing);
            }
            else
            {
                list.Add(new AppliedFilter(field, option));
            }

            filters.Value = list;
        }

        string LabelOf(string key) => fields.FirstOrDefault(f => f.Key == key)?.Label ?? key;

        return Div(
            Attr("data-slot", "filter-bar"),
            Primitive.Splat(Attributes, "bz-filter-bar flex flex-wrap items-center gap-2"),
            search is null ? Spread() : Div(Class("relative w-full sm:w-56"),
                new BzIcon { Icon = BzGlyphs.Search, Attributes = [Class("pointer-events-none absolute start-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground")] },
                new BzInputText { Value = search, Placeholder = placeholder, Attributes = [Class("h-8 ps-8"), Attr("aria-label", placeholder)] }),
            Each(
                () => filters.Value.GroupBy(f => f.Field).Select(g => (Field: g.Key, Values: string.Join(", ", g.Select(f => f.Value)), Count: g.Count())).ToList(),
                chip => chip.Field + "=" + chip.Values,
                chip => Span(
                    Attr("data-slot", "filter-chip"),
                    Attr("data-field", chip.Field),
                    Class("inline-flex h-8 items-center overflow-hidden rounded-md border border-border/80 bg-card text-sm shadow-xs"),
                    Span(Class("px-2 text-muted-foreground"), LabelOf(chip.Field)),
                    Span(Class("border-s border-border/70 px-2 text-muted-foreground"), chip.Count > 1 ? "is any of" : "is"),
                    Span(Class("border-s border-border/70 px-2 font-medium"), chip.Values),
                    Button(
                        Attr("type", "button"),
                        Attr("data-slot", "filter-chip-remove"),
                        Attr("aria-label", "Remove filter " + LabelOf(chip.Field)),
                        Class("flex h-full items-center border-s border-border/70 px-1.5 text-muted-foreground outline-none hover:bg-muted hover:text-foreground focus-visible:bg-muted"),
                        On("click", () => filters.Value = filters.Peek().Where(f => f.Field != chip.Field).ToList()),
                        new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-3.5")] }))),
            new BzDropdownMenu
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuTrigger
                    {
                        RenderAs = new Slot<BzRenderProps>(p => new BzButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ButtonSize.Sm,
                            Attributes = [Splat(p.Attributes), Attr("data-slot", "filter-add"), Class("text-muted-foreground")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzIcon { Icon = FilterIcon },
                                Span("Filter"),
                            }),
                        }),
                    },
                    new BzDropdownMenuContent
                    {
                        Align = Align.Start,
                        Attributes = [Class("min-w-48")],
                        ChildContent = new Slot(() => fields.Select(field => (Content)new BzDropdownMenuSub
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzDropdownMenuSubTrigger
                                {
                                    Attributes = [Attr("data-filter-field", field.Key)],
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        field.Icon is { } icon ? new BzIcon { Icon = icon }.Render() : Spread(),
                                        Span(field.Label),
                                    }),
                                },
                                new BzDropdownMenuSubContent
                                {
                                    Attributes = [Class("min-w-40")],
                                    ChildContent = new Slot(() => field.Options.Select(option => (Content)new BzDropdownMenuCheckboxItem
                                    {
                                        Checked = Selected(filters, field.Key, option),
                                        OnCheckedChange = _ => Toggle(field.Key, option),
                                        OnSelect = e => e.PreventDefault(),
                                        Attributes = [Attr("data-filter-option", option)],
                                        ChildContent = new Slot(() => option),
                                    }).ToArray()),
                                },
                            }),
                        }).ToArray()),
                    },
                }),
            },
            When(() => filters.Value.Count > 0, () => new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.Sm,
                OnClick = () => filters.Value = Array.Empty<AppliedFilter>(),
                Attributes = [Attr("data-slot", "filter-clear"), Class("text-muted-foreground")],
                ChildContent = new Slot(() => "Clear"),
            }.Render()),
            end is null ? Spread() : Div(Class("ms-auto flex items-center gap-2"), end));
    }

    // A checkbox item wants a signal of its own; this one mirrors the shared list.
    private static Signal<bool> Selected(Signal<IReadOnlyList<AppliedFilter>> filters, string field, string option)
    {
        var mirror = new Signal<bool>(filters.Peek().Any(f => f.Field == field && f.Value == option));
        _ = new Effect(() => mirror.Value = filters.Value.Any(f => f.Field == field && f.Value == option));
        return mirror;
    }

    /// <summary>Tabler "filter" (MIT), outline.</summary>
    internal static readonly Icon FilterIcon = new("""<path d="M4 4h16v2.172a2 2 0 0 1 -.586 1.414l-4.414 4.414v7l-6 2v-8.5l-4.48 -4.928a2 2 0 0 1 -.52 -1.345v-2.227" />""", IconKind.Outline);
}
