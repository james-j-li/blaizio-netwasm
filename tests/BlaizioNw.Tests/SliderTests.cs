using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class SliderTests
{
    private static BaseSlider Range(Signal<IReadOnlyList<double>> values, List<IReadOnlyList<double>> commits, double step = 5, int gap = 0) => new()
    {
        Value = values,
        Step = step,
        MinStepsBetweenThumbs = gap,
        Name = "price",
        OnValueCommit = commits.Add,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseSliderTrack { ChildContent = new Slot(() => new BaseSliderRange { Attributes = [Id("range")] }) },
            new BaseSliderThumb { Index = 0, Attributes = [Id("lo")] },
            new BaseSliderThumb { Index = 1, Attributes = [Id("hi")] },
        }),
    };

    [Fact]
    public void A_proposed_value_is_snapped_to_the_step_and_clamped_to_the_domain()
    {
        var values = new Signal<IReadOnlyList<double>>([20, 80]);
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Range(values, []), scripts);
        var slider = scripts.Find("slider.createSlider");

        slider.Callback("OnInput", "[0, 33.4]");
        Assert.Equal("35", r.Find("#lo").GetAttribute("aria-valuenow"));

        slider.Callback("OnInput", "[1, 140]");
        Assert.Equal("100", r.Find("#hi").GetAttribute("aria-valuenow"));
        Assert.Equal([35d, 100d], values.Value);
        Assert.Equal("--bz-slider-range-start:0.35;--bz-slider-range-end:1", r.Find("#range").GetAttribute("style"));
    }

    [Fact]
    public void The_large_step_defaults_to_ten_steps_and_can_be_set()
    {
        var scripts = new FakeScripts();
        using (var r = TestHost.Render(Range(new([20, 80]), []), scripts))
        {
            Assert.Equal("50", r.Find("[data-bz-slider]").GetAttribute("data-large-step"));
        }

        using var s = TestHost.Render(new BzSlider { Step = 0.5, LargeStep = 25, Attributes = [Id("s")] }, new FakeScripts());
        Assert.Equal("25", s.Find("[data-bz-slider]").GetAttribute("data-large-step"));
        Assert.Equal("0.5", s.Find("[data-bz-slider]").GetAttribute("data-step"));
    }

    [Fact]
    public void Thumbs_cannot_pass_each_other_or_come_closer_than_the_gap()
    {
        var values = new Signal<IReadOnlyList<double>>([20, 40]);
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Range(values, [], gap: 2), scripts);

        scripts.Find("slider.createSlider").Callback("OnInput", "[0, 90]");

        Assert.Equal([30d, 40d], values.Value);
    }

    [Fact]
    public void Fractional_steps_do_not_drift_and_post_in_invariant_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var values = new Signal<IReadOnlyList<double>>([0.2, 0.9]);
            var scripts = new FakeScripts();
            using var r = TestHost.Render(Range(values, [], step: 0.1), scripts);

            scripts.Find("slider.createSlider").Callback("OnInput", "[0, 0.30000000000000004]");

            Assert.Equal(0.3, values.Value[0]);
            Assert.Equal("0.3,0.9", string.Join(",", r.FindAll("input[name=price]").Select(i => i.Value)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Commit_reports_the_settled_values()
    {
        var values = new Signal<IReadOnlyList<double>>([20, 80]);
        var commits = new List<IReadOnlyList<double>>();
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Range(values, commits), scripts);
        var slider = scripts.Find("slider.createSlider");

        slider.Callback("OnInput", "[0, 50]");
        slider.Callback("OnCommit");
        Assert.Equal([50d, 80d], Assert.Single(commits));
    }

    [Fact]
    public void The_styled_single_thumb_slider_writes_back_to_a_number_signal()
    {
        var value = new Signal<double>(10);
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzSlider { Value = value, AriaLabel = "Volume", TooltipMode = SliderTooltip.Always }, scripts);

        var thumb = r.Find("[role=slider]");
        Assert.Equal("Volume", thumb.GetAttribute("aria-label"));
        Assert.Equal("10", r.Find("[data-slot=slider-tooltip]").Text);

        scripts.Find("slider.createSlider").Callback("OnInput", "[0, 42]");
        Assert.Equal(42, value.Value);
        Assert.Equal("42", r.Find("[data-slot=slider-tooltip]").Text);

        value.Value = 7;
        Assert.Equal("7", thumb.GetAttribute("aria-valuenow"));
    }
}
