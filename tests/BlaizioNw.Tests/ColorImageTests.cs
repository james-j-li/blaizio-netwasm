using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

// The picker's Image surface (BzColorImage, ImageFillValue): the model, the mode switch, a chosen
// picture becoming the paint, the grade and its filter, and the export.
public class ColorImageTests
{
    private const string OnePhoto = """[[{"id":1,"name":"photo.png","size":2000,"type":"image/png","lastModified":0}]]""";

    [Fact]
    public void The_paint_and_the_filter_follow_the_model()
    {
        var fill = new ImageFillValue("blob:abc");
        Assert.Equal("url(blob:abc) center/cover no-repeat", fill.ToCss());
        Assert.Equal("url(blob:abc) left top/50% repeat", (fill with { Fit = ImageFillFit.Tile }).ToCss());
        Assert.Equal("none", fill.ToFilterCss());
        Assert.Equal("url(\"a b.png\") center/contain no-repeat", new ImageFillValue("a b.png", ImageFillFit.Fit).ToCss());

        var graded = fill with { Exposure = 0.2, Saturation = -0.5, Temperature = 0.4, FilterId = "f1" };
        Assert.Equal("brightness(1.2) saturate(0.5) url(#f1)", graded.ToFilterCss());
        Assert.True(graded.NeedsSvgFilter);
        Assert.Equal("1.1 0 0 0 0 0 1 0 0 0 0 0 0.9 0 0 0 0 0 1 0", graded.ColorMatrix());
        Assert.Equal(new ImageFillValue("blob:abc") { FilterId = "f1" }, graded.Reset());
        Assert.Equal("none", ImageFillValue.Empty.ToCss());
    }

    [Theory]
    [InlineData("url(blob:abc) center/cover no-repeat", "blob:abc", ImageFillFit.Fill)]
    [InlineData("url(\"a b.png\") center/contain no-repeat", "a b.png", ImageFillFit.Fit)]
    [InlineData("url(x.png) left top/50% repeat", "x.png", ImageFillFit.Tile)]
    [InlineData("url('x.png') center/auto no-repeat", "x.png", ImageFillFit.Crop)]
    public void A_paint_reads_back_into_a_source_and_a_fit(string paint, string src, ImageFillFit fit)
    {
        Assert.True(ImageFillValue.TryParse(paint, out var image));
        Assert.Equal(src, image.Src);
        Assert.Equal(fit, image.Fit);
    }

    [Fact]
    public void Text_that_is_no_image_paint_does_not_parse()
    {
        Assert.False(ImageFillValue.TryParse("#2563eb", out _));
        Assert.False(ImageFillValue.TryParse("linear-gradient(red, blue)", out _));
        Assert.False(ImageFillValue.TryParse("url()", out _));
    }

    [Fact]
    public void ShowImage_adds_the_Image_tab_and_the_surface_replaces_the_color_parts()
    {
        var mode = new Signal<ColorPickerMode>(ColorPickerMode.Solid);
        using var r = TestHost.Render(new BzColorPicker { ShowImage = true, Mode = mode }, new FakeScripts());
        var tabs = r.FindAll("[data-slot=color-mode-tab]");
        Assert.Equal(["Solid", "Image"], tabs.Select(t => t.Text).ToArray());
        Assert.NotEmpty(r.FindAll("[data-slot=color-area]"));
        Assert.Empty(r.FindAll("[data-slot=color-image]"));

        r.Click(tabs[1]);
        Assert.Equal(ColorPickerMode.Image, mode.Value);
        Assert.Empty(r.FindAll("[data-slot=color-area]"));
        Assert.NotEmpty(r.FindAll("[data-slot=color-image]"));
        Assert.Equal("Drop an image or click to choose", r.Find("[data-slot=color-image-choose]").Text.Trim());
        Assert.Equal("Drop an image or click to choose", r.Find("input[type=file]").GetAttribute("aria-label"));
        Assert.Equal("image/*", r.Find("input[type=file]").GetAttribute("accept"));
        // Nothing to rotate, reset or grade yet.
        Assert.NotNull(r.Find("[data-slot=color-image-rotate]").GetAttribute("disabled"));
        Assert.NotNull(r.Find("[data-slot=color-image] [data-slot=select-trigger]").GetAttribute("disabled"));
        Assert.Equal(7, r.FindAll("[data-slot=color-image-adjustments] [role=slider]").Count);
    }

    [Fact]
    public void A_chosen_picture_becomes_the_paint_and_the_grade_rides_the_model()
    {
        var scripts = new FakeScripts();
        scripts.Answer("imageFill.loadImage", "\"blob:photo\"");
        var value = new Signal<string>("#2563eb");
        var image = new Signal<ImageFillValue>(ImageFillValue.Empty);
        using var r = TestHost.Render(new BzColorPicker { ShowImage = true, DefaultMode = ColorPickerMode.Image, Value = value, Image = image }, scripts);

        scripts.Find("attachmentFiles.createFileInput").Callback("OnFiles", OnePhoto);
        Assert.Contains("imageFill.loadImage", scripts.Calls);
        Assert.Equal("url(blob:photo) center/cover no-repeat", value.Value);
        Assert.Equal("blob:photo", image.Value.Src);
        Assert.NotNull(image.Value.FilterId);
        Assert.Contains("url(blob:photo)", r.Find("[data-slot=color-image-preview]").GetAttribute("style"));
        Assert.Null(r.Find("[data-slot=color-image-rotate]").GetAttribute("disabled"));
        // The fit select comes alive with the picture too (BzSelect reads Disabled once, so it is rebuilt).
        Assert.Null(r.Find("[data-slot=color-image] [data-slot=select-trigger]").GetAttribute("disabled"));

        // The Temperature slider (the fourth): the model moves and the SVG filter joins the preview.
        var sliders = scripts.Live.Where(c => c.Name == "slider.createSlider").ToList();
        Assert.Equal(7, sliders.Count);
        sliders[3].Callback("OnInput", "[0, 40]");
        Assert.Equal(0.4, image.Value.Temperature, 3);
        Assert.NotEmpty(r.FindAll("filter"));
        Assert.Contains("url(#" + image.Value.FilterId + ")", r.Find("[data-slot=color-image-preview]").GetAttribute("style"));

        r.Click(r.Find("[data-slot=color-image-reset]"));
        Assert.Equal(0, image.Value.Temperature);
        Assert.Empty(r.FindAll("filter"));
        Assert.Equal("blob:photo", image.Value.Src);
    }

    [Fact]
    public void A_value_handed_in_as_an_image_paint_opens_the_Image_surface()
    {
        var value = new Signal<string>("url(\"pics/sky.jpg\") center/contain no-repeat");
        var mode = new Signal<ColorPickerMode>(ColorPickerMode.Solid);
        using var r = TestHost.Render(new BzColorPicker { ShowImage = true, Value = value, Mode = mode }, new FakeScripts());
        Assert.Equal(ColorPickerMode.Image, mode.Value);
        Assert.Contains("sky.jpg", r.Find("[data-slot=color-image-preview]").GetAttribute("style"));

        // A plain color keeps the surface (an image picker also holds colors), as upstream.
        value.Value = "#ff0000";
        Assert.Equal(ColorPickerMode.Image, mode.Value);
    }

    [Fact]
    public void Rotate_takes_the_scripts_new_bitmap()
    {
        var scripts = new FakeScripts();
        scripts.Answer("imageFill.rotateImage", "\"blob:turned\"");
        var image = new Signal<ImageFillValue>(new ImageFillValue("blob:photo"));
        using var r = TestHost.Render(new BzColorPicker { ShowImage = true, Image = image }, scripts);
        Assert.Contains("imageFill.showImage", scripts.Calls);
        r.Click(r.Find("[data-slot=color-image-rotate]"));
        Assert.Equal("blob:turned", image.Value.Src);
    }

    [Fact]
    public async Task The_export_is_baked_only_when_asked_and_after_the_edits_settle()
    {
        var scripts = new FakeScripts();
        scripts.Answer("imageFill.loadImage", "\"blob:photo\"");
        scripts.Answer("imageFill.exportImage", "\"data:image/png;base64,AAAA\"");
        var exports = new List<string?>();
        var app = new BzColorPicker
        {
            ShowImage = true,
            DefaultMode = ColorPickerMode.Image,
            ChildContent = new Slot(() => new BzColorImage { ExportDelayMs = 10, OnExportChange = exports.Add }),
        };
        using var r = TestHost.Render(app, scripts);
        scripts.Find("attachmentFiles.createFileInput").Callback("OnFiles", OnePhoto);
        for (var i = 0; i < 100 && exports.Count == 0; i++) await Task.Delay(10);
        Assert.Equal(["data:image/png;base64,AAAA"], exports);
    }

    [Fact]
    public void Without_a_listener_nothing_is_exported()
    {
        var scripts = new FakeScripts();
        scripts.Answer("imageFill.loadImage", "\"blob:photo\"");
        using var r = TestHost.Render(new BzColorPicker { ShowImage = true, DefaultMode = ColorPickerMode.Image }, scripts);
        scripts.Find("attachmentFiles.createFileInput").Callback("OnFiles", OnePhoto);
        Thread.Sleep(400);
        Assert.DoesNotContain("imageFill.exportImage", scripts.Calls);
    }
}
