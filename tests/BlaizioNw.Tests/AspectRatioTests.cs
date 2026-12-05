using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class AspectRatioTests
{
    [Fact]
    public void Aspect_ratio_reserves_its_height_with_padding()
    {
        Assert.Equal("56.25", BaseAspectRatio.PaddingBottom(16 / 9.0));
        Assert.Equal("100", BaseAspectRatio.PaddingBottom(0));
    }
}
