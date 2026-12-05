using System;
using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CalendarSection
{
    public const string Title = "Calendar";

    public static Node Build()
    {
        // A fixed "today" so the page (and its screenshots) does not drift with the clock.
        var today = new DateTime(2026, 6, 17);
        var picked = new Signal<DateTime?>(today);
        var range = new Signal<DateRange>(new DateRange(new DateTime(2026, 6, 8), new DateTime(2026, 6, 12)));
        return Div(Style("display:flex;flex-wrap:wrap;gap:1.5rem;align-items:flex-start"),
            Div(
                new BzCalendar { Value = picked, Today = today, Attributes = [Id("calendar"), Class("rounded-md border")] },
                P(Id("calendar-echo"), Style("font-size:.8125rem;margin:.5rem 0 0"),
                    Text(() => "Picked: " + (picked.Value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none")))),
            new BzCalendar
            {
                Mode = CalendarMode.Range, Range = range, NumberOfMonths = 2, Today = today, DefaultMonth = today,
                Attributes = [Id("calendar-range"), Class("rounded-md border")],
            },
            new BzCalendar
            {
                CaptionLayout = CalendarCaptionLayout.Dropdown, FromYear = 2020, ToYear = 2030, Today = today, DefaultMonth = today,
                ShowWeekNumber = true, Min = new DateTime(2026, 6, 5), Max = new DateTime(2026, 7, 20),
                Attributes = [Id("calendar-dropdown"), Class("rounded-md border")],
            });
    }
}
