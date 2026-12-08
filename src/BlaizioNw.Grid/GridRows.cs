using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Grid;

/// <summary>Where the visible columns are: the left pins, the centre (which scrolls) and the right pins.</summary>
internal sealed class GridLayout<TRow>
{
    public const double CheckWidth = 40;

    public GridLayout(GridModel<TRow> m, IReadOnlyList<GridColumn<TRow>> visible, bool checkboxes)
    {
        Visible = visible;
        var left = new List<GridColumn<TRow>>();
        var centre = new List<GridColumn<TRow>>();
        var right = new List<GridColumn<TRow>>();
        foreach (var c in visible)
        {
            (m.PinOf(c) == GridPin.Left ? left : m.PinOf(c) == GridPin.Right ? right : centre).Add(c);
        }

        Left = left;
        Centre = centre;
        Right = right;
        CheckW = checkboxes ? CheckWidth : 0;
        ColOffset = checkboxes ? 1 : 0;

        LeftX = new double[left.Count];
        var x = CheckW;
        for (var i = 0; i < left.Count; i++)
        {
            LeftX[i] = x;
            x += m.WidthOf(left[i]);
        }

        LeftW = x;
        Prefix = new double[centre.Count + 1];
        for (var i = 0; i < centre.Count; i++)
        {
            Prefix[i + 1] = Prefix[i] + m.WidthOf(centre[i]);
        }

        CentreW = Prefix[centre.Count];
        RightX = new double[right.Count];
        x = 0;
        for (var i = 0; i < right.Count; i++)
        {
            RightX[i] = x;
            x += m.WidthOf(right[i]);
        }

        RightW = x;
        Widths = new double[visible.Count];
        for (var i = 0; i < visible.Count; i++)
        {
            Widths[i] = m.WidthOf(visible[i]);
        }
    }

    public IReadOnlyList<GridColumn<TRow>> Visible { get; }
    public IReadOnlyList<GridColumn<TRow>> Left { get; }
    public IReadOnlyList<GridColumn<TRow>> Centre { get; }
    public IReadOnlyList<GridColumn<TRow>> Right { get; }
    public double[] LeftX { get; }
    public double[] RightX { get; }
    public double[] Prefix { get; }
    public double[] Widths { get; }
    public double LeftW { get; }
    public double CentreW { get; }
    public double RightW { get; }
    public double CheckW { get; }

    /// <summary>1 when the checkbox column comes first (aria-colindex counts it).</summary>
    public int ColOffset { get; }

    public double TotalW => LeftW + CentreW + RightW;

    /// <summary>Which part a visible column is in: 0 left, 1 centre, 2 right; and its x within that part.</summary>
    public (int Pane, double X, double W) Place(int visibleCol)
    {
        if (visibleCol < Left.Count)
        {
            return (0, LeftX[visibleCol], Widths[visibleCol]);
        }

        var j = visibleCol - Left.Count;
        if (j < Centre.Count)
        {
            return (1, Prefix[j], Widths[visibleCol]);
        }

        var k = j - Centre.Count;
        return (2, k < RightX.Length ? RightX[k] : 0, visibleCol < Widths.Length ? Widths[visibleCol] : 0);
    }
}

/// <summary>A pooled row: the display row it shows follows the window; its element never changes.</summary>
internal sealed class RowSlot
{
    public RowSlot(int index, Func<int, int> itemAt)
    {
        Index = index;
        Item = new Computed<int>(() => itemAt(Row.Value));
        Source = new Computed<int>(() => Item.Value is var v && v >= 0 ? v : -1);
    }

    public int Index { get; }

    /// <summary>The display row shown, or -1 for none.</summary>
    public Signal<int> Row { get; } = new(-1);

    /// <summary>The shown item: a source index (&gt;= 0), a group's id complemented (&lt; 0 and &gt; int.MinValue), or int.MinValue for none.</summary>
    public Computed<int> Item { get; }

    /// <summary>The source index shown, or -1.</summary>
    public Computed<int> Source { get; }

    /// <summary>Changes when the values this slot shows change (an edit of its row; any edit for a group row).</summary>
    public Signal<int> Data { get; } = new(0);
}

/// <summary>A pooled centre column: the centre column index it shows follows the window.</summary>
internal sealed class ColSlot
{
    public ColSlot(int index) => Index = index;

    public int Index { get; }

    /// <summary>The centre column shown, or -1 for none.</summary>
    public Signal<int> Col { get; } = new(-1);
}

internal static class Px
{
    public static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    public static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
}
