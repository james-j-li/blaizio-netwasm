using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class RadioGroupTests
{
    [Fact]
    public void Choosing_a_radio_unchecks_the_others_and_posts_its_value()
    {
        var value = new Signal<string?>(null);
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BaseRadioGroup
        {
            Value = value,
            Name = "plan",
            Required = true,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseRadioGroupItem { Value = "free", Attributes = [Attr("data-test", "free")], Indicator = new Slot(() => Span(Id("dot"))) },
                new BaseRadioGroupItem { Value = "pro", Attributes = [Attr("data-test", "pro")] },
            }),
        }, scripts);

        Assert.Equal("true", r.Find("[role=radiogroup]").GetAttribute("aria-required"));
        Assert.Empty(r.FindAll("#dot"));

        r.Click(r.Find("[data-test=free]"));
        Assert.Equal("true", r.Find("[data-test=free]").GetAttribute("aria-checked"));
        Assert.Single(r.FindAll("#dot"));
        Assert.Equal("free", r.Find("input[name=plan]").Value);

        r.Click(r.Find("[data-test=pro]"));
        Assert.Equal("false", r.Find("[data-test=free]").GetAttribute("aria-checked"));
        Assert.Equal("pro", value.Value);
        Assert.Equal("pro", r.Find("input[name=plan]").Value);
        Assert.Contains("\"selectOnFocus\":true", scripts.Find("rovingFocus.createRovingFocus").Args.ToJson());
    }
}
