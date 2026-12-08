namespace Site;

/// <summary>One row of the grid demos and the grid benchmark: a made-up listed company.</summary>
public sealed class Stock
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string Sector { get; init; } = "";
    public string Country { get; init; } = "";
    public double Price { get; set; }
    public double Change { get; set; }
    public double Volume { get; set; }
    public double MarketCap { get; set; }

    /// <summary>Price over earnings; NaN when the company has none (about one in twenty).</summary>
    public double Pe { get; set; }

    public DateTime Listed { get; init; }
    public DateTime Updated { get; init; }
    public bool Active { get; set; }
    public int Rating { get; set; }
    public string Status { get; set; } = "";
    public double Score { get; set; }
}

/// <summary>
/// The grid's demo and benchmark data: n rows of a made-up stock market, from a seeded generator. It is
/// the same generator as bench/grid/data.js, line for line: every row has its own mulberry32 stream
/// seeded from its index, and only integer arithmetic and one division per number are used, so both
/// produce identical rows. <see cref="Checksum"/> is what bench/grid.mjs compares with the JavaScript
/// one before it measures anything; change one file and the other, or the benchmark refuses to run.
/// </summary>
public static class GridDemoData
{
    private static readonly string[] Pre = Cross(["B", "C", "D", "F", "G", "H", "K", "L", "M", "N", "P", "R", "S", "T", "V", "Z"], ["a", "e", "i", "o"]);
    private static readonly string[] Mid = Cross(["b", "c", "d", "f", "g", "k", "l", "m", "n", "p", "r", "s", "t", "v", "x", "z"], ["an", "er", "ix", "on"]);
    private static readonly string[] Kind =
    [
        "Labs", "Systems", "Holdings", "Group", "Partners", "Works", "Capital", "Energy", "Foods", "Motors", "Media", "Health",
        "Logistics", "Retail", "Bio", "Robotics", "Mining", "Telecom", "Software", "Foundry", "Air", "Marine", "Textiles", "Games",
    ];

    public static readonly string[] Sectors =
    [
        "Technology", "Healthcare", "Financials", "Energy", "Industrials", "Utilities", "Materials", "Real Estate",
        "Consumer Staples", "Consumer Discretionary", "Communication", "Transport",
    ];

    public static readonly string[] Countries =
    [
        "United States", "Canada", "Mexico", "Brazil", "Argentina", "Chile", "Colombia", "Peru", "United Kingdom", "Ireland",
        "France", "Germany", "Netherlands", "Belgium", "Switzerland", "Austria", "Italy", "Spain", "Portugal", "Sweden",
        "Norway", "Denmark", "Finland", "Poland", "Czechia", "Greece", "Turkey", "Israel", "Saudi Arabia", "United Arab Emirates",
        "South Africa", "Nigeria", "Egypt", "India", "China", "Japan", "South Korea", "Singapore", "Australia", "New Zealand",
    ];

    public static readonly string[] Statuses = ["Open", "Closed", "Pre-market", "Halted"];

    private static readonly string?[] Names = new string?[64 * 64 * 24];
    private static readonly DateTime Epoch2000 = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Dec2026 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    private static string[] Cross(string[] a, string[] b)
    {
        var o = new string[a.Length * b.Length];
        for (var i = 0; i < a.Length; i++)
            for (var j = 0; j < b.Length; j++)
                o[i * b.Length + j] = a[i] + b[j];
        return o;
    }

    /// <summary>The seeded stream of row i: mulberry32, as unsigned 32-bit integers.</summary>
    public struct RowRng
    {
        private uint s;

        public RowRng(int i) => s = unchecked(((uint)i + 1) * 0x9E3779B1u ^ 0x2545F491u);

        public uint Next()
        {
            unchecked
            {
                s += 0x6D2B79F5u;
                var t = (s ^ s >> 15) * (1u | s);
                t = (t + (t ^ t >> 7) * (61u | t)) ^ t;
                return t ^ t >> 14;
            }
        }
    }

    /// <summary>Row i (0-based); its id is i + 1.</summary>
    public static Stock Row(int i)
    {
        var r = new RowRng(i);
        var ni = (int)(r.Next() % (uint)Names.Length);
        var name = Names[ni] ??= Pre[ni % 64] + Mid[(ni >> 6) % 64] + " " + Kind[(ni >> 12) % 24];
        var k = r.Next() % 500u;
        var v = (int)(k * 7919u % 17576u);
        var symbol = new string([(char)('A' + v % 26), (char)('A' + v / 26 % 26), (char)('A' + v / 676 % 26)]);
        var sector = Sectors[r.Next() % 12u];
        var country = Countries[r.Next() % 40u];
        var cents = 100 + (long)(r.Next() % 99900u);
        var change = ((long)(r.Next() % 2001u) - 1000) / 100.0;
        var volume = (double)(r.Next() % 5000000u);
        var shares = 1000000 + (long)(r.Next() % 999000000u);
        var pv = r.Next();
        var pe = pv % 20u == 0 ? double.NaN : (100 + (pv >> 5) % 6000u) / 100.0;
        var di = r.Next() % 9500u;
        var sec = r.Next() % (7u * 86400u);
        var active = r.Next() % 5u != 0;
        var rating = 1 + (int)(r.Next() % 5u);
        var sv = r.Next() % 10u;
        var score = (double)(r.Next() % 101u);
        return new Stock
        {
            Id = i + 1, Name = name, Symbol = symbol, Sector = sector, Country = country,
            Price = cents / 100.0, Change = change, Volume = volume, MarketCap = (double)(cents * shares) / 100.0, Pe = pe,
            Listed = Epoch2000.AddDays(di), Updated = Dec2026.AddSeconds(sec),
            Active = active, Rating = rating, Status = Statuses[sv < 6 ? 0 : sv < 8 ? 1 : sv < 9 ? 2 : 3], Score = score,
        };
    }

    /// <summary>n rows.</summary>
    public static Stock[] Rows(int n)
    {
        var o = new Stock[n];
        for (var i = 0; i < n; i++)
            o[i] = Row(i);
        return o;
    }

    /// <summary>The extra numeric columns of the wide case (c16 and up): a cheap hash of the id, as in data.js.</summary>
    public static double Extra(int id, int k) => unchecked((uint)id * ((uint)(k + 7) * 0x9E3779B1u | 1u)) % 100000u / 100.0;

    /// <summary>A 30-day price history ending at the row's price, for the sparkline column (not in data.js).</summary>
    public static double[] History(Stock s)
    {
        var r = new RowRng(s.Id + 7_000_000);
        var o = new double[30];
        var p = s.Price;
        for (var d = 29; d >= 0; d--)
        {
            o[d] = p;
            p = Math.Max(1, p * (1 + ((int)(r.Next() % 801u) - 400) / 10000.0));
        }

        return o;
    }

    /// <summary>The line of a row that the checksum hashes: every field, numbers as integers.</summary>
    public static string Line(Stock o) => string.Join("|",
        I(o.Id), o.Name, o.Symbol, o.Sector, o.Country, I((long)Math.Round(o.Price * 100)), I((long)Math.Round(o.Change * 100)), I((long)o.Volume),
        I((long)Math.Round(o.MarketCap * 100)), I(double.IsNaN(o.Pe) ? -1 : (long)Math.Round(o.Pe * 100)), Ymd(o.Listed),
        Ymd(o.Updated) + " " + Two(o.Updated.Hour) + ":" + Two(o.Updated.Minute), o.Active ? "1" : "0", I(o.Rating), o.Status, I((long)o.Score));

    /// <summary>FNV-1a (32-bit) over the UTF-16 code units of the first n lines, each followed by a newline, as 8 hex digits.</summary>
    public static string Checksum(int n = 1000)
    {
        var h = 0x811C9DC5u;
        for (var i = 0; i < n; i++)
        {
            var s = Line(Row(i)) + "\n";
            foreach (var c in s)
                h = unchecked((h ^ c) * 16777619u);
        }

        return h.ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string Ymd(DateTime d) => I(d.Year) + "-" + Two(d.Month) + "-" + Two(d.Day);

    private static string Two(int v) => v < 10 ? "0" + I(v) : I(v);

    private static string I(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
