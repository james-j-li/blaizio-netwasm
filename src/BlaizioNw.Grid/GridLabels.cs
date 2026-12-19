// Every word BzDataGrid and the chart add-on (BlaizioNw.Grid.Charts) show or read out, in one place, so an app can put
// the grid in its own language, as ChatLabels does for BzChat.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace BlaizioNw.Grid;

/// <summary>
/// The words <see cref="BzDataGrid{TRow}"/> uses: the toolbar, the column menu and filters, the status bar, the context
/// menu, edit errors and what a screen reader hears; and those of the chart add-on (<c>BzGridChartPanel</c>, the Chart
/// button, the header charts). Defaults are English; set the ones you translate with an object initializer,
/// <c>new GridLabels { Undo = "Rückgängig", … }</c>, and give it to <c>BzDataGrid.Labels</c> (and to
/// <c>BzGridChartPanel.Labels</c>). The words with a number or a name in them are functions.
/// </summary>
public sealed class GridLabels
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>The English words (the defaults).</summary>
    public static GridLabels English { get; } = new();

    /// <summary>A count as the grid writes it: 1,234.</summary>
    public static string N(long n) => n.ToString("N0", Inv);

    // ---- the grid ----
    /// <summary>The grid's accessible name when <c>BzDataGrid.AriaLabel</c> is not set.</summary>
    public string Grid { get; init; } = "Data grid";

    public string NoRows { get; init; } = "No rows";

    public string NoRowsMatch { get; init; } = "No rows match";

    public string ClearFilters { get; init; } = "Clear filters";

    public string SelectRow { get; init; } = "Select row";

    public string SelectAllRows { get; init; } = "Select all rows";

    /// <summary>A group key that is empty.</summary>
    public string Blank { get; init; } = "(blank)";

    // ---- the context menu ----
    public string Copy { get; init; } = "Copy";

    public string CopyWithHeaders { get; init; } = "Copy with headers";

    public string FilterByThisValue { get; init; } = "Filter by this value";

    // ---- the toolbar ----
    public string Tools { get; init; } = "Grid tools";

    public string Search { get; init; } = "Search";

    public string SearchRows { get; init; } = "Search rows";

    public string ClearAllFilters { get; init; } = "Clear all filters";

    /// <summary>The chip that clears the filters: "1 filter", "3 filters".</summary>
    public Func<int, string> FilterCount { get; init; } = n => N(n) + (n == 1 ? " filter" : " filters");

    public string Group { get; init; } = "Group";

    /// <summary>The Group button while rows are grouped: "Group (2)".</summary>
    public Func<int, string> GroupCount { get; init; } = n => "Group (" + N(n) + ")";

    public string GroupRowsBy { get; init; } = "Group rows by";

    public string ExpandAll { get; init; } = "Expand all";

    public string CollapseAll { get; init; } = "Collapse all";

    public string Ungroup { get; init; } = "Ungroup";

    public string Columns { get; init; } = "Columns";

    public string ShowColumns { get; init; } = "Show columns";

    public string ShowAll { get; init; } = "Show all";

    public string RowDensity { get; init; } = "Row density";

    public string Compact { get; init; } = "Compact";

    public string Normal { get; init; } = "Normal";

    public string Comfortable { get; init; } = "Comfortable";

    /// <summary>A density button's accessible name: "Compact rows".</summary>
    public Func<string, string> DensityRows { get; init; } = density => density + " rows";

    public string Undo { get; init; } = "Undo";

    public string Redo { get; init; } = "Redo";

    public string ExportCsv { get; init; } = "Export CSV";

    /// <summary>The Export button's short text.</summary>
    public string Export { get; init; } = "Export";

    // ---- the status bar ----
    /// <summary>All rows show: "1 row", "1,234 rows".</summary>
    public Func<long, string> Rows { get; init; } = n => N(n) + (n == 1 ? " row" : " rows");

    /// <summary>A filter or search hides some: "12 of 1,234 rows".</summary>
    public Func<long, long, string> RowsOf { get; init; } = (shown, total) => N(shown) + " of " + N(total) + " rows";

    /// <summary>Added while grouped: " in 4 groups".</summary>
    public Func<long, string> InGroups { get; init; } = n => " in " + N(n) + " groups";

    public Func<long, string> Selected { get; init; } = n => N(n) + " selected";

    /// <summary>The selected range: "Count 12".</summary>
    public Func<long, string> Count { get; init; } = n => "Count " + N(n);

    /// <summary>The selected numbers (sum, average, min, max, already written short) and the count text.</summary>
    public Func<string, string, string, string, string, string> Aggregates { get; init; } =
        (sum, avg, min, max, count) => "Sum " + sum + " · Avg " + avg + " · Min " + min + " · Max " + max + " · " + count;

    public string Pages { get; init; } = "Pages";

    public string PreviousPage { get; init; } = "Previous page";

    public string NextPage { get; init; } = "Next page";

    /// <summary>"Page 2 of 9".</summary>
    public Func<int, int, string> PageOf { get; init; } = (page, pages) => "Page " + page.ToString(Inv) + " of " + pages.ToString(Inv);

    // ---- the column header and its menu ----
    /// <summary>The header's mark while edited rows wait for the next sort or filter.</summary>
    public string EditedRowsStay { get; init; } = "Edited rows stay where they are until the next sort or filter";

    /// <summary>A column's filter button, and the title of its filter form: "Filter Price".</summary>
    public Func<string, string> FilterColumn { get; init; } = title => "Filter " + title;

    /// <summary>A column's menu button: "Price column menu".</summary>
    public Func<string, string> ColumnMenu { get; init; } = title => title + " column menu";

    public string SortAscending { get; init; } = "Sort ascending";

    public string SortDescending { get; init; } = "Sort descending";

    public string ClearSort { get; init; } = "Clear sort";

    /// <summary>The menu item that opens the filter form.</summary>
    public string FilterMenu { get; init; } = "Filter…";

    public string ClearFilter { get; init; } = "Clear filter";

    /// <summary>"Group by Price".</summary>
    public Func<string, string> GroupBy { get; init; } = title => "Group by " + title;

    public string PinLeft { get; init; } = "Pin left";

    public string PinRight { get; init; } = "Pin right";

    public string Unpin { get; init; } = "Unpin";

    public string Autosize { get; init; } = "Autosize";

    public string HideColumn { get; init; } = "Hide column";

    // ---- the filter form ----
    public string Condition { get; init; } = "Condition";

    public string Contains { get; init; } = "Contains";

    public string EqualsTo { get; init; } = "Equals";

    public string NotEquals { get; init; } = "Does not equal";

    public string StartsWith { get; init; } = "Starts with";

    public string EndsWith { get; init; } = "Ends with";

    public string IsEmpty { get; init; } = "Is empty";

    public string Between { get; init; } = "Between";

    public string Value { get; init; } = "Value";

    /// <summary>The second value of Between.</summary>
    public string And { get; init; } = "And";

    public string Any { get; init; } = "Any";

    public string Yes { get; init; } = "Yes";

    public string No { get; init; } = "No";

    public string All { get; init; } = "All";

    public string None { get; init; } = "None";

    public string Clear { get; init; } = "Clear";

    public string Apply { get; init; } = "Apply";

    // ---- editing ----
    public string EnterNumber { get; init; } = "Enter a number";

    public string EnterDate { get; init; } = "Enter a date as yyyy-mm-dd";

    public string EnterYesOrNo { get; init; } = "Enter yes or no";

    public Func<IReadOnlyList<string>, string> ChooseOneOf { get; init; } = options => "Choose one of: " + string.Join(", ", options);

    // ---- what a screen reader hears as the active cell moves ----
    /// <summary>"Price, column header".</summary>
    public Func<string, string> ColumnHeader { get; init; } = title => title + ", column header";

    /// <summary>A group row: its key (or <see cref="Blank"/>), its row count and whether it is open.</summary>
    public Func<string, long, bool, string> GroupRow { get; init; } =
        (key, rows, expanded) => "Group " + key + ", " + N(rows) + " rows, " + (expanded ? "expanded" : "collapsed");

    /// <summary>A cell: its row number (from 1), its column's title and its text.</summary>
    public Func<long, string, string, string> Cell { get; init; } = (row, title, text) => "Row " + row.ToString(Inv) + ", " + title + ", " + text;

    // ---- the chart add-on (BlaizioNw.Grid.Charts) ----
    /// <summary>The toolbar button that opens the chart panel, and the panel's name without a title.</summary>
    public string Chart { get; init; } = "Chart";

    public string ChartButtonTitle { get; init; } = "Chart the selection or columns";

    /// <summary>The panel's name: "Chart: Price by Date".</summary>
    public Func<string, string> ChartOf { get; init; } = title => "Chart: " + title;

    public string CloseChart { get; init; } = "Close chart";

    /// <summary>A chart-type button: "Line chart".</summary>
    public Func<string, string> KindChart { get; init; } = kind => kind + " chart";

    public string ChartType { get; init; } = "Chart type";

    /// <summary>The chart's data choice (the selection, or columns).</summary>
    public string Data { get; init; } = "Data";

    public string Selection { get; init; } = "Selection";

    public string XAxis { get; init; } = "X axis";

    public string RowOrder { get; init; } = "Row order";

    public string Values { get; init; } = "Values";

    public string ChartThis { get; init; } = "Chart this";

    /// <summary>A header histogram's name before it has counted: "Distribution of Price".</summary>
    public Func<string, string> DistributionOf { get; init; } = title => "Distribution of " + title;

    /// <summary>A header histogram's name when the rows hold no value: "Distribution of Price: no values".</summary>
    public Func<string, string> DistributionEmpty { get; init; } = title => "Distribution of " + title + ": no values";

    /// <summary>A header histogram's name: the title, how many values, the lowest and the highest (written as the column writes them).</summary>
    public Func<string, long, string, string, string> DistributionRange { get; init; } =
        (title, values, min, max) => "Distribution of " + title + ": " + N(values) + " values from " + min + " to " + max;

    /// <summary>A header summary bar's name while it has no text: "Summary of Status".</summary>
    public Func<string, string> SummaryOf { get; init; } = title => "Summary of " + title;
}
