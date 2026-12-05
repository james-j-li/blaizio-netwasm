using System;
using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputTimeSection
{
    public const string Title = "Input Time";

    public static Node Build()
    {
        var time = new Signal<TimeSpan?>(new TimeSpan(14, 30, 0));
        return Div(Class("row"),
            new BzInputTime { Value = time, InputAttributes = [Id("time-native")] },
            new BzInputTime { Value = time, HourCycle = InputTimeHourCycle.TwelveHour, InputAttributes = [Id("time-12")] },
            new BzInputTime { DefaultValue = new TimeSpan(9, 5, 30), HourCycle = InputTimeHourCycle.TwentyFourHour, ShowSeconds = true, InputAttributes = [Id("time-24")] },
            new BzInputTime { HourCycle = InputTimeHourCycle.TwentyFourHour, MinuteStep = 15, InputAttributes = [Id("time-step")] },
            new BzInputTime { DefaultValue = new TimeSpan(8, 0, 0), Disabled = true },
            P(Id("time-echo"), Style("font-size:.8125rem;margin:0;font-variant-numeric:tabular-nums"),
                Text(() => "Time: " + (time.Value is { } t ? t.ToString(@"hh\:mm", CultureInfo.InvariantCulture) : "none"))));
    }
}
