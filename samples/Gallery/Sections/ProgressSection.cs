using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ProgressSection
{
    public const string Title = "Progress";

    public static Node Build()
    {
        var value = new Signal<double?>(40);
        return Div(Class("flex flex-col"), Style("gap:1rem;max-width:24rem"),
            new BzProgress { Value = value, AriaLabel = "Upload", Attributes = [Id("progress")] },
            new BzProgress { Indeterminate = true, AriaLabel = "Loading" },
            new BzProgress { Value = 80d, Color = StatusColor.Success, AriaLabel = "Done" },
            Div(Class("row"),
                new BzCircularProgress { Value = value, AriaLabel = "Upload" },
                new BzCircularProgress { Indeterminate = true, AriaLabel = "Loading" },
                new BzCircularProgress { Value = 70d, Sweep = 270, Color = StatusColor.Warning, AriaLabel = "Gauge" },
                new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Sm, Attributes = [Id("progress-more")], OnClick = () => value.Value = (value.Value ?? 0) >= 100 ? 0 : (value.Value ?? 0) + 20, ChildContent = new Slot(() => "+20") }));
    }
}
