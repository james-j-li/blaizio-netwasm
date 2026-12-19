using System.Globalization;
using System.Text;

namespace Ssr;

public sealed record Order(int Id, string Customer, string Product, int Quantity, decimal Price);

/// <summary>Where the orders page reads its orders: the server reads them directly, the browser over HTTP.</summary>
public interface IOrderSource
{
    Task<IReadOnlyList<Order>> LoadAsync(CancellationToken ct);
}

/// <summary>
/// The orders as text, one per line, for the keyed resource that carries them from the server render to
/// the browser (and for the API): no reflection-based JSON in the Wasm app.
/// </summary>
public static class OrderText
{
    public static string Serialize(IReadOnlyList<Order> orders)
    {
        var sb = new StringBuilder();
        foreach (var o in orders)
        {
            sb.Append(o.Id.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(o.Customer).Append('\t').Append(o.Product).Append('\t')
              .Append(o.Quantity.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(o.Price.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        return sb.ToString();
    }

    public static IReadOnlyList<Order> Deserialize(string text)
    {
        var list = new List<Order>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.Split('\t');
            list.Add(new Order(
                int.Parse(f[0], CultureInfo.InvariantCulture), f[1], f[2],
                int.Parse(f[3], CultureInfo.InvariantCulture), decimal.Parse(f[4], CultureInfo.InvariantCulture)));
        }

        return list;
    }
}
