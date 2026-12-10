using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// "Import a calendar file": a file or pasted text is read (<see cref="Ics.Import"/>, which never throws), the events found
/// and what was left out are shown, and Add puts them on the timeline as one undo step.
/// </summary>
internal sealed class SchedulerImportBody : Component
{
    public TimelineModel Model { get; set; } = null!;

    public SchedulerExportOptions Options { get; set; } = null!;

    public Action Close { get; set; } = null!;

    protected override Node Build()
    {
        var m = Model;
        var options = Options;
        var close = Close;
        var pasted = new Signal<string>("");
        var read = new Signal<IcsImportResult?>(null);
        var from = new Signal<string>("");
        var live = m.Schedule.Resources.Where(r => !r.IsRemoved).ToArray();
        var row = new Signal<string?>(live.Length > 0 ? Num(live[0].Id) : null);
        var rowLabel = UseId("bz-scheduler-import-row");

        void Read(string text, string source)
        {
            from.Value = source;
            read.Value = Ics.Import(text, new IcsImportOptions
            {
                UtcOffset = m.Schedule.TimeKind == TimeKind.Utc ? null : TimelineModel.UtcOffsetAt,
            });
        }

        int? Named(string? name) => name is { Length: > 0 }
            ? live.FirstOrDefault(r => string.Equals(r.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase))?.Id
            : null;

        int? RowOf(IcsEvent e) => options.ImportRowOf?.Invoke(e) ?? Named(e.Resource) ?? Named(e.Location)
            ?? (int.TryParse(row.Peek(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null);

        void Add()
        {
            if (read.Peek() is not { } result || result.Events.Count == 0 || m.ReadOnly.Peek())
            {
                return;
            }

            var made = 0;
            var label = m.F(ChromeText.AddedEvents, Num(result.Events.Count));
            using (m.History.Batch(label))
            {
                foreach (var e in result.Events)
                {
                    if (RowOf(e) is not int r || (uint)r >= (uint)m.Schedule.Resources.Count)
                    {
                        continue;
                    }

                    var calendar = m.Schedule.Resources[r].Calendar ?? m.Schedule.Calendar;
                    var work = calendar.WorkBetween(e.Start, e.End);
                    if (work <= TimeSpan.Zero)
                    {
                        work = e.End > e.Start ? e.End - e.Start : TimeSpan.FromHours(1);
                    }

                    if (m.Create(r, e.Start, work, e.Summary.Length > 0 ? e.Summary : "Event") is not null)
                    {
                        made++;
                    }
                }
            }

            close();
            // The chrome's toasts say what the edit did (with Undo); the status line says it too.
            m.LastAction.Value = m.F(ChromeText.AddedEvents, Num(made));
        }

        Node EventRow(IcsEvent e) => Li(
            Class("bz-scheduler-import-event"),
            Span(Class("bz-scheduler-import-name"), e.Summary),
            Span(Class("bz-scheduler-hint"), When(m, e) + (RowName(m, RowOf(e)) is { } on ? " · " + on : "")));

        return Div(
            Class("bz-scheduler-export-body bz-scheduler-import"),
            Attr("data-scheduler", "import-body"),
            Div(
                Class("bz-scheduler-import-source"),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => DataJs.PickFile(".ics,text/calendar", (name, text) => Read(text, name)),
                    Attributes = [Attr("data-scheduler", "import-file")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = SchedulerIcons.Upload }, Text(() => m.T(ChromeText.ChooseFile)) }),
                },
                Span(Class("bz-scheduler-hint"), Attr("data-scheduler", "import-from"), Text(() => from.Value))),
            Div(
                Class("bz-scheduler-section"),
                new BzLabel { ChildContent = new Slot(() => Text(() => m.T(ChromeText.PasteCalendar))) },
                new BzInputText
                {
                    Value = pasted,
                    Rows = 4,
                    Placeholder = "BEGIN:VCALENDAR …",
                    Attributes = [Class("bz-scheduler-import-text"), Attr("data-scheduler", "import-text"), Attr("aria-label", () => m.T(ChromeText.PasteCalendar)), Attr("spellcheck", "false")],
                },
                Div(
                    Class("bz-scheduler-import-read"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ButtonSize.Sm,
                        OnClick = () => Read(pasted.Peek(), ""),
                        Disabled = new Prop<bool>(() => pasted.Value.Trim().Length == 0),
                        Attributes = [Attr("data-scheduler", "import-read")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.ReadText))),
                    })),
            // What was found: the events (and the row each goes on), then what was left out and why.
            Div(
                Class("bz-scheduler-import-found"),
                Attr("data-scheduler", "import-found"),
                Attr("hidden", () => read.Value is null ? "" : null),
                Attr("aria-live", "polite"),
                Div(Class("bz-scheduler-section-title"), Text(() => read.Value is { } r
                    ? r.Events.Count == 0 ? m.T(ChromeText.NoEventsFound) : m.F(ChromeText.FoundEvents, Num(r.Events.Count))
                    : "")),
                Ul(Class("bz-scheduler-import-list"), Attr("data-scheduler", "import-events"), Each(() => read.Value?.Events.Take(200).ToArray() ?? [], e => e, EventRow)),
                Div(
                    Class("bz-scheduler-field bz-scheduler-import-row"),
                    Attr("hidden", () => read.Value is { Events.Count: > 0 } ? null : ""),
                    new BzLabel { Attributes = [Id(rowLabel)], ChildContent = new Slot(() => Text(() => m.T(ChromeText.OnRow))) },
                    new BzSelect
                    {
                        Value = row,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSelectTrigger
                            {
                                Size = SelectTriggerSize.Sm,
                                AriaLabelledBy = rowLabel,
                                Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "import-row")],
                                ChildContent = new Slot(() => new BzSelectValue()),
                            },
                            new BzSelectContent
                            {
                                ChildContent = new Slot(() => live.Take(500).Select(r => (Content)new BzSelectItem
                                {
                                    Value = Num(r.Id),
                                    ChildContent = new Slot(() => r.Name),
                                }).ToArray()),
                            },
                        }),
                    }),
                Div(
                    Class("bz-scheduler-import-warnings"),
                    Attr("hidden", () => read.Value is { Warnings.Count: > 0 } ? null : ""),
                    Div(Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.LeftOut))),
                    Ul(Class("bz-scheduler-import-list"), Attr("data-scheduler", "import-warnings"), Each(() => read.Value?.Warnings.Take(100).ToArray() ?? [], w => w, w => Li(Class("bz-scheduler-hint"), w.ToString()))))),
            BzSchedulerExportMenu.Footer(m, close, ChromeText.AddEvents, BzGlyphs.Plus, "import-add", Add,
                () => read.Value is not { Events.Count: > 0 } || m.ReadOnly.Value,
                () => m.F(ChromeText.AddEvents, Num(read.Value?.Events.Count ?? 0))));
    }

    private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    private static string? RowName(TimelineModel m, int? row) =>
        row is int r && (uint)r < (uint)m.Schedule.Resources.Count ? m.Schedule.Resources[r].Name : null;

    /// <summary>"Mon 3 Mar 09:00–17:00", in the timeline's language (its day and month names).</summary>
    internal static string When(TimelineModel m, IcsEvent e)
    {
        var l = m.Locale;
        string Day(DateTime d) => l.ShortDays[(int)d.DayOfWeek] + " " + d.Day.ToString(CultureInfo.InvariantCulture) + " " + l.Months[d.Month - 1];
        string Clock(DateTime d) => d.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (e.AllDay)
        {
            return e.End.Date > e.Start.Date.AddDays(1) ? Day(e.Start) + " – " + Day(e.End.AddDays(-1)) : Day(e.Start);
        }

        return e.End.Date == e.Start.Date
            ? Day(e.Start) + " " + Clock(e.Start) + "–" + Clock(e.End)
            : Day(e.Start) + " " + Clock(e.Start) + " – " + Day(e.End) + " " + Clock(e.End);
    }
}
