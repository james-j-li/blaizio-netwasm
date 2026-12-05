using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SliderSection
{
    public const string Title = "Slider";

    public static Node Build()
    {
        var volume = new Signal<double>(40);
        var range = new Signal<IReadOnlyList<double>>([20, 80]);
        return Div(Class("flex flex-col"), Style("gap:2rem;max-width:24rem;padding-top:1.5rem"),
            new BzSlider { Value = volume, AriaLabel = "Volume", TooltipMode = SliderTooltip.OnInteraction, Attributes = [Id("slider")] },
            new BzSlider { Values = range, Step = 5, MinStepsBetweenThumbs = 2, AriaLabels = ["Minimum", "Maximum"], TooltipMode = SliderTooltip.Always, Color = StatusColor.Success, Attributes = [Id("slider-range")] },
            Div(Class("row"), Style("height:10rem"),
                new BzSlider { DefaultValue = 30, Orientation = Orientation.Vertical, AriaLabel = "Vertical" },
                new BzSlider { DefaultValue = 60, Disabled = true, AriaLabel = "Disabled", Attributes = [Style("width:10rem")] }),
            P(Id("slider-state"), Style("font-size:.875rem"), Text(() => "Volume " + volume.Value + ", range " + string.Join("-", range.Value))));
    }
}
