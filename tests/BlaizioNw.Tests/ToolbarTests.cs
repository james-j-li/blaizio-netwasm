using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ToolbarTests
{
    [Fact]
    public void A_disabled_toolbar_disables_its_buttons_but_keeps_focusable_ones_reachable()
    {
        var clicks = 0;
        var disabled = new Signal<bool>(false);
        using var r = TestHost.Render(new BaseToolbar
        {
            Disabled = disabled,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseToolbarButton { Attributes = [Id("a")], OnClick = () => clicks++, ChildContent = new Slot(() => "A") },
                new BaseToolbarButton { Attributes = [Id("b")], FocusableWhenDisabled = true, OnClick = () => clicks++, ChildContent = new Slot(() => "B") },
                new BaseToolbarLink { Attributes = [Id("l")], Href = "/x", ChildContent = new Slot(() => "Link") },
            }),
        });

        r.Click(r.Find("#a"));
        Assert.Equal(1, clicks);
        Assert.Equal("/x", r.Find("#l").GetAttribute("href"));

        disabled.Value = true;

        Assert.True(r.Find("#a").HasAttribute("disabled"));
        Assert.False(r.Find("#b").HasAttribute("disabled"));
        Assert.Equal("true", r.Find("#b").GetAttribute("aria-disabled"));
        Assert.Null(r.Find("#l").GetAttribute("href"));
        r.Click(r.Find("#b"));
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Only_a_vertical_toolbar_states_its_orientation()
    {
        using (var r = TestHost.Render(new BaseToolbar()))
        {
            Assert.Null(r.Find("[role=toolbar]").GetAttribute("aria-orientation"));
        }

        using (var r = TestHost.Render(new BaseToolbar { Orientation = Orientation.Vertical }))
        {
            Assert.Equal("vertical", r.Find("[role=toolbar]").GetAttribute("aria-orientation"));
        }
    }
}
