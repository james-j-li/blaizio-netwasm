using System.Collections.Generic;
using System.Linq;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ComboboxSection
{
    public const string Title = "Combobox";

    private static readonly string[] Frameworks = ["Next.js", "SvelteKit", "Nuxt.js", "Remix", "Astro"];

    public static Node Build()
    {
        var value = new Signal<string?>(null);
        var values = new Signal<IReadOnlyList<string>>(new[] { "Remix" });
        var found = new Signal<IReadOnlyList<string>>(Countries.Take(5).ToArray());
        Slot T(string s) => new(() => s);
        return Div(Class("row"),
            Div(Style("width:16rem"),
                new BzCombobox<string>
                {
                    Items = Frameworks,
                    Value = value,
                    Label = "Framework",
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxInput { Placeholder = "Select a framework", ShowClear = true, Attributes = [Attr("data-test", "cb-input")] },
                        new BzComboboxContent
                        {
                            Attributes = [Attr("data-test", "cb-content")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxEmpty { Attributes = [Attr("data-test", "cb-empty")], ChildContent = T("No items found.") },
                                new BzComboboxList<string>
                                {
                                    ChildContent = new Slot<string>(f => new BzComboboxItem<string> { Value = f, ChildContent = T(f) }),
                                },
                            }),
                        },
                    }),
                }),
            Div(Style("width:20rem"),
                new BzCombobox<string>
                {
                    Items = Frameworks,
                    SelectionMode = SelectionMode.Multiple,
                    Values = values,
                    Label = "Frameworks",
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxChips
                        {
                            Attributes = [Attr("data-test", "cbm-chips")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxValue<string>
                                {
                                    Selection = new Slot<IReadOnlyList<string>>(items => items
                                        .Select(i => (Content)new BzComboboxChip<string> { Value = i, ChildContent = T(i) })
                                        .ToArray()),
                                },
                                new BzComboboxChipsInput { Placeholder = "Add framework", Attributes = [Attr("data-test", "cbm-input")] },
                            }),
                        },
                        new BzComboboxContent
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxEmpty { ChildContent = T("No items found.") },
                                new BzComboboxList<string>
                                {
                                    ChildContent = new Slot<string>(f => new BzComboboxItem<string> { Value = f, ChildContent = T(f) }),
                                },
                            }),
                        },
                    }),
                }),
            // Items from a "server": the search hands back a new list, and the list follows it.
            Div(Style("width:16rem"),
                new BzCombobox<string>
                {
                    Items = found,
                    ShouldFilter = false,
                    OnSearchChange = q => found.Value = Countries.Where(c => c.StartsWith(q ?? "", System.StringComparison.OrdinalIgnoreCase)).Take(5).ToArray(),
                    Label = "Country",
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxInput { Placeholder = "Search countries", Attributes = [Attr("data-test", "cbs-input")] },
                        new BzComboboxContent
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxEmpty { ChildContent = T("No country found.") },
                                new BzComboboxList<string>
                                {
                                    ChildContent = new Slot<string>(f => new BzComboboxItem<string> { Value = f, ChildContent = T(f) }),
                                },
                            }),
                        },
                    }),
                }),
            P(Id("cb-state"), Text(() => "value: " + (value.Value ?? "none") + "; values: " + string.Join(",", values.Value))));
    }

    private static readonly string[] Countries =
        ["Argentina", "Australia", "Austria", "Belgium", "Brazil", "Canada", "Chile", "Denmark", "Finland", "France", "Germany", "Greece", "Norway", "Portugal", "Spain", "Sweden"];
}
