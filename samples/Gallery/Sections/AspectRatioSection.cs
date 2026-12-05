using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AspectRatioSection
{
    public const string Title = "AspectRatio";

    public static Node Build() =>
        Div(Style("width:20rem"),
            new BzAspectRatio
            {
                Ratio = 16 / 9.0,
                Attributes = [Id("aspect"), Style("background:var(--muted);border-radius:var(--radius);display:flex;align-items:center;justify-content:center")],
                ChildContent = new Slot(() => "16 : 9"),
            });
}
