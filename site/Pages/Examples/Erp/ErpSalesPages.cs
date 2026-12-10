using System.Globalization;
using BlaizioNw;
using BlaizioNw.Grid;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>The ERP example's invoices, budget, settings and More pages.</summary>
internal static class ErpSalesPages
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---- invoices -------------------------------------------------------------------------------------

    /// <summary>/invoices/*: the list, and one invoice under it.</summary>
    public static Node Invoices() => Div(Class("contents"),
        Routes(
            () => P(Class("m-0 text-sm text-muted-foreground"), "No such invoice page."),
            Route("/", _ => InvoiceList()),
            Route("/{id}", p => ErpData.Invoices.FirstOrDefault(i => i.Number == p.Get("id")) is { } invoice
                ? InvoiceDetail(invoice)
                : NoInvoice(p.Get("id") ?? ""))));

    private static readonly string[] Statuses = ["Draft", "Open", "Overdue", "Paid", "Credited"];

    private static Node InvoiceList()
    {
        var invoices = ErpData.Invoices;
        var search = new Signal<string>("");
        var filters = new Signal<IReadOnlyList<AppliedFilter>>([new AppliedFilter("status", "Overdue")]);

        List<ErpInvoice> Visible()
        {
            var f = filters.Value;
            bool Pass(string field, string value) => !f.Any(x => x.Field == field) || f.Any(x => x.Field == field && x.Value == value);
            var q = search.Value.Trim();
            var o = new List<ErpInvoice>();
            for (var k = invoices.Length - 1; k >= 0; k--)
            {
                var i = invoices[k];
                var c = i.CustomerParty;
                if (Pass("status", i.Status) && Pass("region", ErpData.Regions[c.Region]) && Pass("segment", c.Segment)
                    && (q.Length == 0 || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || i.Number.Contains(q, StringComparison.OrdinalIgnoreCase)))
                {
                    o.Add(i);
                }
            }

            return o;
        }

        var aging = ErpData.AgingBuckets.Select((b, k) =>
        {
            var open = invoices.Where(i => i.Status is "Open" or "Overdue" && ErpData.AgingBucket(i) == k).ToArray();
            return new ErpPoint(b, open.Sum(i => i.Amount), open.Length);
        }).ToArray();
        var paid = invoices.Where(i => i.Status == "Paid").ToArray();

        return Div(Class("contents"),
            Header("Invoices",
                "All " + ErpData.Int(invoices.Length) + " customer invoices of 2026, newest first. The list opens on the overdue ones, the " +
                "invoices that need a reminder; remove that filter to see everything, or add filters for region and customer segment. " +
                "Open an invoice for its lines, VAT and history. The chart shows what is still unpaid, by how late it is.",
                actions: new Slot(() => new BzButton
                {
                    Size = ButtonSize.Sm,
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, Span("New invoice") }),
                })),
            Div(Class("grid gap-4 sm:grid-cols-2 xl:grid-cols-4"),
                new BzStatCard { Label = "Open, not yet due", Value = ErpData.Short(aging[0].A), DeltaLabel = ErpData.Int(aging[0].B) + " invoices" },
                new BzStatCard { Label = "Overdue", Value = ErpData.Short(aging.Skip(1).Sum(a => a.A)), DeltaLabel = ErpData.Int(aging.Skip(1).Sum(a => a.B)) + " invoices", Icon = ErpIcons.Alert },
                new BzStatCard { Label = "Paid this year", Value = ErpData.Short(paid.Sum(i => i.Amount)), DeltaLabel = ErpData.Int(paid.Length) + " invoices" },
                new BzStatCard { Label = "Days sales outstanding", Value = ErpData.Dso.ToString("0", Inv) + " days", DeltaLabel = "last 90 days" }),
            Div(Class("grid gap-4 xl:grid-cols-3"),
                Div(Class("flex min-w-0 flex-col gap-3 xl:col-span-2"),
                    new BzFilterBar
                    {
                        Filters = filters,
                        Search = search,
                        SearchPlaceholder = "Search customer or number",
                        Attributes = [Id("erp-invoice-filters")],
                        Fields =
                        [
                            new("status", "Status", Statuses),
                            new("region", "Region", ErpData.Regions),
                            new("segment", "Segment", ["Retail", "Wholesale", "Hospitality", "Public sector", "Industry"]),
                        ],
                    },
                    Div(Id("erp-invoices"), Class("min-w-0"),
                        new BzDataTable<ErpInvoice>
                        {
                            Items = new(() => Visible()),
                            PageSize = 12,
                            RowKey = i => i.Index,
                            ContainerAriaLabel = "Invoices",
                            DefaultSort = null,
                            OnRowClick = i => BzNav.Go(ErpExample.P("invoices/" + i.Number)),
                            EmptyContent = new Slot(() => "No invoices match these filters."),
                            Columns =
                            [
                                new DataTableColumn<ErpInvoice> { Title = "Number", Cell = new Slot<ErpInvoice>(i => Link(ErpExample.P("invoices/" + i.Number), Class("font-mono text-xs font-medium text-primary underline-offset-4 hover:underline"), i.Number)), SortBy = i => i.Index },
                                new DataTableColumn<ErpInvoice> { Title = "Customer", Cell = new Slot<ErpInvoice>(i => Span(Class("block max-w-48 truncate"), i.CustomerParty.Name)), SortBy = i => i.CustomerParty.Name },
                                new DataTableColumn<ErpInvoice> { Title = "Status", Cell = new Slot<ErpInvoice>(i => Status(i.Status)), SortBy = i => i.Status },
                                new DataTableColumn<ErpInvoice> { Title = "Due", Cell = new Slot<ErpInvoice>(i => Span(Class("whitespace-nowrap tabular-nums"), ErpData.Day(i.Due))), SortBy = i => i.Due },
                                new DataTableColumn<ErpInvoice> { Title = "Days late", Cell = new Slot<ErpInvoice>(i => i.DaysOverdue > 0 ? Span(Class("tabular-nums text-destructive"), i.DaysOverdue.ToString(Inv)) : Span(Class("text-muted-foreground"), "-")), SortBy = i => i.DaysOverdue, Align = "end" },
                                new DataTableColumn<ErpInvoice> { Title = "Amount", Cell = new Slot<ErpInvoice>(i => Span(Class("whitespace-nowrap tabular-nums"), ErpData.Nok(i.Amount))), SortBy = i => i.Amount, Align = "end" },
                            ],
                        }.Render()),
                    Caption("Amounts include VAT. Click a column title to sort; click a row or its number to open the invoice.")),
                Panel("erp-aging", "Receivables by age", "Unpaid invoices, NOK",
                    new BzChart<ErpPoint>
                    {
                        Data = aging,
                        Label = a => a.Label,
                        AriaLabel = "Unpaid invoices by days past due",
                        Width = 480,
                        Height = 210,
                        Series = [new BzChartBarSeries<ErpPoint> { Name = "Unpaid", Value = a => a.A }],
                        ValueFormatter = ErpData.Short,
                        Grid = new BzChartGrid(),
                        XAxis = new BzChartXAxis(),
                        YAxis = new BzChartYAxis { Formatter = v => ErpData.Millions(v) + "M" },
                        Tooltip = new BzChartTooltip(),
                    }.Render(),
                    "Most of what is unpaid is not yet due. Anything past 60 days goes to the reminder run, and past 90 days to the collection agency " +
                    "after a phone call from sales.")));
    }

    private static Node InvoiceDetail(ErpInvoice i)
    {
        var c = i.CustomerParty;
        var lines = ErpData.LinesOf(i.Index);
        var net = lines.Sum(l => l.Net);
        var vat = lines.Sum(l => l.Net * l.VatRate);
        var rows = lines.Select(l => Row(
        [
            Cell(l.Item),
            Num(l.Quantity.ToString("N0", Inv)),
            Num(l.Price.ToString("N2", Inv)),
            Num(ErpData.Pct(l.VatRate, "0")),
            Num(l.Net.ToString("N2", Inv)),
        ])).Concat(
        [
            Row([Cell("Net", "font-medium"), Cell(""), Cell(""), Cell(""), Num(net.ToString("N2", Inv), "font-medium")], "bg-muted/40"),
            Row([Cell("VAT"), Cell(""), Cell(""), Cell(""), Num(vat.ToString("N2", Inv))]),
            Row([Cell("Total, NOK", "font-semibold"), Cell(""), Cell(""), Cell(""), Num((net + vat).ToString("N2", Inv), "font-semibold")], "bg-primary/5"),
        ]);
        (string Title, string Time, StatusTone Tone)[] history =
        [
            ("Created by Jonas Berg", ErpData.Day(i.Issued), StatusTone.Neutral),
            ("Sent by EHF e-invoice", ErpData.Day(i.Issued), StatusTone.Info),
            .. i.Status == "Overdue" ? [("Reminder sent", ErpData.Day(Math.Min(ErpData.Today, i.Due + 14)), StatusTone.Warning)] : Array.Empty<(string, string, StatusTone)>(),
            .. i.Status == "Paid" ? [("Paid in full", ErpData.Day(Math.Min(ErpData.Today, i.Due - 3)), StatusTone.Success)] : Array.Empty<(string, string, StatusTone)>(),
            .. i.Status == "Credited" ? [("Credited in full", ErpData.Day(Math.Min(ErpData.Today, i.Issued + 5)), StatusTone.Warning)] : Array.Empty<(string, string, StatusTone)>(),
        ];

        return Div(Id("erp-invoice"), Class("contents"),
            Link(ErpExample.P("invoices"), Class("inline-flex min-h-11 items-center gap-1 self-start text-sm text-muted-foreground hover:text-foreground"),
                new BzIcon { Icon = BzGlyphs.ArrowLeft }, "All invoices"),
            Header(i.Number,
                "Invoice to " + c.Name + ", " + c.City + ", issued " + ErpData.Day(i.Issued) + " on " + (i.Due - i.Issued).ToString(Inv) +
                " days' terms. The lines below are what was delivered; VAT is 15% on food and 25% on services and freight. " +
                (i.Status == "Overdue" ? "It is " + i.DaysOverdue.ToString(Inv) + (i.DaysOverdue == 1 ? " day" : " days") + " past due, and a reminder has gone out." : "Its status is " + i.Status.ToLowerInvariant() + "."),
                actions: new Slot(() => new Content[]
                {
                    Status(i.Status),
                    i.Status is "Overdue" or "Open" ? ErpAssistant.PromptButton("erp-ask-dunning", "Draft a dunning email", ErpAi.Dunning(i.Number)) : Spread(),
                    new BzButton { Size = ButtonSize.Sm, Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Download PDF") },
                })),
            Div(Class("grid gap-4 lg:grid-cols-3"),
                Div(Class("flex min-w-0 flex-col gap-2 lg:col-span-2"),
                    Table("Invoice lines", [Head("Item", "min-w-48"), Head("Qty", "text-end"), Head("Price", "text-end"), Head("VAT", "text-end"), Head("Net", "text-end")], rows, "erp-invoice-lines"),
                    Caption("Prices are per unit, before VAT.")),
                Div(Class("flex min-w-0 flex-col gap-4"),
                    Panel("erp-invoice-facts", "Details", null,
                        new BzDescriptionList
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                Fact("Customer", c.Name),
                                Fact("Segment", c.Segment),
                                Fact("Region", ErpData.Regions[c.Region]),
                                Fact("Issued", ErpData.Day(i.Issued)),
                                Fact("Due", ErpData.Day(i.Due)),
                                Fact("Department", ErpData.Departments[i.Department]),
                                Fact("KID", "00" + (i.Index * 7919 % 1_000_000).ToString("000000", Inv) + "4"),
                            }),
                        }.Render()),
                    Panel("erp-invoice-history", "History", null,
                        new BzTimeline
                        {
                            ChildContent = new Slot(() => history.Select(h => (Content)new BzTimelineItem { Tone = h.Tone, Title = new Slot(() => h.Title), Time = h.Time }).ToArray()),
                        }.Render()))));
    }

    private static Content Fact(string term, string value) => new BzDescriptionItem { Term = term, ChildContent = new Slot(() => value) };

    private static Node NoInvoice(string id) => Div(Class("flex flex-col gap-2"),
        H1(Class("m-0 text-xl font-semibold"), "No invoice " + id),
        Link(ErpExample.P("invoices"), Class("text-sm font-medium text-primary"), "Back to all invoices"));

    // ---- budget vs actual ----------------------------------------------------------------------------

    public static Node Budget()
    {
        var lines = ErpData.BudgetLines();
        var model = new GridModel<LedgerRow>(new IndexSource(lines.Length),
        [
            new(GridColumns.Text<LedgerRow>("dept", "Department", r => ErpData.Departments[lines[r.I].Department])) { Width = 130, Pin = GridPin.Left, Groupable = true, Options = ErpData.Departments },
            new(GridColumns.Text<LedgerRow>("category", "Category", r => lines[r.I].Category)) { Width = 150, Groupable = true, Options = ErpData.BudgetCategories },
            new(GridColumns.Currency<LedgerRow>("budget", "Budget YTD", r => lines[r.I].Budget, "NOK"))
            {
                Width = 150,
                Aggregate = GridAggregate.Sum,
                Set = (r, v) => lines[r.I].Budget = Convert.ToDouble(v, Inv),
                Validate = (_, v) => v is double d && d < 0 ? "A budget cannot be negative" : null,
            },
            new(GridColumns.Currency<LedgerRow>("actual", "Actual YTD", r => lines[r.I].Actual, "NOK")) { Width = 150, Aggregate = GridAggregate.Sum },
            new(GridColumns.Currency<LedgerRow>("variance", "Variance", r => lines[r.I].Variance, "NOK")) { Width = 140, Aggregate = GridAggregate.Sum, Tone = r => lines[r.I].Variance < 0 ? "negative" : "positive" },
            new(GridColumns.Percent<LedgerRow>("pct", "Variance %", r => lines[r.I].VariancePct)) { Width = 110, Tone = r => lines[r.I].VariancePct < -0.05 ? "negative" : lines[r.I].VariancePct > 0.05 ? "positive" : null },
            new(GridColumns.Progress<LedgerRow>("used", "Used", r => lines[r.I].Budget == 0 ? 0 : Math.Min(150, lines[r.I].Actual / lines[r.I].Budget * 100), 150)) { Width = 130 },
        ]);
        model.Selection.Mode = GridSelectionMode.Multiple;

        ErpPoint[] Totals()
        {
            _ = model.DataVersion.Value;
            return ErpData.Departments.Select((d, k) => new ErpPoint(d, lines.Where(l => l.Department == k).Sum(l => l.Budget), lines.Where(l => l.Department == k).Sum(l => l.Actual))).ToArray();
        }

        string Summary()
        {
            _ = model.DataVersion.Value;
            var b = lines.Sum(l => l.Budget);
            var a = lines.Sum(l => l.Actual);
            var over = lines.Count(l => l.Actual > l.Budget * 1.05);
            return string.Create(Inv, $"Budget {ErpData.Short(b)}, spent {ErpData.Short(a)} ({a / b:P1}). {over} of {lines.Length} lines are more than 5% over.");
        }

        return Div(Class("contents"),
            Header("Budget vs actual",
                "Each department's spend from January to November against its budget, by cost category. The budget column is editable: " +
                "double-click a cell (or select it and type), enter a new figure and press Enter; Ctrl+Z undoes it. The variance, the totals " +
                "and the radar chart follow every edit. A negative variance means the line has spent more than planned.",
                actions: new Slot(() => ErpAssistant.PromptButton("erp-ask-variance", "Explain this variance", ErpAi.VarianceBudget))),
            P(Id("erp-budget-summary"), Class("m-0 text-sm font-medium tabular-nums"), Attr("aria-live", "polite"), Text(Summary)),
            Div(Class("grid gap-4 xl:grid-cols-3"),
                Div(Class("flex min-w-0 flex-col gap-2 xl:col-span-2"),
                    Div(Id("erp-budget-grid"), Class("h-[30rem] min-w-0"),
                        new BzDataGrid<LedgerRow> { Model = model, AriaLabel = "Budget by department and category" }.Render()),
                    Caption("Used is actual over budget, up to 150%. Group by department from its column menu to see each department's total.")),
                Panel("erp-budget-radar", "Spend by department", "Budget and actual, year to date",
                    Div(Class("mx-auto w-full max-w-80"),
                        new BzRadarChart<ErpPoint>
                        {
                            Data = new(Totals),
                            Label = d => d.Label,
                            AriaLabel = "Budget and actual spend by department",
                            ValueFormatter = ErpData.Short,
                            Series =
                            [
                                new BzRadarSeries<ErpPoint> { Name = "Budget", Value = d => d.A },
                                new BzRadarSeries<ErpPoint> { Name = "Actual", Value = d => d.B },
                            ],
                            Tooltip = new BzChartTooltip(),
                            Legend = new BzChartLegend(),
                        }),
                    "Where the actual shape reaches past the budget, that department is over. Sales and Warehouse are the biggest spenders; " +
                    "Marketing's campaign in November pushed it past its plan.")));
    }

    // ---- settings -------------------------------------------------------------------------------------

    public static Node Settings() => Div(Class("contents"),
        Header("Settings",
            "Company details, the accounting rules every posting follows, and who hears about what. Each tab is its own address, so a " +
            "link can open a tab directly and the back button moves between them.",
            tabs: new Slot(() => new BzNavTabs
            {
                Label = "Settings sections",
                Attributes = [Id("erp-settings-tabs")],
                Items =
                [
                    new("Company", ErpExample.P("settings")),
                    new("Accounting", ErpExample.P("settings/accounting")),
                    new("Notifications", ErpExample.P("settings/notifications")),
                ],
            })),
        // Nested again, relative to /settings.
        Routes(
            () => P(Class("m-0 text-sm text-muted-foreground"), "No such settings page."),
            Route("/", _ => Company()),
            Route("/accounting", _ => Accounting()),
            Route("/notifications", _ => Notify())));

    private static Node Company() => Form("Company", "The legal entity on invoices and reports.",
        Field("erp-name", "Legal name", new BzInputText { Value = new Signal<string>(ErpData.Company), Attributes = [Id("erp-name")] }.Render()),
        Field("erp-org", "Organisation no.", new BzInputText { Value = new Signal<string>("923 456 789 MVA"), Attributes = [Id("erp-org")] }.Render()),
        Field("erp-address", "Address", new BzInputText { Value = new Signal<string>("Dronning Eufemias gate 16, 0191 Oslo"), Attributes = [Id("erp-address")] }.Render()),
        Field("erp-currency", "Base currency", new BzSegmentedControl { Value = new Signal<string>("NOK"), Small = true, Label = "Base currency", Options = [new("NOK"), new("SEK"), new("EUR")] }.Render()));

    private static Node Accounting() => Form("Accounting", "Rules every posting follows. Changes apply from the next open period.",
        Field("erp-fy", "Fiscal year", Span(Class("text-sm"), "1 January to 31 December 2026")),
        Field("erp-vat", "VAT period", new BzSegmentedControl { Value = new Signal<string>("2m"), Small = true, Label = "VAT period", Options = [new("1m", "Monthly"), new("2m", "Every 2 months"), new("1y", "Yearly")] }.Render()),
        Switch("Lock November", "No postings dated on or before 30 November once the close is signed off.", true),
        Switch("Require a second approver", "Journal entries over NOK 250,000 need a second person.", true),
        Switch("Post exchange differences daily", "Revalue foreign-currency balances every night.", false));

    private static Node Notify() => Form("Notifications", "Who is told, and when.",
        Switch("Overdue invoices", "Email the account owner when an invoice is 7 days late.", true),
        Switch("Budget overruns", "Tell the department head when a line passes 105% of budget.", true),
        Switch("Bank file imported", "A note in the bell when the night's bank file is matched.", true),
        Switch("Weekly cash report", "Every Monday at 08:00, to the CFO and the board.", false));

    private static Node Form(string title, string text, params Content[] rows) =>
        Div(Class("grid gap-6 lg:grid-cols-3"),
            Div(Class("flex flex-col gap-1"),
                H2(Class("m-0 text-base font-semibold"), title),
                P(Class("m-0 text-sm text-muted-foreground"), text)),
            Div(Class("flex flex-col gap-4 rounded-xl border border-border/70 bg-card p-4 lg:col-span-2"),
                Spread(rows),
                Div(Class("flex justify-end gap-2 border-t border-border/60 pt-4"),
                    new BzButton { Variant = ButtonVariant.Ghost, Size = ButtonSize.Sm, Attributes = [Class("pointer-coarse:h-11")], ChildContent = new Slot(() => "Cancel") },
                    new BzButton { Size = ButtonSize.Sm, Attributes = [Class("pointer-coarse:h-11")], ChildContent = new Slot(() => "Save changes") })));

    private static Content Field(string id, string label, Content control) =>
        Div(Class("grid gap-1.5 sm:grid-cols-[10rem_1fr] sm:items-center"),
            new BzLabel { For = id, ChildContent = new Slot(() => label) },
            Div(Class("min-w-0"), control));

    private static Content Switch(string title, string description, bool on) =>
        Div(Class("flex items-center justify-between gap-4"),
            Div(Class("flex flex-col"),
                Span(Class("text-sm font-medium"), title),
                Span(Class("text-xs text-muted-foreground"), description)),
            new BzSwitch { DefaultChecked = on, AriaLabel = title });

    // ---- more -----------------------------------------------------------------------------------------

    /// <summary>/more: every page that is not in the phone's bottom bar, as large rows.</summary>
    public static Node More() => Div(Class("contents"),
        Header("More",
            "Everything in Northwind's ERP that does not fit in the bar at the bottom of a phone. On a wider screen the same pages are in " +
            "the sidebar, grouped by what they are for."),
        Div(Id("erp-more"), Class("grid gap-3 sm:grid-cols-2"),
            Spread(ErpExample.Pages.Where(p => !p.Bottom).Select(p => (Content)Link(p.Href,
                Class("flex min-h-16 items-center gap-4 rounded-xl border border-border/70 bg-card p-4 hover:bg-muted/40"),
                Span(Class("flex size-10 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary"), new BzIcon { Icon = p.Icon }),
                Span(Class("flex min-w-0 flex-col"),
                    Span(Class("text-sm font-semibold"), p.Label),
                    Span(Class("text-xs text-muted-foreground"), p.Summary)))).ToArray())));
}
