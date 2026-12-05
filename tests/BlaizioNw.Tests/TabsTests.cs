using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class TabsTests
{
    private static BaseTabs Tabs(Signal<string?> value, TabsActivationMode mode, FakeScripts scripts) => new()
    {
        Value = value,
        ActivationMode = mode,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseTabsList
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BaseTabsTrigger { Value = "one", Attributes = [Attr("data-test", "one")], ChildContent = new Slot(() => "One") },
                    new BaseTabsTrigger { Value = "two", Attributes = [Attr("data-test", "two")], ChildContent = new Slot(() => "Two") },
                    new BaseTabsTrigger { Value = "off", Disabled = true, Attributes = [Attr("data-test", "off")], ChildContent = new Slot(() => "Off") },
                }),
            },
            new BaseTabsContent { Value = "one", ChildContent = new Slot(() => "Panel one") },
            new BaseTabsContent { Value = "two", ChildContent = new Slot(() => "Panel two") },
        }),
    };

    [Fact]
    public void Selecting_a_tab_shows_its_panel_labelled_by_it()
    {
        var value = new Signal<string?>("one");
        using var r = TestHost.Render(Tabs(value, TabsActivationMode.Manual, new FakeScripts()));

        Assert.Equal("Panel one", r.Find("[role=tabpanel]").Text);
        Assert.Equal("true", r.Find("[data-test=one]").GetAttribute("aria-selected"));

        r.Click(r.Find("[data-test=two]"));

        var panel = r.Find("[role=tabpanel]");
        Assert.Equal("Panel two", panel.Text);
        Assert.Equal(r.Find("[data-test=two]").GetAttribute("id"), panel.GetAttribute("aria-labelledby"));
        Assert.Equal("false", r.Find("[data-test=one]").GetAttribute("aria-selected"));
        Assert.Equal("", r.Find("[data-test=two]").GetAttribute("data-roving-active"));
    }

    [Fact]
    public void A_disabled_tab_cannot_be_selected()
    {
        var value = new Signal<string?>("one");
        using var r = TestHost.Render(Tabs(value, TabsActivationMode.Manual, new FakeScripts()));
        r.Click(r.Find("[data-test=off]"));
        Assert.Equal("one", value.Value);
    }

    [Fact]
    public void Automatic_activation_asks_the_roving_focus_to_select_on_focus()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Tabs(new Signal<string?>("one"), TabsActivationMode.Automatic, scripts), scripts);
        Assert.Contains("\"selectOnFocus\":true", scripts.Find("rovingFocus.createRovingFocus").Args.ToJson());
    }
}
