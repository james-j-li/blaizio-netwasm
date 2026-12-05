using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SelectSection
{
    public const string Title = "Select";

    public static Node Build()
    {
        var fruit = new Signal<string?>(null);
        var toppings = new Signal<IReadOnlyList<string>>(new[] { "cheese" });
        var size = new Signal<string?>("m");
        Slot T(string s) => new(() => s);
        Content Item(string value, string label) => new BzSelectItem { Value = value, Attributes = [Attr("data-test", "sel-" + value)], ChildContent = T(label) };
        return Div(Class("row"),
            new BzSelect
            {
                Value = fruit,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        AriaLabel = "Fruit",
                        Attributes = [Attr("data-test", "sel-trigger"), Style("width:12rem")],
                        ChildContent = new Slot(() => new BzSelectValue { Placeholder = "Select a fruit" }),
                    },
                    new BzSelectContent
                    {
                        Attributes = [Attr("data-test", "sel-content")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSelectGroup
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzSelectLabel { ChildContent = T("Fruits") },
                                    Item("apple", "Apple"),
                                    Item("banana", "Banana"),
                                    Item("blueberry", "Blueberry"),
                                }),
                            },
                            new BzSelectSeparator(),
                            new BzSelectGroup
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzSelectLabel { ChildContent = T("Other") },
                                    Item("grapes", "Grapes"),
                                    new BzSelectItem { Value = "pineapple", Disabled = true, ChildContent = T("Pineapple") },
                                }),
                            },
                        }),
                    },
                }),
            },
            new BzSelect
            {
                SelectionMode = SelectionMode.Multiple,
                Values = toppings,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        AriaLabel = "Toppings",
                        Attributes = [Attr("data-test", "sel-multi-trigger"), Style("width:14rem")],
                        ChildContent = new Slot(() => new BzSelectValue { Placeholder = "Toppings" }),
                    },
                    new BzSelectContent
                    {
                        Attributes = [Attr("data-test", "sel-multi-content")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Item("cheese", "Cheese"),
                            Item("ham", "Ham"),
                            Item("olives", "Olives"),
                            Item("mushrooms", "Mushrooms"),
                        }),
                    },
                }),
            },
            new BzSelect
            {
                Value = size,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        AriaLabel = "Size",
                        Size = SelectTriggerSize.Sm,
                        Attributes = [Attr("data-test", "sel-aligned-trigger")],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Position = SelectPosition.ItemAligned,
                        Scroll = SelectScrollMode.Buttons,
                        Attributes = [Attr("data-test", "sel-aligned-content")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            Item("s", "Small"),
                            Item("m", "Medium"),
                            Item("l", "Large"),
                        }),
                    },
                }),
            },
            P(Id("sel-state"), Text(() => "fruit: " + (fruit.Value ?? "none") + ", toppings: " + string.Join("+", toppings.Value) + ", size: " + size.Value)));
    }
}
