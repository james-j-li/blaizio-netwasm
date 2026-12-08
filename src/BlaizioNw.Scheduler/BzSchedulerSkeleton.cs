using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// A stand-in for the timeline while its schedule loads: a header strip and <see cref="Rows"/> rows, each
/// with a name and two or three rounded bars at different places, all Blaizio skeleton blocks (a shimmer
/// that stops under reduced motion). It fills its parent, as the timeline does; announced once as
/// "Loading the schedule".
/// </summary>
/// <example><code>
/// Div(Class("flex h-[34rem] flex-col"), loading ? new BzSchedulerSkeleton() : chrome.View(model))
/// </code></example>
public sealed class BzSchedulerSkeleton : Component
{
    /// <summary>How many rows to draw.</summary>
    public int Rows { get; set; } = 10;

    /// <summary>What a screen reader hears.</summary>
    public string Label { get; set; } = "Loading the schedule";

    protected override Node Build()
    {
        var rows = new Content[Math.Max(0, Rows)];
        for (var r = 0; r < rows.Length; r++)
        {
            rows[r] = Row(r);
        }

        return Div([
            Attr("role", "status"),
            Attr("aria-busy", "true"),
            Attr("aria-label", Label),
            Attr("data-slot", "scheduler-skeleton"),
            Splat(Attributes, "bz-scheduler-skeleton"),
            Div(
                Class("bz-scheduler-skeleton-head"),
                Attr("aria-hidden", "true"),
                Div(Class("bz-scheduler-skeleton-label"), Block("width:4.5rem;height:0.625rem")),
                Div(
                    Class("bz-scheduler-skeleton-ticks"),
                    Block("width:5rem;height:0.625rem"),
                    Block("width:3.5rem;height:0.625rem"),
                    Block("width:3.5rem;height:0.625rem"),
                    Block("width:3.5rem;height:0.625rem"))),
            Div([Class("bz-scheduler-skeleton-rows"), Attr("aria-hidden", "true"), .. rows]),
        ]);
    }

    private static Content Row(int r)
    {
        var bars = new List<Content>(3);
        foreach (var (left, width) in Bars(r))
        {
            bars.Add(Block(string.Create(CultureInfo.InvariantCulture, $"left:{left}%;width:{width}%"), "bz-scheduler-skeleton-bar"));
        }

        var name = 45 + (r * 37 % 40);
        return Div(
            Class("bz-scheduler-skeleton-row"),
            Div(Class("bz-scheduler-skeleton-label"), Block(string.Create(CultureInfo.InvariantCulture, $"width:{name}%;height:0.75rem"))),
            Div([Class("bz-scheduler-skeleton-lane"), .. bars]));
    }

    /// <summary>Two or three bars per row, spread out differently on each (a fixed pattern, so it never flickers).</summary>
    internal static IReadOnlyList<(int Left, int Width)> Bars(int row)
    {
        var count = row % 3 == 1 ? 3 : 2;
        var list = new List<(int, int)>(count);
        var at = 2 + (row * 29 % 23);
        for (var i = 0; i < count; i++)
        {
            var width = 10 + ((row * 13 + i * 17) % 16);
            if (at + width > 98)
            {
                break;
            }

            list.Add((at, width));
            at += width + 6 + ((row * 7 + i * 11) % 14);
        }

        return list;
    }

    private static Content Block(string style, string? @class = null) => new BzSkeleton
    {
        Attributes = [Style(style), @class is null ? Spread() : Class(@class)],
    };
}
