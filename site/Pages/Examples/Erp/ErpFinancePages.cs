using System.Globalization;
using BlaizioNw;
using BlaizioNw.Grid;
using BlaizioNw.Grid.Charts;
using BlaizioNw.Plot;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>The ERP example's accounting pages: overview, general ledger, profit and loss, balance sheet and cash flow.</summary>
internal static class ErpFinancePages
{
    /// <summary>The journal on the ledger page: a year of postings.</summary>
    public const int LedgerRows = 50_000;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---- overview -------------------------------------------------------------------------------------

    public static Node Overview()
    {
        var ytd = ErpData.Ytd(ErpData.Actual);
        var prior = ErpData.Ytd(ErpData.PriorYear);
        var budget = ErpData.Ytd(ErpData.Budget);
        var closed = ErpData.Closed(ErpData.Actual).ToArray();
        var margin = ytd.GrossProfit / ytd.Revenue;
        var priorMargin = prior.GrossProfit / prior.Revenue;
        var cash = ErpData.Cash.Balance;
        var overdue = ErpData.OverdueReceivables;
        var overdueCount = ErpData.Invoices.Count(i => i.Status == "Overdue");
        ErpPoint[] mix =
        [
            new("Cost of sales", ytd.CostOfSales), new("Payroll", ytd.Payroll), new("Rent", ytd.Rent),
            new("Marketing", ytd.Marketing), new("IT, travel, other", ytd.It + ytd.Travel + ytd.OtherOpex),
        ];

        return Div(Class("contents"),
            Header("Overview",
                "How Northwind Trading AS stands after eleven closed months of fiscal 2026. Figures are year to date to 30 November " +
                "unless a card says otherwise, compared with the same months of 2025. Revenue is ahead of last year and of budget; " +
                "the open question for December is overdue receivables, which the Invoices page breaks down by age.",
                actions: new Slot(() => new Content[]
                {
                    ErpAssistant.PromptButton("erp-ask-close", "Summarize month close", ErpAi.MonthClose),
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(ErpExample.P("invoices"), Spread(p.Attributes), new BzIcon { Icon = BzGlyphs.Plus }, "New invoice")),
                    },
                })),
            Div(Id("erp-kpis"), Class("grid gap-4 sm:grid-cols-2 xl:grid-cols-3"),
                new BzStatCard { Label = "Revenue, year to date", Value = ErpData.Short(ytd.Revenue), Delta = ErpData.Pct(ytd.Revenue / prior.Revenue - 1), Trend = Trend.Up, DeltaLabel = "vs 2025", Icon = ErpIcons.Coin, Sparkline = closed.Select(m => m.Revenue).ToArray() },
                new BzStatCard { Label = "Gross margin", Value = ErpData.Pct(margin), Delta = ((margin - priorMargin) * 100).ToString("+0.0;-0.0", Inv) + "pt", Trend = margin >= priorMargin ? Trend.Up : Trend.Down, DeltaLabel = "vs 2025", Icon = ErpIcons.Percent, Sparkline = closed.Select(m => m.GrossProfit / m.Revenue).ToArray() },
                new BzStatCard { Label = "EBITDA", Value = ErpData.Short(ytd.Ebitda), Delta = ErpData.Pct(ytd.Ebitda / budget.Ebitda - 1), Trend = ytd.Ebitda >= budget.Ebitda ? Trend.Up : Trend.Down, DeltaLabel = "vs budget", Icon = ErpIcons.Trending, Sparkline = closed.Select(m => m.Ebitda).ToArray() },
                new BzStatCard { Label = "Cash in bank", Value = ErpData.Short(cash[^1]), Delta = ErpData.Pct(cash[^1] / cash[0] - 1), Trend = cash[^1] >= cash[0] ? Trend.Up : Trend.Down, DeltaLabel = "since 1 January", Icon = ErpIcons.Cash, Sparkline = Enumerable.Range(0, 24).Select(k => cash[Math.Min(cash.Length - 1, k * cash.Length / 24)]).ToArray() },
                new BzStatCard { Label = "Days sales outstanding", Value = ErpData.Dso.ToString("0", Inv) + " days", Delta = "3 days", Trend = Trend.Up, UpIsGood = false, DeltaLabel = "vs October", Icon = ErpIcons.Clock },
                new BzStatCard { Label = "Overdue receivables", Value = ErpData.Short(overdue), Delta = overdueCount.ToString(Inv) + " invoices", Trend = Trend.Up, UpIsGood = false, DeltaLabel = "past due today", Icon = ErpIcons.Alert }),
            Div(Class("grid gap-4 lg:grid-cols-3"),
                Panel("erp-revenue-chart", "Revenue and costs by month", "NOK, January to November 2026",
                    new BzChart<ErpPoint>
                    {
                        Data = closed.Select(m => new ErpPoint(ErpData.MonthNames[m.Month], m.Revenue, m.CostOfSales + m.Opex, m.Ebitda)).ToArray(),
                        Label = m => m.Label,
                        AriaLabel = "Revenue, total costs and EBITDA by month",
                        Width = 480,
                        Height = 225,
                        Series =
                        [
                            new BzChartBarSeries<ErpPoint> { Name = "Revenue", Value = m => m.A },
                            new BzChartBarSeries<ErpPoint> { Name = "Costs", Value = m => m.B },
                            new BzChartLineSeries<ErpPoint> { Name = "EBITDA", Value = m => m.C, Curved = true },
                        ],
                        ValueFormatter = ErpData.Short,
                        Grid = new BzChartGrid(),
                        XAxis = new BzChartXAxis(),
                        YAxis = new BzChartYAxis { Formatter = v => ErpData.Millions(v) + "M" },
                        Tooltip = new BzChartTooltip(),
                        Legend = new BzChartLegend(),
                    }.Render(),
                    "Bars are revenue and total costs (cost of sales plus operating expenses); the line is EBITDA. June carries the holiday-pay " +
                    "accrual and July the summer slowdown, which is why EBITDA dips in both. Hover or tap a month for the exact figures.",
                    "lg:col-span-2"),
                Panel("erp-cost-mix", "Where the money goes", "Costs year to date",
                    Div(Class("mx-auto w-full max-w-72"),
                        new BzPieChart<ErpPoint>
                        {
                            Data = mix,
                            Label = x => x.Label,
                            Value = x => x.A,
                            InnerRadius = 0.6,
                            ValueFormatter = ErpData.Short,
                            AriaLabel = "Costs by kind, year to date",
                            CenterContent = new Slot(() => new Content[]
                            {
                                Span(Class("text-lg font-semibold tabular-nums"), ErpData.Short(mix.Sum(m => m.A))),
                                Span(Class("text-xs text-muted-foreground"), "Total costs"),
                            }),
                            Tooltip = new BzChartTooltip(),
                            Legend = new BzChartLegend(),
                        }),
                    "Cost of sales is about three fifths of everything Northwind spends: it moves with revenue. Payroll is the largest cost it controls directly.")),
            Div(Class("grid gap-4 lg:grid-cols-2"),
                Panel("erp-close", "Month-end close: November", "6 of 9 tasks done · due 10 December", CloseChecklist(),
                    "The close runs in this order every month. Tasks turn green as their owners finish them; the controller signs off last, " +
                    "after the reports have been reviewed against budget."),
                Panel("erp-recent", "Latest invoices", "The ten most recent, newest first", RecentInvoices(),
                    "Open the Invoices page to filter by status or customer, or select a row to see its lines.")));
    }

    private static Node CloseChecklist()
    {
        (string Task, string Owner, StatusTone Tone, Icon? Icon, string Time)[] steps =
        [
            ("Bank reconciliation", "Ingrid Solberg", StatusTone.Success, BzGlyphs.Check, "2 Dec"),
            ("Accounts receivable cut-off", "Jonas Berg", StatusTone.Success, BzGlyphs.Check, "3 Dec"),
            ("Supplier invoices and accruals", "Jonas Berg", StatusTone.Success, BzGlyphs.Check, "4 Dec"),
            ("Payroll and holiday pay", "Maja Lie", StatusTone.Success, BzGlyphs.Check, "4 Dec"),
            ("Inventory count and valuation", "Erik Dahl", StatusTone.Success, BzGlyphs.Check, "5 Dec"),
            ("Depreciation run", "Ingrid Solberg", StatusTone.Success, BzGlyphs.Check, "8 Dec"),
            ("VAT reconciliation", "Maja Lie", StatusTone.Primary, null, "In progress"),
            ("Management reports", "Ingrid Solberg", StatusTone.Neutral, null, "Due 10 Dec"),
            ("Controller sign-off", "Kari Nilsen", StatusTone.Neutral, null, "Due 10 Dec"),
        ];
        return Div(Class("flex flex-col gap-4"),
            new BzProgress { Value = 6, Max = 9, AriaLabel = "Close progress" }.Render(),
            new BzTimeline
            {
                ChildContent = new Slot(() => steps.Select(s => (Content)new BzTimelineItem
                {
                    Tone = s.Tone,
                    Icon = s.Icon,
                    Title = new Slot(() => s.Task),
                    Time = s.Time,
                    ChildContent = new Slot(() => s.Owner),
                }).ToArray()),
            }.Render());
    }

    private static Node RecentInvoices()
    {
        var recent = ErpData.Invoices.Where(i => i.Status != "Draft").TakeLast(10).Reverse().ToArray();
        return Ul(Class("m-0 flex list-none flex-col divide-y divide-border/60 p-0"),
            Spread(recent.Select(i => (Content)Li(
                Link(ErpExample.P("invoices/" + i.Number), Class("flex min-h-11 items-center gap-3 py-2 text-sm hover:bg-muted/40"),
                    Span(Class("w-24 shrink-0 font-mono text-xs text-muted-foreground"), i.Number),
                    Span(Class("min-w-0 flex-1 truncate"), i.CustomerParty.Name),
                    Span(Class("hidden sm:inline-flex"), Status(i.Status)),
                    Span(Class("w-24 text-end tabular-nums"), ErpData.Short(i.Amount))))).ToArray()));
    }

    // ---- general ledger -------------------------------------------------------------------------------

    public static Node Ledger()
    {
        var source = new LedgerSource();
        var model = new GridModel<LedgerRow>(source, source.Columns(sparkline: true));
        model.Density.Value = GridDensity.Compact;
        var panel = new BzGridChartPanel<LedgerRow> { Model = model, Open = new Signal<bool>(false), ChartHeight = "16rem" };
        panel.Spec.Kind.Value = GridChartKind.Bar;
        panel.Spec.XColumn.Value = "class";
        panel.Spec.YColumns.Value = ["amount"];
        var progress = new Signal<double>(0);
        var status = new Signal<string>("Posting the year's journal...");
        var grouped = new Signal<bool>(false);
        var scope = new Signal<string>("all");

        async Task Load()
        {
            var ledger = await ErpLedger.BuildAsync(LedgerRows, p => progress.Value = p * 100);
            source.Reset(ledger);
            _ = model.RowCount;
            status.Value = string.Create(Inv, $"{LedgerRows:N0} postings, made in your browser in {ledger.Milliseconds:0} ms.");
            if (!panel.Open.Peek() && BrowserReadings.MatchMedia?.Invoke("(min-width: 64rem)") == true)
            {
                panel.Open.Value = true;
            }
        }

        _ = Load();

        void Scope(string value)
        {
            scope.Value = value;
            model.SetFilter("class", value switch
            {
                "revenue" => new GridFilter("class", GridFilterOp.Equals, "Revenue"),
                "costs" => new GridFilter("class", GridFilterOp.In, new[] { "Cost of sales", "Payroll", "Operating expenses" }),
                "balance" => new GridFilter("class", GridFilterOp.In, new[] { "Assets", "Liabilities", "Equity" }),
                _ => null,
            });
        }

        return Div(Class("contents"),
            Header("General ledger",
                "The journal: every posting Northwind made in 2026, one row each, with the account, the counterparty and the department " +
                "that owns it. Sort any column, open a column's menu to filter it, group by account to see balances, or press Export to " +
                "download what is in view as CSV. The chart button opens a chart of the rows in view beside the grid.",
                actions: new Slot(() => new BzSegmentedControl
                {
                    Value = scope,
                    OnValueChange = Scope,
                    Small = true,
                    Label = "Accounts",
                    Attributes = [Class("pointer-coarse:[&_[role=radio]]:h-11")],
                    Options = [new("all", "All"), new("revenue", "Revenue"), new("costs", "Costs"), new("balance", "Balance")],
                })),
            Div(Class("flex flex-wrap items-center gap-2"),
                Chip("erp-ledger-group", "Group by account", () => grouped.Value, () =>
                {
                    grouped.Value = !grouped.Value;
                    model.GroupBy.Value = grouped.Value ? ["account"] : [];
                }),
                Span(Class("ms-auto text-xs text-muted-foreground tabular-nums"), Attr("aria-live", "polite"), Id("erp-ledger-status"), Text(() => status.Value))),
            When(() => progress.Value < 100,
                () => new BzProgress { Value = new(() => (double?)progress.Value), AriaLabel = "Making the journal" }.Render()),
            Div(Id("erp-ledger-grid"), Class("h-[40rem] min-w-0 md:h-[36rem]"),
                new BzDataGrid<LedgerRow>
                {
                    Model = model,
                    AriaLabel = "General ledger",
                    ToolbarExtra = GridCharts.ChartButton(panel),
                    SidePanel = new Slot(() => panel),
                }.Render()),
            Caption("Debit and credit follow the account: revenue, liabilities and equity are credited, everything else debited, and a " +
                "reversal flips the side. The sparkline is the account's total by month, so rows of the same account share it. Amounts are " +
                "in Norwegian kroner and include no VAT."));
    }

    // ---- profit and loss ------------------------------------------------------------------------------

    private sealed record PnlLine(string Label, Func<PnlMonth, double> Value, bool Cost, string Kind = "line");

    private static readonly PnlLine[] Lines =
    [
        new("Revenue", m => m.Revenue, false),
        new("Cost of sales", m => m.CostOfSales, true),
        new("Gross profit", m => m.GrossProfit, false, "subtotal"),
        new("Payroll", m => m.Payroll, true),
        new("Rent and facilities", m => m.Rent, true),
        new("Marketing", m => m.Marketing, true),
        new("IT and software", m => m.It, true),
        new("Travel", m => m.Travel, true),
        new("Other operating expenses", m => m.OtherOpex, true),
        new("EBITDA", m => m.Ebitda, false, "subtotal"),
        new("Depreciation", m => m.Depreciation, true),
        new("Operating profit (EBIT)", m => m.Ebit, false, "subtotal"),
        new("Net financial items", m => m.NetFinancial, false),
        new("Profit before tax", m => m.PreTax, false, "subtotal"),
        new("Income tax (22%)", m => m.Tax, true),
        new("Net income", m => m.NetIncome, false, "total"),
    ];

    public static Node Pnl()
    {
        var a = ErpData.Actual;
        var b = ErpData.Budget;
        PnlMonth Q(PnlMonth[] x, int q, int last = 11) => PnlMonth.Sum(x.Skip(q * 3).Take(Math.Min(3, last - q * 3 + 1)));
        var tab = new Signal<string?>("month");
        return Div(Class("contents"),
            Header("Profit and loss",
                "The income statement in millions of kroner, from revenue down to net income. Choose a view: the last three closed months, " +
                "the quarters of 2026 (the fourth to date), or the year to date against 2025. The last columns compare the latest period " +
                "with its budget; a green badge helps the result and a red one hurts it, so a cost under budget is green.",
                actions: new Slot(() => ErpAssistant.PromptButton("erp-ask-variance", "Explain this variance", ErpAi.VariancePnl))),
            new BzTabs
            {
                Value = tab,
                Attributes = [Id("erp-pnl-tabs")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzTabsList
                    {
                        AriaLabel = "Period",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTabsTrigger { Value = "month", ChildContent = new Slot(() => "Month") },
                            new BzTabsTrigger { Value = "quarter", ChildContent = new Slot(() => "Quarter") },
                            new BzTabsTrigger { Value = "ytd", ChildContent = new Slot(() => "Year to date") },
                        }),
                    },
                    new BzTabsContent { Value = "month", ChildContent = new Slot(() => PnlTable("erp-pnl-month",
                        [("Sep", a[8]), ("Oct", a[9]), ("Nov", a[10])], ("Nov budget", b[10]))) },
                    new BzTabsContent { Value = "quarter", ChildContent = new Slot(() => PnlTable("erp-pnl-quarter",
                        [("Q1", Q(a, 0)), ("Q2", Q(a, 1)), ("Q3", Q(a, 2)), ("Q4 to date", Q(a, 3, ErpData.LastClosed))], ("Q4 budget", Q(b, 3, ErpData.LastClosed)))) },
                    new BzTabsContent { Value = "ytd", ChildContent = new Slot(() => PnlTable("erp-pnl-ytd",
                        [("2025", ErpData.Ytd(ErpData.PriorYear)), ("2026", ErpData.Ytd(a))], ("Budget", ErpData.Ytd(b)))) },
                }),
            }.Render(),
            Caption("Subtotals are in bold and net income is highlighted. Tax is 22% of a positive result before tax. Variance is the latest " +
                "period against its budget, as a share of the budget; under one percent either way it is grey. On a phone, swipe the table sideways for the budget columns."),
            Panel("erp-pnl-margins", "Margins by month", "Gross and EBITDA margin, 2026",
                new BzChart<ErpPoint>
                {
                    Data = ErpData.Closed(a).Select(m => new ErpPoint(ErpData.MonthNames[m.Month], m.GrossProfit / m.Revenue * 100, m.Ebitda / m.Revenue * 100)).ToArray(),
                    Label = m => m.Label,
                    AriaLabel = "Gross margin and EBITDA margin by month",
                    Width = 480,
                    Height = 195,
                    Series =
                    [
                        new BzChartLineSeries<ErpPoint> { Name = "Gross margin", Value = m => m.A, Curved = true },
                        new BzChartLineSeries<ErpPoint> { Name = "EBITDA margin", Value = m => m.B, Curved = true },
                    ],
                    ValueFormatter = v => v.ToString("0.0", Inv) + "%",
                    Grid = new BzChartGrid(),
                    XAxis = new BzChartXAxis(),
                    YAxis = new BzChartYAxis { Formatter = v => v.ToString("0", Inv) + "%" },
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend(),
                }.Render(),
                "Gross margin holds between 40 and 43 percent all year: prices follow purchase costs. EBITDA margin swings with payroll, " +
                "which is level in kroner while revenue is seasonal."));
    }

    private static Node PnlTable(string id, (string Label, PnlMonth Value)[] periods, (string Label, PnlMonth Value) budget)
    {
        var last = periods[^1].Value;
        Content[] heads = [Head("NOK million", "min-w-36 sm:min-w-44"), .. periods.Select(p => Head(p.Label, "text-end")), Head(budget.Label, "text-end"), Head("Variance", "text-end")];
        var rows = Lines.Select(l =>
        {
            var actual = l.Value(last);
            var plan = l.Value(budget.Value);
            var fraction = plan == 0 ? 0 : (actual - plan) / Math.Abs(plan);
            var good = l.Cost ? actual <= plan : actual >= plan;
            var strong = l.Kind is "subtotal" or "total" ? " font-semibold" : "";
            Content[] cells =
            [
                Cell(Span(Class(l.Kind == "line" ? "ps-3" : ""), l.Label), "whitespace-nowrap" + strong),
                .. periods.Select(p => Num(ErpData.Millions(l.Value(p.Value)), strong.Trim())),
                Num(ErpData.Millions(plan), "text-muted-foreground"),
                Cell(Variance(fraction, good), "text-end"),
            ];
            return Row(cells, l.Kind switch { "total" => "bg-primary/5 font-semibold", "subtotal" => "bg-muted/40", _ => null });
        });
        return Table("Profit and loss", heads, rows, id);
    }

    // ---- balance sheet --------------------------------------------------------------------------------

    private sealed record BsLine(string Label, double Now, double Then, string Kind = "line");

    private static (BsLine[] Lines, Dictionary<string, double> Now, Dictionary<string, double> Then)? _bs;

    private static (BsLine[] Lines, Dictionary<string, double> Now, Dictionary<string, double> Then) BalanceSheet()
    {
        if (_bs is { } cached)
        {
            return cached;
        }

        var result = ErpData.Ytd(ErpData.Actual).NetIncome;
        var prior = PnlMonth.Sum(ErpData.PriorYear).NetIncome;
        var now = new Dictionary<string, double>
        {
            ["Machinery and plant"] = 4_210_000, ["Fixtures and fittings"] = 1_120_000, ["Office equipment"] = 640_000,
            ["Inventory"] = 21_380_000, ["Accounts receivable"] = ErpData.OpenReceivables, ["Other receivables"] = 1_310_000,
            ["Prepaid expenses"] = 920_000, ["Cash and bank"] = ErpData.CashToday,
            ["Share capital"] = 5_000_000, ["Retained earnings"] = 14_600_000, ["Result for the year"] = result,
            ["Long-term bank loan"] = 12_000_000, ["Accounts payable"] = 14_240_000, ["VAT and taxes due"] = 5_830_000, ["Holiday pay due"] = 3_910_000,
        };
        var then = new Dictionary<string, double>
        {
            ["Machinery and plant"] = 4_830_000, ["Fixtures and fittings"] = 1_310_000, ["Office equipment"] = 520_000,
            ["Inventory"] = 18_940_000, ["Accounts receivable"] = 17_650_000, ["Other receivables"] = 1_080_000,
            ["Prepaid expenses"] = 810_000, ["Cash and bank"] = ErpData.Cash.Balance[0] - ErpData.Cash.In[0] + ErpData.Cash.Out[0],
            ["Share capital"] = 5_000_000, ["Retained earnings"] = 14_600_000 - prior + 4_000_000, ["Result for the year"] = prior,
            ["Long-term bank loan"] = 13_500_000, ["Accounts payable"] = 12_610_000, ["VAT and taxes due"] = 4_920_000, ["Holiday pay due"] = 3_430_000,
        };
        foreach (var d in new[] { now, then })
        {
            // What is left balances the sheet: accrued expenses, or a receivable when it would be negative.
            var assets = d["Machinery and plant"] + d["Fixtures and fittings"] + d["Office equipment"] + d["Inventory"] + d["Accounts receivable"] + d["Other receivables"] + d["Prepaid expenses"] + d["Cash and bank"];
            var claims = d["Share capital"] + d["Retained earnings"] + d["Result for the year"] + d["Long-term bank loan"] + d["Accounts payable"] + d["VAT and taxes due"] + d["Holiday pay due"];
            var plug = assets - claims;
            if (plug < 800_000)
            {
                d["Other receivables"] += 800_000 - plug;
                plug = 800_000;
            }

            d["Accrued expenses"] = plug;
        }

        BsLine L(string k) => new(k, now[k], then[k]);
        BsLine S(string label, string kind, params string[] keys) => new(label, keys.Sum(k => now[k]), keys.Sum(k => then[k]), kind);
        string[] fixedAssets = ["Machinery and plant", "Fixtures and fittings", "Office equipment"];
        string[] currentAssets = ["Inventory", "Accounts receivable", "Other receivables", "Prepaid expenses", "Cash and bank"];
        string[] equity = ["Share capital", "Retained earnings", "Result for the year"];
        string[] longTerm = ["Long-term bank loan"];
        string[] current = ["Accounts payable", "VAT and taxes due", "Holiday pay due", "Accrued expenses"];
        BsLine[] lines =
        [
            new("Assets", 0, 0, "section"),
            .. fixedAssets.Select(L), S("Non-current assets", "subtotal", fixedAssets),
            .. currentAssets.Select(L), S("Current assets", "subtotal", currentAssets),
            S("Total assets", "total", [.. fixedAssets, .. currentAssets]),
            new("Equity and liabilities", 0, 0, "section"),
            .. equity.Select(L), S("Equity", "subtotal", equity),
            .. longTerm.Select(L), .. current.Select(L), S("Current liabilities", "subtotal", current),
            S("Total equity and liabilities", "total", [.. equity, .. longTerm, .. current]),
        ];
        var built = (lines, now, then);
        _bs = built;
        return built;
    }

    public static Node Balance()
    {
        var (lines, now, _) = BalanceSheet();
        double Sum(params string[] keys) => keys.Sum(k => now[k]);
        var currentAssets = Sum("Inventory", "Accounts receivable", "Other receivables", "Prepaid expenses", "Cash and bank");
        var currentLiabilities = Sum("Accounts payable", "VAT and taxes due", "Holiday pay due", "Accrued expenses");
        var equity = Sum("Share capital", "Retained earnings", "Result for the year");
        var total = currentAssets + Sum("Machinery and plant", "Fixtures and fittings", "Office equipment");
        var ytd = ErpData.Ytd(ErpData.Actual);
        var days = ErpData.Today - 8;
        Content[] heads = [Head("NOK million", "min-w-48"), Head("30 Nov 2026", "text-end"), Head("31 Dec 2025", "text-end"), Head("Change", "text-end")];
        var rows = lines.Select(l => l.Kind == "section"
            ? Row([Cell(l.Label, "pt-4 text-xs font-semibold uppercase tracking-wide text-muted-foreground"), Cell(""), Cell(""), Cell("")])
            : Row(
                [
                    Cell(Span(Class(l.Kind == "line" ? "ps-3" : ""), l.Label), "whitespace-nowrap"),
                    Num(ErpData.Millions(l.Now)),
                    Num(ErpData.Millions(l.Then), "text-muted-foreground"),
                    Num((l.Now - l.Then >= 0 ? "+" : "") + ErpData.Millions(l.Now - l.Then), l.Now >= l.Then ? "text-foreground" : "text-muted-foreground"),
                ],
                l.Kind switch { "total" => "bg-primary/5 font-semibold", "subtotal" => "bg-muted/40 font-semibold", _ => null }));

        return Div(Class("contents"),
            Header("Balance sheet",
                "What Northwind owns and owes at the end of November, against the last year-end. Assets on top, then how they are " +
                "financed: equity first, then the bank loan and what is due within a year. The two totals always match. The ratios " +
                "beside the table are the ones the bank's loan covenant and the board pack look at."),
            Div(Class("grid gap-4 lg:grid-cols-3"),
                Div(Class("flex min-w-0 flex-col gap-2 lg:col-span-2"),
                    Table("Balance sheet", heads, rows, "erp-balance"),
                    Caption("Result for the year is the profit to 30 November; it moves to retained earnings when the year is closed. Accrued " +
                        "expenses include costs received but not yet invoiced.")),
                Panel("erp-ratios", "Key ratios", "At 30 November 2026",
                    new BzDescriptionList
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            Ratio("Current ratio", (currentAssets / currentLiabilities).ToString("0.00", Inv), "Current assets over current liabilities. The covenant floor is 1.20."),
                            Ratio("Quick ratio", ((currentAssets - now["Inventory"]) / currentLiabilities).ToString("0.00", Inv), "As above, without inventory."),
                            Ratio("Equity ratio", ErpData.Pct(equity / total), "Equity as a share of total assets."),
                            Ratio("Debt to equity", (now["Long-term bank loan"] / equity).ToString("0.00", Inv), "Interest-bearing debt over equity."),
                            Ratio("Working capital", ErpData.Short(currentAssets - currentLiabilities), "Current assets less current liabilities."),
                            Ratio("Inventory days", (now["Inventory"] / (ytd.CostOfSales / days)).ToString("0", Inv) + " days", "How long stock lasts at this year's pace."),
                            Ratio("Return on equity", ErpData.Pct(ytd.NetIncome / days * 365 / equity), "Net income, annualised, over equity."),
                        }),
                    }.Render(),
                    "Ratios are computed from the figures in the table on the left; change a figure and they follow.")));
    }

    private static Content Ratio(string term, string value, string note) => new BzDescriptionItem
    {
        Term = term,
        ChildContent = new Slot(() => Div(Class("flex flex-col items-end gap-0.5 text-end"),
            Span(Class("font-semibold tabular-nums"), value),
            Span(Class("text-xs text-muted-foreground"), note))),
    };

    // ---- cash flow ------------------------------------------------------------------------------------

    public static Node Cashflow()
    {
        var (balance, ins, outs) = ErpData.Cash;
        var plot = new PlotModel
        {
            X = new PlotAxis { Kind = PlotAxisKind.Time },
            Y = new PlotAxis { Label = "NOK", Format = v => ErpData.Nok(v) },
        };
        var series = plot.Add(new PlotSeries("Bank balance", PlotKind.Area) { Baseline = 0 });
        var floor = plot.Add(new PlotSeries("Covenant floor", PlotKind.Line));
        var x = new double[balance.Length];
        for (var d = 0; d < x.Length; d++)
        {
            x[d] = new DateTimeOffset(ErpData.Jan1.AddDays(d)).ToUnixTimeMilliseconds();
        }

        series.SetData(x, balance);
        floor.SetData([x[0], x[^1]], [10_000_000, 10_000_000]);
        var months = Enumerable.Range(0, ErpData.LastClosed + 2).Select(m =>
        {
            double i = 0, o = 0;
            for (var d = 0; d < balance.Length; d++)
            {
                if (ErpLedger.MonthOf(d) == m)
                {
                    i += ins[d];
                    o += outs[d];
                }
            }

            return new ErpPoint(ErpData.MonthNames[m], i, o);
        }).ToArray();
        var forecast = ErpData.Forecast();
        Content[] heads = [Head("Week", "min-w-36"), Head("Opening", "text-end"), Head("Receipts", "text-end"), Head("Payroll", "text-end"), Head("Suppliers", "text-end"), Head("VAT and taxes", "text-end"), Head("Other", "text-end"), Head("Closing", "text-end")];
        var rows = forecast.Select(w => Row(
        [
            Cell(w.Label, "whitespace-nowrap"),
            Num(ErpData.Millions(w.Opening), "text-muted-foreground"),
            Num(ErpData.Millions(w.Receipts), "text-success"),
            Num(w.Payroll == 0 ? "-" : ErpData.Millions(-w.Payroll)),
            Num(ErpData.Millions(-w.Suppliers)),
            Num(w.Taxes == 0 ? "-" : ErpData.Millions(-w.Taxes)),
            Num(ErpData.Millions(-w.Other)),
            Num(ErpData.Millions(w.Closing), w.Closing < 10_000_000 ? "font-semibold text-destructive" : "font-semibold"),
        ]));

        return Div(Class("contents"),
            Header("Cash flow",
                "The operating account day by day since 1 January, money in and out by month, and the treasurer's 13-week forecast. " +
                "Payroll leaves on the 12th, rent and software on the 1st, and VAT every other month on the 10th, which is what gives the " +
                "balance its saw-tooth. The bank's covenant asks for at least NOK 10 million at every month-end.",
                actions: new Slot(() => ErpAssistant.PromptButton("erp-ask-forecast", "Forecast cash, 13 weeks", ErpAi.Forecast))),
            Panel("erp-cash-plot", "Bank balance by day", "DNB operating account, 1 January to today",
                Div(Class("h-72 sm:h-80"), new BzPlot { Model = plot, AriaLabel = "Bank balance by day" }.Render()),
                "Drag to pan and pinch or scroll to zoom; double-click to see the whole year again. The flat line is the covenant floor. " +
                "The balance is drawn on the GPU by BzPlot, which handles millions of points just as well as these three hundred."),
            Div(Class("grid gap-4 lg:grid-cols-5"),
                Panel("erp-cash-bars", "In and out by month", "Receipts and payments, NOK",
                    new BzChart<ErpPoint>
                    {
                        Data = months,
                        Label = m => m.Label,
                        AriaLabel = "Receipts and payments by month",
                        Width = 480,
                        Height = 225,
                        Series =
                        [
                            new BzChartBarSeries<ErpPoint> { Name = "In", Value = m => m.A, Color = "var(--chart-2)" },
                            new BzChartBarSeries<ErpPoint> { Name = "Out", Value = m => m.B, Color = "var(--chart-5)" },
                        ],
                        ValueFormatter = ErpData.Short,
                        Grid = new BzChartGrid(),
                        XAxis = new BzChartXAxis(),
                        YAxis = new BzChartYAxis { Formatter = v => ErpData.Millions(v) + "M" },
                        Tooltip = new BzChartTooltip(),
                        Legend = new BzChartLegend(),
                    }.Render(),
                    "Even months are heavier on the way out: that is when VAT is paid. December is the month so far.",
                    "lg:col-span-2"),
                Div(Class("flex min-w-0 flex-col gap-2 lg:col-span-3"),
                    Intro("13-week forecast", "From next Monday, in NOK million. Receipts follow the order book and the open invoices' due dates; payments follow the supplier ledger and the tax calendar."),
                    Table("13-week cash forecast", heads, rows, "erp-forecast"),
                    Caption("A closing balance under the covenant floor would show in red. On a narrow screen the table scrolls sideways."))));
    }
}
