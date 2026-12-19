using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>InputText and InputGroup.</summary>
public class InputTextTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Component c)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(c, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void A_text_field_follows_typing_and_a_value_the_caller_sets()
    {
        var value = new Signal<string>("");
        var changes = new List<string>();
        var (r, _) = Render(new BzInputText { Value = value, OnValueChange = changes.Add, Placeholder = "Name" });
        using (r)
        {
            var input = r.Find("input[data-slot=input]");
            Assert.Equal("Name", input.GetAttribute("placeholder"));
            r.Input(input, "Ada");
            Assert.Equal("Ada", value.Value);
            Assert.Equal(["Ada"], changes);

            value.Value = "Grace";
            Assert.Equal("Grace", input.Value);
        }
    }

    [Fact]
    public void Rows_make_a_textarea()
    {
        var (r, _) = Render(new BzInputText { Rows = 3 });
        using (r)
        {
            var area = r.Find("textarea[data-slot=textarea]");
            Assert.Equal("3", area.GetAttribute("rows"));
            Assert.Contains("bz-textarea", area.GetAttribute("class"));
        }
    }

    // A prerendered or server-rendered page writes a textarea's value as its text (that is its value in HTML), so
    // the first render carries the same text: hydration then keeps the page's node instead of replacing it.
    [Fact]
    public void A_textarea_starts_with_its_value_as_text_as_a_prerendered_page_has_it()
    {
        var value = new Signal<string>("# Notes");
        var (r, _) = Render(new BzInputText { Rows = 3, Value = value });
        using (r)
        {
            var area = r.Find("textarea");
            Assert.Equal("# Notes", area.Text);
            Assert.Equal("# Notes", area.Value);
            r.Input(area, "# Notes!");
            Assert.Equal("# Notes!", area.Value);
        }

        var (empty, _) = Render(new BzInputText { Rows = 3 });
        using (empty)
        {
            Assert.Equal("", empty.Find("textarea").Text);
        }
    }

    [Fact]
    public void A_debounced_field_waits_but_enter_and_leaving_commit_at_once()
    {
        var value = new Signal<string>("");
        var keys = new List<string>();
        var (r, _) = Render(new BzInputText { Value = value, DebounceDelay = 60_000, OnKeyDown = e => keys.Add(e.Key) });
        using (r)
        {
            var input = r.Find("input");
            r.Input(input, "hel");
            Assert.Equal("", value.Value);

            r.KeyDown(input, "Enter");
            Assert.Equal("hel", value.Value);
            Assert.Equal(["Enter"], keys);

            r.Input(input, "hello");
            r.Dispatch(input, new DomEvent("focusout"));
            Assert.Equal("hello", value.Value);
        }
    }

    [Fact]
    public void Guard_attributes_are_written_and_the_guards_loaded()
    {
        var (r, scripts) = Render(new BzInputText { PreventKeys = "enter", AutoFocus = true, AutoSelect = true });
        using (r)
        {
            var input = r.Find("input");
            Assert.Equal("enter", input.GetAttribute("data-bz-prevent-keys"));
            Assert.True(input.HasAttribute("data-bz-autofocus"));
            Assert.True(input.HasAttribute("data-bz-autoselect"));
            Assert.Contains("core.installGuards", scripts.Calls);
        }
    }

    [Fact]
    public void A_group_input_carries_the_control_slot_and_the_addons_their_edges()
    {
        var (r, _) = Render(new BzInputGroup
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzInputGroupInput { Placeholder = "Search" },
                new BzInputGroupAddon { Align = InputGroupAddonAlign.InlineEnd, ChildContent = new Slot(() => new BzInputGroupText { ChildContent = new Slot(() => "USD") }) },
            }),
        });
        using (r)
        {
            Assert.Equal("group", r.Find("[data-slot=input-group]").GetAttribute("role"));
            var input = r.Find("input");
            Assert.Equal("input-group-control", input.GetAttribute("data-slot"));
            Assert.Contains("bz-input-group-input", input.GetAttribute("class"));
            Assert.Contains("bz-input", input.GetAttribute("class"));
            var addon = r.Find("[data-slot=input-group-addon]");
            Assert.Equal("inline-end", addon.GetAttribute("data-align"));
            Assert.Equal("USD", addon.Text);
        }
    }

}
