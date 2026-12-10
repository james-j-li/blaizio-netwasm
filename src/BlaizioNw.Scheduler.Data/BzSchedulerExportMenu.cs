using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Export;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>The options of <see cref="BzSchedulerExportMenu"/>.</summary>
public sealed class SchedulerExportOptions
{
    /// <summary>The files' name, without the extension ("timeline").</summary>
    public string FileName { get; init; } = "timeline";

    /// <summary>The title printed at the top of each page, and the calendar's name in a .ics file; null: none.</summary>
    public string? Title { get; init; }

    /// <summary>Which of the five it offers (all by default).</summary>
    public bool Csv { get; init; } = true;

    /// <inheritdoc cref="Csv"/>
    public bool Png { get; init; } = true;

    /// <inheritdoc cref="Csv"/>
    public bool Print { get; init; } = true;

    /// <inheritdoc cref="Csv"/>
    public bool Ics { get; init; } = true;

    /// <summary>"Import a calendar file" (default on; off while the timeline is read-only).</summary>
    public bool Import { get; init; } = true;

    /// <summary>
    /// The row an imported event goes on (null: the one the picker in the import names). Default: a row named as its
    /// resource or location, else the picked row.
    /// </summary>
    public Func<IcsEvent, int?>? ImportRowOf { get; init; }
}

/// <summary>
/// Export and Import (<see cref="SchedulerExportExtensions.UseExport"/>): an Export menu in the toolbar (in More on a phone) with a
/// spreadsheet (the events, or the rows as shown), a picture (normal or double size, the whole plan or what is on screen, with
/// a preview), print or PDF (paper, orientation, pages wide, title, with the pages previewed) and a calendar file; and "Import a
/// calendar file", from a file or pasted text, which shows the events and what was left out before adding them as one undo
/// step. Every file goes through the timeline's <see cref="TimelineOptions.OnExport"/> first.
/// </summary>
public sealed class BzSchedulerExportMenu(SchedulerExportOptions? options = null) : SchedulerChromePart
{
    private readonly SchedulerExportOptions _options = options ?? new SchedulerExportOptions();
    private readonly Signal<string?> _kind = new(null);
    private readonly Signal<bool> _dialog = new(false);
    private readonly Signal<bool> _sheet = new(false);
    private readonly Signal<bool> _chooser = new(false);
    private int _opened;

    /// <summary>Opens one of them: "csv", "png", "print" or "import" (a dialog; a sheet on a phone).</summary>
    public void Open(string kind)
    {
        _opened++;
        _kind.Value = kind;
        if (SchedulerChromeKit.UseSheet())
        {
            _sheet.Value = true;
        }
        else
        {
            _dialog.Value = true;
        }
    }

    /// <summary>Downloads the plan as a calendar file (.ics) at once.</summary>
    public void SaveIcs(TimelineModel m)
    {
        var text = Scheduling.Ics.Export(m.Schedule, null, new IcsExportOptions
        {
            CalendarName = _options.Title,
            UtcOffset = m.Schedule.TimeKind == TimeKind.Utc ? null : TimelineModel.UtcOffsetAt,
        });
        TimelineExport.Save(m, ExportKind.Ics, _options.FileName + ".ics", Scheduling.Ics.MediaType, text);
    }

    public override SchedulerToolbarItem? ToolbarItem(TimelineModel m) => new(Menu(m), WideOnly: true);

    public override SchedulerMoreItem? MoreItem(TimelineModel m) => new(
        "more-export",
        () => m.T(ChromeText.Export),
        () => "",
        SchedulerIcons.Export,
        () => _chooser.Value = true);

    public override Node? Overlay(TimelineModel m) => Div(
        Style("display:contents"),
        Chooser(m),
        new BzDialog
        {
            Open = _dialog,
            ChildContent = new Slot(() => new BzDialogContent
            {
                CloseLabel = m.T(ChromeText.Close),
                Attributes = [Class("bz-scheduler-export-dialog"), Attr("data-scheduler", "export-surface"), Attr("data-kind", () => _kind.Value ?? ""), m.Dir(), m.Lang()],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogHeader
                    {
                        ChildContent = new Slot(() => new BzDialogTitle { ChildContent = new Slot(() => Text(() => TitleOf(m, _kind.Value))) }),
                    },
                    Each(() => _dialog.Value ? new[] { (_kind.Value ?? "") + "-" + _opened } : [], k => k, _ => Body(m, _kind.Peek() ?? "", () => _dialog.Value = false)),
                }),
            }),
        },
        new BzSchedulerSheet
        {
            Open = _sheet,
            Model = m,
            Part = "export-surface",
            Attributes = [Class("bz-scheduler-export-sheet"), Attr("data-kind", () => _kind.Value ?? "")],
            Title = new Slot(() => Text(() => TitleOf(m, _kind.Value))),
            ChildContent = new Slot(() => Each(() => _sheet.Value ? new[] { (_kind.Value ?? "") + "-" + _opened } : [], k => k, _ => Body(m, _kind.Peek() ?? "", () => _sheet.Value = false))),
        });

    private static string TitleOf(TimelineModel m, string? kind) => kind switch
    {
        "csv" => m.T(ChromeText.ExportCsv),
        "png" => m.T(ChromeText.ExportImage),
        "print" => m.T(ChromeText.ExportPrint),
        "import" => m.T(ChromeText.ImportIcs),
        _ => m.T(ChromeText.Export),
    };

    private IEnumerable<(string Kind, ChromeText Label, Icon Icon)> Entries()
    {
        if (_options.Csv)
        {
            yield return ("csv", ChromeText.ExportCsv, SchedulerIcons.Table);
        }

        if (_options.Png)
        {
            yield return ("png", ChromeText.ExportImage, SchedulerIcons.Image);
        }

        if (_options.Print)
        {
            yield return ("print", ChromeText.ExportPrint, SchedulerIcons.Printer);
        }

        if (_options.Ics)
        {
            yield return ("ics", ChromeText.ExportIcs, SchedulerIcons.Calendar);
        }
    }

    private void Choose(TimelineModel m, string kind)
    {
        if (kind == "ics")
        {
            SaveIcs(m);
        }
        else
        {
            Open(kind);
        }
    }

    // ---- the menu (a wide screen) and the chooser (a phone) ---------------------------------------------

    private Node Menu(TimelineModel m) => new BzDropdownMenu
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzDropdownMenuTrigger
            {
                RenderAs = new Slot<BzRenderProps>(p => new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Attr("data-scheduler", "export"), Splat(p.Attributes)],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = SchedulerIcons.Export }, Text(() => m.T(ChromeText.Export)), new BzIcon { Icon = BzGlyphs.ChevronDown } }),
                }),
            },
            new BzDropdownMenuContent
            {
                Align = Align.End,
                Attributes = [Class("bz-scheduler-export-menu"), Attr("data-scheduler", "export-menu"), m.Dir(), m.Lang()],
                ChildContent = new Slot(() => new Content[]
                {
                    Div([Class("bz-scheduler-contents"), .. Entries().Select(e => (Content)new BzDropdownMenuItem
                    {
                        Attributes = [Attr("data-scheduler", "export-" + e.Kind)],
                        OnSelect = _ => SchedulerChromeKit.AfterKey(() => Choose(m, e.Kind)),
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = e.Icon }, Text(() => m.T(e.Label)) }),
                    })]),
                    _options.Import ? new BzDropdownMenuSeparator() : Spread(),
                    _options.Import
                        ? new BzDropdownMenuItem
                        {
                            Disabled = new Prop<bool>(() => m.ReadOnly.Value),
                            Attributes = [Attr("data-scheduler", "import-ics")],
                            OnSelect = _ => SchedulerChromeKit.AfterKey(() => Open("import")),
                            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = SchedulerIcons.Upload }, Text(() => m.T(ChromeText.ImportIcs)) }),
                        }
                        : Spread(),
                }),
            },
        }),
    }.Render();

    private Node Chooser(TimelineModel m)
    {
        Node Row(string kind, ChromeText label, Icon icon) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            OnClick = () =>
            {
                _chooser.Value = false;
                SchedulerChromeKit.AfterMore(() => Choose(m, kind));
            },
            Attributes = [Class("bz-scheduler-sheet-item"), Attr("data-scheduler", kind == "import" ? "import-ics" : "export-" + kind)],
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, Span(Class("bz-scheduler-sheet-item-label"), Text(() => m.T(label))) }),
        }.Render();

        return new BzSchedulerSheet
        {
            Open = _chooser,
            Model = m,
            Part = "export-menu",
            Title = new Slot(() => Text(() => m.T(ChromeText.Export))),
            ChildContent = new Slot(() => Div(
                [
                    Class("bz-scheduler-sheet-menu"),
                    Attr("role", "group"),
                    .. Entries().Select(e => (Content)Row(e.Kind, e.Label, e.Icon)),
                    _options.Import ? Div(Class("bz-scheduler-sheet-separator")) : Spread(),
                    _options.Import ? Row("import", ChromeText.ImportIcs, SchedulerIcons.Upload) : Spread(),
                ])),
        }.Render();
    }

    // ---- the bodies -------------------------------------------------------------------------------------

    private Node Body(TimelineModel m, string kind, Action close) => kind switch
    {
        "csv" => CsvBody(m, close),
        "png" => PngBody(m, close),
        "print" => PrintBody(m, close),
        "import" => new SchedulerImportBody { Model = m, Options = _options, Close = close }.Render(),
        _ => Div(),
    };

    private Node CsvBody(TimelineModel m, Action close)
    {
        var what = new Signal<string?>("events");
        string Csv() => what.Value == "rows" ? TimelineExport.RowsCsv(m) : TimelineExport.EventsCsv(m);
        return Div(
            Class("bz-scheduler-export-body"),
            Attr("data-scheduler", "export-csv-body"),
            Radios(m, ChromeText.CsvWhat, "csv-what", what, [("events", () => m.T(ChromeText.CsvEvents)), ("rows", () => m.T(ChromeText.CsvRows))]),
            P(Class("bz-scheduler-hint"), Attr("data-scheduler", "csv-lines"), Text(() => m.F(ChromeText.Lines, Num(Math.Max(0, Csv().Count(c => c == '\n')))))),
            Footer(m, close, ChromeText.Download, SchedulerIcons.Download, "export-download", () =>
            {
                TimelineExport.SaveCsv(m, Csv(), _options.FileName + (what.Peek() == "rows" ? "-rows" : "") + ".csv");
                close();
            }));
    }

    private Node PngBody(TimelineModel m, Action close)
    {
        var scale = new Signal<string?>("1");
        var area = new Signal<string?>("whole");
        var previewId = UseId("bz-scheduler-png-preview");
        PngOptions Options(bool preview) => new()
        {
            Scale = scale.Peek() == "2" ? 2 : 1,
            VisibleOnly = area.Peek() == "screen",
            FileName = _options.FileName,
            Download = !preview,
            PreviewInto = preview ? "#" + previewId : null,
        };

        string Size()
        {
            _ = scale.Value;
            _ = area.Value;
            var (w, h) = TimelineExport.PictureSize(m, Options(true));
            var s = scale.Peek() == "2" ? 2 : 1;
            return Num(w * s) + " × " + Num(h * s) + " px";
        }

        _ = new Effect(() =>
        {
            _ = scale.Value;
            _ = area.Value;
            // Drawn once the dialog is in the page (and again when an option changes).
            Timers.After(60, () => TimelineExport.Png(m, Options(true)));
        });

        return Div(
            Class("bz-scheduler-export-body"),
            Attr("data-scheduler", "export-png-body"),
            Div(
                Class("bz-scheduler-export-options"),
                Radios(m, ChromeText.ImageScale, "png-scale", scale, [("1", () => m.T(ChromeText.Scale1)), ("2", () => m.T(ChromeText.Scale2))]),
                Radios(m, ChromeText.ImageArea, "png-area", area, [("whole", () => m.T(ChromeText.WholePlan)), ("screen", () => m.T(ChromeText.OnScreen))])),
            Div(Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.Preview)), Span(Class("bz-scheduler-hint"), Attr("data-scheduler", "png-size"), Text(Size))),
            Div(Id(previewId), Class("bz-scheduler-export-preview"), Attr("data-scheduler", "png-preview"), Attr("role", "img"), Attr("aria-label", () => m.T(ChromeText.Preview))),
            Footer(m, close, ChromeText.Download, SchedulerIcons.Download, "export-download", () =>
            {
                TimelineExport.Png(m, Options(false));
                close();
            }));
    }

    private Node PrintBody(TimelineModel m, Action close)
    {
        var paper = new Signal<string?>(PaperSize.A4.ToString());
        var orientation = new Signal<string?>("landscape");
        var wide = new Signal<string?>("1");
        var title = new Signal<string>(_options.Title ?? "");
        var pages = new Signal<int>(0);
        var previewId = UseId("bz-scheduler-print-preview");
        PrintOptions Options(bool preview) => new()
        {
            Paper = Enum.TryParse<PaperSize>(paper.Peek(), out var p) ? p : PaperSize.A4,
            Orientation = orientation.Peek() == "portrait" ? PageOrientation.Portrait : PageOrientation.Landscape,
            PagesWide = int.TryParse(wide.Peek(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 1,
            Title = title.Peek().Trim().Length > 0 ? title.Peek().Trim() : null,
            PreviewInto = preview ? "#" + previewId : null,
            FileName = _options.FileName + ".pdf",
        };

        IDisposable? later = null;
        _ = new Effect(() =>
        {
            _ = paper.Value;
            _ = orientation.Value;
            _ = wide.Value;
            _ = title.Value;
            later?.Dispose();
            later = Timers.After(80, () => pages.Value = TimelineExport.Print(m, Options(true)).Pages.Count);
        });

        return Div(
            Class("bz-scheduler-export-body"),
            Attr("data-scheduler", "export-print-body"),
            Div(
                Class("bz-scheduler-export-options"),
                Radios(m, ChromeText.Paper, "print-paper", paper, [.. new[] { PaperSize.A4, PaperSize.A3, PaperSize.Letter, PaperSize.Legal }.Select(s => (s.ToString(), (Func<string>)s.ToString))]),
                Radios(m, ChromeText.Orientation, "print-orientation", orientation, [("landscape", () => m.T(ChromeText.Landscape)), ("portrait", () => m.T(ChromeText.Portrait))]),
                Radios(m, ChromeText.PagesWide, "print-wide", wide, [("1", () => "1"), ("2", () => "2"), ("3", () => "3"), ("4", () => "4")]),
                Div(
                    Class("bz-scheduler-section"),
                    new BzLabel { ChildContent = new Slot(() => Text(() => m.T(ChromeText.PrintTitle))) },
                    new BzInputText { Value = title, DebounceDelay = 250, Attributes = [Attr("data-scheduler", "print-title"), Attr("aria-label", () => m.T(ChromeText.PrintTitle))] })),
            Div(Class("bz-scheduler-section-title"), Text(() => m.T(ChromeText.Preview)), Span(Class("bz-scheduler-hint"), Attr("data-scheduler", "print-pages"), Text(() => pages.Value == 0 ? "" : m.F(ChromeText.PageCount, Num(pages.Value))))),
            Div(Id(previewId), Class("bz-scheduler-export-preview bz-scheduler-print-preview"), Attr("data-scheduler", "print-preview")),
            P(Class("bz-scheduler-hint"), Text(() => m.T(ChromeText.PdfHint))),
            Footer(m, close, ChromeText.Print, SchedulerIcons.Printer, "export-print-go", () =>
            {
                close();
                // Once the dialog has gone: the print shows the chart alone.
                Timers.After(300, () => TimelineExport.Print(m, Options(false)));
            }));
    }

    // ---- small pieces -----------------------------------------------------------------------------------

    internal static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    /// <summary>A titled row of radios with labels of their own.</summary>
    internal static Node Radios(TimelineModel m, ChromeText title, string part, Signal<string?> value, (string Value, Func<string> Label)[] options)
    {
        var titleId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-section"),
            Div(Id(titleId), Class("bz-scheduler-section-title"), Text(() => m.T(title))),
            new BzRadioGroup
            {
                Value = value,
                AriaLabelledBy = titleId,
                Orientation = Orientation.Horizontal,
                Attributes = [Class("bz-scheduler-radios"), Attr("data-scheduler", part)],
                ChildContent = new Slot(() => options.Select(o => (Content)Label(
                    Class("bz-scheduler-radio"),
                    new BzRadioGroupItem { Value = o.Value, Attributes = [Attr("data-value", o.Value)] },
                    Text(o.Label))).ToArray()),
            });
    }

    /// <summary>Cancel and the main button, at the foot (a sheet keeps it in view).</summary>
    internal static Node Footer(TimelineModel m, Action close, ChromeText label, Icon icon, string part, Action run, Func<bool>? disabled = null, Func<string>? text = null) => Div(
        Class("bz-scheduler-editor-footer"),
        Div(Class("bz-scheduler-spacer")),
        new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            OnClick = close,
            Attributes = [Attr("data-scheduler", "export-cancel")],
            ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
        },
        new BzButton
        {
            Size = ButtonSize.Sm,
            OnClick = run,
            Disabled = disabled is null ? default : new Prop<bool>(disabled),
            Attributes = [Attr("data-scheduler", part)],
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, Text(text ?? (() => m.T(label))) }),
        });
}

/// <summary><c>chrome.UseExport(options)</c>.</summary>
public static class SchedulerExportExtensions
{
    /// <summary>Adds Export and Import (<see cref="BzSchedulerExportMenu"/>) to the toolbar (to More on a phone).</summary>
    public static BzSchedulerExportMenu UseExport(this BzSchedulerChrome chrome, SchedulerExportOptions? options = null) =>
        chrome.Use(new BzSchedulerExportMenu(options));
}
