using System.Runtime.InteropServices.JavaScript;
using BlaizioNw.Browser;
using BlaizioNw.Grid.Browser;
using NetWasm.UI;
using NetWasm.UI.Browser;

namespace Ssr.Client;

public static partial class Program
{
    public static void Main()
    {
    }

    /// <summary>
    /// The page passes its origin: the orders API is on the same server. The first load of the "orders"
    /// resource reads the value the server sent with the page, so hydrating makes no request.
    /// </summary>
    [JSExport("start")]
    public static void Start(string origin) =>
        BrowserApp.Start(
            new AppRoot(),
            new Services()
                .AddBlaizio()
                .AddBlaizioGrid()
                .Add<IOrderSource>(new HttpOrderSource(new HttpClient { BaseAddress = new Uri(origin + "/") })),
            "#app");
}

/// <summary>The orders over HTTP, for loads after the first (a refetch or a client-side visit).</summary>
internal sealed class HttpOrderSource(HttpClient http) : IOrderSource
{
    public async Task<IReadOnlyList<Order>> LoadAsync(CancellationToken ct) =>
        OrderText.Deserialize(await http.GetStringAsync("api/orders", ct).ConfigureAwait(false));
}
