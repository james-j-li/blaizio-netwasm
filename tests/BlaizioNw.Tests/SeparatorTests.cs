using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class SeparatorTests
{
    [Fact]
    public void A_separator_announces_itself_only_when_semantic()
    {
        using (var r = TestRenderer.Render(new BaseSeparator { Orientation = Orientation.Vertical }))
        {
            Assert.Equal("none", r.Find("div").GetAttribute("role"));
            Assert.Null(r.Find("div").GetAttribute("aria-orientation"));
        }
        using (var r2 = TestRenderer.Render(new BaseSeparator { Orientation = Orientation.Vertical, Decorative = false }))
        {
            Assert.Equal("separator", r2.Find("div").GetAttribute("role"));
            Assert.Equal("vertical", r2.Find("div").GetAttribute("aria-orientation"));
        }
        using var r3 = TestRenderer.Render(new BaseSeparator { Decorative = false });
        Assert.Null(r3.Find("div").GetAttribute("aria-orientation"));
    }
}
