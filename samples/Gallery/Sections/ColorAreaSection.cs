using System;
using System.Globalization;
using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

// ColorArea is headless (upstream has no styled layer): the square and the thumb are painted here.
internal static class ColorAreaSection
{
    public const string Title = "Color Area";

    public static Node Build()
    {
        var point = new Signal<ColorAreaPoint>(new ColorAreaPoint(0.7, 0.8));
        return Div(Class("row"),
            new BaseColorArea
            {
                Value = point,
                Attributes =
                [
                    Id("color-area"),
                    Style("position:relative;width:14rem;height:9rem;border-radius:.5rem;touch-action:none;cursor:crosshair;" +
                          "background:linear-gradient(to top,#000,transparent),linear-gradient(to right,#fff,hsl(210 100% 50%))"),
                ],
                ChildContent = new Slot(() => new BaseColorAreaThumb
                {
                    Attributes =
                    [
                        Style("position:absolute;left:calc(var(--bz-color-area-x)*100%);top:calc(var(--bz-color-area-y)*100%);" +
                              "width:1rem;height:1rem;border-radius:9999px;border:2px solid #fff;transform:translate(-50%,-50%);" +
                              "box-shadow:0 0 0 1px rgb(0 0 0/.4),0 1px 3px rgb(0 0 0/.4);outline-offset:2px"),
                    ],
                }),
            },
            P(Id("color-area-echo"), Style("font-size:.8125rem;margin:0;font-variant-numeric:tabular-nums"),
                Text(() => string.Format(CultureInfo.InvariantCulture, "x {0:0.00}, y {1:0.00}", point.Value.X, point.Value.Y))));
    }
}
