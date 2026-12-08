using BlaizioNw.Grid;
using BlaizioNw.Grid.Charts;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DataGridSection
{
    public const string Title = "Data Grid";

    /// <summary>One order. Quantity and Paid are editable; Total follows Quantity.</summary>
    public sealed class Order
    {
        public int Id { get; init; }
        public string Customer { get; init; } = "";
        public string Product { get; init; } = "";
        public string Region { get; init; } = "";
        public string Status { get; set; } = "";
        public int Quantity { get; set; }
        public double Price { get; init; }
        public double Total => Quantity * Price;
        public DateTime Ordered { get; init; }
        public bool Paid { get; set; }
        public double Shipped { get; set; }

        /// <summary>Units ordered by this customer in each of the last twelve weeks.</summary>
        public double[] Weekly { get; init; } = [];
    }

    private static readonly string[] Customers = ["Acme", "Globex", "Initech", "Umbrella", "Hooli", "Stark", "Wayne", "Tyrell", "Wonka", "Cyberdyne"];
    private static readonly string[] Products = ["Keyboard", "Monitor", "Dock", "Webcam", "Headset", "Mouse", "Laptop stand", "Cable kit"];
    private static readonly string[] Regions = ["North", "South", "East", "West"];
    private static readonly string[] Statuses = ["Delivered", "Shipped", "Pending", "Cancelled"];

    private static Order[] Orders(int count)
    {
        var rng = new Random(7);
        return Enumerable.Range(1, count).Select(i => new Order
        {
            Id = i,
            Customer = Customers[rng.Next(Customers.Length)],
            Product = Products[rng.Next(Products.Length)],
            Region = Regions[rng.Next(Regions.Length)],
            Status = Statuses[rng.Next(10) switch { < 5 => 0, < 8 => 1, < 9 => 2, _ => 3 }],
            Quantity = 1 + rng.Next(40),
            Price = Math.Round(5 + rng.NextDouble() * 295, 2),
            Ordered = new DateTime(2026, 1, 1).AddDays(rng.Next(330)),
            Paid = rng.Next(4) != 0,
            Shipped = rng.Next(101),
            Weekly = Enumerable.Range(0, 12).Select(_ => (double)rng.Next(2, 40)).ToArray(),
        }).ToArray();
    }

    private static string? Tone(string status) => status switch
    {
        "Delivered" => "positive",
        "Shipped" => "info",
        "Pending" => "warning",
        "Cancelled" => "negative",
        _ => null,
    };

    public static Node Build() =>
        Div(Id("data-grid-demo"), Style("height:28rem;width:100%;min-width:0"),
            new BzDataGrid<Order> { Model = Model(1000), AriaLabel = "Orders" });

    /// <summary>The demo's grid model over <paramref name="count"/> orders (the site's Data Grid page uses 2,000).</summary>
    public static GridModel<Order> Model(int count)
    {
        var model = new GridModel<Order>(new GridListSource<Order>(Orders(count)),
        [
            new(GridColumns.Number<Order>("id", "Order", o => o.Id, "0")) { Width = 90, Pin = GridPin.Left },
            new(GridColumns.Text<Order>("customer", "Customer", o => o.Customer)) { Groupable = true, Options = Customers },
            new(GridColumns.Text<Order>("product", "Product", o => o.Product)) { Groupable = true, Options = Products },
            new(GridColumns.Text<Order>("region", "Region", o => o.Region)) { Width = 110, Groupable = true, Options = Regions },
            new(GridColumns.Status<Order>("status", "Status", o => o.Status, Tone)) { Options = Statuses, Set = (o, v) => o.Status = v as string ?? o.Status },
            new(GridColumns.Number<Order>("quantity", "Qty", o => o.Quantity, "N0"))
            {
                Width = 90,
                Aggregate = GridAggregate.Sum,
                Set = (o, v) => o.Quantity = Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture),
                Validate = (_, v) => v is double d && (d < 1 || d > 999 || d != Math.Floor(d)) ? "A whole number from 1 to 999" : null,
            },
            GridColumns.Currency<Order>("price", "Price", o => o.Price),
            new(GridColumns.Currency<Order>("total", "Total", o => o.Total)) { Aggregate = GridAggregate.Sum },
            GridColumns.Date<Order>("ordered", "Ordered", o => o.Ordered),
            new(GridColumns.Boolean<Order>("paid", "Paid", o => o.Paid)) { Set = (o, v) => o.Paid = v is true },
            GridColumns.Progress<Order>("shipped", "Shipped", o => o.Shipped),
            new(GridCharts.Sparkline<Order>("weekly", "12 weeks", o => o.Weekly, SparkKind.Bar)) { Width = 120 },
        ]);
        model.Selection.Mode = GridSelectionMode.Multiple;
        model.Selection.Checkboxes = true;
        return model;
    }
}
