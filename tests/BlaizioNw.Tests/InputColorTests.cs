using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class InputColorTests
{
    [Fact]
    public void An_entry_is_converted_into_the_format_cleared_or_flagged()
    {
        Assert.Equal(new InputColorText.Entry("#ff0000", false), InputColorText.Read(" f00 ", ColorFormat.Hex, alpha: false));
        Assert.Equal(new InputColorText.Entry("rgb(255 0 0)", false), InputColorText.Read("#ff0000", ColorFormat.Rgb, alpha: false));
        Assert.Equal(new InputColorText.Entry("#ff0000", false), InputColorText.Read("#ff000080", ColorFormat.Hex, alpha: false));
        Assert.Equal(new InputColorText.Entry("#ff000080", false), InputColorText.Read("#ff000080", ColorFormat.Hex, alpha: true));
        Assert.Equal(new InputColorText.Entry("oklch(0.7 0.185 285)", false), InputColorText.Read("oklch(0.7 0.185 285)", ColorFormat.Oklch, alpha: false));
        Assert.Equal(new InputColorText.Entry(null, false), InputColorText.Read("  ", ColorFormat.Hex, alpha: false));
        Assert.Equal(new InputColorText.Entry("nope", true), InputColorText.Read("nope", ColorFormat.Hex, alpha: false));

        Assert.Equal("nope", InputColorText.Display("nope", "#fff", ColorFormat.Hex, false));
        Assert.Equal("rgb(255 255 255)", InputColorText.Display(null, "#fff", ColorFormat.Rgb, false));
        Assert.Equal("", InputColorText.Display(null, null, ColorFormat.Rgb, false));
        Assert.Equal("transparent", InputColorText.SwatchPaint(null, false));
    }

    [Fact]
    public void The_field_commits_on_change_and_keeps_invalid_text_flagged()
    {
        var value = new Signal<string?>("#2563eb");
        var changes = new List<string?>();
        using var r = TestHost.Render(new BzInputColor { Value = value, OnValueChange = changes.Add, ShowPicker = false, Name = "c" });
        var input = r.Find("input[data-slot=input-color-input]");
        Assert.Equal("#2563eb", input.Value);
        Assert.Equal("c", input.GetAttribute("name"));
        Assert.Contains("background-image:linear-gradient(rgb(37 99 235)", r.Find("[data-slot=input-color-swatch]").GetAttribute("style"));

        r.Change(input, "zzz");
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("zzz", input.Value);
        Assert.Equal("#2563eb", value.Value);

        r.Change(input, "0f0");
        Assert.Null(input.GetAttribute("aria-invalid"));
        Assert.Equal("#00ff00", value.Value);
        Assert.Equal("#00ff00", input.Value);

        r.Change(input, "");
        Assert.Null(value.Value);
        Assert.Equal(["#00ff00", null], changes);
        Assert.Contains("transparent", r.Find("[data-slot=input-color-swatch]").GetAttribute("style"));
    }

    [Fact]
    public void The_popup_picker_writes_into_the_field()
    {
        var value = new Signal<string?>("#ff0000");
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzInputColor { Value = value, Swatches = ["#0000ff"] }, scripts);
        var button = r.Find("button[aria-label='Open color picker']");

        r.Click(button);
        Assert.Equal("Color picker", r.Find("[data-slot=popover-content]").GetAttribute("aria-label"));
        Assert.Empty(r.FindAll("[data-slot=color-input]"));    // the field already shows the text

        r.Click(r.Find("[data-slot=color-swatch]"));

        Assert.Equal("#0000ff", value.Value);
        Assert.Equal("#0000ff", r.Find("input[data-slot=input-color-input]").Value);
        Assert.Equal("true", button.GetAttribute("aria-expanded"));   // stays open while you work
    }
}
