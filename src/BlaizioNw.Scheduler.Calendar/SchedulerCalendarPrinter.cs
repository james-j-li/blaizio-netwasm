using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;

namespace BlaizioNw.Scheduler;

/// <summary>
/// 0.8.0 part 2: what the calendar toolbar's Print opens (<see cref="BzSchedulerCalendarToolbar.Printer"/>). Made by
/// <c>SchedulerCalendarPrint.Create</c> (or <c>calendarPart.UsePrint()</c>): an app that never makes one carries none
/// of the print code (Scheduling.Export's <c>CalendarPrint</c>). The print dialog is in the browser build only (Scheduling.Export draws
/// and prints in the page); the server build has this type, so a toolbar's <see cref="BzSchedulerCalendarToolbar.Printer"/> stays.
/// </summary>
public abstract class SchedulerCalendarPrinter
{
    /// <summary>The dialog (a bottom sheet on a phone) for <paramref name="calendar"/>, open while <paramref name="open"/> is.</summary>
    public abstract Node Dialog(CalendarModel calendar, Signal<bool> open);
}
