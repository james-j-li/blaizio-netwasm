using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ColorPickerTests
{
    private static string Hex(string text, ColorFormat format = ColorFormat.Hex)
    {
        Assert.True(ColorMath.TryParse(text, out var h, out var s, out var v, out var a), text);
        return ColorMath.Format(h, s, v, a, format);
    }

    [Theory]
    [InlineData("#2563eb", "#2563eb")]
    [InlineData("2563EB", "#2563eb")]
    [InlineData("#f80", "#ff8800")]
    [InlineData("#2563eb80", "#2563eb80")]
    [InlineData("rgb(37 99 235)", "#2563eb")]
    [InlineData("rgba(37, 99, 235, 0.5)", "#2563eb80")]
    [InlineData("255 128 0", "#ff8000")]
    [InlineData("hsl(0 100% 50%)", "#ff0000")]
    [InlineData("hsb(120 100% 100%)", "#00ff00")]
    [InlineData("hwb(240 0% 0%)", "#0000ff")]
    [InlineData("device-cmyk(0% 100% 100% 0%)", "#ff0000")]
    [InlineData("oklch(0.628 0.2577 29.23)", "#ff0000")]
    public void Every_format_parses_into_the_same_color(string text, string hex) => Assert.Equal(hex, Hex(text));

    [Theory]
    [InlineData("rgb(a b c)")]
    [InlineData("banana")]
    [InlineData("#12")]
    [InlineData("")]
    [InlineData("rgb(1 2)")]
    public void Text_that_is_no_color_does_not_parse(string text) =>
        Assert.False(ColorMath.TryParse(text, out _, out _, out _, out _));

    [Fact]
    public void Serialization_writes_each_format_and_alpha_only_where_needed()
    {
        Assert.Equal("rgb(37 99 235)", Hex("#2563eb", ColorFormat.Rgb));
        Assert.Equal("rgb(37 99 235 / 0.5)", Hex("rgba(37, 99, 235, 0.5)", ColorFormat.Rgb));
        Assert.Equal("rgba(37, 99, 235, 1)", Hex("#2563eb", ColorFormat.Rgba));
        Assert.Equal("hsl(0 100% 50%)", Hex("#f00", ColorFormat.Hsl));
        Assert.Equal("device-cmyk(0% 100% 100% 0%)", Hex("#f00", ColorFormat.Cmyk));
        Assert.Equal("hsb(0 0% 0%)", Hex("#000", ColorFormat.Hsb));
        Assert.True(ColorMath.AreEqual("#ff0000", "rgb(255 0 0)"));
        Assert.False(ColorMath.AreEqual("#ff0000", "#ff000080"));
        Assert.Equal(ColorFormat.Oklch, ColorMath.PerceptualFormat(" OKLCH(0.7 0.1 20)"));
        Assert.Null(ColorMath.PerceptualFormat("#fff"));
    }

    [Fact]
    public void A_gradient_round_trips_through_its_css()
    {
        var g = new GradientValue(GradientType.Linear, 90, [new GradientStop("#ff0000", 0), new GradientStop("#0000ff", 1)]);
        Assert.Equal("linear-gradient(90deg, #ff0000 0%, #0000ff 100%)", g.ToCss());
        Assert.True(GradientValue.TryParse(g.ToCss(), out var back));
        Assert.Equal(90, back.Angle);
        Assert.Equal(["#ff0000", "#0000ff"], back.Stops.Select(s => s.Color));

        Assert.True(GradientValue.TryParse("linear-gradient(to right, #f00, rgb(0, 0, 255))", out var keyword));
        Assert.Equal(90, keyword.Angle);
        Assert.Equal([0d, 1d], keyword.Stops.Select(s => s.Position));

        Assert.True(GradientValue.TryParse("conic-gradient(from 45deg at center, #000 0%, #fff 100%)", out var conic));
        Assert.Equal(GradientType.Angular, conic.Type);
        Assert.Equal(45, conic.Angle);

        var diamond = g with { Type = GradientType.Diamond };
        Assert.True(GradientValue.TryParse(diamond.ToCss(), out var d));
        Assert.Equal(GradientType.Diamond, d.Type);

        Assert.False(GradientValue.TryParse("#fff", out _));
        Assert.Equal("#800080", g.ColorAt(0.5));
        Assert.Equal(2, g.WithStopRemoved(0).Stops.Count);   // two is the floor
        Assert.Equal(1, g.WithStopAdded(0.5, out _).Stops.Count(s => s.Position == 0.5));
    }

    [Fact]
    public void A_channel_edit_rebuilds_the_color_keeping_the_others()
    {
        Assert.Equal(["0", "100%", "50%"], ColorChannels.Components("hsl(0 100% 50%)", ColorFormat.Hsl));
        Assert.Equal(["37", "99", "235"], ColorChannels.Components("rgba(37, 99, 235, 1)", ColorFormat.Rgba));
        Assert.Equal("hsl(120 100% 50%)", ColorChannels.Rebuild(["0", "100%", "50%"], ColorFormat.Hsl, 0, 120));
        Assert.Equal("hsl(0 40% 50%)", ColorChannels.Rebuild(["0", "100%", "50%"], ColorFormat.Hsl, 1, 40));
        Assert.Null(ColorChannels.Rebuild(["0"], ColorFormat.Hsl, 3, 1));
    }

    private static BzColorPicker Picker(Signal<string> value, List<string>? commits = null, bool gradient = false) => new()
    {
        Value = value,
        ShowAlpha = true,
        ShowSaved = true,
        ShowGradient = gradient,
        Swatches = ["#ff0000", "#00ff00"],
        OnValueCommit = commits is null ? null : commits.Add,
    };

    [Fact]
    public void Dragging_the_hue_rewrites_the_value_and_a_commit_follows_on_release()
    {
        var value = new Signal<string>("#ff0000");
        var commits = new List<string>();
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Picker(value, commits), scripts);
        var sliders = scripts.Live.Where(c => c.Name == "slider.createSlider").ToList();
        Assert.Equal(2, sliders.Count);    // hue and alpha

        // 120 on the alpha slider clamps to 1 (no change); on the hue slider it is green.
        FakeScripts.Created? alpha = null;
        foreach (var s in sliders)
        {
            var before = value.Value;
            s.Callback("OnInput", "[0, 120]");
            if (value.Value == before)
            {
                alpha = s;
            }
        }

        Assert.Equal("#00ff00", value.Value);
        Assert.Equal("120", r.Find("[data-color-slider=hue] [role=slider]").GetAttribute("aria-valuenow"));

        alpha!.Callback("OnInput", "[0, 0.5]");
        Assert.Equal("#00ff0080", value.Value);
        Assert.Equal("0.5", r.Find("[data-color-slider=alpha] [role=slider]").GetAttribute("aria-valuenow"));
        alpha.Callback("OnCommit");
        Assert.Equal(["#00ff0080"], commits);
    }

    [Fact]
    public void The_area_moves_saturation_and_value()
    {
        var value = new Signal<string>("#ff0000");
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Picker(value), scripts);

        scripts.Find("colorArea.createColorArea").Callback("OnInput", "[0, 1]");

        Assert.Equal("#ffffff", value.Value);
        Assert.Equal("Saturation 0%, Brightness 100%", r.Find("[data-slot=color-area-thumb]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    public void A_swatch_applies_its_color_and_marks_itself_pressed()
    {
        var value = new Signal<string>("#2563eb");
        using var r = TestHost.Render(Picker(value));
        var green = r.Find("[data-slot=color-swatch][aria-label='#00ff00']");
        Assert.Equal("false", green.GetAttribute("aria-pressed"));

        r.Click(green);

        Assert.Equal("#00ff00", value.Value);
        Assert.Equal("true", green.GetAttribute("aria-pressed"));
        Assert.True(green.HasAttribute("data-selected"));

        value.Value = "rgb(255 0 0)";      // from outside, in another format
        Assert.Equal("true", r.Find("[data-slot=color-swatch][aria-label='#ff0000']").GetAttribute("aria-pressed"));
        Assert.Equal("false", green.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void The_text_input_accepts_any_format_and_drops_what_does_not_parse()
    {
        var value = new Signal<string>("#2563eb");
        using var r = TestHost.Render(Picker(value));
        var input = r.Find("input[data-slot=color-input]");
        Assert.Equal("#2563eb", input.Value);

        r.Change(input, "hsl(0 100% 50%)");
        Assert.Equal("#ff0000", value.Value);
        Assert.Equal("#ff0000", input.Value);

        r.Change(input, "nonsense");
        Assert.Equal("#ff0000", value.Value);
    }

    [Fact]
    public void The_opacity_field_shows_and_sets_alpha()
    {
        var value = new Signal<string>("#ff000080");
        using var r = TestHost.Render(Picker(value));
        var field = r.Find("[data-slot=color-opacity] input");
        Assert.Equal("50%", field.Value);

        r.Input(field, "25");
        r.Dispatch(field, new DomEvent("focusout"));

        Assert.Equal("#ff000040", value.Value);
    }

    [Fact]
    public void Saving_banks_the_color_once_and_a_saved_color_can_be_removed()
    {
        var value = new Signal<string>("#ff0000");
        using var r = TestHost.Render(Picker(value));
        var add = r.Find("[data-slot=color-saved-add]");
        Assert.Equal("Add current color", add.GetAttribute("aria-label"));

        r.Click(add);
        r.Click(add);
        Assert.Single(r.FindAll("[data-slot=color-saved-remove]"));

        r.Click(r.Find("[data-slot=color-saved-remove]"));
        Assert.Empty(r.FindAll("[data-slot=color-saved-remove]"));
    }

    [Fact]
    public void The_gradient_surface_seeds_a_ramp_and_the_color_parts_edit_the_selected_stop()
    {
        var value = new Signal<string>("#ff0000");
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Picker(value, gradient: true), scripts);
        var tabs = r.FindAll("[data-slot=color-mode-tab]");
        Assert.Equal(["Solid", "Gradient"], tabs.Select(t => t.Text));
        Assert.Empty(r.FindAll("[data-slot=color-gradient-bar]"));

        r.Click(tabs[1]);

        Assert.Equal("true", tabs[1].GetAttribute("aria-checked"));
        Assert.Equal("linear-gradient(180deg, #ff0000 0%, #ff000000 100%)", value.Value);
        Assert.Equal(2, r.FindAll("[data-slot=color-gradient-thumb]").Count);
        Assert.True(r.FindAll("[data-slot=color-gradient-thumb]")[0].HasAttribute("data-active"));

        r.Click(r.Find("[data-slot=color-swatch][aria-label='#00ff00']"));
        Assert.Equal("linear-gradient(180deg, #00ff00 0%, #ff000000 100%)", value.Value);

        r.Click(r.Find("[data-slot=color-gradient-add]"));
        Assert.Equal(3, r.FindAll("[data-slot=color-gradient-thumb]").Count);
        Assert.True(r.FindAll("[data-slot=color-gradient-thumb]")[1].HasAttribute("data-active"));

        r.KeyDown(r.FindAll("[data-slot=color-gradient-thumb]")[1], "Delete");
        Assert.Equal(2, r.FindAll("[data-slot=color-gradient-thumb]").Count);
        Assert.True(r.Find("[data-slot=color-gradient-remove]").HasAttribute("disabled"));

        value.Value = "#0000ff";            // a plain color from outside leaves the gradient
        Assert.Equal("true", tabs[0].GetAttribute("aria-checked"));
        Assert.Empty(r.FindAll("[data-slot=color-gradient-bar]"));
    }

    [Fact]
    public void An_oklch_value_comes_back_as_authored_while_the_color_is_untouched()
    {
        var value = new Signal<string>("oklch(0.7 0.185 285)");
        var format = new Signal<ColorFormat>(ColorFormat.Oklch);
        using var r = TestHost.Render(new BzColorPicker { Value = value, Format = format, ShowInput = true, Swatches = ["#ff0000"] });

        Assert.Equal(["0.7", "0.185", "285°"], r.FindAll("[data-slot=color-channel] input").Select(i => i.Value));

        r.Click(r.Find("[data-slot=color-swatch]"));
        Assert.StartsWith("oklch(0.628 0.258 29.2", value.Value);
    }

    // Whether the browser has the EyeDropper API is a reading of the page: a prerendered or server-rendered page
    // cannot know it, so the button comes on mount, and the first render matches that page.
    [Fact]
    public async Task The_eye_dropper_comes_on_mount_where_the_browser_has_it_never_in_a_server_render()
    {
        BzEyeDropper.IsSupported = () => true;
        BzEyeDropper.Open = () => Task.FromResult<string?>(null);
        try
        {
            var page = await NetWasm.UI.Server.ServerRenderer.RenderAsync(
                () => new BzColorPicker { Value = new Signal<string>("#ff0000"), ShowEyeDropper = true },
                new NetWasm.UI.Server.ServerRenderOptions { Path = "/" });
            Assert.True(page.Rendered);
            Assert.DoesNotContain("color-eyedropper", page.Html);

            using (var r = TestHost.Render(new BzColorPicker { Value = new Signal<string>("#ff0000"), ShowEyeDropper = true }))
            {
                Assert.Single(r.FindAll("[data-slot=color-eyedropper]"));
            }

            BzEyeDropper.IsSupported = () => false;
            using (var r = TestHost.Render(new BzColorPicker { Value = new Signal<string>("#ff0000"), ShowEyeDropper = true }))
            {
                Assert.Empty(r.FindAll("[data-slot=color-eyedropper]"));
            }
        }
        finally
        {
            BzEyeDropper.IsSupported = null;
            BzEyeDropper.Open = null;
        }
    }
}


public class ColorPickerChannelTests
{
    [Fact]
    public void Editing_one_channel_rewrites_the_value()
    {
        var value = new Signal<string>("#2563eb");
        var format = new Signal<ColorFormat>(ColorFormat.Hex);
        using var r = TestHost.Render(new BzColorPicker { Value = value, Format = format, ShowAlpha = true });
        format.Value = ColorFormat.Hsl;
        var fields = r.FindAll("[data-slot=color-channel] input");
        Assert.Equal(["221°", "83%", "53%"], fields.Select(f => f.Value));

        r.Focus(fields[1]);
        r.Input(fields[1], "40");
        Assert.Equal("hsl(221.21 40% 53.33%)", value.Value);
        r.KeyDown(fields[1], "Enter");

        Assert.Equal("hsl(221.21 40% 53.33%)", value.Value);
    }
}
