using System.Diagnostics;
using System.Globalization;
using BlaizioNw.Plot;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// BzPlot (src/BlaizioNw.Plot): a chart for millions of points. Four live demos, each generated in
/// WebAssembly as the page opens: a million-point time series with a navigator (and a switch up to ten
/// million), a quarter of a million scatter points, a live stream, and twenty years of daily bars.
/// The ids here are what tests/e2e/site.mjs and bench/plot.mjs drive.
/// </summary>
public static class PlotPage
{
    private static readonly int[] Sizes = [100_000, 1_000_000, 10_000_000];
    private static readonly int[] ScatterSizes = [250_000, 1_000_000];
    private static readonly int[] Rates = [100, 1_000];

    private const string Usage = """
        using BlaizioNw.Plot;
        using BlaizioNw.Plot.Browser;

        // Where the app builds its services:
        new Services().AddBlaizio().AddBlaizioPlot();

        var plot = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Navigator = true };
        var sensor = plot.Add(new PlotSeries("Sensor A"));
        sensor.SetData(times, values);          // millions of points: x ascending, any spacing

        var live = plot.Add(new PlotSeries("Live", PlotKind.Area) { MaxPoints = 2_000_000 });
        live.Append(newTimes, newValues);        // only the new points are uploaded

        // In a component; the plot fills its parent's height.
        Div(Class("h-96"), new BzPlot { Model = plot }.Render());
        """;

    public static Node Build()
    {
        SiteJs.SetTitle("Plot - BlaizioNw");
        return Main(Id("main"), Class("mx-auto w-full max-w-7xl flex-1 px-4 py-10 sm:px-6 lg:py-14"),
            Div(Class("mb-8 flex max-w-3xl flex-col gap-3"),
                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "New") }.Render(),
                H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), "Plot"),
                P(Class("m-0 text-lg text-muted-foreground"),
                    "A chart for millions of points, built on NetWasm.UI. C# keeps the data and decides what each frame draws; ",
                    "WebGL2 draws it. Every chart below was generated in WebAssembly as the page opened. ",
                    "Scroll to zoom, drag to pan, Shift and drag to zoom to a box, double-click to see everything.")),
            TimeSeries(),
            Div(Class("mt-10 grid gap-10 lg:grid-cols-2"), Scatter(), Live()),
            Bars(),
            Features(),
            BenchmarkSection(),
            UsageBlock());
    }

    // ---- 1. a million points, up to ten million ----------------------------------------------------

    private static Node TimeSeries()
    {
        var m = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Y = new PlotAxis { Label = "°C" }, Navigator = true };
        var a = m.Add(new PlotSeries("Sensor A"));
        var b = m.Add(new PlotSeries("Sensor B", PlotKind.Area) { Baseline = 0 });
        var size = new Signal<int>(Sizes[1]);
        var timing = new Signal<string>("");

        void Load(int total)
        {
            var watch = Stopwatch.StartNew();
            var (ax, ay) = PlotDemoData.Sensor(total / 2, 1, 21, 1);
            var (bx, by) = PlotDemoData.Sensor(total / 2, 2, 8, 0.6);
            var generated = watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            a.Take(ax, ay);
            b.Take(bx, by);
            var loaded = watch.Elapsed.TotalMilliseconds;
            size.Value = total;
            timing.Value = string.Create(CultureInfo.InvariantCulture,
                $"Generated in {generated:0} ms; levels of detail built and uploaded to the GPU in {loaded:0} ms.");
            m.ResetView(0);
        }

        Load(size.Peek());

        return Section(Attr("aria-labelledby", "plot-ts-title"),
            Div(Class("mb-3 flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1"),
                    H2(Id("plot-ts-title"), Class("m-0 text-xl font-semibold tracking-tight"),
                        Text(() => $"{Short(size.Value)} points, one per second")),
                    P(Class("m-0 text-sm text-muted-foreground"), "Two sensors over days of readings. Drag the handle in the strip below to move through them.")),
                Div([Class("inline-flex gap-1 rounded-lg border border-border p-0.5"), Attr("role", "group"), Attr("aria-label", "Points"),
                    .. Sizes.Select(n => (Content)Choice("plot-size-" + Short(n).ToLowerInvariant(), Short(n), () => size.Value == n, () => Load(n)))])),
            Div(Id("plot-ts"), Class("h-[30rem] rounded-xl border border-border p-3"),
                new BzPlot { Model = m, AriaLabel = "Two sensors' readings over time" }.Render()),
            StatusLine("plot-ts-status", m, timing));
    }

    // ---- 2. scatter ------------------------------------------------------------------------------

    private static Node Scatter()
    {
        var m = new PlotModel { ZoomBoth = true };
        var s = m.Add(new PlotSeries("Clusters", PlotKind.Scatter) { PointSize = 2.5, Groups = ["North", "East", "Band", "Core", "South"] });
        var size = new Signal<int>(ScatterSizes[0]);

        void Load(int n)
        {
            var (x, y, g) = PlotDemoData.Clusters(n, 7);
            s.Take(x, y, g);
            size.Value = n;
            m.ResetView(0);
        }

        Load(size.Peek());
        return Section(Attr("aria-labelledby", "plot-scatter-title"),
            Div(Class("mb-3 flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1"),
                    H2(Id("plot-scatter-title"), Class("m-0 text-xl font-semibold tracking-tight"), Text(() => $"{Short(size.Value)} scatter points")),
                    P(Class("m-0 text-sm text-muted-foreground"), "Both axes zoom. Hover a point; hide a cluster in the legend.")),
                Div([Class("inline-flex gap-1 rounded-lg border border-border p-0.5"), Attr("role", "group"), Attr("aria-label", "Points"),
                    .. ScatterSizes.Select(n => (Content)Choice("plot-scatter-" + Short(n).ToLowerInvariant(), Short(n), () => size.Value == n, () => Load(n)))])),
            Div(Id("plot-scatter"), Class("h-[24rem] rounded-xl border border-border p-3"),
                new BzPlot { Model = m, AriaLabel = "Points in five clusters" }.Render()),
            StatusLine("plot-scatter-status", m, null));
    }

    // ---- 3. live ---------------------------------------------------------------------------------

    private static Node Live()
    {
        var m = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, FollowWindow = 10_000 };
        var series = new[]
        {
            m.Add(new PlotSeries("Channel 1") { MaxPoints = 2_000_000, LineWidth = 1.25 }),
            m.Add(new PlotSeries("Channel 2") { MaxPoints = 2_000_000, LineWidth = 1.25 }),
            m.Add(new PlotSeries("Channel 3") { MaxPoints = 2_000_000, LineWidth = 1.25 }),
        };
        var running = new Signal<bool>(true);
        var rate = new Signal<int>(Rates[1]);
        var received = new Signal<long>(0);
        var rng = new Random(3);
        var t = PlotDemoData.Start;
        var x = Array.Empty<double>();
        var y = Array.Empty<double>();
        var walk = new double[series.Length];
        const double Tick = 16;

        SetInterval(() =>
        {
            if (!running.Peek())
            {
                return;
            }

            var k = rate.Peek();
            if (x.Length != k)
            {
                x = new double[k];
                y = new double[k];
            }

            for (var j = 0; j < k; j++)
            {
                x[j] = t + j * Tick / k;
            }

            for (var s = 0; s < series.Length; s++)
            {
                for (var j = 0; j < k; j++)
                {
                    var time = (x[j] - PlotDemoData.Start) / 1000;
                    walk[s] = walk[s] * 0.9995 + PlotDemoData.Gauss(rng) * 0.02;
                    y[j] = s * 3 + Math.Sin(time * (1.3 + s * 0.7)) * 1.2 + Math.Sin(time * 11 + s) * 0.3 + walk[s] + PlotDemoData.Gauss(rng) * 0.08;
                }

                series[s].Append(x, y);
            }

            t += Tick;
            received.Value += (long)k * series.Length;
        }, (int)Tick);

        return Section(Attr("aria-labelledby", "plot-live-title"),
            Div(Class("mb-3 flex flex-wrap items-end justify-between gap-3"),
                Div(Class("flex flex-col gap-1"),
                    H2(Id("plot-live-title"), Class("m-0 text-xl font-semibold tracking-tight"), "Live"),
                    P(Class("m-0 text-sm text-muted-foreground"),
                        Text(() => $"{rate.Value * 3 * 60:N0} points a second, the last 10 seconds in view. ")),
                    P(Id("plot-live-received"), Class("m-0 text-sm text-muted-foreground"), Text(() => $"{received.Value:N0} received"))),
                Div(Class("flex flex-wrap gap-2"),
                    Div([Class("inline-flex gap-1 rounded-lg border border-border p-0.5"), Attr("role", "group"), Attr("aria-label", "Rate"),
                        .. Rates.Select(r => (Content)Choice("plot-rate-" + r, $"{r * 3:N0}/frame", () => rate.Value == r, () => rate.Value = r))]),
                    Toggle("plot-live-pause", () => running.Value ? "Pause" : "Resume", () => !running.Value, () => running.Value = !running.Peek()),
                    Toggle("plot-live-follow", () => "Follow", () => m.Following.Value, () =>
                    {
                        if (!m.Following.Peek())
                        {
                            m.ResetView();
                        }
                        else
                        {
                            m.Following.Value = false;
                        }
                    }))),
            Div(Id("plot-live"), Class("h-[24rem] rounded-xl border border-border p-3"),
                new BzPlot { Model = m, AriaLabel = "Three live channels" }.Render()),
            StatusLine("plot-live-status", m, null));
    }

    // ---- 4. bars ---------------------------------------------------------------------------------

    private static Node Bars()
    {
        var m = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Y = new PlotAxis { Format = v => v.ToString("0.0", CultureInfo.InvariantCulture) } };
        var s = m.Add(new PlotSeries("Daily orders", PlotKind.Bar));
        var (x, y) = PlotDemoData.Daily(20 * 365, 11);
        s.Take(x, y);
        return Section(Class("mt-10"), Attr("aria-labelledby", "plot-bars-title"),
            Div(Class("mb-3 flex flex-col gap-1"),
                H2(Id("plot-bars-title"), Class("m-0 text-xl font-semibold tracking-tight"), "Twenty years of daily bars"),
                P(Class("m-0 text-sm text-muted-foreground"), "7,300 bars. Zoomed out, each pixel shows the highest and lowest day it covers; zoom in to see the weekends.")),
            Div(Id("plot-bars"), Class("h-[18rem] rounded-xl border border-border p-3"),
                new BzPlot { Model = m, AriaLabel = "Daily orders over twenty years" }.Render()));
    }

    // ---- shared pieces ---------------------------------------------------------------------------

    private static Node StatusLine(string id, PlotModel m, Signal<string>? timing) =>
        P(Id(id), Class("mt-2 min-h-6 text-sm text-muted-foreground tabular-nums"), Attr("aria-live", "off"),
            Text(() =>
            {
                var s = m.Stats.Value;
                var stats = s.Fps > 0
                    ? string.Create(CultureInfo.InvariantCulture, $"{s.Fps:0} fps · {s.FrameMs:0.0} ms to draw a frame · {s.Vertices:N0} vertices drawn")
                    : s.Vertices > 0 ? string.Create(CultureInfo.InvariantCulture, $"{s.Vertices:N0} vertices drawn") : "";
                var t = timing?.Value ?? "";
                return t.Length > 0 && stats.Length > 0 ? t + " " + stats : t + stats;
            }));

    private static Node Choice(string id, string label, Func<bool> on, Action pick) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Ghost,
            Attributes =
            [
                Id(id),
                Class(() => on() ? "bg-secondary text-secondary-foreground" : "text-muted-foreground"),
                Attr("aria-pressed", () => on() ? "true" : "false"),
            ],
            OnClick = () =>
            {
                if (!on())
                {
                    pick();
                }
            },
            ChildContent = new Slot(() => label),
        }.Render();

    private static Node Toggle(string id, Func<string> label, Func<bool> on, Action toggle) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Outline,
            Attributes =
            [
                Id(id),
                Class(() => on() ? "border-primary text-primary" : ""),
                Attr("aria-pressed", () => on() ? "true" : "false"),
            ],
            OnClick = toggle,
            ChildContent = new Slot(() => Text(label)),
        }.Render();

    private static string Short(int n) => n >= 1_000_000 ? $"{n / 1_000_000}M" : $"{n / 1_000}K";

    private static Node Features() =>
        Section(Class("mt-14 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), Attr("aria-label", "What it does"),
            Feature("Levels of detail", "Each series keeps a pyramid of its lowest and highest points per bucket. A frame draws the level whose bucket fits in a pixel: the shape of the line with every spike kept, from a few thousand vertices at any size."),
            Feature("C# decides, WebGL draws", "The data never leaves C# as anything but float32 vertices, uploaded once. On each new view C# picks the level and the range in microseconds, and the GPU draws it. Zooming moves no data."),
            Feature("Smooth zoom and pan", "The wheel, a drag, a pinch, a box, the arrow keys and + and -: all eased per frame. The y axis follows the visible points unless you move it yourself."),
            Feature("Live data", "Appending uploads only the new points and the buckets they touch. The live chart takes 180,000 points a second and stays on the newest ten seconds."),
            Feature("Line, area, scatter, bars", "Scatter points are coloured by group, with the legend hiding groups; bars and areas share a baseline. Hover finds the nearest point through a grid index, so a million points answer at once."),
            Feature("In the theme", "Series take --chart-1 to --chart-5; the grid, the axes and the tooltip take the theme's own tokens. Switch the theme: the canvas follows."));

    private static Node Feature(string title, string body) =>
        Div(Class("flex flex-col gap-2 rounded-2xl border border-border p-5"),
            H3(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), body));

    private static Node BenchmarkSection() =>
        Section(Class("mt-14 flex max-w-4xl flex-col gap-4"), Attr("aria-labelledby", "plot-bench"),
            H2(Id("plot-bench"), Class("m-0 text-2xl font-bold tracking-tight"), "Against other chart libraries"),
            P(Class("m-0 text-muted-foreground"), PlotBenchmark.Summary),
            Div(Class("overflow-x-auto rounded-xl border border-border"),
                Table(Class("w-full border-collapse text-sm"),
                    Thead(Tr([Class("border-b border-border text-left"),
                        .. PlotBenchmark.Header.Select(h => (Content)Th(Class("px-3 py-2 font-medium whitespace-nowrap"), h))])),
                    Tbody([.. PlotBenchmark.Rows.Select(r => (Content)Tr([Class("border-b border-border last:border-0"),
                        .. r.Select((c, i) => (Content)Td(Class(i == 0 ? "px-3 py-2 font-medium whitespace-nowrap" : "px-3 py-2 tabular-nums whitespace-nowrap"), c))]))]))),
            P(Class("m-0 text-sm text-muted-foreground"), PlotBenchmark.Method));

    private static Node UsageBlock() =>
        Section(Class("mt-14 flex max-w-3xl flex-col gap-4"), Attr("aria-labelledby", "plot-use"),
            H2(Id("plot-use"), Class("m-0 text-2xl font-bold tracking-tight"), "Use it"),
            P(Class("m-0 text-muted-foreground"),
                "Add the NuGet package ", Code("BlaizioNw.Plot.Browser"), " to the browser app (", Code("dotnet add package BlaizioNw.Plot.Browser --prerelease"),
                "; it brings ", Code("BlaizioNw.Plot"), "). Its stylesheet and script come with it; inside BlaizioNw it takes the theme with nothing to configure."),
            new BzCodeBlock
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCodeBlockHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockTitle { ChildContent = new Slot(() => "Plot.cs") },
                            new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                        }),
                    },
                    new BzCodeBlockContent { Code = Usage, Language = "csharp" },
                }),
            }.Render());
}
