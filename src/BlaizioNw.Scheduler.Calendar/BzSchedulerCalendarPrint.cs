using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.Export;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// 0.8.0 part 2: what the calendar toolbar's Print opens (<see cref="BzSchedulerCalendarToolbar.Printer"/>). Made by
/// <see cref="SchedulerCalendarPrint.Create"/> (or <c>calendarPart.UsePrint()</c>): an app that never makes one carries none
/// of the print code (Scheduling.Export's <see cref="CalendarPrint"/>).
/// </summary>
public abstract class SchedulerCalendarPrinter
{
    /// <summary>The dialog (a bottom sheet on a phone) for <paramref name="calendar"/>, open while <paramref name="open"/> is.</summary>
    public abstract Node Dialog(CalendarModel calendar, Signal<bool> open);
}

/// <summary>The calendar's print dialog, for <see cref="BzSchedulerCalendarToolbar.Printer"/>.</summary>
public static class SchedulerCalendarPrint
{
    /// <summary>A print dialog: paper, orientation, how many periods, the key, and the pages previewed (<see cref="CalendarPrint.Pages"/>).</summary>
    /// <param name="title">The title printed over each page (null: the period alone).</param>
    public static SchedulerCalendarPrinter Create(string? title = null) => new Printer(title);

    /// <summary>The calendar part's toolbar gets Print (<see cref="Create"/>).</summary>
    public static SchedulerCalendarPart UsePrint(this SchedulerCalendarPart part, string? title = null)
    {
        part.Printer = Create(title);
        return part;
    }

    private sealed class Printer(string? title) : SchedulerCalendarPrinter
    {
        public override Node Dialog(CalendarModel calendar, Signal<bool> open) =>
            new BzSchedulerCalendarPrintDialog { Calendar = calendar, Open = open, PrintTitle = title }.Render();
    }
}

/// <summary>The print dialog itself: settings beside a preview of the pages, then Cancel and Print.</summary>
internal sealed class BzSchedulerCalendarPrintDialog : Component
{
    // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
    private static readonly RenderLocal<int[]> s_made = new(() => new int[1]);

    public CalendarModel Calendar { get; set; } = null!;

    public Signal<bool> Open { get; set; } = null!;

    public string? PrintTitle { get; set; }

    protected override Node Build()
    {
        var c = Calendar;
        var m = c.Timeline;
        var open = Open;
        var title = PrintTitle;
        var n = (++s_made.Value[0]).ToString(CultureInfo.InvariantCulture);
        var previewId = "bz-cal-print-preview-" + n;

        // The settings, kept between openings.
        var view = new Signal<string?>("current");
        var paper = new Signal<string?>("A4");
        var portrait = new Signal<string>("landscape");
        var periods = new Signal<string?>("1");
        var legend = new Signal<bool>(true);

        CalendarPrintOptions Options(string? into)
        {
            var v = view.Value switch
            {
                "month" => CalendarViewKind.Month,
                "week" => CalendarViewKind.Week,
                "day" => CalendarViewKind.Day,
                "list" => CalendarViewKind.List,
                _ => (CalendarViewKind?)null,
            };
            return new CalendarPrintOptions
            {
                View = v,
                Paper = paper.Value switch { "A3" => PaperSize.A3, "Letter" => PaperSize.Letter, "Legal" => PaperSize.Legal, _ => PaperSize.A4 },
                Orientation = portrait.Value == "portrait" ? PageOrientation.Portrait : PageOrientation.Landscape,
                Periods = int.TryParse(periods.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? p : 1,
                Legend = legend.Value,
                LegendName = id => id >= 0 && id < m.Schedule.Resources.Count ? m.Schedule.Resources[id].Name : null,
                Title = title,
                PreviewInto = into,
            };
        }

        // The page count, live.
        string Pages()
        {
            _ = m.Revision.Value;
            _ = c.Date.Value;
            _ = c.View.Value;
            _ = m.LocaleRevision.Value;
            var count = CalendarPrint.Pages(c, Options(null)).Pages.Count;
            return count == 1 ? m.T(ChromeText.PageOne) : m.F(ChromeText.PagesCount, count.ToString(CultureInfo.InvariantCulture));
        }

        void Print()
        {
            CalendarPrint.Print(c, Options(null));
            open.Value = false;
        }

        Node Choice(string id, Func<string> label, Signal<string?> value, (string Value, Func<string> Text)[] items) => Div(
            Class("bz-cal-print-field"),
            Label(Attr("for", id + "-" + n), Class("bz-cal-print-label"), Text(label)),
            new BzSelect
            {
                Value = value,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        Attributes = [Id(id + "-" + n), Class("bz-cal-print-select"), Attr("data-scheduler", id)],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Attributes = [m.Dir(), m.Lang(), Attr("data-scheduler", id + "-list")],
                        ChildContent = new Slot(() => items.Select(i => (Content)new BzSelectItem
                        {
                            Value = i.Value,
                            Attributes = [Attr("data-value", i.Value)],
                            ChildContent = new Slot(() => Text(i.Text)),
                        }).ToArray()),
                    },
                }),
            });

        var legendLabel = "bz-cal-print-legend-" + n;
        Node Settings() => Div(
            Class("bz-cal-print-settings"),
            Choice("cal-print-view", () => m.T(ChromeText.CalendarViewLabel), view,
            [
                ("current", () => SchedulerCalendarOptions.Label(c, c.View.Value == CalendarViewKind.Year ? CalendarViewKind.Month : c.View.Value)),
                ("month", () => m.T(ChromeText.ViewMonth)),
                ("week", () => m.T(ChromeText.ViewWeek)),
                ("day", () => m.T(ChromeText.ViewDay)),
                ("list", () => m.T(ChromeText.ViewList)),
            ]),
            Choice("cal-print-paper", () => m.T(ChromeText.Paper), paper,
            [
                ("A4", () => "A4"),
                ("A3", () => "A3"),
                ("Letter", () => m.T(ChromeText.PaperLetter)),
                ("Legal", () => m.T(ChromeText.PaperLegal)),
            ]),
            Div(
                Class("bz-cal-print-field"),
                Span(Class("bz-cal-print-label"), Text(() => m.T(ChromeText.Orientation))),
                Each(
                    () => new[] { m.LocaleRevision.Value },
                    k => k,
                    _ => new BzSegmentedControl
                    {
                        Value = portrait,
                        Small = true,
                        Label = m.T(ChromeText.Orientation),
                        Options = [new Segment("landscape", m.T(ChromeText.Landscape)), new Segment("portrait", m.T(ChromeText.Portrait))],
                        Attributes = [Class("bz-cal-print-orientation"), Attr("data-scheduler", "cal-print-orientation"), m.Dir()],
                    }.Render())),
            Choice("cal-print-periods", () => m.T(ChromeText.PrintPeriods), periods,
                [.. Enumerable.Range(1, 6).Select(i => (i.ToString(CultureInfo.InvariantCulture), (Func<string>)(() => i.ToString(CultureInfo.InvariantCulture))))]),
            Div(
                Class("bz-scheduler-switch bz-cal-print-switch"),
                Span(Id(legendLabel), Text(() => m.T(ChromeText.Legend))),
                new BzSwitch { Checked = legend, Size = SwitchSize.Sm, AriaLabelledBy = legendLabel, Attributes = [Attr("data-scheduler", "cal-print-legend")] }),
            P(Class("bz-cal-print-count"), Attr("data-scheduler", "cal-print-count"), Attr("aria-live", "polite"), Text(Pages)));

        Node Body() => Div(
            Class("bz-cal-print"),
            Attr("data-scheduler", "cal-print"),
            Settings(),
            Div(
                Class("bz-cal-print-preview-wrap"),
                P(Class("bz-cal-print-hint"), Text(() => m.T(ChromeText.PrintHint))),
                new PreviewBox { Id = previewId, Draw = () =>
                {
                    _ = m.Revision.Value;
                    _ = c.Date.Value;
                    _ = c.View.Value;
                    _ = m.LocaleRevision.Value;
                    CalendarPrint.Print(c, Options("#" + previewId));
                },
                Model = m,
             }),
            Div(
                Class("bz-scheduler-editor-footer bz-cal-print-footer"),
                Div(Class("bz-scheduler-spacer")),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => open.Value = false,
                    Attributes = [Attr("data-scheduler", "cal-print-cancel")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    OnClick = Print,
                    Attributes = [Attr("data-scheduler", "cal-print-go")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = CalendarIcons.Printer }, Text(() => m.T(ChromeText.Print)) }),
                }));

        // Built while open: the preview draws only then.
        Node Shown() => Div(Class("bz-scheduler-contents"), Each(() => open.Value ? new[] { 1 } : Array.Empty<int>(), k => k, _ => Body()));

        if (SchedulerSurface.UseSheet())
        {
            return new BzSchedulerSheet
            {
                Open = open,
                Model = m,
                Part = "cal-print-surface",
                Attributes = [Class("bz-cal-print-sheet")],
                Title = new Slot(() => Text(() => m.T(ChromeText.PrintCalendar))),
                ChildContent = new Slot(() => Shown()),
            }.Render();
        }

        return new BzDialog
        {
            Open = open,
            ChildContent = new Slot(() => new BzDialogContent
            {
                CloseLabel = m.T(ChromeText.Close),
                Attributes = [Class("bz-cal-print-dialog"), Attr("data-scheduler", "cal-print-surface"), m.Dir(), m.Lang()],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDialogTitle { ChildContent = new Slot(() => Text(() => m.T(ChromeText.PrintCalendar))) },
                        }),
                    },
                    Shown(),
                }),
            }),
        }.Render();
    }

    /// <summary>The box the pages are drawn into, once it is on the page, and again when a setting or the calendar changes.</summary>
    private sealed class PreviewBox : Component
    {
        public string Id { get; set; } = "";

        public Action Draw { get; set; } = null!;

        public TimelineModel Model { get; set; } = null!;

        protected override Node Build()
        {
            var draw = Draw;
            OnMount(() => _ = new Effect(draw));
            return Div(
                Html.Id(Id),
                Class("bz-cal-print-preview"),
                Attr("data-scheduler", "cal-print-preview"),
                Attr("role", "img"),
                Attr("aria-label", () => Model.T(ChromeText.Preview)));
        }
    }
}
