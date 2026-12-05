using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ImageTests
{
    [Fact]
    public void Status_moves_through_loading_loaded_and_error_and_retry_makes_a_new_img()
    {
        var changes = new List<ImageStatus>();
        var root = new BaseImage
        {
            OnStatusChange = changes.Add,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseImageImg { Src = "x.png", Alt = "x" },
                new BaseImagePlaceholder { ChildContent = new Slot(() => "…") },
                new BaseImageFallback { ChildContent = new Slot(() => "failed") },
            }),
        };
        using var r = TestRenderer.Render(root);
        var image = r.Find("[data-slot=image]");
        Assert.Equal("loading", image.GetAttribute("data-state"));
        Assert.Single(r.FindAll("[data-slot=image-placeholder]"));

        var first = r.Find("img");
        r.Dispatch(first, new DomEvent("error"));
        Assert.Equal("error", image.GetAttribute("data-state"));
        Assert.Equal("failed", r.Find("[data-slot=image-fallback]").Text);
        Assert.Empty(r.FindAll("[data-slot=image-placeholder]"));

        Scheduler.Batch(root.Retry);
        Assert.Equal("loading", image.GetAttribute("data-state"));
        Assert.NotEqual(first, r.Find("img"));

        r.Dispatch(r.Find("img"), new DomEvent("load"));
        Assert.Equal("loaded", r.Find("img").GetAttribute("data-state"));
        Assert.Equal([ImageStatus.Error, ImageStatus.Loading, ImageStatus.Loaded], changes);
    }

    [Fact]
    public void Sources_turn_the_img_into_a_picture()
    {
        using var r = TestRenderer.Render(new BaseImage
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BaseImageImg { Src = "x.png" },
                new BaseImageSource { SrcSet = "x.webp", Type = "image/webp" },
            }),
        });
        var picture = r.Find("picture[data-slot=image-picture]");
        Assert.Equal("image/webp", picture.Find("source").GetAttribute("type"));
        Assert.Single(picture.FindAll("img"));
    }
}
