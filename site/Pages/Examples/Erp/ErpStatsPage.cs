using System.Diagnostics;
using System.Globalization;
using BlaizioNw;
using BlaizioNw.Grid;
using BlaizioNw.Plot;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>
/// /examples/erp/stats: up to a million ledger postings in a BzDataGrid, with charts that follow it. One
/// effect watches the grid's view (filters, search, sort) and selection; after a short pause it makes one
/// pass over the rows in view and writes the monthly sums by account class (BzPlot), the ten largest
/// customers (BzChart) and four figures (count, sum, mean, 95th percentile). The chips beside the charts
/// go the other way: they set the grid's filters.
/// </summary>
internal static class ErpStatsPage
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly Segment[] Sizes = [new("100k", "100K"), new("250k", "250K"), new("1m", "1M")];

    private static int RowsOf(string size) => size switch { "100k" => 100_000, "1m" => 1_000_000, _ => 250_000 };

    /// <summary>The account classes the plot draws, one series each.</summary>
    private static readonly AccountClass[] Plotted = [AccountClass.Revenue, AccountClass.CostOfSales, AccountClass.Payroll, AccountClass.Operating];

    private sealed record Figures(int Count, double Sum, double Mean, double P95, double Ms, int Selected, double SelectedSum)
    {
        public static readonly Figures None = new(0, 0, 0, 0, 0, 0, 0);
    }

    private const int DebounceMs = 80;

    // "Show in table" from the assistant: filters for the grid, applied now when the page is showing,
    // else once its rows are made.
    private static (string Column, string[] Values)[]? _pending;
    private static Action<(string Column, string[] Values)[]>? _apply;

    /// <summary>Opens the statistics page with these columns filtered (any of the values); the charts follow.</summary>
    public static void ShowFiltered((string Column, string[] Values)[] filters)
    {
        if (_apply is { } apply)
        {
            apply(filters);
        }
        else
        {
            _pending = filters;
            BzNav.Go(ErpExample.P("stats"));
        }
    }

    private static void Apply(GridModel<LedgerRow> model, (string Column, string[] Values)[] filters)
    {
        model.ClearFilters();
        foreach (var (column, values) in filters)
        {
            model.SetFilter(column, new GridFilter(column, GridFilterOp.In, values));
        }
    }

    public static Node Build()
    {
        var coarse = BrowserReadings.MatchMedia?.Invoke("(pointer: coarse)") == true;
        var wide = BrowserReadings.MatchMedia?.Invoke("(min-width: 64rem)") == true;
        var size = new Signal<string>(coarse ? "100k" : "250k");
        var source = new LedgerSource();
        var model = new GridModel<LedgerRow>(source, source.Columns(sparkline: false));
        model.Density.Value = GridDensity.Compact;
        model.Selection.Mode = GridSelectionMode.Multiple;
        model.Selection.Checkboxes = true;

        var progress = new Signal<double>(0);
        var loading = new Signal<bool>(true);
        var caption = new Signal<string>("Making the postings...");
        var figures = new Signal<Figures>(Figures.None);
        var top = new Signal<IReadOnlyList<ErpPoint>>(Array.Empty<ErpPoint>());

        var plot = new PlotModel
        {
            X = new PlotAxis { Kind = PlotAxisKind.Time, Format = v => DateTimeOffset.FromUnixTimeMilliseconds((long)v).ToString("MMM yyyy", Inv) },
            Y = new PlotAxis { Label = "NOK", Format = v => ErpData.Nok(v) },
        };
        var series = Plotted.Select(c => plot.Add(new PlotSeries(ErpData.ClassName(c)))).ToArray();
        var selectedSeries = plot.Add(new PlotSeries("Selected rows", PlotKind.Bar));
        var months = Enumerable.Range(0, 12).Select(m => (double)new DateTimeOffset(ErpData.Jan1.AddMonths(m)).ToUnixTimeMilliseconds()).ToArray();

        // ---- table to chart: one pass over the rows in view, after a pause -------------------------------
        var buffer = Array.Empty<double>();
        void Recompute()
        {
            var watch = Stopwatch.StartNew();
            var l = source.Ledger;
            var idx = model.ViewSourceIndexes;
            var n = idx.Length;
            if (buffer.Length < n)
            {
                buffer = new double[Math.Max(n, 1024)];
            }

            var sums = new double[Plotted.Length * 12];
            var customers = new double[ErpData.Customers.Length];
            var classOf = ErpData.Accounts.Select(a => Array.IndexOf(Plotted, a.Class)).ToArray();
            var amount = l.Amount;
            var date = l.Date;
            var account = l.Account;
            var customer = l.Customer;
            double sum = 0;
            for (var k = 0; k < n; k++)
            {
                var i = idx[k];
                var a = amount[i];
                sum += a;
                buffer[k] = a;
                var c = classOf[account[i]];
                if (c >= 0)
                {
                    sums[c * 12 + ErpLedger.MonthOf(date[i])] += a;
                }

                var who = customer[i];
                if (who >= 0)
                {
                    customers[who] += a;
                }
            }

            var p95 = n == 0 ? 0 : Select(buffer, n, (int)Math.Round(0.95 * (n - 1)));

            // The selection: its count, its sum, and its months as bars on the plot.
            var selected = model.Selection.SelectedRowCount;
            double selectedSum = 0;
            var selectedMonths = new double[12];
            if (selected > 0)
            {
                foreach (var i in model.Selection.SelectedSourceIndexes())
                {
                    selectedSum += amount[i];
                    selectedMonths[ErpLedger.MonthOf(date[i])] += amount[i];
                }
            }

            for (var c = 0; c < Plotted.Length; c++)
            {
                series[c].SetData(months, sums.AsSpan(c * 12, 12));
            }

            if (selected > 0)
            {
                selectedSeries.SetData(months, selectedMonths);
            }
            else
            {
                selectedSeries.Clear();
            }

            plot.ResetView(0);
            var order = Enumerable.Range(0, customers.Length).Where(c => customers[c] > 0).OrderByDescending(c => customers[c]).Take(10);
            top.Value = order.Select(c => new ErpPoint(ShortName(ErpData.Customers[c].Name), customers[c])).ToArray();
            figures.Value = new Figures(n, sum, n == 0 ? 0 : sum / n, p95, watch.Elapsed.TotalMilliseconds, selected, selectedSum);
        }

        IDisposable? pending = null;
        _ = new Effect(() =>
        {
            _ = model.ViewVersion.Value;
            _ = model.DataVersion.Value;
            _ = model.Selection.RowsVersion.Value;
            if (loading.Value)
            {
                return;
            }

            pending?.Dispose();
            pending = Timers.After(DebounceMs, Recompute);
        });
        OnCleanup(() => pending?.Dispose());

        // ---- making the rows: in chunks, behind a progress bar ------------------------------------------
        var generation = 0;
        var rows = new Signal<int>(0);
        var generated = new Signal<double>(0);
        async Task Load(string key)
        {
            var mine = ++generation;
            var n = RowsOf(key);
            loading.Value = true;
            progress.Value = 0;
            caption.Value = "Making " + n.ToString("N0", Inv) + " postings...";
            var watch = Stopwatch.StartNew();
            var ledger = await ErpLedger.BuildAsync(n, p =>
            {
                if (mine == generation)
                {
                    progress.Value = p * 100;
                }
            });
            if (mine != generation)
            {
                return;
            }

            var made = ledger.Milliseconds > 0 ? ledger.Milliseconds : watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            source.Reset(ledger);
            _ = model.RowCount;
            caption.Value = string.Create(Inv, $"{n:N0} postings made in your browser in {made:0} ms and handed to the grid in {watch.Elapsed.TotalMilliseconds:0} ms.");
            rows.Value = n;
            generated.Value = made;
            loading.Value = false;
            if (_pending is { } pending)
            {
                _pending = null;
                Apply(model, pending);
            }
        }

        _apply = filters =>
        {
            if (loading.Peek())
            {
                _pending = filters;
            }
            else
            {
                Apply(model, filters);
            }
        };
        OnCleanup(() => _apply = null);

        _ = Load(size.Peek());

        var charts = Charts(model, plot, figures, top);
        var grid = Div(Id("erp-stats-grid"), Class(wide ? "h-full min-w-0" : "h-[32rem] min-w-0"),
            new BzDataGrid<LedgerRow> { Model = model, AriaLabel = "Ledger postings" }.Render());

        return Div(Class("contents"),
            Header("Statistics",
                "The whole journal as raw rows, analysed as you work. Filter, search or select in the grid and the charts recompute in a single " +
                "pass over the rows in view; tap a chip beside the charts and it filters the grid. Choose how many postings to make: even a million " +
                "rows are made in a fraction of a second, and filtering them stays interactive. Nothing is downloaded; the rows are made " +
                "in your browser from a fixed seed.",
                actions: new Slot(() => new Content[]
                {
                    ErpAssistant.PromptButton("erp-ask-unusual", "Find unusual postings", ErpAi.Unusual),
                    new BzSegmentedControl
                    {
                        Value = size,
                        OnValueChange = v => _ = Load(v),
                        Label = "Rows",
                        Options = Sizes,
                        Attributes = [Id("erp-stats-size"), Class("pointer-coarse:[&_[role=radio]]:h-11 pointer-coarse:[&_[role=radio]]:px-4")],
                    },
                })),
            Div(Class("flex flex-col gap-2"),
                When(() => loading.Value,
                    () => new BzProgress { Value = new(() => (double?)progress.Value), AriaLabel = "Making the postings", Attributes = [Id("erp-stats-progress")] }.Render()),
                P(Id("erp-stats-caption"), Class("m-0 text-xs text-muted-foreground tabular-nums"), Attr("aria-live", "polite"),
                    Attr("data-rows", () => rows.Value.ToString(Inv)), Attr("data-ms", () => generated.Value.ToString("0", Inv)),
                    Text(() => caption.Value))),
            wide
                ? Div(Id("erp-stats-split"), Class("h-[46rem] min-w-0 rounded-xl border border-border/70"),
                    new BzResizablePanelGroup
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzResizablePanel { DefaultSize = 56, MinSize = 35, ChildContent = new Slot(() => Div(Class("h-full min-w-0 p-2"), grid)) },
                            new BzResizableHandle { Handle = ResizableHandleVariant.Grip, AriaLabel = "Resize the grid and the charts" },
                            new BzResizablePanel { DefaultSize = 44, MinSize = 28, ChildContent = new Slot(() => Div(Class("h-full min-w-0 overflow-y-auto p-4"), charts)) },
                        }),
                    }.Render())
                : Div(Class("flex min-w-0 flex-col gap-4"), charts, grid),
            Caption("Sum, mean and the 95th percentile are of the Amount column over the rows in view. The plot draws each account class's " +
                "total by month; select rows (the checkboxes, or Shift and Ctrl with a click) and their months appear as bars. The top customers " +
                "are by revenue in view. The figures update about a tenth of a second after the last change."));
    }

    private static Node Charts(GridModel<LedgerRow> model, PlotModel plot, Signal<Figures> figures, Signal<IReadOnlyList<ErpPoint>> top) =>
        Div(Id("erp-stats-charts"), Class("flex min-w-0 flex-col gap-4"),
            Live(() => figures.Value, f => Div(Id("erp-stats-cards"), Class("grid grid-cols-2 gap-3"), Attr("data-count", f.Count.ToString(Inv)),
                new BzStatCard { Label = "Rows in view", Value = f.Count.ToString("N0", Inv), DeltaLabel = string.Create(Inv, $"analysed in {f.Ms:0} ms"), Icon = ErpIcons.Hash },
                new BzStatCard { Label = "Sum", Value = ErpData.Short(f.Sum), DeltaLabel = "Amount, NOK", Icon = ErpIcons.Sigma },
                new BzStatCard { Label = "Mean", Value = ErpData.Nok(f.Mean), DeltaLabel = "per posting" },
                new BzStatCard { Label = "95th percentile", Value = ErpData.Nok(f.P95), DeltaLabel = "95% of postings are smaller" })),
            Live(() => figures.Value, f => f.Selected == 0
                ? P(Id("erp-stats-selection"), Class("m-0 text-xs text-muted-foreground"), "No rows selected. Select rows in the grid to see them on the plot.")
                : P(Id("erp-stats-selection"), Class("m-0 text-xs font-medium tabular-nums"), string.Create(Inv, $"{f.Selected:N0} rows selected, totalling {ErpData.Nok(f.SelectedSum)}."))),
            Panel("erp-stats-plot", "By month and account class", "Sum of Amount in view, NOK",
                Div(Class("h-64"), new BzPlot { Model = plot, AriaLabel = "Monthly totals by account class" }.Render()),
                "Revenue peaks in the fourth quarter; payroll is level apart from the June holiday pay."),
            Filters(model),
            Panel("erp-stats-top", "Top 10 customers", "Revenue in view, NOK",
                new BzChart<ErpPoint>
                {
                    Data = new(() => top.Value),
                    Label = t => t.Label,
                    AriaLabel = "The ten customers with the most revenue in view",
                    Width = 420,
                    Height = 280,
                    Series = [new BzChartBarSeries<ErpPoint> { Name = "Revenue", Value = t => t.A }],
                    ValueFormatter = ErpData.Short,
                    Grid = new BzChartGrid(),
                    XAxis = new BzChartXAxis(),
                    YAxis = new BzChartYAxis { Formatter = v => ErpData.Short(v).Replace("NOK ", "", StringComparison.Ordinal) },
                    Tooltip = new BzChartTooltip(),
                }.Render(),
                "Customers are ranked by the revenue postings that pass the filters; a handful of wholesale chains carry most of it."));

    /// <summary>Chips that filter the grid: chart to table. Each group is one column's filter (any of the chosen values).</summary>
    private static Node Filters(GridModel<LedgerRow> model) =>
        Div(Id("erp-stats-chips"), Class("flex flex-col gap-3"),
            ChipGroup(model, "class", "Account class", Plotted.Select(ErpData.ClassName).ToArray()),
            ChipGroup(model, "region", "Region", ErpData.Regions),
            ChipGroup(model, "dept", "Department", ErpData.Departments),
            Div(new BzButton
            {
                Size = ButtonSize.Sm,
                Variant = ButtonVariant.Ghost,
                Attributes = [Id("erp-stats-clear"), Class("pointer-coarse:h-11")],
                OnClick = model.ClearFilters,
                ChildContent = new Slot(() => "Clear all filters"),
            }));

    private static Node ChipGroup(GridModel<LedgerRow> model, string column, string label, string[] values) =>
        Div(Attr("role", "group"), Attr("aria-label", label), Class("flex flex-wrap items-center gap-1.5"),
            Span(Class("w-full text-xs font-medium text-muted-foreground"), label),
            Spread(values.Select(v => (Content)Chip("erp-chip-" + column + "-" + Slug(v), v,
                () => Chosen(model, column).Contains(v),
                () =>
                {
                    var set = Chosen(model, column).ToList();
                    if (!set.Remove(v))
                    {
                        set.Add(v);
                    }

                    model.SetFilter(column, set.Count == 0 ? null : new GridFilter(column, GridFilterOp.In, set.ToArray()));
                })).ToArray()));

    /// <summary>The values a column's filter lets through (tracked: it reads the model's filters).</summary>
    private static IReadOnlyList<string> Chosen(GridModel<LedgerRow> model, string column)
    {
        _ = model.Filters.Value;
        return model.FilterOf(column) switch
        {
            { Op: GridFilterOp.In, Value: IEnumerable<string> set } => set.ToArray(),
            { Op: GridFilterOp.Equals, Value: string one } => [one],
            _ => [],
        };
    }

    private static string Slug(string s) => s.ToLowerInvariant().Replace(' ', '-');

    private static string ShortName(string name)
    {
        var space = name.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? name : name.Substring(0, space);
    }

    /// <summary>The k-th smallest of the first n values (they are reordered): quickselect, linear on average.</summary>
    private static double Select(double[] a, int n, int k)
    {
        int lo = 0, hi = n - 1;
        while (lo < hi)
        {
            var pivot = a[lo + (hi - lo) / 2];
            int i = lo, j = hi;
            while (i <= j)
            {
                while (a[i] < pivot)
                {
                    i++;
                }

                while (a[j] > pivot)
                {
                    j--;
                }

                if (i <= j)
                {
                    (a[i], a[j]) = (a[j], a[i]);
                    i++;
                    j--;
                }
            }

            if (k <= j)
            {
                hi = j;
            }
            else if (k >= i)
            {
                lo = i;
            }
            else
            {
                break;
            }
        }

        return a[k];
    }
}
