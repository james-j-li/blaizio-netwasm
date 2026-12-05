using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ProgressTests
{
    [Fact]
    public void Progress_clamps_its_value_and_says_how_far_along_it_is()
    {
        var value = new Signal<double?>(150);
        using var r = TestHost.Render(new BaseProgress { Value = value, Max = 200 });

        var bar = r.Find("[role=progressbar]");
        Assert.Equal("150", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("75%", bar.GetAttribute("aria-valuetext"));
        Assert.Equal("loading", bar.GetAttribute("data-state"));

        value.Value = 999;
        Assert.Equal("200", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("complete", bar.GetAttribute("data-state"));

        value.Value = null;
        Assert.Null(bar.GetAttribute("aria-valuenow"));
        Assert.Equal("indeterminate", bar.GetAttribute("data-state"));
    }
}
