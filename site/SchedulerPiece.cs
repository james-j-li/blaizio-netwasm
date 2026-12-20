using NetWasm.Splitting;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using Scheduling.Demos;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The scheduler's pages and the dashboard example (the two users of the scheduler), compiled into a piece of
/// their own: with NetWasmCodeSplitting the publish cuts the code reachable only from the LazyModule.LoadAsync
/// lambda below into BlaizioNw.Site.scheduler.lazy.wasm, so every other page downloads about 1.5 MB (gzip) less
/// before it is interactive (bench/results/site-download-2026-12-19.md). A page of the piece opened directly is
/// loaded before the app starts (Program.Start), so its first render still equals the prerendered HTML; a page
/// reached from another one shows "Loading" until the piece arrives. Without splitting (dotnet run, the tests)
/// LoadAsync runs the lambda at once.
/// </summary>
internal static class SchedulerPiece
{
    private const string Piece = "scheduler";

    // Filled by the piece: the only references to its pages, so nothing in the main module reaches them.
    private static Func<string, RouteParams?, Node>? _build;
    private static readonly Signal<bool> Loaded = new(false);
    private static Task? _loading;

    /// <summary>Whether a page path (with or without the site's base) is one of the piece's pages.</summary>
    public static bool Wants(string path) => Under(path, "/scheduler") || Under(path, DashboardExample.Base);

    private static bool Under(string path, string prefix)
    {
        var at = path.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (at < 0) return false;
        var end = at + prefix.Length;
        return end == path.Length || path[end] is '/' or '.' or '?' or '#';
    }

    public static Task LoadAsync() => _loading ??= Load();

    private static async Task Load()
    {
        try
        {
            await LazyModule.LoadAsync(Piece, () => { _build = Build; });
        }
        catch
        {
            // A failed load (the network dropped) leaves the piece unloaded; the next visit to one of its pages tries again.
            _loading = null;
            throw;
        }
        Loaded.Value = true;
    }

    /// <summary>The page <paramref name="key"/> names, or a status line that becomes it once the piece has loaded.</summary>
    public static Node Page(string key, RouteParams? match = null)
    {
        if (_build is { } build) return build(key, match);
        _ = LoadAsync();
        return Div(Class("contents"), When(() => Loaded.Value,
            () => _build!(key, match),
            () => Div(Class("mx-auto w-full max-w-6xl px-4 py-10 text-sm text-muted-foreground sm:px-6"), Attr("role", "status"), "Loading the scheduler")));
    }

    private static Node Build(string key, RouteParams? match) => key switch
    {
        "home" => SchedulerPage.Build(),
        "data" => SchedulerDataPage.Build(),
        "calendar" => SchedulerCalendarPage.Build(),
        "event-dialog" => SchedulerEventDialogPage.Build(),
        "assistant" => SchedulerAssistantPage.Build(),
        "my" => SchedulerMyPage.Build(),
        "showcase" => SchedulerShowcasePage.Build(),
        "demos" => SchedulerDemosPage.Build(),
        "demo" => match is not null && DemoCatalog.Find(match.Get("id")) is { } demo ? SchedulerDemoPage.Build(demo) : NotFoundPage.Build(),
        "dashboard" => DashboardExample.Build(),
        _ => NotFoundPage.Build(),
    };
}
