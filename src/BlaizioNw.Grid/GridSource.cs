using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BlaizioNw.Grid;

/// <summary>The rows a grid shows. Raise <see cref="Changed"/> after values or the row count change.</summary>
public interface IGridSource<TRow>
{
    int Count { get; }
    TRow this[int index] { get; }
    event Action? Changed;
}

/// <summary>A grid source over a list held in memory.</summary>
public sealed class GridListSource<TRow> : IGridSource<TRow>
{
    private IReadOnlyList<TRow> _rows;

    public GridListSource(IReadOnlyList<TRow> rows) => _rows = rows ?? throw new ArgumentNullException(nameof(rows));

    public int Count => _rows.Count;

    public TRow this[int index] => _rows[index];

    public event Action? Changed;

    /// <summary>Replaces the rows.</summary>
    public void Reset(IReadOnlyList<TRow> rows)
    {
        _rows = rows ?? throw new ArgumentNullException(nameof(rows));
        Changed?.Invoke();
    }

    /// <summary>Says the rows' values changed in place.</summary>
    public void NotifyChanged() => Changed?.Invoke();
}

/// <summary>What a server row model is asked for. (The types exist now; a server row model comes later.)</summary>
public sealed record GridRequest(int Start, int Count, IReadOnlyList<GridSort> Sorts, IReadOnlyList<GridFilter> Filters, string Search, IReadOnlyList<string> GroupBy);

/// <summary>A page of rows from a server row model.</summary>
public sealed record GridPage<TRow>(IReadOnlyList<TRow> Rows, int TotalCount);

/// <summary>Fetches rows from a server. Planned; the grid does not call it yet.</summary>
public interface IGridRowProvider<TRow>
{
    ValueTask<GridPage<TRow>> Fetch(GridRequest request, CancellationToken ct);
}
