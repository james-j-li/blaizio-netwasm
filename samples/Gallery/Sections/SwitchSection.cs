using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SwitchSection
{
    public const string Title = "Switch";

    public static Node Build()
    {
        var on = new Signal<bool>(false);
        return Div(Class("row"),
            new BzSwitch { Checked = on, AriaLabel = "Airplane mode", Attributes = [Id("switch")] },
            new BzSwitch { DefaultChecked = true, Size = SwitchSize.Sm, Color = StatusColor.Success, AriaLabel = "Small" },
            new BzSwitch { Disabled = true, AriaLabel = "Disabled" },
            Span(Id("switch-state"), Style("font-size:.875rem"), Text(() => on.Value ? "on" : "off")));
    }
}
