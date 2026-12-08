using System.Globalization;
using BlaizioNw.Grid;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// /grid/bench/{n}: one BzDataGrid of n rows (16 columns, or ?cols=100) in a fixed 1200×600 box, nothing
/// else on the page, for bench/grid.mjs to compare with other grids showing the same data. It marks
/// "bench:data" once the rows are generated, puts the generator's checksum on #grid for the harness to
/// compare with bench/grid/data.js, and takes the harness's filters through globalThis.bzBench.
/// </summary>
public static class GridBenchPage
{
    public static Node Build(int n)
    {
        SiteJs.SetTitle("Grid benchmark - BlaizioNw");
        var cols = int.TryParse(SiteJs.Query("cols"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var c) ? Math.Clamp(c, 16, 400) : 16;
        var rows = GridDemoData.Rows(n);
        SiteJs.Mark("bench:data");
        var model = new GridModel<Stock>(new GridListSource<Stock>(rows), Columns(cols));
        model.CustomRowHeight.Value = 32;   // every grid in the benchmark has 32 px rows
        _ = SiteJs.BenchHooks(json => Filter(model, json));
        return Main(Id("main"), Class("p-4"),
            Div(Id("grid"), Attr("data-checksum", GridDemoData.Checksum(1000)), Style("width:1200px;height:600px"),
                new BzDataGrid<Stock> { Model = model, Toolbar = false, StatusBar = false, Animate = false, AriaLabel = "Benchmark grid" }.Render()));
    }

    /// <summary>The benchmark's columns: the 16 of the dataset, then numeric ones up to <paramref name="count"/>, all 150 px.</summary>
    public static GridColumn<Stock>[] Columns(int count)
    {
        var list = new List<GridColumn<Stock>>
        {
            W(GridColumns.Number<Stock>("id", "ID", s => s.Id, "0")),
            W(GridColumns.Text<Stock>("name", "Name", s => s.Name)),
            W(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)),
            W(GridColumns.Text<Stock>("sector", "Sector", s => s.Sector)),
            W(GridColumns.Text<Stock>("country", "Country", s => s.Country)),
            W(GridColumns.Number<Stock>("price", "Price", s => s.Price)),
            W(GridColumns.Number<Stock>("change", "Change %", s => s.Change)),
            W(GridColumns.Number<Stock>("volume", "Volume", s => s.Volume, "N0")),
            W(GridColumns.Number<Stock>("mcap", "Market cap", s => s.MarketCap, "N0")),
            W(GridColumns.Number<Stock>("pe", "P/E", s => s.Pe)),
            W(GridColumns.Date<Stock>("listed", "Listed", s => s.Listed)),
            W(GridColumns.Date<Stock>("updated", "Updated", s => s.Updated, "yyyy-MM-dd HH:mm")),
            W(GridColumns.Boolean<Stock>("active", "Active", s => s.Active)),
            W(GridColumns.Number<Stock>("rating", "Rating", s => s.Rating, "0")),
            W(GridColumns.Status<Stock>("status", "Status", s => s.Status)),
            W(GridColumns.Number<Stock>("score", "Score", s => s.Score, "0")),
        };
        for (var k = 16; k < count; k++)
        {
            var kk = k;
            var id = "c" + k.ToString(CultureInfo.InvariantCulture);
            list.Add(W(GridColumns.Number<Stock>(id, "C" + k.ToString(CultureInfo.InvariantCulture), s => GridDemoData.Extra(s.Id, kk))));
        }

        return list.ToArray();
    }

    private static GridColumn<Stock> W(GridColumn<Stock> c) => new(c) { Width = 150 };

    /// <summary>
    /// The harness's filter specs, a JSON array of {"field","op","value"} where op is "contains" (text)
    /// or "gt" (number), replacing the current filters. Parsed by hand: the shape is fixed and tiny.
    /// </summary>
    private static void Filter(GridModel<Stock> model, string json)
    {
        model.ClearFilters();
        foreach (var part in json.Split('}'))
        {
            var field = Value(part, "field");
            var op = Value(part, "op");
            var value = Value(part, "value");
            if (field.Length == 0)
            {
                continue;
            }

            model.SetFilter(field, op == "gt"
                ? new GridFilter(field, GridFilterOp.Greater, double.Parse(value, CultureInfo.InvariantCulture))
                : new GridFilter(field, GridFilterOp.Contains, value));
        }
    }

    private static string Value(string obj, string key)
    {
        var i = obj.IndexOf("\"" + key + "\":", StringComparison.Ordinal);
        if (i < 0)
        {
            return "";
        }

        var s = obj.Substring(i + key.Length + 3).TrimStart();
        if (s.StartsWith('"'))
        {
            return s.Substring(1, s.IndexOf('"', 1) - 1);
        }

        var end = s.IndexOfAny([',', '}', ']']);
        return (end < 0 ? s : s.Substring(0, end)).Trim();
    }
}
