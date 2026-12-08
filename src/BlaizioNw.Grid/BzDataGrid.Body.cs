using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid;

// The rows: pooled row elements, each with pinned cells (built per column) and pooled centre cells;
// the range and active-cell overlays; the editor.
public sealed partial class BzDataGrid<TRow>
{
    private Node RenderRow(RowSlot rs)
    {
        var m = _m;
        return Div(
            Class(() => RowClass(rs)),
            Attr("role", "row"),
            Attr("data-slot", "grid-row"),
            Attr("aria-rowindex", () => rs.Row.Value >= 0 && rs.Item.Value != int.MinValue ? Px.I(rs.Row.Value + 2) : null),
            Attr("aria-selected", () =>
            {
                if (m.Selection.Mode == GridSelectionMode.None)
                {
                    return null;
                }

                _ = m.Selection.RowsVersion.Value;
                var src = rs.Source.Value;
                return src < 0 ? null : m.Selection.IsRowSelected(src) ? "true" : "false";
            }),
            Attr("aria-expanded", () => GroupOf(rs) is { } g ? (g.Expanded ? "true" : "false") : null),
            Attr("aria-level", () =>
            {
                var item = rs.Item.Value;
                if (item == int.MinValue || m.GroupBy.Value.Count == 0)
                {
                    return null;
                }

                var r = rs.Row.Value;
                return Px.I(m.RowAt(r).Level + 1);
            }),
            Attr("data-src", () => rs.Source.Value is var s && s >= 0 ? Px.I(s) : null),
            Style(() =>
            {
                var r = rs.Row.Value;
                if (r < 0 || rs.Item.Value == int.MinValue)
                {
                    return "display:none";
                }

                // top, not a transform: a transform would make each row a stacking context, and the
                // pinned parts must stack above the centre's range overlay.
                return "top:" + Px.F((r - _rowStart.Value) * m.RowHeight) + "px";
            }),
            GroupLabel(rs),
            Div(
                Class("bz-grid-pin bz-grid-pin-l"),
                Style(() => "width:" + Px.F(_layout.Value.LeftW) + "px"),
                m.Selection.Checkboxes ? CheckCell(rs) : Spread(),
                Each(() => _layout.Value.Left, c => c.Id, c => PinnedCell(rs, c))),
            Div(
                Class("bz-grid-centre"),
                Style(() => "width:" + Px.F(_layout.Value.CentreW) + "px"),
                Each(() => ColSlotList(), cs => cs.Index, cs => CentreCell(rs, cs))),
            Div(
                Class("bz-grid-pin bz-grid-pin-r"),
                Style(() => "width:" + Px.F(_layout.Value.RightW) + "px"),
                Each(() => _layout.Value.Right, c => c.Id, c => PinnedCell(rs, c))));
    }

    private string RowClass(RowSlot rs)
    {
        var item = rs.Item.Value;
        var r = rs.Row.Value;
        var cls = "bz-grid-row";
        if (item < 0 && item != int.MinValue)
        {
            cls += " is-group";
        }

        if ((r & 1) == 1)
        {
            cls += " is-odd";
        }

        return cls;
    }

    private GridGroupInfo? GroupOf(RowSlot rs)
    {
        var item = rs.Item.Value;
        if (item >= 0 || item == int.MinValue)
        {
            return null;
        }

        return _m.GroupAt(rs.Row.Value);
    }

    private Node GroupLabel(RowSlot rs)
    {
        var m = _m;
        return Div(
            Class("bz-grid-glabel"),
            Attr("aria-hidden", "true"),
            Style(() => GroupOf(rs) is { } g ? "--bz-grid-level:" + Px.I(g.Level) : "display:none"),
            Span(Class("bz-grid-gtoggle"), Attr("data-toggle", ""), Text(() => GroupOf(rs) is { Expanded: true } ? "▾" : "▸")),
            Span(Class("bz-grid-gkey"), Text(() => GroupOf(rs) is { } g ? GroupTitle(g) : "")),
            Span(Class("bz-grid-gcount"), Text(() => GroupOf(rs) is { } g ? g.LeafCount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "")));
    }

    private string GroupTitle(GridGroupInfo g)
    {
        var c = _m.FindColumn(g.ColumnId);
        return (c?.Title ?? g.ColumnId) + ": " + (g.Key.Length == 0 ? "(blank)" : g.Key);
    }

    private Node CheckCell(RowSlot rs)
    {
        var m = _m;
        return Div(
            Class("bz-grid-cell bz-grid-check"),
            Attr("role", "gridcell"),
            Attr("aria-colindex", "1"),
            Attr("data-check", ""),
            Style("left:0;width:" + Px.F(GridLayout<TRow>.CheckWidth) + "px"),
            Span(
                Class("bz-grid-checkbox"),
                Attr("role", "checkbox"),
                Attr("aria-label", "Select row"),
                Attr("aria-checked", () =>
                {
                    _ = m.Selection.RowsVersion.Value;
                    var s = rs.Source.Value;
                    return s >= 0 && m.Selection.IsRowSelected(s) ? "true" : "false";
                }),
                _host is null ? OnClick(() =>
                {
                    if (rs.Row.Peek() >= 0)
                    {
                        Press("x", rs.Row.Peek(), -1, GridMods.None);
                    }
                }) : Spread()));
    }

    /// <summary>A pinned column's cell: always rendered, its column fixed.</summary>
    private Node PinnedCell(RowSlot rs, GridColumn<TRow> c)
    {
        var m = _m;
        Func<int> index = () => _layout.Value.Visible is var v ? IndexIn(v, c) : -1;
        var custom = c.Cell is { } factory ? factory(new GridCellContext<TRow>(m, c, rs.Source)) : null;
        return Div(
            Attr("role", "gridcell"),
            Attr("id", CellId(rs.Index, IndexIn(_layout.Value.Visible, c), false, 0)),
            Attr("aria-colindex", () => Px.I(index() + 1 + _layout.Value.ColOffset)),
            Attr("data-col", c.Id),
            c.Editable ? Spread() : Attr("aria-readonly", "true"),
            Class(CellClass(c)),
            Attr("data-tone", () => Tone(rs, c)),
            Style(() =>
            {
                var l = _layout.Value;
                var i = index();
                var (_, x, w) = i >= 0 ? l.Place(i) : (0, 0, 0);
                return "left:" + Px.F(x) + "px;width:" + Px.F(w) + "px";
            }),
            Span(Class("bz-grid-v"), Style(() => ValueStyle(rs, c)), Text(() => CellText(rs, c))),
            custom is null ? Spread() : custom);
    }

    /// <summary>A pooled centre cell: shows whichever centre column its slot holds.</summary>
    private Node CentreCell(RowSlot rs, ColSlot cs)
    {
        var m = _m;
        Func<GridColumn<TRow>?> column = () =>
        {
            var j = cs.Col.Value;
            var l = _layout.Value;
            return j >= 0 && j < l.Centre.Count ? l.Centre[j] : null;
        };
        return Div(
            Attr("role", "gridcell"),
            Attr("id", CellId(rs.Index, 0, true, cs.Index)),
            Attr("aria-colindex", () => cs.Col.Value is var j && j >= 0 ? Px.I(_layout.Value.Left.Count + j + 1 + _layout.Value.ColOffset) : null),
            Attr("data-col", () => column()?.Id),
            Class(() => column() is { } c ? CellClass(c) : "bz-grid-cell is-off"),
            Attr("data-tone", () => column() is { } c ? Tone(rs, c) : null),
            Style(() =>
            {
                var j = cs.Col.Value;
                var l = _layout.Value;
                if (j < 0 || j >= l.Centre.Count)
                {
                    return "display:none";
                }

                return "left:" + Px.F(l.Prefix[j]) + "px;width:" + Px.F(l.Prefix[j + 1] - l.Prefix[j]) + "px";
            }),
            Span(Class("bz-grid-v"), Style(() => column() is { } c ? ValueStyle(rs, c) : null), Text(() => column() is { } c ? CellText(rs, c) : "")),
            // A column's own cell content is built when the slot starts showing that column.
            Each(() => column() is { Cell: not null } c ? new[] { c } : Array.Empty<GridColumn<TRow>>(), c => c.Id, c => Span(Class("bz-grid-custom"), c.Cell!(new GridCellContext<TRow>(m, c, rs.Source)))));
    }

    private static int IndexIn(IReadOnlyList<GridColumn<TRow>> list, GridColumn<TRow> c)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], c))
            {
                return i;
            }
        }

        return -1;
    }

    private static string CellClass(GridColumn<TRow> c) =>
        "bz-grid-cell k-" + KindName(c.Kind) + " a-" + c.EffectiveAlign + (c.Editable ? " is-editable" : "") + (c.Cell is not null ? " has-custom" : "");

    private static string KindName(GridColumnKind k) => k switch
    {
        GridColumnKind.Number => "number",
        GridColumnKind.Currency => "currency",
        GridColumnKind.Percent => "percent",
        GridColumnKind.Date => "date",
        GridColumnKind.Boolean => "boolean",
        GridColumnKind.Status => "status",
        GridColumnKind.Progress => "progress",
        GridColumnKind.Custom => "custom",
        _ => "text",
    };

    private string CellText(RowSlot rs, GridColumn<TRow> c)
    {
        var item = rs.Item.Value;
        if (item == int.MinValue)
        {
            return "";
        }

        _ = rs.Data.Value;
        if (item >= 0)
        {
            return c.Cell is not null ? "" : _m.GetText(item, c);
        }

        if (c.Aggregate == GridAggregate.None)
        {
            return "";
        }

        return _m.FormatAggregate(c, c.Aggregate, _m.Aggregate(c, c.Aggregate, ~item));
    }

    private string? Tone(RowSlot rs, GridColumn<TRow> c)
    {
        var item = rs.Item.Value;
        if (item < 0)
        {
            return null;
        }

        _ = rs.Data.Value;
        if (c.Tone is not null)
        {
            return _m.ToneOf(item, c);
        }

        if (c.Kind == GridColumnKind.Boolean && c.Bool is { } b)
        {
            return b(_m.Source[item]) ? "positive" : "off";
        }

        return null;
    }

    /// <summary>A progress column's fill (a CSS variable on the value).</summary>
    private string? ValueStyle(RowSlot rs, GridColumn<TRow> c)
    {
        if (c.Kind != GridColumnKind.Progress)
        {
            return null;
        }

        var item = rs.Item.Value;
        if (item < 0)
        {
            return null;
        }

        _ = rs.Data.Value;
        var v = _m.GetNumber(item, c);
        var p = double.IsNaN(v) || c.Max <= 0 ? 0 : Math.Max(0, Math.Min(100, v / c.Max * 100));
        return "--p:" + Px.F(p) + "%";
    }

    // ---- overlays ----------------------------------------------------------------------------------

    /// <summary>The range and the active cell as rectangles over the rows, one set per part (left, centre, right).</summary>
    private Node Overlays() =>
        Div(
            Class("bz-grid-ovls"),
            Attr("aria-hidden", "true"),
            Pane(0, "bz-grid-ovl bz-grid-ovl-l"),
            Pane(1, "bz-grid-ovl bz-grid-ovl-c"),
            Pane(2, "bz-grid-ovl bz-grid-ovl-r"));

    private Node Pane(int pane, string cls) =>
        Div(
            Class(cls),
            Style(() =>
            {
                var l = _layout.Value;
                var w = pane == 0 ? l.LeftW : pane == 1 ? l.CentreW : l.RightW;
                return "width:" + Px.F(w) + "px";
            }),
            Div(Class("bz-grid-range"), Style(() => RangeStyle(pane))),
            Div(Class("bz-grid-active"), Style(() => ActiveStyle(pane))),
            Each(() => EditorKeys(pane), k => k, _ => Editor()));

    /// <summary>The part of [c0, c1] in a pane, as x and width; null when none.</summary>
    private (double X, double W)? PaneSpan(int pane, int c0, int c1)
    {
        var l = _layout.Value;
        double x0 = double.MaxValue, x1 = double.MinValue;
        for (var c = c0; c <= c1 && c < l.Visible.Count; c++)
        {
            var (p, x, w) = l.Place(c);
            if (p != pane)
            {
                continue;
            }

            x0 = Math.Min(x0, x);
            x1 = Math.Max(x1, x + w);
        }

        return x0 <= x1 ? (x0, x1 - x0) : null;
    }

    private string Rect(int pane, int r0, int r1, int c0, int c1)
    {
        if (PaneSpan(pane, c0, c1) is not { } s)
        {
            return "display:none";
        }

        var rh = _m.RowHeight;
        var top = (r0 - _rowStart.Value) * rh;
        return "transform:translate(" + Px.F(s.X) + "px," + Px.F(top) + "px);width:" + Px.F(s.W) + "px;height:" + Px.F((r1 - r0 + 1) * rh) + "px";
    }

    private string RangeStyle(int pane)
    {
        if (_m.Selection.Range.Value is not { } r)
        {
            return "display:none";
        }

        var rows = _m.RowCount;
        return Rect(pane, Math.Max(0, r.Row0), Math.Min(rows - 1, r.Row1), r.Col0, r.Col1);
    }

    private string ActiveStyle(int pane)
    {
        if (_m.Selection.Active.Value is not { Row: >= 0 } a || a.Row >= _m.RowCount)
        {
            return "display:none";
        }

        return Rect(pane, a.Row, a.Row, a.Col, a.Col);
    }

    private IReadOnlyList<string> EditorKeys(int pane)
    {
        if (_m.Editing.Active.Value is not { } s)
        {
            return Array.Empty<string>();
        }

        var l = _layout.Value;
        if (s.Cell.Col >= l.Visible.Count || l.Place(s.Cell.Col).Pane != pane)
        {
            return Array.Empty<string>();
        }

        return new[] { Px.I(s.Cell.Row) + ":" + Px.I(s.Cell.Col) };
    }

    /// <summary>The editor over the active cell: a text box, a date box, or a list of the column's options.</summary>
    private Node Editor()
    {
        var m = _m;
        var session = m.Editing.Current!;
        var c = _layout.Value.Visible[session.Cell.Col];
        var errorId = _gid + "-edit-error";
        Content input;
        Element field;
        if (c.Options is { Count: > 0 } options)
        {
            var items = new List<Content>
            {
                Attr("data-slot", "grid-editor-input"),
                Attr("aria-label", c.Title),
                OnChange(e => m.Editing.Update(e.Value ?? "")),
            };
            foreach (var o in options)
            {
                var opt = o;
                items.Add(El("option", Attr("value", opt), opt == session.Text ? Attr("selected", "") : Spread(), opt));
            }

            field = Select(items.ToArray());
            input = field;
        }
        else
        {
            // A date picker for a plain date; text when the value has a time or the person started typing.
            var type = c.IsDate && c.Text is null && session.Text.Length == 10 && session.Text[4] == '-' ? "date" : "text";
            field = Input(
                Attr("data-slot", "grid-editor-input"),
                Attr("type", type),
                Attr("aria-label", c.Title),
                Attr("spellcheck", "false"),
                Attr("autocomplete", "off"),
                Attr("inputmode", c.IsNumeric ? "decimal" : "text"),
                Attr("aria-invalid", () => m.Editing.Active.Value?.Error is null ? null : "true"),
                Attr("aria-describedby", () => m.Editing.Active.Value?.Error is null ? null : errorId),
                Value(session.Text),
                OnInput(e => m.Editing.Update(e.Value ?? "")),
                OnBlur(_ =>
                {
                    if (m.Editing.Current is { } now)
                    {
                        m.Editing.Commit(now.Text);
                    }
                }));
            input = field;
        }

        OnMount(() =>
        {
            field.Focus();
        });

        return Div(
            Class("bz-grid-editor"),
            Attr("data-slot", "grid-editor"),
            Attr("data-grid-ui", ""),
            Style(() =>
            {
                if (m.Editing.Active.Value is not { } s)
                {
                    return "display:none";
                }

                var l = _layout.Value;
                if (s.Cell.Col >= l.Visible.Count)
                {
                    return "display:none";
                }

                var (_, x, w) = l.Place(s.Cell.Col);
                var top = (s.Cell.Row - _rowStart.Value) * m.RowHeight;
                return "transform:translate(" + Px.F(x) + "px," + Px.F(top) + "px);width:" + Px.F(Math.Max(w, 120)) + "px;height:" + Px.F(m.RowHeight) + "px";
            }),
            input,
            Div(
                Class("bz-grid-editor-error"),
                Attr("id", errorId),
                Attr("role", "alert"),
                Attr("hidden", () => m.Editing.Active.Value?.Error is null ? "" : null),
                Text(() => m.Editing.Active.Value?.Error ?? "")));
    }
}
