using BlaizioNw.Grid;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Ssr;

/// <summary>
/// A data grid over orders loaded through a keyed resource: the server loads them (directly, from its
/// OrderStore) and sends them with the page, so the browser hydrates without requesting them again.
/// </summary>
public static class OrdersPage
{
    public static Node Build()
    {
        var source = Inject<IOrderSource>();
        var orders = Resource.Create("orders", source.LoadAsync, OrderText.Serialize, OrderText.Deserialize);
        return Div(Class("flex flex-col gap-4"),
            H1(Id("title"), Class("text-2xl font-semibold"), "Orders"),
            When(() => orders.Value is not null,
                () => Div(Id("orders"), Style("height:420px"), new BzDataGrid<Order> { Model = Model(orders.Value!), AriaLabel = "Orders" }),
                () => P(Id("loading"), "Loading orders...")));
    }

    private static GridModel<Order> Model(IReadOnlyList<Order> orders) =>
        new(new GridListSource<Order>(orders.ToList()),
        [
            new(GridColumns.Number<Order>("id", "Order", o => o.Id, "0")) { Width = 90 },
            GridColumns.Text<Order>("customer", "Customer", o => o.Customer),
            GridColumns.Text<Order>("product", "Product", o => o.Product),
            GridColumns.Number<Order>("quantity", "Qty", o => o.Quantity, "N0"),
            GridColumns.Currency<Order>("price", "Price", o => (double)o.Price),
        ]);
}
