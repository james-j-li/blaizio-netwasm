using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ChartSection
{
    public const string Title = "Chart";

    private sealed record Month(string Name, double Desktop, double Mobile);

    private sealed record Browser(string Name, double Visitors);

    private static readonly Month[] Months =
    [
        new("Jan", 186, 80), new("Feb", 305, 200), new("Mar", 237, 120),
        new("Apr", 73, 190), new("May", 209, 130), new("Jun", 214, 140),
    ];

    private static readonly Browser[] Browsers =
    [
        new("Chrome", 275), new("Safari", 200), new("Firefox", 187), new("Edge", 173), new("Other", 90),
    ];

    private const string Card = "width:26rem;padding:1rem;border:1px solid var(--border);border-radius:.75rem";

    public static Node Build()
    {
        var months = new Signal<IReadOnlyList<Month>>(Months);
        var shift = 0;

        return Div(Style("display:flex;flex-wrap:wrap;gap:1.5rem;align-items:flex-start"),
            Div(Style(Card),
                new BzChart<Month>
                {
                    Attributes = [Id("chart-bar")],
                    Data = months,
                    Label = m => m.Name,
                    AriaLabel = "Visitors by month",
                    Series =
                    [
                        new BzChartBarSeries<Month> { Name = "Desktop", Value = m => m.Desktop },
                        new BzChartBarSeries<Month> { Name = "Mobile", Value = m => m.Mobile },
                    ],
                    Grid = new BzChartGrid(),
                    XAxis = new BzChartXAxis(),
                    YAxis = new BzChartYAxis(),
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend(),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("chart-shuffle"), Style("margin-top:.75rem")],
                    OnClick = () =>
                    {
                        shift++;
                        months.Value = Months.Select((m, i) => m with { Desktop = Months[(i + shift) % Months.Length].Desktop }).ToArray();
                    },
                    ChildContent = new Slot(() => "New data"),
                }),
            Div(Style(Card),
                new BzChart<Month>
                {
                    Attributes = [Id("chart-area")],
                    Data = Months,
                    Label = m => m.Name,
                    Stacked = true,
                    Series =
                    [
                        new BzChartAreaSeries<Month> { Name = "Mobile", Value = m => m.Mobile, Curved = true, Gradient = true },
                        new BzChartAreaSeries<Month> { Name = "Desktop", Value = m => m.Desktop, Curved = true, Gradient = true },
                    ],
                    Grid = new BzChartGrid { Vertical = true },
                    XAxis = new BzChartXAxis(),
                    YAxis = new BzChartYAxis(),
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend { Position = ChartLegendPosition.Top },
                }),
            Div(Style(Card),
                new BzChart<Month>
                {
                    Attributes = [Id("chart-scatter")],
                    Data = Months.OrderBy(m => m.Mobile).ToArray(),
                    XValue = m => m.Mobile,
                    Series =
                    [
                        new BzChartScatterSeries<Month> { Name = "Desktop", Value = m => m.Desktop },
                        new BzChartLineSeries<Month> { Name = "Trend", Value = m => m.Mobile * 1.2, Color = "var(--chart-4)" },
                    ],
                    Grid = new BzChartGrid { Vertical = true },
                    XAxis = new BzChartXAxis(),
                    YAxis = new BzChartYAxis(),
                    Tooltip = new BzChartTooltip(),
                }),
            Div(Style(Card),
                new BzPieChart<Browser>
                {
                    Attributes = [Id("chart-pie")],
                    Data = Browsers,
                    Label = b => b.Name,
                    Value = b => b.Visitors,
                    InnerRadius = 0.6,
                    AriaLabel = "Visitors by browser",
                    CenterContent = new Slot(() => new Content[]
                    {
                        Span(Style("font-size:1.5rem;font-weight:700"), Browsers.Sum(b => b.Visitors).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        Span(Style("font-size:.75rem;color:var(--muted-foreground)"), "Visitors"),
                    }),
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend(),
                }),
            Div(Style(Card),
                new BzRadarChart<Month>
                {
                    Attributes = [Id("chart-radar")],
                    Data = Months,
                    Label = m => m.Name,
                    AriaLabel = "Desktop and mobile visitors by month",
                    Series =
                    [
                        new BzRadarSeries<Month> { Name = "Desktop", Value = m => m.Desktop },
                        new BzRadarSeries<Month> { Name = "Mobile", Value = m => m.Mobile },
                    ],
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend(),
                }),
            Div(Style(Card),
                new BzRadialBarChart<Browser>
                {
                    Attributes = [Id("chart-radial")],
                    Data = Browsers,
                    Label = b => b.Name,
                    Value = b => b.Visitors,
                    AriaLabel = "Visitors by browser",
                    Tooltip = new BzChartTooltip(),
                    Legend = new BzChartLegend(),
                }));
    }
}
