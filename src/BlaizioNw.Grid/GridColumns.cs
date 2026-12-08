using System;

namespace BlaizioNw.Grid;

/// <summary>
/// Columns of each kind in one line. To adjust one, copy it: <c>new GridColumn&lt;Row&gt;(GridColumns.Text&lt;Row&gt;(...)) { Width = 200 }</c>.
/// </summary>
public static class GridColumns
{
    public static GridColumn<T> Text<T>(string id, string title, Func<T, string?> get) =>
        new(id, title, GridColumnKind.Text) { Text = get, Searchable = true };

    public static GridColumn<T> Number<T>(string id, string title, Func<T, double> get, string format = "N2") =>
        new(id, title, GridColumnKind.Number) { Number = get, Format = format, Width = 120 };

    /// <summary>An amount in <paramref name="currency"/> (an ISO code: USD, EUR, GBP, JPY, CNY; others are written after the number).</summary>
    public static GridColumn<T> Currency<T>(string id, string title, Func<T, double> get, string currency = "USD") =>
        new(id, title, GridColumnKind.Currency) { Number = get, Format = currency, Width = 120 };

    /// <summary>A fraction shown as a percentage: 0.125 is 12.5%.</summary>
    public static GridColumn<T> Percent<T>(string id, string title, Func<T, double> get, string format = "P1") =>
        new(id, title, GridColumnKind.Percent) { Number = get, Format = format, Width = 100 };

    public static GridColumn<T> Date<T>(string id, string title, Func<T, DateTime?> get, string format = "yyyy-MM-dd") =>
        new(id, title, GridColumnKind.Date) { Date = get, Format = format, Width = 120 };

    public static GridColumn<T> Boolean<T>(string id, string title, Func<T, bool> get) =>
        new(id, title, GridColumnKind.Boolean) { Bool = get, Width = 90 };

    /// <summary>A badge; <paramref name="tone"/> maps the text to positive, negative, warning or info.</summary>
    public static GridColumn<T> Status<T>(string id, string title, Func<T, string?> get, Func<string, string?>? tone = null) =>
        new(id, title, GridColumnKind.Status)
        {
            Text = get,
            Tone = tone is null ? null : r => get(r) is { } v ? tone(v) : null,
            Groupable = true,
            Width = 120,
        };

    /// <summary>A bar from 0 to <paramref name="max"/>.</summary>
    public static GridColumn<T> Progress<T>(string id, string title, Func<T, double> get, double max = 100) =>
        new(id, title, GridColumnKind.Progress) { Number = get, Max = max, Format = "N0", Width = 140 };
}
