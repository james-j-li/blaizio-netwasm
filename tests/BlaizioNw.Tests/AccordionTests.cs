using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class AccordionTests
{
    private static BaseAccordion Accordion(SelectionMode mode, bool collapsible = false, Signal<string?>? value = null) => new()
    {
        SelectionMode = mode,
        Collapsible = collapsible,
        Value = value,
        HeadingLevel = 4,
        ChildContent = new Slot(() => new Content[]
        {
            Item("a"),
            Item("b"),
        }),
    };

    private static BaseAccordionItem Item(string v) => new()
    {
        Value = v,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseAccordionTrigger { Attributes = [Attr("data-test", "t-" + v)], ChildContent = new Slot(() => "Trigger " + v) },
            new BaseAccordionContent { Attributes = [Attr("data-test", "c-" + v)], ChildContent = new Slot(() => "Content " + v) },
        }),
    };

    [Fact]
    public void Single_mode_keeps_one_item_open_and_labels_its_region()
    {
        using var r = TestHost.Render(Accordion(SelectionMode.Single));

        r.Click(r.Find("[data-test=t-a]"));
        var content = r.Find("[data-test=c-a]");
        Assert.Equal("region", content.GetAttribute("role"));
        Assert.Equal(r.Find("[data-test=t-a]").GetAttribute("id"), content.GetAttribute("aria-labelledby"));
        Assert.Equal(content.GetAttribute("id"), r.Find("[data-test=t-a]").GetAttribute("aria-controls"));
        Assert.Equal("h4", r.Find("[data-test=t-a]").Parent!.Tag);

        r.Click(r.Find("[data-test=t-b]"));
        Assert.Equal("false", r.Find("[data-test=t-a]").GetAttribute("aria-expanded"));
        Assert.Equal("true", r.Find("[data-test=t-b]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void A_single_accordion_only_closes_its_open_item_when_collapsible()
    {
        var value = new Signal<string?>("a");
        using (var r = TestHost.Render(Accordion(SelectionMode.Single, value: value)))
        {
            r.Click(r.Find("[data-test=t-a]"));
            Assert.Equal("a", value.Value);
        }

        using (var r = TestHost.Render(Accordion(SelectionMode.Single, collapsible: true, value: value)))
        {
            r.Click(r.Find("[data-test=t-a]"));
            Assert.Null(value.Value);
        }
    }

    [Fact]
    public void Multiple_mode_opens_items_independently()
    {
        using var r = TestHost.Render(Accordion(SelectionMode.Multiple));

        r.Click(r.Find("[data-test=t-a]"));
        r.Click(r.Find("[data-test=t-b]"));

        Assert.Equal("true", r.Find("[data-test=t-a]").GetAttribute("aria-expanded"));
        Assert.Equal("true", r.Find("[data-test=t-b]").GetAttribute("aria-expanded"));
    }
}
