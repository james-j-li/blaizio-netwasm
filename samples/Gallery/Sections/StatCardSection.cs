using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class StatCardSection
{
    public const string Title = "Stat Card";

    public static Node Build() => Div(Class("grid gap-4 sm:grid-cols-3"),
        new BzStatCard
        {
            Label = "Revenue",
            Value = "$48,210",
            Delta = "12.4%",
            Trend = Trend.Up,
            DeltaLabel = "vs last month",
            Sparkline = [12, 14, 13, 17, 16, 19, 22, 21, 25],
            Attributes = [Id("stat-revenue")],
        },
        new BzStatCard
        {
            Label = "Error rate",
            Value = "0.42%",
            Delta = "0.08pt",
            Trend = Trend.Up,
            UpIsGood = false,
            DeltaLabel = "vs last week",
            Sparkline = [3, 2, 4, 3, 5, 4, 6],
        },
        new BzStatCard
        {
            Label = "Active users",
            Value = "2,318",
            Delta = "0%",
            DeltaLabel = "no change",
            Footer = new Slot(() => "Updated a minute ago"),
        });
}
