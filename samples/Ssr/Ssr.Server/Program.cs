using Microsoft.AspNetCore.ResponseCompression;
using Ssr;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["text/javascript", "application/wasm"]);
});

// One store for the process (read-only data); each render resolves it from the request's scope.
builder.Services.AddSingleton<IOrderSource, OrderStore>();
// The schedule's jobs, sized by --events (20,000 by default: about a job a week for each of 100 people in ten teams).
builder.Services.AddSingleton<ICrewScheduleSource>(new CrewStore(builder.Configuration.GetValue("events", 20000), DateTime.Today));
// Server rendering: concurrent renders, each with its own state, up to a limit (the defaults: 64 at once, a queue of 256).
builder.Services.AddNetWasmUI();

var app = builder.Build();
app.UseResponseCompression();

// The API, mapped before the pages: the browser calls it for loads after the first.
app.MapGet("/api/orders", async (IOrderSource orders, CancellationToken ct) =>
    Results.Text(OrderText.Serialize(await orders.LoadAsync(ct)), "text/plain"));
app.MapGet("/api/schedule", async (string? team, ICrewScheduleSource store, CancellationToken ct) =>
    Results.Text(CrewSchedule.Write(await store.LoadAsync(team ?? "1", ct)), "text/plain"));
app.MapFallback("/api/{**path}", () => Results.NotFound());

// The schedule page rendered in the browser only, for comparison: the client's shell, as a static host would serve it.
var shell = Path.Combine(AppContext.BaseDirectory, "client", "index.html");
app.MapGet("/schedule/csr", () => Results.File(shell, "text/html"));

// Every other extension-less path: AppRoot rendered at that path into the client's index.html, with the
// "orders" resource's value in the page. The client's files are served from the output's client folder.
app.MapNetWasmUI<AppRoot>();

app.Run();

/// <summary>The orders, read directly on the server (a database would go here). Honors the token.</summary>
internal sealed class OrderStore : IOrderSource
{
    private static readonly string[] Customers = ["Acme", "Globex", "Initech", "Umbrella", "Hooli", "Stark"];
    private static readonly string[] Products = ["Widget", "Gadget", "Sprocket", "Gizmo"];

    private static readonly IReadOnlyList<Order> All = Enumerable.Range(1, 200)
        .Select(i => new Order(i, Customers[i % Customers.Length], Products[i * 7 % Products.Length], 1 + i * 13 % 40, 5m + i * 37 % 300 / 4m))
        .ToList();

    public async Task<IReadOnlyList<Order>> LoadAsync(CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return All;
    }
}
