using System;
using System.Collections.Generic;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid.Charts;

/// <summary>How the chart panel draws its data.</summary>
public enum GridChartKind
{
    /// <summary>A line per value column over x.</summary>
    Line,

    /// <summary>A filled area per value column over x.</summary>
    Area,

    /// <summary>Bars: one per category (summed) when x is text, else one per row.</summary>
    Bar,

    /// <summary>A dot per row at (x, value).</summary>
    Scatter,

    /// <summary>The first value column's share per category (summed); row counts when there is no value column.</summary>
    Pie,
}

/// <summary>
/// What a <see cref="BzGridChartPanel{TRow}"/> charts. Every part is a signal, so the panel follows a
/// change at once, and an app can drive it (a preset chart, a saved view).
/// </summary>
public sealed class GridChartSpec
{
    /// <summary>The kind of chart.</summary>
    public Signal<GridChartKind> Kind { get; } = new(GridChartKind.Line);

    /// <summary>
    /// The column along x, by id. A number or date column is a scale (rows sorted by it); a text,
    /// status or boolean column is categories (values summed per category). Null is the row order.
    /// </summary>
    public Signal<string?> XColumn { get; } = new(null);

    /// <summary>The value columns, by id; columns that are not numbers are skipped.</summary>
    public Signal<IReadOnlyList<string>> YColumns { get; } = new(Array.Empty<string>());

    /// <summary>
    /// Chart the selected cell range (its number columns as series, its rows in view order) rather
    /// than <see cref="YColumns"/> over every filtered row.
    /// </summary>
    public Signal<bool> FromRange { get; } = new(false);
}
