using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class InputNumberTests
{
    private static TestRenderer Render<T>(BzInputNumber<T> field) =>
        TestRenderer.Render(field, new Services().Add<IBzScripts>(new FakeScripts()));

    private static void Blur(TestRenderer r, TestElement e) => r.Dispatch(e, new DomEvent("focusout"));

    [Fact]
    public void Typing_commits_live_and_leaving_clamps_snaps_and_formats()
    {
        var value = new Signal<decimal>(0);
        using var r = Render(new BzInputNumber<decimal>
        {
            Value = value, Min = 0, Max = 100, Step = 0.5, Format = "N2", Culture = CultureInfo.InvariantCulture,
        });
        var input = r.Find("[role=spinbutton]");
        Assert.Equal("0.00", input.Value);

        r.Focus(input);
        Assert.Equal("0", input.Value);   // raw while editing
        r.Input(input, "42.3");
        Assert.Equal(42.3m, value.Value);
        Assert.Equal("42.3", input.Value);

        Blur(r, input);
        Assert.Equal(42.5m, value.Value);   // snapped to the 0.5 grid
        Assert.Equal("42.50", input.Value);

        r.Focus(input);
        r.Input(input, "250");
        Assert.Equal(100m, value.Value);   // clamped live
        Blur(r, input);
        Assert.Equal("100.00", input.Value);
        Assert.Equal("100", input.GetAttribute("aria-valuenow"));
        Assert.Equal("0", input.GetAttribute("aria-valuemin"));
        Assert.Equal("100", input.GetAttribute("aria-valuemax"));
    }

    [Fact]
    public void Arrow_keys_step_shift_takes_the_large_step_and_home_end_jump_to_the_bounds()
    {
        var value = new Signal<int>(5);
        using var r = Render(new BzInputNumber<int> { Value = value, Min = 0, Max = 50 });
        var input = r.Find("[role=spinbutton]");

        r.KeyDown(input, "ArrowUp");
        Assert.Equal(6, value.Value);
        r.KeyDown(input, "ArrowUp", EventModifiers.Shift);
        Assert.Equal(16, value.Value);
        r.KeyDown(input, "ArrowDown");
        Assert.Equal(15, value.Value);
        r.KeyDown(input, "End");
        Assert.Equal(50, value.Value);
        Assert.Equal("50", input.Value);
        r.KeyDown(input, "Home");
        Assert.Equal(0, value.Value);
    }

    [Fact]
    public void A_step_button_disables_itself_at_the_bound_it_moves_towards()
    {
        var value = new Signal<int>(9);
        using var r = Render(new BzInputNumber<int> { Value = value, Max = 10 });
        var up = r.Find("[data-direction=increment]");
        Assert.False(up.HasAttribute("disabled"));
        Assert.Equal("-1", up.GetAttribute("tabindex"));
        Assert.Equal("Increase", up.GetAttribute("aria-label"));

        r.Dispatch(up, new DomEvent("pointerdown"));
        r.Dispatch(up, new DomEvent("pointerup"));

        Assert.Equal(10, value.Value);
        Assert.True(up.HasAttribute("disabled"));
        Assert.False(r.Find("[data-direction=decrement]").HasAttribute("disabled"));
    }

    [Fact]
    public void A_whole_number_field_refuses_a_fraction_and_an_empty_one_reverts_on_leaving()
    {
        var value = new Signal<int>(7);
        using var r = Render(new BzInputNumber<int> { Value = value });
        var input = r.Find("[role=spinbutton]");

        r.Focus(input);
        r.Input(input, "2.7");
        Assert.Equal(7, value.Value);
        r.Input(input, "");
        Blur(r, input);
        Assert.Equal(7, value.Value);
        Assert.Equal("7", input.Value);
    }

    [Fact]
    public void A_nullable_field_can_be_emptied_and_steps_from_the_nearest_bound()
    {
        var value = new Signal<double?>(3);
        using var r = Render(new BzInputNumber<double?> { Value = value, Min = 1 });
        var input = r.Find("[role=spinbutton]");

        r.Focus(input);
        r.Input(input, "");
        Assert.Null(value.Value);
        Assert.Null(input.GetAttribute("aria-valuenow"));
        Blur(r, input);
        Assert.Equal("", input.Value);

        r.KeyDown(input, "ArrowUp");
        Assert.Equal(2d, value.Value);
    }

    [Fact]
    public void A_value_the_caller_changes_reaches_the_display()
    {
        var value = new Signal<int>(1);
        using var r = Render(new BzInputNumber<int> { Value = value });
        var input = r.Find("[role=spinbutton]");

        value.Value = 12;
        Assert.Equal("12", input.Value);

        // Mid-edit, a reset still lands; the user's own echo does not rewrite their text.
        r.Focus(input);
        r.Input(input, "40.");
        value.Value = 3;
        Assert.Equal("3", input.Value);
    }

    [Fact]
    public void A_disabled_field_is_disabled_everywhere_and_ignores_keys()
    {
        var value = new Signal<int>(1);
        using var r = Render(new BzInputNumber<int> { Value = value, Disabled = true });
        var input = r.Find("[role=spinbutton]");

        Assert.True(input.HasAttribute("disabled"));
        Assert.True(r.Find("[data-bz-input-number-group]").HasAttribute("data-disabled"));
        Assert.True(r.Find("[data-direction=increment]").HasAttribute("disabled"));
        r.KeyDown(input, "ArrowUp");
        Assert.Equal(1, value.Value);
    }
}
