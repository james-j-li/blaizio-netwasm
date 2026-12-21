using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class SelectTests
{
    private sealed record Rendered(TestRenderer R, FakeScripts Scripts, Signal<string?> Value, Signal<IReadOnlyList<string>> Values, Signal<bool> Open);

    private static Rendered Render(bool multiple = false, string? value = null, string? name = null, bool disabled = false)
    {
        var scripts = new FakeScripts();
        var v = new Signal<string?>(value);
        var vs = new Signal<IReadOnlyList<string>>(Array.Empty<string>());
        var open = new Signal<bool>(false);
        Content Item(string val, string label, bool off = false) => new BaseSelectItem
        {
            Value = val,
            Disabled = off,
            Attributes = [Attr("data-test", val)],
            Indicator = new Slot(() => Span(Attr("data-test", "tick-" + val))),
            ChildContent = new Slot(() => label),
        };
        var app = new BaseSelect
        {
            Value = v,
            Values = vs,
            Open = open,
            Name = name,
            Disabled = disabled,
            SelectionMode = multiple ? SelectionMode.Multiple : SelectionMode.Single,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseSelectTrigger
                {
                    AriaLabel = "Fruit",
                    Attributes = [Attr("data-test", "t")],
                    ChildContent = new Slot(() => new BaseSelectValue
                    {
                        Placeholder = "Pick one",
                        Tokens = new Slot<SelectTokens>(ctx => ctx.Options.Select(o => (Content)Span(Attr("data-test", "token"), o.Content)).ToArray()),
                    }),
                },
                new BaseSelectContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BaseSelectGroup
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BaseSelectLabel { ChildContent = new Slot(() => "Fruits") },
                                Item("apple", "Apple"),
                                Item("banana", "Banana"),
                                Item("kiwi", "Kiwi", off: true),
                            }),
                        },
                    }),
                },
            }),
        };
        return new Rendered(TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, v, vs, open);
    }

    [Fact]
    public void The_trigger_is_a_named_combobox_wired_to_the_listbox()
    {
        var s = Render();
        using (s.R)
        {
            var t = s.R.Find("[data-test=t]");
            var listbox = s.R.Find("[role=listbox]");
            Assert.Equal("combobox", t.GetAttribute("role"));
            Assert.Equal("Fruit", t.GetAttribute("aria-label"));
            Assert.Equal("listbox", t.GetAttribute("aria-haspopup"));
            Assert.Equal(listbox.GetAttribute("id"), t.GetAttribute("aria-controls"));
            Assert.Equal(t.GetAttribute("id"), listbox.GetAttribute("aria-labelledby"));
            Assert.Equal("Fruits", s.R.Find("#" + s.R.Find("[role=group]").GetAttribute("aria-labelledby")).Text);
        }
    }

    [Fact]
    public void Closed_the_listbox_stays_rendered_but_hidden_and_the_placeholder_shows()
    {
        var s = Render();
        using (s.R)
        {
            var listbox = s.R.Find("[role=listbox]");
            Assert.Equal("hidden", listbox.GetAttribute("hidden"));
            Assert.Equal("closed", listbox.GetAttribute("data-state"));
            Assert.Equal(3, s.R.FindAll("[role=option]").Count);
            Assert.True(s.R.Find("[data-test=t]").HasAttribute("data-placeholder"));
            Assert.Contains("Pick one", s.R.Find("[data-test=t]").Text);
            Assert.DoesNotContain(s.Scripts.Live, c => c.Name == "menu.createMenu");
        }
    }

    [Fact]
    public void A_value_set_before_the_list_ever_opened_shows_its_label_in_the_trigger()
    {
        var s = Render(value: "banana");
        using (s.R)
        {
            var t = s.R.Find("[data-test=t]");
            Assert.Contains("Banana", t.Text);
            Assert.DoesNotContain("Pick one", t.Text);
            Assert.False(t.HasAttribute("data-placeholder"));
            Assert.Equal("true", s.R.Find("[data-test=banana]").GetAttribute("aria-selected"));
        }
    }

    [Fact]
    public void Opening_shows_the_list_and_lands_focus_on_the_selected_option()
    {
        var s = Render(value: "apple");
        using (s.R)
        {
            s.R.KeyDown(s.R.Find("[data-test=t]"), "ArrowDown");

            Assert.True(s.Open.Value);
            var listbox = s.R.Find("[role=listbox]");
            Assert.Null(listbox.GetAttribute("hidden"));
            Assert.Equal("open", listbox.GetAttribute("data-state"));
            Assert.Contains("\"initialFocus\":\"selected\"", s.Scripts.Find("menu.createMenu").Args.ToJson());
            Assert.Equal("true", s.R.Find("[data-test=t]").GetAttribute("aria-expanded"));
        }
    }

    // The data table opens a pick list from its first render when typing starts an edit.
    [Fact]
    public void A_select_open_from_its_first_render_attaches_its_listbox_behaviour()
    {
        var scripts = new FakeScripts();
        var app = new BaseSelect
        {
            DefaultValue = "apple",
            DefaultOpen = true,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseSelectTrigger { AriaLabel = "Fruit", ChildContent = new Slot(() => new BaseSelectValue()) },
                new BaseSelectContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[] { new BaseSelectItem { Value = "apple", ChildContent = new Slot(() => "Apple") } }),
                },
            }),
        };
        using var r = TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts));

        Assert.Null(r.Find("[role=listbox]").GetAttribute("hidden"));
        Assert.Contains("\"initialFocus\":\"selected\"", scripts.Find("menu.createMenu").Args.ToJson());
    }

    [Fact]
    public void Picking_an_option_sets_the_value_closes_and_gives_focus_back()
    {
        var s = Render();
        using (s.R)
        {
            s.R.Click(s.R.Find("[data-test=t]"));
            s.R.Click(s.R.Find("[data-test=banana]"));

            Assert.Equal("banana", s.Value.Value);
            Assert.False(s.Open.Value);
            Assert.Equal("hidden", s.R.Find("[role=listbox]").GetAttribute("hidden"));
            Assert.Contains("Banana", s.R.Find("[data-test=t]").Text);
            Assert.Single(s.R.FindAll("[data-test=tick-banana]"));
            Assert.Empty(s.R.FindAll("[data-test=tick-apple]"));
            Assert.Contains("menu.focusTrigger", s.Scripts.Calls);
            Assert.DoesNotContain(s.Scripts.Live, c => c.Name is "menu.createMenu" or "positioning.createPositioning");
        }
    }

    [Fact]
    public void A_disabled_option_cannot_be_picked()
    {
        var s = Render();
        using (s.R)
        {
            s.Open.Value = true;
            var kiwi = s.R.Find("[data-test=kiwi]");
            Assert.Equal("true", kiwi.GetAttribute("aria-disabled"));
            s.R.Click(kiwi);
            Assert.Null(s.Value.Value);
            Assert.True(s.Open.Value);
        }
    }

    [Fact]
    public void Escape_tab_and_an_outside_press_close_it()
    {
        var s = Render();
        using (s.R)
        {
            foreach (var key in new[] { "Escape", "Tab" })
            {
                s.Open.Value = true;
                s.R.KeyDown(s.R.Find("[role=listbox]"), key);
                Assert.False(s.Open.Value);
            }

            s.Open.Value = true;
            s.Scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");
            Assert.False(s.Open.Value);
        }
    }

    [Fact]
    public void A_multiple_select_toggles_values_stays_open_and_renders_tokens()
    {
        var s = Render(multiple: true);
        using (s.R)
        {
            Assert.Equal("true", s.R.Find("[role=listbox]").GetAttribute("aria-multiselectable"));
            Assert.True(s.R.Find("[data-test=t]").HasAttribute("data-multiple"));
            s.Open.Value = true;
            s.R.Click(s.R.Find("[data-test=banana]"));
            s.R.Click(s.R.Find("[data-test=apple]"));

            Assert.Equal(["banana", "apple"], s.Values.Value);
            Assert.True(s.Open.Value);
            Assert.Equal(["Banana", "Apple"], s.R.FindAll("[data-test=token]").Select(e => e.Text).ToArray());

            s.R.Click(s.R.Find("[data-test=banana]"));
            Assert.Equal(["apple"], s.Values.Value);
        }
    }

    [Fact]
    public void Backspace_on_a_closed_multiple_trigger_removes_the_last_token()
    {
        var s = Render(multiple: true);
        using (s.R)
        {
            s.Values.Value = ["apple", "banana"];
            s.R.KeyDown(s.R.Find("[data-test=t]"), "Backspace");
            Assert.Equal(["apple"], s.Values.Value);
            Assert.False(s.Open.Value);
        }
    }

    [Fact]
    public void A_name_posts_the_selection_through_hidden_inputs()
    {
        var s = Render(multiple: true, name: "fruit");
        using (s.R)
        {
            Assert.Empty(s.R.FindAll("input[type=hidden]"));
            s.Values.Value = ["apple", "banana"];
            var inputs = s.R.FindAll("input[type=hidden]");
            Assert.Equal(["apple", "banana"], inputs.Select(i => i.GetAttribute("value") ?? "").ToArray());
            Assert.All(inputs, i => Assert.Equal("fruit", i.GetAttribute("name")));
        }
    }

    [Fact]
    public void A_disabled_select_does_not_open()
    {
        var s = Render(disabled: true);
        using (s.R)
        {
            var t = s.R.Find("[data-test=t]");
            Assert.True(t.HasAttribute("disabled"));
            s.R.Click(t);
            Assert.False(s.Open.Value);
        }
    }

    // A prerendered or server-rendered page is written after the first update, and the browser adopts it with
    // its first render, before that update: whatever the trigger shows must already be there when the select
    // has been built, not one update later (or hydration throws the trigger's label away and builds it again).
    // The order of builds tells: the label in the trigger must be built before whatever follows the select.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_selected_label_is_in_the_first_render_not_one_update_later(bool multiple)
    {
        var order = new List<string>();
        var app = new Probe(() => Div(
            new BaseSelect
            {
                DefaultValue = multiple ? null : "banana",
                DefaultValues = multiple ? ["banana"] : null,
                SelectionMode = multiple ? SelectionMode.Multiple : SelectionMode.Single,
                ChildContent = new Slot(() => new Content[]
                {
                    new BaseSelectTrigger
                    {
                        ChildContent = new Slot(() => new BaseSelectValue
                        {
                            Placeholder = "Pick one",
                            Tokens = multiple ? new Slot<SelectTokens>(ctx => ctx.Options.Select(o => (Content)Span(Attr("data-test", "token"), o.Content)).ToArray()) : null,
                        }),
                    },
                    new BaseSelectContent
                    {
                        Inline = true,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BaseSelectItem { Value = "apple", ChildContent = new Slot(() => "Apple") },
                            new BaseSelectItem
                            {
                                Value = "banana",
                                ChildContent = new Slot(() =>
                                {
                                    order.Add("label");
                                    return "Banana";
                                }),
                            },
                        }),
                    },
                }),
            },
            new Probe(() =>
            {
                order.Add("next");
                return Span();
            })));
        using var r = TestRenderer.Render(app, new Services().Add<IBzScripts>(new FakeScripts()));

        // Once in the option, once in the trigger: both before the select's next sibling.
        Assert.Equal(["label", "label", "next"], order);
        Assert.Contains("Banana", r.Find("[role=combobox]").Text);
        Assert.DoesNotContain("Pick one", r.Find("[role=combobox]").Text);
    }

    private sealed class Probe(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
