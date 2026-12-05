using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CheckboxSection
{
    public const string Title = "Checkbox";

    public static Node Build()
    {
        var state = new Signal<CheckedState>(CheckedState.Indeterminate);
        return Div(Class("row"),
            Label(Class("flex items-center gap-2"), Style("font-size:.875rem"),
                new BzCheckbox { Checked = state, Attributes = [Id("checkbox")] },
                "Accept terms"),
            Label(Class("flex items-center gap-2"), Style("font-size:.875rem"),
                new BzCheckbox { DefaultChecked = CheckedState.Checked, Color = StatusColor.Success },
                "Success"),
            Label(Class("flex items-center gap-2"), Style("font-size:.875rem"),
                new BzCheckbox { Disabled = true },
                "Disabled"),
            Span(Id("checkbox-state"), Style("font-size:.875rem"), Text(() => state.Value.ToAttribute())));
    }
}
