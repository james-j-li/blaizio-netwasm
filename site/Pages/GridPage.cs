using System.Diagnostics;
using System.Globalization;
using BlaizioNw.Grid;
using BlaizioNw.Grid.Charts;
using BlaizioNw.Ui;
using Gallery.Sections;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// BzDataGrid (src/BlaizioNw.Grid): a virtualized data grid. Three live demos, generated in WebAssembly as
/// the page opens: a market of 100,000 companies (a switch up to a million) with sparklines, header
/// histograms, grouping and the chart panel; 2,000 editable orders with validation and undo; and
/// 10,000 rows by 200 columns. The ids here are what tests/e2e/grid.mjs drives.
/// </summary>
public static class GridPage
{
    private static readonly int[] Sizes = [10_000, 100_000, 1_000_000];

    private const string Usage = """
        using BlaizioNw.Grid;
        using BlaizioNw.Grid.Browser;

        // Where the app builds its services:
        new Services().AddBlaizio().AddBlaizioGrid();

        var model = new GridModel<Stock>(new GridListSource<Stock>(stocks),
        [
            new(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)) { Pin = GridPin.Left },
            GridColumns.Text<Stock>("name", "Name", s => s.Name),
            new(GridColumns.Currency<Stock>("price", "Price", s => s.Price))
            {
                Aggregate = GridAggregate.Avg,
                Set = (s, v) => s.Price = (double)v!,                   // editable
                Validate = (_, v) => (double)v! <= 0 ? "Must be above zero" : null,
            },
            GridColumns.Status<Stock>("status", "Status", s => s.Status, v => v == "Halted" ? "negative" : null),
            GridColumns.Progress<Stock>("score", "Score", s => s.Score),
        ]);
        model.Sorts.Value = [new GridSort("price", Descending: true)];
        model.GroupBy.Value = ["sector"];

        // In a component; the grid fills its parent's height.
        Div(Class("h-[32rem]"), new BzDataGrid<Stock> { Model = model }.Render());
        """;

    public static Node Build()
    {
        SiteJs.SetTitle("Data Grid - BlaizioNw");
        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "New") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Data Grid"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "A data grid for a million rows, built on NetWasm.UI. Sorting, filtering, grouping and editing run in C# on ",
                    "WebAssembly; the page only ever holds the rows you can see. Click a header to sort (Shift adds a column), ",
                    "open a column's menu to filter, pin or hide it, select a range and press Ctrl+C, or just start typing in a cell.")),
            Markets(),
            Div(Class("mt-14 grid gap-10"), Orders(), Wide()),
            Features(),
            BenchmarkSection(),
            UsageBlock());
    }

    // ---- 1. a market of 100,000 companies, up to a million --------------------------------------------

    private static Node Markets()
    {
        var source = new GridListSource<Stock>(Array.Empty<Stock>());
        var model = new GridModel<Stock>(source, MarketColumns());
        model.Selection.Mode = GridSelectionMode.Multiple;
        model.Selection.Checkboxes = true;
        // The chart panel starts open on market cap by status: filter or edit and it follows.
        var panel = new BzGridChartPanel<Stock> { Model = model, Open = new Signal<bool>(true), ChartHeight = "16rem" };
        panel.Spec.Kind.Value = GridChartKind.Pie;
        panel.Spec.XColumn.Value = "status";
        panel.Spec.YColumns.Value = ["mcap"];
        var size = new Signal<int>(Sizes[1]);
        var timing = new Signal<string>("");
        var grouped = new Signal<bool>(false);

        void Load(int n)
        {
            var watch = Stopwatch.StartNew();
            var rows = GridDemoData.Rows(n);
            var generated = watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            source.Reset(rows);
            _ = model.RowCount;
            size.Value = n;
            timing.Value = string.Create(CultureInfo.InvariantCulture,
                $"{n:N0} rows generated in {generated:0} ms and handed to the grid in {watch.Elapsed.TotalMilliseconds:0} ms.");
        }

        Load(size.Peek());

        return Section(Attr("aria-labelledby", "grid-hero-title"),
            Div(Class("mb-3 flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1"),
                    H2(Id("grid-hero-title"), Class("m-0 text-xl font-semibold tracking-tight"),
                        Text(() => $"Markets: {Short(size.Value)} companies")),
                    P(Class("m-0 text-sm text-muted-foreground"),
                        "Made-up listings with a 30-day sparkline per row and histograms under Price and Volume. The chart beside the grid follows every filter and edit.")),
                Div(Class("flex flex-wrap items-center gap-2"),
                    Toggle("grid-group-sector", () => grouped.Value ? "Grouped by sector" : "Group by sector", () => grouped.Value, () =>
                    {
                        grouped.Value = !grouped.Value;
                        model.GroupBy.Value = grouped.Value ? ["sector"] : [];
                    }),
                    Div([Class("inline-flex gap-1 rounded-lg border border-border p-0.5"), Attr("role", "group"), Attr("aria-label", "Rows"),
                        .. Sizes.Select(n => (Content)Choice("grid-size-" + Short(n).ToLowerInvariant(), Short(n), () => size.Value == n, () => Load(n)))]))),
            // Taller on a phone, where the chart panel docks below the grid instead of beside it.
            Div(Id("grid-hero"), Class("h-[52rem] min-w-0 md:h-[36rem]"),
                new BzDataGrid<Stock>
                {
                    Model = model,
                    AriaLabel = "Markets",
                    ToolbarExtra = GridCharts.ChartButton(panel),
                    SidePanel = new Slot(() => panel),
                }.Render()),
            P(Id("grid-hero-status"), Class("mt-2 mb-0 min-h-5 text-xs text-muted-foreground tabular-nums"), Text(() => timing.Value)));
    }

    private static string? ChangeTone(Stock s) => s.Change > 0 ? "positive" : s.Change < 0 ? "negative" : null;

    private static string? StatusTone(string status) => status switch
    {
        "Open" => "positive",
        "Pre-market" => "info",
        "Halted" => "negative",
        _ => null,
    };

    private static GridColumn<Stock>[] MarketColumns() =>
    [
        new(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)) { Width = 96, Pin = GridPin.Left },
        new(GridColumns.Text<Stock>("name", "Name", s => s.Name)) { Width = 180 },
        new(GridColumns.Text<Stock>("sector", "Sector", s => s.Sector)) { Width = 170, Groupable = true, Options = GridDemoData.Sectors },
        new(GridColumns.Text<Stock>("country", "Country", s => s.Country)) { Width = 150, Groupable = true, Options = GridDemoData.Countries },
        new(GridColumns.Currency<Stock>("price", "Price", s => s.Price)) { Width = 130, Aggregate = GridAggregate.Avg, HeaderExtra = GridCharts.Histogram<Stock>() },
        new(GridColumns.Percent<Stock>("change", "Change", s => s.Change / 100, "P2")) { Width = 110, Aggregate = GridAggregate.Avg, Tone = ChangeTone },
        new(GridCharts.Sparkline<Stock>("trend", "30 days", GridDemoData.History)) { Width = 120 },
        new(GridColumns.Number<Stock>("volume", "Volume", s => s.Volume, "N0")) { Width = 130, Aggregate = GridAggregate.Sum, HeaderExtra = GridCharts.Histogram<Stock>() },
        new(GridColumns.Currency<Stock>("mcap", "Market cap", s => s.MarketCap)) { Width = 170, Aggregate = GridAggregate.Sum },
        new(GridColumns.Number<Stock>("pe", "P/E", s => s.Pe)) { Width = 90 },
        GridColumns.Date<Stock>("listed", "Listed", s => s.Listed),
        new(GridColumns.Date<Stock>("updated", "Updated", s => s.Updated, "yyyy-MM-dd HH:mm")) { Width = 150 },
        GridColumns.Boolean<Stock>("active", "Active", s => s.Active),
        new(GridColumns.Number<Stock>("rating", "Rating", s => s.Rating, "0")) { Width = 90, Aggregate = GridAggregate.Avg },
        GridColumns.Status<Stock>("status", "Status", s => s.Status, StatusTone),
        new(GridColumns.Progress<Stock>("score", "Score", s => s.Score)) { Aggregate = GridAggregate.Max },
    ];

    // ---- 2. editing: 2,000 orders ------------------------------------------------------------------

    private static Node Orders()
    {
        var model = DataGridSection.Model(2_000);
        var log = new Signal<string>("Double-click a quantity, or select a cell and type. Try 0: it is refused.");
        model.Editing.Edited = e => log.Value = string.Create(CultureInfo.InvariantCulture,
            $"Order {e.SourceIndex + 1}: {e.ColumnId} {e.Old} → {e.New}");
        return Section(Attr("aria-labelledby", "grid-edit-title"),
            Div(Class("mb-3 flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1"),
                    H2(Id("grid-edit-title"), Class("m-0 text-xl font-semibold tracking-tight"), "2,000 orders, editable"),
                    P(Class("m-0 text-sm text-muted-foreground"),
                        "Quantity, status and paid are editable, with typed editors and validation. Ctrl+Z and Ctrl+Y (or the toolbar) undo and redo; the totals follow, and Export writes what is in view as CSV."))),
            Div(Id("grid-edit"), Class("h-[28rem] min-w-0"),
                new BzDataGrid<DataGridSection.Order> { Model = model, AriaLabel = "Orders" }.Render()),
            P(Id("grid-edit-log"), Class("mt-2 mb-0 text-xs text-muted-foreground"), Attr("aria-live", "polite"), Text(() => log.Value)));
    }

    // ---- 3. wide: 10,000 rows by 200 columns ----------------------------------------------------------

    private static Node Wide()
    {
        var columns = GridBenchPage.Columns(200);
        columns[0] = new GridColumn<Stock>(columns[0]) { Width = 90, Pin = GridPin.Left };
        var model = new GridModel<Stock>(new GridListSource<Stock>(GridDemoData.Rows(10_000)), columns);
        model.Density.Value = GridDensity.Compact;
        return Section(Attr("aria-labelledby", "grid-wide-title"),
            Div(Class("mb-3 flex flex-col gap-1"),
                H2(Id("grid-wide-title"), Class("m-0 text-xl font-semibold tracking-tight"), "10,000 rows by 200 columns"),
                P(Class("m-0 text-sm text-muted-foreground"),
                    "Columns are virtualized too: scroll sideways and only the columns in view exist. Compact rows.")),
            Div(Id("grid-wide"), Class("h-[24rem] min-w-0"),
                new BzDataGrid<Stock> { Model = model, AriaLabel = "Two hundred columns", Toolbar = false }.Render()));
    }

    // ---- shared -------------------------------------------------------------------------------------

    private static Node Choice(string id, string label, Func<bool> on, Action pick) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Ghost,
            Attributes =
            [
                Id(id),
                Class(() => on() ? "bg-secondary text-secondary-foreground" : "text-muted-foreground"),
                Attr("aria-pressed", () => on() ? "true" : "false"),
            ],
            OnClick = () =>
            {
                if (!on())
                {
                    pick();
                }
            },
            ChildContent = new Slot(() => label),
        }.Render();

    private static Node Toggle(string id, Func<string> label, Func<bool> on, Action toggle) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Outline,
            Attributes =
            [
                Id(id),
                Class(() => on() ? "border-primary text-primary" : ""),
                Attr("aria-pressed", () => on() ? "true" : "false"),
            ],
            OnClick = toggle,
            ChildContent = new Slot(() => Text(label)),
        }.Render();

    private static string Short(int n) => n >= 1_000_000 ? $"{n / 1_000_000}M" : $"{n / 1_000}K";

    private static Node Features() =>
        Section(Class("mt-14 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), Attr("aria-label", "What it does"),
            Feature("Rows and columns virtualized", "A fixed pool of row and cell elements is reused as you scroll; past 8 million pixels the scroll space is scaled, so a million rows scroll like a thousand. No element is created after the first paint."),
            Feature("Sort, filter, search", "Multi-column sorts are radix and counting sorts over cached columns; typed filters for text, numbers, dates, booleans and sets; a quick search that narrows the previous result as you type."),
            Feature("Group and aggregate", "Group by any column, nested, with sum, average, min, max and count per group, expand and collapse, and the aggregates of the selection in the status bar."),
            Feature("Edit with undo", "Typed editors with validation: a refused value keeps the editor open with the reason. Every edit, and every multi-cell clear, can be undone and redone."),
            Feature("Keyboard and screen readers", "One tab stop, the ARIA grid pattern with aria-activedescendant, arrows, Page and Home and End keys, ranges with Shift, Ctrl+A, Ctrl+C, typing to edit."),
            Feature("Columns you arrange", "Resize, reorder, pin left or right, hide and autosize from the column menu or by dragging; CSV export of what is in view or of everything."));

    private static Node Feature(string title, string body) =>
        Div(Class("flex flex-col gap-2 rounded-2xl border border-border p-5"),
            H3(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), body));

    private static Node BenchmarkSection() =>
        Section(Class("mt-14 flex max-w-5xl flex-col gap-4"), Attr("aria-labelledby", "grid-bench"),
            H2(Id("grid-bench"), Class("m-0 text-2xl font-bold tracking-tight"), "Against other data grids"),
            P(Class("m-0 text-muted-foreground"), GridBenchmark.Summary),
            Div(Class("overflow-x-auto rounded-xl border border-border"),
                Table(Class("w-full border-collapse text-sm"),
                    Thead(Tr([Class("border-b border-border text-left"),
                        .. GridBenchmark.Header.Select(h => (Content)Th(Class("px-3 py-2 font-medium whitespace-nowrap"), h))])),
                    Tbody([.. GridBenchmark.Rows.Select(r => (Content)Tr([Class("border-b border-border last:border-0"),
                        .. r.Select((c, i) => (Content)Td(Class(i == 0 ? "px-3 py-2 font-medium whitespace-nowrap" : "px-3 py-2 tabular-nums whitespace-nowrap"), c))]))]))),
            P(Class("m-0 text-sm text-muted-foreground"), GridBenchmark.Method));

    private static Node UsageBlock() =>
        Section(Class("mt-14 flex max-w-3xl flex-col gap-4"), Attr("aria-labelledby", "grid-use"),
            H2(Id("grid-use"), Class("m-0 text-2xl font-bold tracking-tight"), "Use it"),
            P(Class("m-0 text-muted-foreground"),
                "Add the NuGet package ", Code("BlaizioNw.Grid.Browser"), " to the browser app (", Code("dotnet add package BlaizioNw.Grid.Browser --prerelease"),
                "; it brings ", Code("BlaizioNw.Grid"), "). For sparklines and the chart panel, add ", Code("BlaizioNw.Grid.Charts"), " and call ", Code("AddBlaizioPlot()"),
                ". Its stylesheet and script come with it, and it takes the theme with nothing to configure."),
            new BzCodeBlock
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "Grid.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = Usage, Language = "csharp" },
                }),
            }.Render());
}
