using System.Diagnostics;
using System.Globalization;
using BlaizioNw.Grid;
using BlaizioNw.Grid.Charts;
using NetWasm.UI.Reactive;

namespace Site;

/// <summary>A ledger row for the grid: only its index. Every value is read from the ledger's arrays.</summary>
internal readonly record struct LedgerRow(int I);

/// <summary>
/// The general ledger of the ERP example as struct-of-arrays: one array per field, so a million postings
/// take about 20 MB and a pass over them touches only the fields it reads. Made in 50,000-row chunks that
/// yield to the browser between them, so a progress bar can move while it runs.
/// </summary>
internal sealed class ErpLedger
{
    public const int Chunk = 50_000;

    public int Count { get; }

    /// <summary>Signed in the account's natural direction: revenue and costs positive, a reversal negative.</summary>
    public double[] Amount { get; }

    /// <summary>Day of the fiscal year (0 = 1 January), ascending with the row.</summary>
    public int[] Date { get; }

    /// <summary>Index into <see cref="ErpData.Accounts"/>.</summary>
    public ushort[] Account { get; }

    public byte[] Dept { get; }

    public byte[] Region { get; }

    /// <summary>The counterparty: a customer index, or -1 - vendor index, or int.MinValue for none.</summary>
    public int[] Customer { get; }

    /// <summary>How long the last <see cref="BuildAsync"/> took to make the rows.</summary>
    public double Milliseconds { get; private set; }

    private ErpLedger(int n)
    {
        Count = n;
        Amount = new double[n];
        Date = new int[n];
        Account = new ushort[n];
        Dept = new byte[n];
        Region = new byte[n];
        Customer = new int[n];
    }

    public static readonly ErpLedger Empty = new(0);

    // Accounts by class, for picking one quickly.
    private static readonly int[][] ByClass = Enumerable.Range(0, 8)
        .Select(c => ErpData.Accounts.Where(a => (int)a.Class == c).Select(a => a.Index).ToArray()).ToArray();

    // Typical posting size by class (NOK).
    private static readonly double[] Size = [24_000, 13_000, 18_000, 4_200, 6_500, 21_000, 16_000, 90_000];

    private static readonly double[] Season = Enumerable.Range(0, 12).Select(ErpData.SeasonOf).ToArray();

    private static readonly int[] MonthOfDay = Enumerable.Range(0, 365).Select(d => ErpData.Jan1.AddDays(d).Month - 1).ToArray();

    private static readonly Dictionary<int, ErpLedger> Cache = new();

    /// <summary>
    /// n postings over the year, the same for the same n. <paramref name="progress"/> gets the share done
    /// (0 to 1) after each chunk. Kept, so coming back to a page does not make them again.
    /// </summary>
    public static async Task<ErpLedger> BuildAsync(int n, Action<double>? progress = null)
    {
        if (Cache.TryGetValue(n, out var cached))
        {
            progress?.Invoke(1);
            return cached;
        }

        var l = new ErpLedger(n);
        var watch = Stopwatch.StartNew();
        for (var start = 0; start < n; start += Chunk)
        {
            l.Fill(start, Math.Min(n, start + Chunk));
            progress?.Invoke(Math.Min(n, start + Chunk) / (double)n);
            if (start + Chunk < n)
            {
                await Task.Yield();
            }
        }

        l.Milliseconds = watch.Elapsed.TotalMilliseconds;
        // Keep two sizes at most: the ledger page's and the statistics page's last one.
        if (Cache.Count >= 2)
        {
            Cache.Remove(Cache.Keys.First(k => k != ErpFinancePages.LedgerRows));
        }

        Cache[n] = l;
        return l;
    }

    private void Fill(int from, int to)
    {
        var n = Count;
        for (var i = from; i < to; i++)
        {
            // Each row has its own stream, so a chunk is the same whatever came before it.
            var r = new ErpRng((ulong)i * 2654435761UL + 17);
            var day = (int)((long)i * 365 / n);
            var month = MonthOfDay[day];
            var pick = r.Int(100);
            var cls = pick < 30 ? AccountClass.Revenue
                : pick < 50 ? AccountClass.CostOfSales
                : pick < 62 ? AccountClass.Payroll
                : pick < 86 ? AccountClass.Operating
                : pick < 89 ? AccountClass.Financial
                : pick < 95 ? AccountClass.Assets
                : pick < 99 ? AccountClass.Liabilities
                : AccountClass.Equity;
            var accounts = ByClass[(int)cls];
            // Skewed: the first accounts of a class (sales, purchases, salaries) are the busy ones.
            var account = accounts[(int)(accounts.Length * r.Unit() * r.Unit())];
            var season = cls is AccountClass.Revenue or AccountClass.CostOfSales ? Season[month] : 1;
            var amount = Size[(int)cls] * season * Math.Exp(0.75 * r.Normal());
            if (r.Int(40) == 0)
            {
                amount = -amount * 0.4;       // a reversal or a credit note
            }

            Amount[i] = Math.Round(amount, 2);
            Date[i] = day;
            Account[i] = (ushort)account;
            Dept[i] = (byte)(cls switch
            {
                AccountClass.Revenue => r.Int(4) == 0 ? 1 : 0,
                AccountClass.CostOfSales => r.Int(3) == 0 ? 3 : 2,
                _ => r.Int(ErpData.Departments.Length),
            });
            if (cls == AccountClass.Revenue)
            {
                var c = (int)(ErpData.Customers.Length * Math.Pow(r.Unit(), 2.4));
                Customer[i] = c;
                Region[i] = (byte)ErpData.Customers[c].Region;
            }
            else if (cls is AccountClass.CostOfSales or AccountClass.Operating)
            {
                var v = (int)(ErpData.Vendors.Length * r.Unit() * r.Unit());
                Customer[i] = -1 - v;
                Region[i] = (byte)ErpData.Vendors[v].Region;
            }
            else
            {
                Customer[i] = int.MinValue;
                Region[i] = (byte)r.Int(4);
            }
        }
    }

    public string CounterpartyOf(int i) => Customer[i] switch
    {
        int.MinValue => "",
        >= 0 and var c => ErpData.Customers[c].Name,
        var v => ErpData.Vendors[-1 - v].Name,
    };

    public AccountClass ClassOf(int i) => ErpData.Accounts[Account[i]].Class;

    /// <summary>The credit side: revenue, liabilities and equity accounts, or a reversal of a debit account.</summary>
    public bool IsCredit(int i)
    {
        var credit = ClassOf(i) is AccountClass.Revenue or AccountClass.Liabilities or AccountClass.Equity;
        return Amount[i] < 0 ? !credit : credit;
    }

    private double[][]? _trend;

    /// <summary>Each account's total by month: the sparkline column's values.</summary>
    public double[] TrendOf(int account)
    {
        if (_trend is null)
        {
            var t = new double[ErpData.Accounts.Length][];
            for (var a = 0; a < t.Length; a++)
            {
                t[a] = new double[12];
            }

            for (var i = 0; i < Count; i++)
            {
                t[Account[i]][MonthOfDay[Date[i]]] += Amount[i];
            }

            _trend = t;
        }

        return _trend[account];
    }

    public static int MonthOf(int day) => MonthOfDay[Math.Clamp(day, 0, 364)];
}

/// <summary>
/// A fixed number of index rows, for a grid over any array: the budget grid uses it, so both grids in the
/// example are <c>BzDataGrid&lt;LedgerRow&gt;</c> and the grid's code is in the download once.
/// </summary>
internal sealed class IndexSource(int count) : IGridSource<LedgerRow>
{
    public int Count => count;

    public LedgerRow this[int index] => new(index);

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}

/// <summary>The grid's view of a ledger: rows are indexes, and <see cref="Reset"/> swaps in another ledger.</summary>
internal sealed class LedgerSource : IGridSource<LedgerRow>
{
    public ErpLedger Ledger { get; private set; } = ErpLedger.Empty;

    public int Count => Ledger.Count;

    public LedgerRow this[int index] => new(index);

    public event Action? Changed;

    public void Reset(ErpLedger ledger)
    {
        Ledger = ledger;
        Changed?.Invoke();
    }

    /// <summary>The journal's columns. <paramref name="sparkline"/> adds the account's monthly trend.</summary>
    public GridColumn<LedgerRow>[] Columns(bool sparkline)
    {
        var accounts = ErpData.Accounts;
        var classNames = ErpData.ClassNames;
        var list = new List<GridColumn<LedgerRow>>
        {
            new(GridColumns.Number<LedgerRow>("entry", "Entry", r => r.I + 1, "0")) { Width = 90, Pin = GridPin.Left },
            new(GridColumns.Date<LedgerRow>("date", "Date", r => ErpData.Jan1.AddDays(Ledger.Date[r.I]))) { Width = 112 },
            new(GridColumns.Text<LedgerRow>("account", "Account", r => accounts[Ledger.Account[r.I]].Label)) { Width = 220, Groupable = true, Options = accounts.Select(a => a.Label).ToArray() },
            new(GridColumns.Text<LedgerRow>("class", "Class", r => classNames[(int)accounts[Ledger.Account[r.I]].Class])) { Width = 150, Groupable = true, Options = classNames },
            new(GridColumns.Currency<LedgerRow>("debit", "Debit", r => Ledger.IsCredit(r.I) ? 0 : Math.Abs(Ledger.Amount[r.I]), "NOK")) { Width = 140, Aggregate = GridAggregate.Sum },
            new(GridColumns.Currency<LedgerRow>("credit", "Credit", r => Ledger.IsCredit(r.I) ? Math.Abs(Ledger.Amount[r.I]) : 0, "NOK")) { Width = 140, Aggregate = GridAggregate.Sum },
            new(GridColumns.Currency<LedgerRow>("amount", "Amount", r => Ledger.Amount[r.I], "NOK")) { Width = 140, Aggregate = GridAggregate.Sum, Tone = r => Ledger.Amount[r.I] < 0 ? "negative" : null },
            new(GridColumns.Text<LedgerRow>("dept", "Department", r => ErpData.Departments[Ledger.Dept[r.I]])) { Width = 130, Groupable = true, Options = ErpData.Departments },
            new(GridColumns.Text<LedgerRow>("region", "Region", r => ErpData.Regions[Ledger.Region[r.I]])) { Width = 120, Groupable = true, Options = ErpData.Regions },
            new(GridColumns.Text<LedgerRow>("party", "Counterparty", r => Ledger.CounterpartyOf(r.I))) { Width = 200 },
        };
        if (sparkline)
        {
            list.Insert(4, new(GridCharts.Sparkline<LedgerRow>("trend", "Account, 12 months", r => Ledger.TrendOf(Ledger.Account[r.I]))) { Width = 130 });
        }

        return list.ToArray();
    }

    public static string Rows(int n) => n.ToString("N0", CultureInfo.InvariantCulture);
}
