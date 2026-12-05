using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class BreadcrumbTests
{
    [Fact]
    public void A_breadcrumb_link_with_only_a_click_is_a_button_and_the_active_item_is_the_page()
    {
        using var r = TestRenderer.Render(new BzBreadcrumbList
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzBreadcrumbItem { ChildContent = new Slot(() => new BzBreadcrumbLink { OnClick = () => { }, ChildContent = new Slot(() => "Docs") }) },
                new BzBreadcrumbItem { Active = true, ChildContent = new Slot(() => "Here") },
            }),
        });
        Assert.Equal("button", r.Find("[data-slot=breadcrumb-link]").GetAttribute("type"));
        Assert.Equal("page", r.Find("[data-slot=breadcrumb-page]").GetAttribute("aria-current"));
        Assert.Equal("Here", r.Find("[aria-current=page]").Text);
    }
}
