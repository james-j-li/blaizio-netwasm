using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ToggleGroupTests
{
    private static BaseToggleGroup Group(SelectionMode mode, Signal<string?>? value = null, Signal<IReadOnlyList<string>>? values = null, string? name = null) => new()
    {
        SelectionMode = mode,
        Value = value,
        Values = values,
        Name = name,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseToggleGroupItem { Value = "b", Attributes = [Attr("data-test", "b")], ChildContent = new Slot(() => "B") },
            new BaseToggleGroupItem { Value = "i", Attributes = [Attr("data-test", "i")], ChildContent = new Slot(() => "I") },
        }),
    };

    [Fact]
    public void A_toggle_reports_its_pressed_state()
    {
        var changes = new List<bool>();
        using var r = TestHost.Render(new BaseToggle { Attributes = [Id("t")], OnPressedChange = changes.Add, ChildContent = new Slot(() => "Bold") });

        r.Click(r.Find("#t"));

        Assert.Equal("true", r.Find("#t").GetAttribute("aria-pressed"));
        Assert.Equal("on", r.Find("#t").GetAttribute("data-state"));
        Assert.Equal([true], changes);
    }

    [Fact]
    public void Single_mode_presses_one_item_at_a_time_and_unpresses_it_again()
    {
        var value = new Signal<string?>(null);
        using var r = TestHost.Render(Group(SelectionMode.Single, value: value));

        r.Click(r.Find("[data-test=b]"));
        r.Click(r.Find("[data-test=i]"));
        Assert.Equal("i", value.Value);
        Assert.Equal("false", r.Find("[data-test=b]").GetAttribute("aria-pressed"));
        Assert.Equal("true", r.Find("[data-test=i]").GetAttribute("aria-pressed"));

        r.Click(r.Find("[data-test=i]"));
        Assert.Null(value.Value);
    }

    [Fact]
    public void Multiple_mode_posts_one_hidden_input_per_pressed_item()
    {
        var values = new Signal<IReadOnlyList<string>>([]);
        using var r = TestHost.Render(Group(SelectionMode.Multiple, values: values, name: "style"));

        r.Click(r.Find("[data-test=b]"));
        r.Click(r.Find("[data-test=i]"));

        Assert.Equal(["b", "i"], values.Value);
        Assert.Equal("b,i", string.Join(",", r.FindAll("input[name=style]").Select(i => i.Value)));
    }

    [Fact]
    public void Inside_a_toolbar_the_group_leaves_roving_focus_to_the_toolbar()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BaseToolbar { ChildContent = new Slot(() => Group(SelectionMode.Single)) }, scripts);

        Assert.Single(scripts.Live, c => c.Name == "rovingFocus.createRovingFocus");
        Assert.Equal("toolbar", r.Find("[data-test=b]").Parent!.Parent!.GetAttribute("role"));
    }
}
