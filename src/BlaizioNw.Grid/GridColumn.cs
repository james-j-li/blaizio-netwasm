using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

/// <summary>
/// A column: how to read a row's value, how to show it, and what the person may do with it. The
/// typed accessor for the column's kind is the fast path (Number for Number, Currency, Percent and
/// Progress; Date for Date; Bool for Boolean; Text for the rest); <see cref="Display"/> overrides the text shown.
/// </summary>
public sealed class GridColumn<TRow>
{
    public GridColumn(string id, string title, GridColumnKind kind = GridColumnKind.Text)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Title = title ?? id;
        Kind = kind;
    }

    /// <summary>
    /// A copy of <paramref name="other"/>, so a column from <see cref="GridColumns"/> can be adjusted:
    /// <c>new GridColumn&lt;Row&gt;(GridColumns.Number&lt;Row&gt;("price", "Price", r =&gt; r.Price)) { Width = 90 }</c>.
    /// </summary>
    public GridColumn(GridColumn<TRow> other, string? id = null, string? title = null)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        Id = id ?? other.Id;
        Title = title ?? other.Title;
        Kind = other.Kind;
        Text = other.Text;
        Number = other.Number;
        Date = other.Date;
        Bool = other.Bool;
        Format = other.Format;
        Display = other.Display;
        Width = other.Width;
        MinWidth = other.MinWidth;
        MaxWidth = other.MaxWidth;
        Pin = other.Pin;
        Hidden = other.Hidden;
        Align = other.Align;
        Sortable = other.Sortable;
        Filterable = other.Filterable;
        Resizable = other.Resizable;
        Reorderable = other.Reorderable;
        Groupable = other.Groupable;
        Searchable = other.Searchable;
        Aggregate = other.Aggregate;
        Set = other.Set;
        Validate = other.Validate;
        Options = other.Options;
        Tone = other.Tone;
        Cell = other.Cell;
        HeaderExtra = other.HeaderExtra;
        Max = other.Max;
    }

    public string Id { get; }
    public string Title { get; }
    public GridColumnKind Kind { get; }

    public Func<TRow, string?>? Text { get; init; }
    /// <summary>The value as a number; NaN means empty.</summary>
    public Func<TRow, double>? Number { get; init; }
    public Func<TRow, DateTime?>? Date { get; init; }
    public Func<TRow, bool>? Bool { get; init; }

    /// <summary>A .NET format string (N2, P1, yyyy-MM-dd), or a currency code for Currency columns.</summary>
    public string? Format { get; init; }

    /// <summary>The text shown, when the kind's formatting is not wanted.</summary>
    public Func<TRow, string>? Display { get; init; }

    public double Width { get; init; } = 140;
    public double MinWidth { get; init; } = 60;
    public double MaxWidth { get; init; } = 800;
    public GridPin Pin { get; init; }
    public bool Hidden { get; init; }

    /// <summary>"start", "center" or "end". Number kinds align to the end unless this is set otherwise.</summary>
    public string Align { get; init; } = "start";

    public bool Sortable { get; init; } = true;
    public bool Filterable { get; init; } = true;
    public bool Resizable { get; init; } = true;
    public bool Reorderable { get; init; } = true;
    public bool Groupable { get; init; }

    /// <summary>Whether the quick search looks in this column.</summary>
    public bool Searchable { get; init; }

    /// <summary>The summary shown in group rows and the status bar.</summary>
    public GridAggregate Aggregate { get; init; }

    /// <summary>Writes an edited value; a column with one is editable.</summary>
    public Action<TRow, object?>? Set { get; init; }

    /// <summary>Checks an edited value; returns the error text, or null when it is fine.</summary>
    public Func<TRow, object?, string?>? Validate { get; init; }

    /// <summary>The choices of a select editor and a set filter.</summary>
    public IReadOnlyList<string>? Options { get; init; }

    /// <summary>"positive", "negative", "warning" or "info", written to the cell's data-tone.</summary>
    public Func<TRow, string?>? Tone { get; init; }

    /// <summary>Builds a cell's content once per pooled cell; it follows <see cref="GridCellContext{TRow}.SourceIndex"/>.</summary>
    public Func<GridCellContext<TRow>, Node>? Cell { get; init; }

    /// <summary>Content under the header's title (a histogram, a summary bar).</summary>
    public Func<GridHeaderContext<TRow>, Node>? HeaderExtra { get; init; }

    /// <summary>The value a Progress column shows as full.</summary>
    public double Max { get; init; } = 100;

    internal bool IsNumeric => Kind is GridColumnKind.Number or GridColumnKind.Currency or GridColumnKind.Percent or GridColumnKind.Progress
        || (Kind is GridColumnKind.Custom or GridColumnKind.Status && Number is not null && Text is null);

    internal bool IsDate => Kind == GridColumnKind.Date || (Date is not null && Text is null && Number is null);

    internal bool IsBool => Kind == GridColumnKind.Boolean || (Bool is not null && Text is null && Number is null && Date is null);

    internal bool Editable => Set is not null;

    /// <summary>The alignment actually used: numbers and dates end-aligned unless the column says otherwise.</summary>
    internal string EffectiveAlign => Align != "start" ? Align
        : IsNumeric && Kind != GridColumnKind.Progress ? "end"
        : Kind == GridColumnKind.Boolean ? "center"
        : "start";
}

/// <summary>What a column's <see cref="GridColumn{TRow}.Cell"/> factory gets: the slot's row follows scrolling.</summary>
public sealed class GridCellContext<TRow>
{
    private readonly IReadOnlySignal<int> _source;

    internal GridCellContext(GridModel<TRow> model, GridColumn<TRow> column, IReadOnlySignal<int> source)
    {
        Model = model;
        Column = column;
        _source = source;
    }

    public GridModel<TRow> Model { get; }
    public GridColumn<TRow> Column { get; }

    /// <summary>The row the slot shows, by source index; -1 when the slot is empty or holds a group row.</summary>
    public IReadOnlySignal<int> SourceIndex => _source;

    /// <summary>A reactive read of the slot's row: re-runs when the slot moves to another row or a value changes.</summary>
    public Func<T> Bind<T>(Func<TRow, T> read, T empty)
    {
        var model = Model;
        var source = _source;
        return () =>
        {
            var i = source.Value;
            _ = model.DataVersion.Value;
            return i >= 0 && i < model.Source.Count ? read(model.Source[i]) : empty;
        };
    }
}

/// <summary>What a column's <see cref="GridColumn{TRow}.HeaderExtra"/> factory gets.</summary>
public sealed class GridHeaderContext<TRow>
{
    internal GridHeaderContext(GridModel<TRow> model, GridColumn<TRow> column)
    {
        Model = model;
        Column = column;
    }

    public GridModel<TRow> Model { get; }
    public GridColumn<TRow> Column { get; }
}
