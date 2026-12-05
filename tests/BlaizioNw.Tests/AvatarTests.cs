using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class AvatarTests
{
    [Fact]
    public void The_fallback_shows_until_the_image_loads_and_returns_when_it_fails()
    {
        var src = new Signal<string?>("a.png");
        using var r = TestRenderer.Render(new BaseAvatar
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BaseAvatarImage { Src = src, Alt = "Ada" },
                new BaseAvatarFallback { ChildContent = new Slot(() => "AL") },
            }),
        });

        Assert.Equal("display:none", r.Find("img").GetAttribute("style"));
        Assert.Equal("AL", r.Find("[data-slot=avatar-fallback]").Text);

        r.Dispatch(r.Find("img"), new DomEvent("load"));
        Assert.Empty(r.FindAll("[data-slot=avatar-fallback]"));
        Assert.Null(r.Find("img").GetAttribute("style"));

        src.Value = null; // a source taken away fires no event: it counts as failed
        Assert.Equal("AL", r.Find("[data-slot=avatar-fallback]").Text);
    }
}
