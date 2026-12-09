using System.Globalization;

namespace Site;

/// <summary>
/// A seeded xorshift64* generator: the ERP example's data is made in the browser from fixed seeds, so it
/// is the same on every visit and nothing but the code is downloaded.
/// </summary>
internal struct ErpRng
{
    private ulong _s;

    public ErpRng(ulong seed) => _s = seed * 0x9E3779B97F4A7C15UL | 1UL;

    public ulong Next()
    {
        unchecked
        {
            _s ^= _s >> 12;
            _s ^= _s << 25;
            _s ^= _s >> 27;
            return _s * 0x2545F4914F6CDD1DUL;
        }
    }

    /// <summary>A double in [0, 1).</summary>
    public double Unit() => (Next() >> 11) * (1.0 / (1UL << 53));

    /// <summary>An int in [0, n).</summary>
    public int Int(int n) => (int)((Next() >> 33) % (ulong)n);

    /// <summary>Roughly normal, mean 0 and deviation 1 (the sum of four uniforms, rescaled).</summary>
    public double Normal() => (Unit() + Unit() + Unit() + Unit() - 2) * 1.7320508;
}

/// <summary>The classes of the chart of accounts, in report order.</summary>
internal enum AccountClass : byte { Revenue, CostOfSales, Payroll, Operating, Financial, Assets, Liabilities, Equity }

/// <summary>
/// One point of any chart in the example: a label and up to three values. Every chart uses this one type, as
/// each type a generic chart is made for adds its own copy of the chart's code to the download.
/// </summary>
internal sealed record ErpPoint(string Label, double A, double B = 0, double C = 0);

internal sealed record ErpAccount(int Index, int Number, string Name, AccountClass Class)
{
    public string Label { get; } = Number.ToString(CultureInfo.InvariantCulture) + " " + Name;
}

internal sealed record ErpParty(int Index, string Name, string City, int Region, string Segment);

internal sealed record InvoiceLine(string Item, double Quantity, double Price, double VatRate)
{
    public double Net => Quantity * Price;
}

internal sealed record ErpInvoice(int Index, string Number, int Customer, int Issued, int Due, double Amount, string Status, int Department)
{
    public ErpParty CustomerParty => ErpData.Customers[Customer];
    public int DaysOverdue => Status == "Overdue" ? ErpData.Today - Due : 0;
}

/// <summary>One month of the income statement (NOK).</summary>
internal sealed record PnlMonth(int Month, double Revenue, double CostOfSales, double Payroll, double Rent, double Marketing, double It, double Travel, double OtherOpex, double Depreciation, double NetFinancial)
{
    public double GrossProfit => Revenue - CostOfSales;
    public double Opex => Payroll + Rent + Marketing + It + Travel + OtherOpex;
    public double Ebitda => GrossProfit - Opex;
    public double Ebit => Ebitda - Depreciation;
    public double PreTax => Ebit + NetFinancial;
    public double Tax => Math.Max(0, PreTax * 0.22);
    public double NetIncome => PreTax - Tax;

    public static PnlMonth Sum(IEnumerable<PnlMonth> months, int label = -1)
    {
        double r = 0, c = 0, p = 0, re = 0, m = 0, it = 0, t = 0, o = 0, d = 0, f = 0;
        foreach (var x in months)
        {
            r += x.Revenue; c += x.CostOfSales; p += x.Payroll; re += x.Rent; m += x.Marketing; it += x.It; t += x.Travel; o += x.OtherOpex; d += x.Depreciation; f += x.NetFinancial;
        }

        return new PnlMonth(label, r, c, p, re, m, it, t, o, d, f);
    }
}

/// <summary>A department's budget line for the budget page: editable budget, actual year to date.</summary>
internal sealed class BudgetLine
{
    public int Department { get; init; }
    public string Category { get; init; } = "";
    public double Budget { get; set; }
    public double Actual { get; init; }
    public double[] Monthly { get; init; } = [];
    public double Variance => Budget - Actual;
    public double VariancePct => Budget == 0 ? 0 : (Budget - Actual) / Budget;
}

/// <summary>
/// Made-up data for the ERP example, Northwind Trading AS, fiscal year 2026: a 60-account chart of accounts,
/// 400 customers, 120 vendors, 8 departments, about 6,000 invoices, the monthly income statement with its
/// budget, and the bank balance by day. All of it is generated on first use from fixed seeds.
/// </summary>
internal static class ErpData
{
    public const string Company = "Northwind Trading AS";
    public const int Year = 2026;

    /// <summary>Today as a day of the fiscal year (0 = 1 January): 9 December 2026.</summary>
    public const int Today = 342;

    /// <summary>The last closed month (0-based): November.</summary>
    public const int LastClosed = 10;

    public static readonly DateTime Jan1 = new(Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly string[] MonthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    public static readonly string[] Departments = ["Sales", "Marketing", "Operations", "Warehouse", "Finance", "IT", "HR", "Management"];

    public static readonly string[] Regions = ["Oslo", "Bergen", "Trondheim", "Stavanger", "Nordics", "Europe"];

    public static readonly string[] ClassNames = ["Revenue", "Cost of sales", "Payroll", "Operating expenses", "Financial", "Assets", "Liabilities", "Equity"];

    public static string ClassName(AccountClass c) => ClassNames[(int)c];

    private static readonly string[] CustomerA = ["Nord", "Fjord", "Vest", "Aust", "Berg", "Lys", "Sol", "Havn", "Skog", "Elv", "Stein", "Polar", "Aurora", "Viking", "Kyst", "Bolge", "Fjell", "Is", "Storm", "Lind"];
    private static readonly string[] CustomerB = ["vik", "dal", "heim", "land", "berg", "sund", "nes", "strand", "haug", "foss"];
    private static readonly string[] CustomerSuffix = [" AS", " Handel AS", " Gruppen AS", " Engros AS"];
    private static readonly string[] VendorA = ["Fresh", "Global", "Prime", "Euro", "Nordic", "Atlas", "Baltic", "Arctic", "Delta", "Crown", "Summit", "Harbor"];
    private static readonly string[] VendorB = [" Foods", " Supply", " Packaging", " Freight", " Systems", " Energy", " Office", " Logistics", " Trading", " Imports"];
    private static readonly string[] VendorSuffix = [" Ltd", " GmbH", " AB", " AS", " ApS"];
    private static readonly string[] Cities = ["Oslo", "Bergen", "Trondheim", "Stavanger", "Drammen", "Kristiansand", "Tromso", "Bodo", "Stockholm", "Copenhagen", "Hamburg", "Rotterdam"];

    public static readonly ErpAccount[] Accounts = BuildAccounts();

    public static readonly ErpParty[] Customers = BuildParties(400, 11, CustomerA, CustomerB, CustomerSuffix, ["Retail", "Wholesale", "Hospitality", "Public sector", "Industry"]);

    public static readonly ErpParty[] Vendors = BuildParties(120, 23, VendorA, VendorB, VendorSuffix, ["Goods", "Freight", "Services", "Facilities", "IT"]);

    private static ErpAccount[] BuildAccounts()
    {
        (int, string, AccountClass)[] rows =
        [
            (1200, "Machinery and plant", AccountClass.Assets), (1250, "Fixtures and fittings", AccountClass.Assets), (1280, "Office equipment", AccountClass.Assets),
            (1400, "Inventory", AccountClass.Assets), (1500, "Accounts receivable", AccountClass.Assets), (1530, "Accrued income", AccountClass.Assets),
            (1570, "Other receivables", AccountClass.Assets), (1700, "Prepaid expenses", AccountClass.Assets), (1900, "Cash", AccountClass.Assets),
            (1920, "Bank, operating", AccountClass.Assets), (1950, "Bank, tax withholding", AccountClass.Assets), (1960, "Money market fund", AccountClass.Assets),
            (2000, "Share capital", AccountClass.Equity), (2050, "Retained earnings", AccountClass.Equity), (2080, "Result for the year", AccountClass.Equity),
            (2200, "Long-term bank loan", AccountClass.Liabilities), (2400, "Accounts payable", AccountClass.Liabilities), (2600, "Tax withholding", AccountClass.Liabilities),
            (2700, "Output VAT", AccountClass.Liabilities), (2710, "Input VAT", AccountClass.Liabilities), (2740, "VAT settlement", AccountClass.Liabilities),
            (2770, "Employer's contributions due", AccountClass.Liabilities), (2900, "Accrued expenses", AccountClass.Liabilities), (2940, "Holiday pay due", AccountClass.Liabilities),
            (3000, "Sales, goods, domestic", AccountClass.Revenue), (3100, "Sales, goods, export", AccountClass.Revenue), (3200, "Sales, services", AccountClass.Revenue),
            (3400, "Public grants", AccountClass.Revenue), (3600, "Rental income", AccountClass.Revenue), (3900, "Other operating income", AccountClass.Revenue),
            (4000, "Purchases of goods", AccountClass.CostOfSales), (4100, "Freight inwards", AccountClass.CostOfSales), (4300, "Purchases for export", AccountClass.CostOfSales),
            (4500, "Subcontractors", AccountClass.CostOfSales), (4900, "Change in inventory", AccountClass.CostOfSales),
            (5000, "Salaries", AccountClass.Payroll), (5090, "Holiday pay", AccountClass.Payroll), (5200, "Benefits in kind", AccountClass.Payroll),
            (5400, "Employer's contributions", AccountClass.Payroll), (5420, "Pension", AccountClass.Payroll), (5900, "Other staff costs", AccountClass.Payroll),
            (6000, "Depreciation", AccountClass.Operating), (6300, "Rent", AccountClass.Operating), (6340, "Electricity and heating", AccountClass.Operating),
            (6400, "Equipment leasing", AccountClass.Operating), (6540, "Small equipment", AccountClass.Operating), (6700, "Accounting and audit", AccountClass.Operating),
            (6720, "Legal fees", AccountClass.Operating), (6800, "Office supplies", AccountClass.Operating), (6900, "Telephone and internet", AccountClass.Operating),
            (7000, "Fuel", AccountClass.Operating), (7100, "Vehicle costs", AccountClass.Operating), (7140, "Travel", AccountClass.Operating),
            (7320, "Advertising", AccountClass.Operating), (7500, "Insurance", AccountClass.Operating), (7770, "Bank fees", AccountClass.Operating),
            (8050, "Interest income", AccountClass.Financial), (8150, "Interest expense", AccountClass.Financial), (8160, "Currency losses", AccountClass.Financial),
            (8300, "Income tax", AccountClass.Financial),
        ];
        return rows.Select((r, i) => new ErpAccount(i, r.Item1, r.Item2, r.Item3)).ToArray();
    }

    private static ErpParty[] BuildParties(int n, ulong seed, string[] a, string[] b, string[] suffix, string[] segments)
    {
        var rng = new ErpRng(seed);
        var o = new ErpParty[n];
        var combos = a.Length * b.Length;
        for (var i = 0; i < n; i++)
        {
            // A walk over the pairs that never repeats one before the suffix changes.
            var k = (int)(i * 7L % combos);
            var name = a[k % a.Length] + b[k / a.Length % b.Length] + suffix[i / combos % suffix.Length];
            var city = rng.Int(Cities.Length);
            var region = city < 4 ? city : city < 8 ? rng.Int(4) : city < 10 ? 4 : 5;
            o[i] = new ErpParty(i, name, Cities[city], region, segments[rng.Int(segments.Length)]);
        }

        return o;
    }

    // ---- the income statement by month, with budget and the year before -------------------------------

    private static readonly double[] Season = [0.82, 0.86, 0.98, 1.0, 1.05, 1.02, 0.78, 0.92, 1.08, 1.12, 1.18, 1.25];

    /// <summary>Revenue's share of the year by month (sums to 12).</summary>
    public static double SeasonOf(int month) => Season[month];

    /// <summary>The year's twelve months; the months after <see cref="LastClosed"/> are the forecast.</summary>
    public static readonly PnlMonth[] Actual = BuildPnl(2026, 1.0, 0.0);

    public static readonly PnlMonth[] Budget = BuildPnl(77, 0.985, 1.0);

    public static readonly PnlMonth[] PriorYear = BuildPnl(2025, 0.9, 0.0);

    private static PnlMonth[] BuildPnl(ulong seed, double scale, double smooth)
    {
        var rng = new ErpRng(seed);
        var o = new PnlMonth[12];
        for (var m = 0; m < 12; m++)
        {
            double Noise(double pct) => 1 + (1 - smooth) * pct * rng.Normal();
            var revenue = 15_400_000 * Season[m] * scale * Noise(0.035);
            var cogs = revenue * (0.585 + (1 - smooth) * 0.012 * rng.Normal());
            var payroll = (3_050_000 + (m == 5 ? 1_400_000 : 0) + (m == 11 ? 650_000 : 0)) * scale * Noise(0.015);
            var marketing = (420_000 + (m is 2 or 3 or 8 or 9 ? 380_000 : 0) + (m == 10 ? 520_000 : 0)) * Noise(0.08);
            o[m] = new PnlMonth(m, revenue, cogs, payroll, 612_000, marketing, 348_000 * Noise(0.05), 142_000 * Noise(0.2), 296_000 * Noise(0.1), 284_000, -88_000 * Noise(0.15));
        }

        return o;
    }

    /// <summary>The closed months, January to <see cref="LastClosed"/>.</summary>
    public static IEnumerable<PnlMonth> Closed(PnlMonth[] months) => months.Take(LastClosed + 1);

    public static PnlMonth Ytd(PnlMonth[] months) => PnlMonth.Sum(Closed(months));

    // ---- invoices ---------------------------------------------------------------------------------------

    private static readonly (string Item, double Price)[] Products =
    [
        ("Arabica coffee beans, 1 kg", 289), ("Earl Grey tea, 100 bags", 119), ("Dark chocolate 70%, 24 bars", 540), ("Olive oil, extra virgin, 5 L", 649),
        ("Smoked salmon, 1 kg", 459), ("Lingonberry jam, 12 jars", 372), ("Brown cheese, 10 x 500 g", 990), ("Crispbread, 20 packs", 420),
        ("Mineral water, 24 x 0.5 L", 168), ("Cloudberry preserve, 6 jars", 534), ("Pasta, durum, 10 kg", 310), ("Basmati rice, 10 kg", 365),
        ("Delivery and handling", 450), ("Pallet freight, Oslo region", 1_250), ("Cold-chain surcharge", 680), ("Shelf merchandising, hours", 640),
    ];

    /// <summary>The invoice's lines, made again from its number each time they are shown.</summary>
    public static InvoiceLine[] LinesOf(int invoice)
    {
        var rng = new ErpRng(900_000UL + (ulong)invoice);
        var n = 2 + rng.Int(5);
        var o = new InvoiceLine[n];
        for (var i = 0; i < n; i++)
        {
            var (item, price) = Products[rng.Int(Products.Length)];
            var qty = price >= 450 ? 1 + rng.Int(8) : 6 + rng.Int(80);
            o[i] = new InvoiceLine(item, qty, price, item.StartsWith("Delivery", StringComparison.Ordinal) || item.Contains("freight", StringComparison.OrdinalIgnoreCase) || item.Contains("surcharge", StringComparison.Ordinal) || item.Contains("hours", StringComparison.Ordinal) ? 0.25 : 0.15);
        }

        return o;
    }

    private static ErpInvoice[]? _invoices;

    /// <summary>About 6,000 invoices over the year to today, numbered in date order.</summary>
    public static ErpInvoice[] Invoices => _invoices ??= BuildInvoices();

    private static ErpInvoice[] BuildInvoices()
    {
        var rng = new ErpRng(4242);
        var list = new List<ErpInvoice>(6200);
        for (var day = 0; day <= Today; day++)
        {
            var weekday = (int)Jan1.AddDays(day).DayOfWeek;
            if (weekday is 0 or 6)
            {
                continue;
            }

            var count = (int)(24 * Season[Jan1.AddDays(day).Month - 1] * (0.7 + 0.6 * rng.Unit()));
            for (var k = 0; k < count; k++)
            {
                var i = list.Count;
                var customer = (int)(Customers.Length * Math.Pow(rng.Unit(), 2.2));
                var terms = rng.Int(10) switch { < 6 => 30, < 8 => 14, < 9 => 45, _ => 60 };
                var lines = LinesOf(i);
                var amount = lines.Sum(l => l.Net * (1 + l.VatRate));
                var paidBy = day + (int)(terms * (0.6 + 0.8 * rng.Unit())) + (rng.Int(9) == 0 ? 40 + rng.Int(60) : 0);
                var status = rng.Int(150) == 0 ? "Credited"
                    : day > Today - 2 && rng.Int(3) == 0 ? "Draft"
                    : paidBy <= Today ? "Paid"
                    : day + terms < Today ? "Overdue"
                    : "Open";
                list.Add(new ErpInvoice(i, "INV-" + (26_00001 + i).ToString(CultureInfo.InvariantCulture), customer, day, day + terms, amount, status, rng.Int(3) == 0 ? 2 : 0));
            }
        }

        return list.ToArray();
    }

    public static readonly string[] AgingBuckets = ["Not due", "1-30 days", "31-60 days", "61-90 days", "90+ days"];

    public static int AgingBucket(ErpInvoice i) => i.Status != "Overdue" ? 0 : i.DaysOverdue switch { <= 30 => 1, <= 60 => 2, <= 90 => 3, _ => 4 };

    public static double OpenReceivables => Invoices.Where(i => i.Status is "Open" or "Overdue").Sum(i => i.Amount);

    public static double OverdueReceivables => Invoices.Where(i => i.Status == "Overdue").Sum(i => i.Amount);

    /// <summary>Days sales outstanding: open receivables over the last 90 days' sales, times 90.</summary>
    public static double Dso
    {
        get
        {
            var sales = Invoices.Where(i => i.Issued > Today - 90 && i.Status != "Credited").Sum(i => i.Amount);
            return sales <= 0 ? 0 : OpenReceivables / sales * 90;
        }
    }

    // ---- budget by department -----------------------------------------------------------------------------

    public static readonly string[] BudgetCategories = ["Payroll", "Travel", "Marketing", "IT and software", "Facilities"];

    /// <summary>Forty budget lines: each department by five cost categories, budget and actual year to date.</summary>
    public static BudgetLine[] BudgetLines()
    {
        var rng = new ErpRng(5150);
        double[] headcount = [14, 6, 11, 16, 5, 5, 3, 3];
        var o = new List<BudgetLine>(40);
        for (var d = 0; d < Departments.Length; d++)
        {
            for (var c = 0; c < BudgetCategories.Length; c++)
            {
                var basis = c switch
                {
                    0 => headcount[d] * 52_000,
                    1 => (d == 0 ? 26_000 : 6_000) * headcount[d] / 3,
                    2 => d == 1 ? 210_000 : d == 0 ? 30_000 : 2_000,
                    3 => d == 5 ? 160_000 : 4_000 * headcount[d],
                    _ => 3_500 * headcount[d],
                };
                var budget = Math.Round(basis * 11 / 1000) * 1000;
                var drift = 1 + 0.09 * rng.Normal() + (d == 1 && c == 2 ? 0.14 : 0) + (d == 5 && c == 3 ? 0.11 : 0);
                var monthly = new double[LastClosed + 1];
                for (var m = 0; m <= LastClosed; m++)
                {
                    monthly[m] = basis * drift * (0.85 + 0.3 * rng.Unit());
                }

                o.Add(new BudgetLine { Department = d, Category = BudgetCategories[c], Budget = budget, Actual = Math.Round(monthly.Sum()), Monthly = monthly });
            }
        }

        return o.ToArray();
    }

    // ---- the bank balance by day, and the next 13 weeks -----------------------------------------------------

    private static (double[] Balance, double[] In, double[] Out)? _cash;

    /// <summary>The operating account's closing balance, receipts and payments for each day of the year to today.</summary>
    public static (double[] Balance, double[] In, double[] Out) Cash => _cash ??= BuildCash();

    private static (double[] Balance, double[] In, double[] Out) BuildCash()
    {
        var rng = new ErpRng(1920);
        var n = Today + 1;
        var balance = new double[n];
        var ins = new double[n];
        var outs = new double[n];
        var b = 18_400_000.0;
        for (var d = 0; d < n; d++)
        {
            var date = Jan1.AddDays(d);
            var weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var month = date.Month - 1;
            var daily = Actual[month].Revenue / 21;
            var i = weekend ? 0 : daily * (0.55 + 0.9 * rng.Unit());
            var o = weekend ? 0 : Actual[month].CostOfSales / 21 * (0.5 + 0.9 * rng.Unit());
            // Payroll on the 12th, or the Monday after when that is a weekend.
            var payday = new DateTime(Year, date.Month, 12, 0, 0, 0, DateTimeKind.Utc);
            while (payday.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                payday = payday.AddDays(1);
            }

            if (date == payday)
            {
                o += Actual[month].Payroll * 0.82;
            }

            if (date.Day == 10 && date.Month % 2 == 0)
            {
                o += Actual[month].Revenue * 0.38;   // VAT, every other month
            }

            if (date.Day == 1)
            {
                o += 612_000 + 348_000;               // rent and software, at the start of the month
            }

            b += i - o;
            balance[d] = b;
            ins[d] = i;
            outs[d] = o;
        }

        // The made-up flows drift; tilt them so the year ends where the books say: NOK 26.4 million today.
        var drift = 26_400_000 - balance[n - 1];
        for (var d = 0; d < n; d++)
        {
            balance[d] += drift * (d + 1) / n;
            ins[d] += Math.Max(0, drift / n);
            outs[d] += Math.Max(0, -drift / n);
        }

        return (balance, ins, outs);
    }

    public static double CashToday => Cash.Balance[^1];

    public sealed record ForecastWeek(string Label, double Opening, double Receipts, double Payroll, double Suppliers, double Taxes, double Other)
    {
        public double Closing => Opening + Receipts - Payroll - Suppliers - Taxes - Other;
        public double Net => Closing - Opening;
    }

    /// <summary>The 13-week cash forecast from the Monday after today.</summary>
    public static ForecastWeek[] Forecast()
    {
        var rng = new ErpRng(1313);
        var o = new ForecastWeek[13];
        var opening = CashToday;
        var monday = Jan1.AddDays(Today);
        while (monday.DayOfWeek != DayOfWeek.Monday)
        {
            monday = monday.AddDays(1);
        }

        for (var w = 0; w < 13; w++)
        {
            var start = monday.AddDays(7 * w);
            var end = start.AddDays(6);
            var month = start.Year > Year ? start.Month - 1 : start.Month - 1;
            var season = Season[month] * (start.Year > Year ? 1.06 : 1);
            var receipts = 15_400_000 * season / 4.33 * (0.9 + 0.2 * rng.Unit());
            var payroll = start.Day <= 12 && end.Day >= 12 || end.Month != start.Month && end.Day >= 12 ? 3_150_000 * 0.82 : 0;
            var suppliers = receipts * 0.6 * (0.92 + 0.16 * rng.Unit());
            var taxes = (start.Day <= 10 && end.Day >= 10 || end.Month != start.Month && end.Day >= 10) && end.Month % 2 == 0 ? 15_400_000 * season * 0.36 : 0;
            var other = 230_000 * (0.8 + 0.4 * rng.Unit()) + (start.Day <= 3 ? 960_000 : 0);
            var label = "W" + ISOWeek.GetWeekOfYear(start).ToString(CultureInfo.InvariantCulture) + " · " + start.ToString("d MMM", CultureInfo.InvariantCulture);
            o[w] = new ForecastWeek(label, opening, receipts, payroll, suppliers, taxes, other);
            opening = o[w].Closing;
        }

        return o;
    }

    // ---- formatting -----------------------------------------------------------------------------------------

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>NOK 1,234,567.</summary>
    public static string Nok(double v) => (v < 0 ? "-NOK " : "NOK ") + Math.Abs(v).ToString("N0", Inv);

    /// <summary>NOK 48.2M, NOK 312k.</summary>
    public static string Short(double v)
    {
        var a = Math.Abs(v);
        var s = a >= 1_000_000_000 ? (a / 1_000_000_000).ToString("0.##", Inv) + "B"
            : a >= 1_000_000 ? (a / 1_000_000).ToString("0.0", Inv) + "M"
            : a >= 1_000 ? (a / 1_000).ToString("0", Inv) + "k"
            : a.ToString("0", Inv);
        return (v < 0 ? "-NOK " : "NOK ") + s;
    }

    /// <summary>A plain millions figure for table cells: 48.2.</summary>
    public static string Millions(double v) => (v / 1_000_000).ToString("#,0.0;-#,0.0;0.0", Inv);

    public static string Pct(double v, string format = "0.0") => (v * 100).ToString(format, Inv) + "%";

    public static string Int(double v) => v.ToString("N0", Inv);

    public static string Day(int day) => Jan1.AddDays(day).ToString("d MMM yyyy", Inv);
}
