using System;
using System.Collections.Generic;

namespace BlaizioNw.Grid;

/// <summary>What a column holds, which decides its formatting, alignment, editor and filter.</summary>
public enum GridColumnKind { Text, Number, Currency, Percent, Date, Boolean, Status, Progress, Custom }

/// <summary>Where a column is pinned: it stays in view while the rest scrolls sideways.</summary>
public enum GridPin { None, Left, Right }

/// <summary>A summary of a column's numbers over a group or all filtered rows.</summary>
public enum GridAggregate { None, Sum, Avg, Min, Max, Count }

/// <summary>Row height: 28, 36 or 44 px.</summary>
public enum GridDensity { Compact, Normal, Comfy }

/// <summary>How many rows may be selected.</summary>
public enum GridSelectionMode { None, Single, Multiple }

/// <summary>How a row selection combines with the current one.</summary>
public enum GridSelect { Replace, Toggle, Range }

/// <summary>Modifier keys. <see cref="Ctrl"/> is Ctrl or Cmd.</summary>
[Flags]
public enum GridMods { None = 0, Shift = 1, Ctrl = 2, Alt = 4 }

/// <summary>A filter's comparison. <see cref="In"/> takes an <c>IReadOnlyCollection&lt;string&gt;</c>.</summary>
public enum GridFilterOp { Contains, Equals, NotEquals, StartsWith, EndsWith, Less, LessOrEqual, Greater, GreaterOrEqual, Between, In, IsTrue, IsFalse, IsEmpty }

/// <summary>One key of a multi-column sort.</summary>
public readonly record struct GridSort(string ColumnId, bool Descending);

/// <summary>A filter on one column. Text comparisons ignore ASCII case.</summary>
public sealed record GridFilter(string ColumnId, GridFilterOp Op, object? Value = null, object? Value2 = null);

/// <summary>A cell by display row and visible-column index.</summary>
public readonly record struct GridCell(int Row, int Col);

/// <summary>A rectangle of cells, normalized (Row0 &lt;= Row1, Col0 &lt;= Col1) and inclusive.</summary>
public readonly record struct GridRange(int Row0, int Col0, int Row1, int Col1)
{
    /// <summary>The range between two corners, in any order.</summary>
    public static GridRange Between(GridCell a, GridCell b) =>
        new(Math.Min(a.Row, b.Row), Math.Min(a.Col, b.Col), Math.Max(a.Row, b.Row), Math.Max(a.Col, b.Col));

    public int Rows => Row1 - Row0 + 1;
    public int Cols => Col1 - Col0 + 1;
    public bool Contains(int row, int col) => row >= Row0 && row <= Row1 && col >= Col0 && col <= Col1;
}

/// <summary>A displayed row: a leaf (SourceIndex &gt;= 0, GroupId = -1) or a group header (SourceIndex = -1).</summary>
public readonly record struct GridViewRow(int SourceIndex, int GroupId, int Level)
{
    public bool IsGroup => SourceIndex < 0;
}

/// <summary>A group header's facts.</summary>
public sealed record GridGroupInfo(int Id, int Level, string ColumnId, string Key, int LeafCount, bool Expanded);

/// <summary>One edited value, as recorded for undo.</summary>
public sealed record GridEdit(int SourceIndex, string ColumnId, object? Old, object? New);

/// <summary>The cell being edited, the text in its editor and its validation error.</summary>
public sealed record GridEditSession(GridCell Cell, string Text, string? Error);

/// <summary>How <see cref="GridModel{TRow}.ToCsv"/> writes. RawValues writes invariant values rather than displayed text.</summary>
public sealed record GridCsvOptions(bool Headers = true, bool AllColumns = false, bool RawValues = true, char Separator = ',');
