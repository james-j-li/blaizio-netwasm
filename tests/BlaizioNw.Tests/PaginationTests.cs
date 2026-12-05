using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class PaginationTests
{
    [Fact]
    public void A_button_link_marks_the_current_page_and_ignores_clicks_while_disabled()
    {
        var page = new Signal<int>(1);
        using var r = TestRenderer.Render(new BzPaginationContent
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzPaginationPrevious { Disabled = new Prop<bool>(() => page.Value == 1), OnClick = () => page.Value--, Attributes = [Id("prev")] },
                new BzPaginationLink { Active = new Prop<bool>(() => page.Value == 2), OnClick = () => page.Value = 2, Attributes = [Id("p2")], ChildContent = new Slot(() => "2") },
            }),
        });
        Assert.True(r.Find("#prev").HasAttribute("disabled"));
        r.Click(r.Find("#prev"));
        Assert.Equal(1, page.Value);

        r.Click(r.Find("#p2"));
        Assert.Equal("page", r.Find("#p2").GetAttribute("aria-current"));
        Assert.False(r.Find("#prev").HasAttribute("disabled"));
        r.Click(r.Find("#prev"));
        Assert.Equal(1, page.Value);
        Assert.Null(r.Find("#p2").GetAttribute("aria-current"));
    }

    [Fact]
    public void A_disabled_href_link_loses_its_href_and_leaves_the_tab_order()
    {
        using var r = TestRenderer.Render(new BzPaginationLink { Href = "/p/2", Disabled = true, ChildContent = new Slot(() => "2") });
        var a = r.Find("a");
        Assert.Null(a.GetAttribute("href"));
        Assert.Equal("true", a.GetAttribute("aria-disabled"));
        Assert.Equal("-1", a.GetAttribute("tabindex"));
    }
}
