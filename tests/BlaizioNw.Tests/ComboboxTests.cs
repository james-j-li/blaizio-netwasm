using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ComboboxTests
{
    private sealed record Fruit(int Id, string Name);

    private static readonly Fruit[] Fruits = [new(1, "Apple"), new(2, "Banana"), new(3, "Cherry")];

    private static TestRenderer Single(Signal<Fruit?> value, FakeScripts scripts, string? name = null, Prop<IReadOnlyList<Fruit>>? items = null) =>
        TestRenderer.Render(
            new BzCombobox<Fruit>
            {
                Items = items ?? Fruits,
                ItemToStringValue = f => f.Name,
                Value = value,
                Name = name,
                Label = "Fruit",
                ChildContent = new Slot(() => new Content[]
                {
                    new BzComboboxInput { Placeholder = "Pick", ShowClear = true },
                    new BzComboboxContent
                    {
                        Inline = true,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzComboboxEmpty { ChildContent = new Slot(() => "None") },
                            new BzComboboxList<Fruit>
                            {
                                ChildContent = new Slot<Fruit>(f => new BzComboboxItem<Fruit>
                                {
                                    Value = f,
                                    Attributes = [Attr("data-test", f.Name)],
                                    ChildContent = new Slot(() => f.Name),
                                }),
                            },
                        }),
                    },
                }),
            },
            new Services().Add<IBzScripts>(scripts));

    [Fact]
    public void The_input_is_a_combobox_controlling_the_list_and_anchoring_the_popup()
    {
        var scripts = new FakeScripts();
        using var r = Single(new Signal<Fruit?>(null), scripts);
        var input = r.Find("input[role=combobox]");
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("list", input.GetAttribute("aria-autocomplete"));
        Assert.Equal("Fruit", input.GetAttribute("aria-label"));
        Assert.Null(r.FindAll("[role=listbox]").FirstOrDefault());

        r.Click(input);
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        var list = r.Find("[role=listbox]");
        Assert.Equal(list.GetAttribute("id"), input.GetAttribute("aria-controls"));
        var content = r.Find("[data-slot=combobox-content]");
        Assert.Equal("open", content.GetAttribute("data-state"));
        Assert.Equal("false", content.GetAttribute("data-chips"));
        Assert.NotNull(r.Find("[data-slot=input-group][data-bz-combobox-anchor]"));
        Assert.Single(scripts.Live, c => c.Name == "combobox.createCombobox");
    }

    [Fact]
    public void Typing_filters_and_a_miss_shows_the_empty_state()
    {
        var scripts = new FakeScripts();
        using var r = Single(new Signal<Fruit?>(null), scripts);
        var input = r.Find("input[role=combobox]");
        r.Input(input, "an");
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.NotNull(r.Find("[data-test=Apple]").GetAttribute("hidden"));
        Assert.Null(r.Find("[data-test=Banana]").GetAttribute("hidden"));
        Assert.Empty(r.FindAll("[data-slot=combobox-empty]"));

        r.Input(input, "zzz");
        Assert.Single(r.FindAll("[data-slot=combobox-empty]"));
    }

    [Fact]
    public void A_pick_sets_the_typed_value_closes_and_echoes_its_text()
    {
        var scripts = new FakeScripts();
        var value = new Signal<Fruit?>(null);
        using var r = Single(value, scripts, name: "fruit");
        var input = r.Find("input[role=combobox]");
        r.Input(input, "ch");
        r.Click(r.Find("[data-test=Cherry]"));
        Assert.Equal(Fruits[2], value.Value);
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("Cherry", input.GetProperty("value"));
        Assert.Equal("Cherry", r.Find("input[type=hidden][name=fruit]").GetAttribute("value"));

        // Reopened, the chosen item is marked and nothing is filtered out.
        r.Click(input);
        Assert.Equal("true", r.Find("[data-test=Cherry]").GetAttribute("aria-selected"));
        Assert.Single(r.FindAll("[data-test=Cherry] [data-bz-combobox-item-indicator]"));
        Assert.Empty(r.FindAll("[role=option][hidden]"));
    }

    [Fact]
    public void Setting_the_typed_signal_moves_the_selection_and_clear_drops_it()
    {
        var scripts = new FakeScripts();
        var value = new Signal<Fruit?>(null);
        using var r = Single(value, scripts);
        Assert.Empty(r.FindAll("[data-slot=combobox-clear]"));
        value.Value = Fruits[1];
        var input = r.Find("input[role=combobox]");
        Assert.Equal("Banana", input.GetProperty("value"));

        r.Click(r.Find("[data-slot=combobox-clear]"));
        Assert.Null(value.Value);
        Assert.Equal("", input.GetProperty("value"));
        Assert.Contains("combobox.focusInput", scripts.Calls);
    }

    [Fact]
    public void Escape_closes_and_the_abandoned_search_goes()
    {
        var scripts = new FakeScripts();
        var value = new Signal<Fruit?>(Fruits[0]);
        using var r = Single(value, scripts);
        var input = r.Find("input[role=combobox]");
        r.Input(input, "Ban");
        r.KeyDown(input, "Escape");
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("Apple", input.GetProperty("value"));
        Assert.Equal(Fruits[0], value.Value);
    }

    [Fact]
    public void Emptying_a_single_select_field_deselects()
    {
        var scripts = new FakeScripts();
        var value = new Signal<Fruit?>(Fruits[0]);
        using var r = Single(value, scripts);
        r.Input(r.Find("input[role=combobox]"), "");
        Assert.Null(value.Value);
    }

    [Fact]
    public void Multiple_toggles_chips_and_backspace_removes_the_last()
    {
        var scripts = new FakeScripts();
        var values = new Signal<IReadOnlyList<string>>(new[] { "Apple" });
        using var r = TestRenderer.Render(
            new BzCombobox<string>
            {
                Items = new[] { "Apple", "Banana", "Cherry" },
                SelectionMode = SelectionMode.Multiple,
                Values = values,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzComboboxChips
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzComboboxValue<string>
                            {
                                Selection = new Slot<IReadOnlyList<string>>(items =>
                                    items.Select(i => (Content)new BzComboboxChip<string> { Value = i, ChildContent = new Slot(() => i) }).ToArray()),
                            },
                            new BzComboboxChipsInput(),
                        }),
                    },
                    new BzComboboxContent
                    {
                        Inline = true,
                        ChildContent = new Slot(() => new BzComboboxList<string>
                        {
                            ChildContent = new Slot<string>(f => new BzComboboxItem<string> { Value = f, Attributes = [Attr("data-test", f)], ChildContent = new Slot(() => f) }),
                        }),
                    },
                }),
            },
            new Services().Add<IBzScripts>(scripts));
        Assert.Single(r.FindAll("[data-slot=combobox-chip]"));
        Assert.NotNull(r.Find("[data-slot=combobox-chips][data-bz-combobox-anchor]"));
        var input = r.Find("input[role=combobox]");
        r.Click(input);
        r.Click(r.Find("[data-test=Cherry]"));
        Assert.Equal(["Apple", "Cherry"], values.Value);
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Equal(2, r.FindAll("[data-slot=combobox-chip]").Count());

        r.Click(r.Find("[data-slot=combobox-chip][data-value=Apple] [data-slot=combobox-chip-remove]"));
        Assert.Equal(["Cherry"], values.Value);

        r.KeyDown(input, "Backspace");
        Assert.Empty(values.Value);
        Assert.Empty(r.FindAll("[data-slot=combobox-chip]"));
    }

    [Fact]
    public void New_items_re_render_the_list_and_a_pick_from_them_sticks()
    {
        var scripts = new FakeScripts();
        var value = new Signal<Fruit?>(null);
        var items = new Signal<IReadOnlyList<Fruit>>(Fruits);
        using var r = Single(value, scripts, items: items);
        r.Click(r.Find("input[role=combobox]"));
        Assert.Equal(3, r.FindAll("[role=option]").Count);

        // A server-side search hands over a new list while the popup is open.
        items.Value = [new(4, "Date"), new(5, "Elderberry")];
        Assert.Equal(["Date", "Elderberry"], r.FindAll("[role=option]").Select(o => o.Text).ToArray());
        r.Click(r.Find("[data-test=Elderberry]"));
        Assert.Equal(5, value.Value?.Id);

        // The pick stays shown when the list moves on without it.
        items.Value = Fruits;
        Assert.Equal("Elderberry", r.Find("input[role=combobox]").Value);
        r.Click(r.Find("input[role=combobox]"));
        Assert.Equal(3, r.FindAll("[role=option]").Count);
        Assert.Empty(r.FindAll("[role=option][aria-selected=true]"));
    }
}
