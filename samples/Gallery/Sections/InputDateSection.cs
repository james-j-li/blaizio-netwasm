using System;
using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputDateSection
{
    public const string Title = "Input Date";

    public static Node Build()
    {
        var date = new Signal<DateTime?>(new DateTime(2026, 11, 19));
        return Div(Class("row"),
            new BzInputDate { Value = date, InputAttributes = [Id("date-iso")] },
            new BzInputDate { Value = date, Format = "dd/MM/yyyy", ShowCalendar = true, InputAttributes = [Id("date-calendar")] },
            new BzInputDate { Format = "MM-dd-yyyy", InputAttributes = [Id("date-empty")] },
            new BzInputDate { DefaultValue = new DateTime(2026, 1, 2), Disabled = true, ShowCalendar = true },
            P(Id("date-echo"), Style("font-size:.8125rem;margin:0;font-variant-numeric:tabular-nums"),
                Text(() => "Date: " + (date.Value is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "none"))));
    }
}
