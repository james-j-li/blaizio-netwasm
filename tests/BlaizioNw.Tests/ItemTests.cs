using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ItemTests
{
    [Fact]
    public void A_pressable_item_is_a_button_with_a_tab_stop_and_a_link_item_is_not()
    {
        var pressed = 0;
        var scripts = new FakeScripts();
        using (var r = TestRenderer.Render(new BzItem { OnClick = () => pressed++ }, new Services().Add<IBzScripts>(scripts)))
        {
            var item = r.Find("[data-slot=item]");
            Assert.Equal("button", item.GetAttribute("role"));
            Assert.Equal("0", item.GetAttribute("tabindex"));
            Assert.True(item.HasAttribute("data-bz-key-click"));
            Assert.Contains("core.installGuards", scripts.Calls);
            r.Click(item);
            Assert.Equal(1, pressed);
        }

        using var r2 = TestRenderer.Render(new BzMarker());
        Assert.Null(r2.Find("[data-slot=marker]").GetAttribute("role"));
    }
}
