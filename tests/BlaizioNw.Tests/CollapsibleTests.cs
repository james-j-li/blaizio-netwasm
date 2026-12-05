using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class CollapsibleTests
{
    private static TestRenderer Render(Component app, FakeScripts? scripts = null) =>
        TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts ?? new FakeScripts()));

    private static BaseCollapsible Collapsible(Signal<bool>? open = null, bool keep = false, Action<bool>? onChange = null, bool disabled = false) => new()
    {
        Open = open,
        OnOpenChange = onChange,
        Disabled = disabled,
        ChildContent = new Slot(() => new Content[]
        {
            new BaseCollapsibleTrigger { Attributes = [Id("t")], ChildContent = new Slot(() => "Toggle") },
            new BaseCollapsibleContent { KeepRendered = keep, Attributes = [Attr("data-test", "c")], ChildContent = new Slot(() => "Body") },
        }),
    };

    [Fact]
    public void The_trigger_opens_the_content_and_points_at_it()
    {
        var changes = new List<bool>();
        using var r = Render(Collapsible(onChange: changes.Add));

        Assert.Equal("false", r.Find("#t").GetAttribute("aria-expanded"));
        Assert.Empty(r.FindAll("[data-test=c]"));

        r.Click(r.Find("#t"));

        Assert.Equal("true", r.Find("#t").GetAttribute("aria-expanded"));
        Assert.Equal("Body", r.Find("[data-test=c]").Text);
        Assert.Equal(r.Find("#t").GetAttribute("aria-controls"), r.Find("[data-test=c]").GetAttribute("id"));
        Assert.Equal([true], changes);
    }

    [Fact]
    public void A_controlled_collapsible_follows_its_signal()
    {
        var open = new Signal<bool>(true);
        using var r = Render(Collapsible(open));

        Assert.Equal("open", r.Find("#t").GetAttribute("data-state"));
        open.Value = false;
        Assert.Equal("closed", r.Find("#t").GetAttribute("data-state"));
    }

    [Fact]
    public void Kept_content_stays_findable_while_closed_and_is_measured_when_opened()
    {
        var scripts = new FakeScripts();
        using var r = Render(Collapsible(keep: true), scripts);

        Assert.Equal("until-found", r.Find("[data-test=c]").GetAttribute("hidden"));
        Assert.Equal("closed", r.Find("[data-test=c]").GetAttribute("data-state"));

        r.Click(r.Find("#t"));

        Assert.False(r.Find("[data-test=c]").HasAttribute("hidden"));
        Assert.Equal("open", r.Find("[data-test=c]").GetAttribute("data-state"));
        Assert.Contains("measure", scripts.Find("collapse.createCollapse").Invoked);

        // A find-in-page hit opens it.
        r.Click(r.Find("#t"));
        scripts.Find("collapse.createCollapse").Callback("OnCloseFinished");
        Assert.Equal("until-found", r.Find("[data-test=c]").GetAttribute("hidden"));
        scripts.Find("collapse.createCollapse").Callback("OnBeforeMatch");
        Assert.Equal("true", r.Find("#t").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void A_disabled_collapsible_does_not_toggle()
    {
        using var r = Render(Collapsible(disabled: true));
        r.Click(r.Find("#t"));
        Assert.Equal("false", r.Find("#t").GetAttribute("aria-expanded"));
        Assert.True(r.Find("#t").HasAttribute("disabled"));
    }
}
