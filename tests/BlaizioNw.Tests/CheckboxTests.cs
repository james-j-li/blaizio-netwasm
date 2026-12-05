using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class CheckboxTests
{
    [Fact]
    public void An_indeterminate_checkbox_is_mixed_and_a_click_checks_it()
    {
        var state = new Signal<CheckedState>(CheckedState.Indeterminate);
        using var r = TestHost.Render(new BaseCheckbox
        {
            Checked = state,
            Name = "terms",
            Attributes = [Id("c")],
            Indicator = new Slot<CheckboxContext>(_ => new BaseCheckboxIndicator { Attributes = [Id("i")] }),
        });

        Assert.Equal("mixed", r.Find("#c").GetAttribute("aria-checked"));
        Assert.Equal("indeterminate", r.Find("#c").GetAttribute("data-state"));
        Assert.Single(r.FindAll("#i"));
        Assert.Empty(r.FindAll("input[name=terms]"));

        r.Click(r.Find("#c"));
        Assert.Equal(CheckedState.Checked, state.Value);
        Assert.Equal("true", r.Find("#c").GetAttribute("aria-checked"));
        Assert.Single(r.FindAll("input[name=terms]"));

        r.Click(r.Find("#c"));
        Assert.Equal("false", r.Find("#c").GetAttribute("aria-checked"));
        Assert.Empty(r.FindAll("#i"));
    }

    [Fact]
    public void A_switch_flips_and_a_disabled_one_does_not()
    {
        var on = new Signal<bool>(false);
        var disabled = new Signal<bool>(false);
        using var r = TestHost.Render(new BaseSwitch { Checked = on, Disabled = disabled, AriaLabel = "Wi-Fi", Attributes = [Id("s")] });

        Assert.Equal("switch", r.Find("#s").GetAttribute("role"));
        r.Click(r.Find("#s"));
        Assert.Equal("true", r.Find("#s").GetAttribute("aria-checked"));

        disabled.Value = true;
        r.Click(r.Find("#s"));
        Assert.True(on.Value);
    }
}
