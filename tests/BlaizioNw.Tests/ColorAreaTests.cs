using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ColorAreaTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Component c)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(c, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void A_color_area_clamps_what_the_script_proposes_and_reports_both_axes()
    {
        var value = new Signal<ColorAreaPoint>(new(0.5, 0.5));
        var commits = new List<ColorAreaPoint>();
        var (r, scripts) = Render(new BaseColorArea
        {
            Value = value,
            OnValueCommit = commits.Add,
            ChildContent = new Slot(() => new BaseColorAreaThumb { Attributes = [Style("background:red")] }),
        });
        using (r)
        {
            var thumb = r.Find("[role=slider]");
            Assert.Equal("Saturation 50%, Brightness 50%", thumb.GetAttribute("aria-valuetext"));
            Assert.Equal("0", thumb.GetAttribute("tabindex"));

            var area = scripts.Find("colorArea.createColorArea");
            area.Callback("OnInput", "[1.4, 0.25]");
            area.Callback("OnCommit");

            Assert.Equal(new ColorAreaPoint(1, 0.25), value.Value);
            Assert.Equal([new ColorAreaPoint(1, 0.25)], commits);
            Assert.Equal("Saturation 100%, Brightness 25%", thumb.GetAttribute("aria-valuetext"));
            Assert.Equal("25", thumb.GetAttribute("aria-valuenow"));
            Assert.Equal("1", thumb.GetAttribute("data-x"));
            Assert.Equal("--bz-color-area-x:1;--bz-color-area-y:0.75;background:red", thumb.GetAttribute("style"));
        }
    }

    [Fact]
    public void A_disabled_color_area_ignores_the_script_and_leaves_the_tab_order()
    {
        var value = new Signal<ColorAreaPoint>(default);
        var (r, scripts) = Render(new BaseColorArea { Value = value, Disabled = true, ChildContent = new Slot(() => new BaseColorAreaThumb()) });
        using (r)
        {
            scripts.Find("colorArea.createColorArea").Callback("OnInput", "[0.5, 0.5]");
            Assert.Equal(default, value.Value);
            var thumb = r.Find("[role=slider]");
            Assert.Null(thumb.GetAttribute("tabindex"));
            Assert.Equal("true", thumb.GetAttribute("aria-disabled"));
            Assert.True(r.Find("[data-bz-color-area]").HasAttribute("data-disabled"));
        }
    }
}
