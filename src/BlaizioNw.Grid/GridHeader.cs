using System;
using System.Collections.Generic;
using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid;

// The header row: sort, the column menu, the filter popover, the resize handle and HeaderExtra.
public sealed partial class BzDataGrid<TRow>
{
    private Node Header()
    {
        var m = _m;
        var windowed = new Computed<IReadOnlyList<GridColumn<TRow>>>(() =>
        {
            var l = _layout.Value;
            var start = Math.Min(_colStart.Value, l.Centre.Count);
            var end = Math.Max(start, _colEndEff.Value);
            var list = new List<GridColumn<TRow>>(end - start);
            for (var j = start; j < end; j++)
            {
                list.Add(l.Centre[j]);
            }

            return list;
        });

        return Div(
            Class("bz-grid-head"),
            Attr("role", "row"),
            Attr("aria-rowindex", "1"),
            Attr("data-slot", "grid-head"),
            Style(() =>
            {
                foreach (var c in _layout.Value.Visible)
                {
                    if (c.HeaderExtra is not null)
                    {
                        return "--bz-grid-head-h:72px";
                    }
                }

                return null;
            }),
            Div(
                Class("bz-grid-pin bz-grid-pin-l"),
                Style(() => "width:" + Px.F(_layout.Value.LeftW) + "px"),
                m.Selection.Checkboxes ? CheckHeader() : Spread(),
                Each(() => _layout.Value.Left, c => c.Id, HeaderCell)),
            Div(
                Class("bz-grid-centre"),
                Style(() => "width:" + Px.F(_layout.Value.CentreW) + "px"),
                Each(() => windowed.Value, c => c.Id, HeaderCell)),
            Div(
                Class("bz-grid-pin bz-grid-pin-r"),
                Style(() => "width:" + Px.F(_layout.Value.RightW) + "px"),
                Each(() => _layout.Value.Right, c => c.Id, HeaderCell)));
    }

    private Node CheckHeader()
    {
        var m = _m;
        return Div(
            Class("bz-grid-hcell bz-grid-check"),
            Attr("role", "columnheader"),
            Attr("aria-colindex", "1"),
            Attr("data-check", ""),
            Style("left:0;width:" + Px.F(GridLayout<TRow>.CheckWidth) + "px"),
            Span(
                Class("bz-grid-checkbox"),
                Attr("role", "checkbox"),
                Attr("aria-label", "Select all rows"),
                Attr("aria-checked", () =>
                {
                    _ = m.Selection.RowsVersion.Value;
                    _ = m.ViewVersion.Value;
                    var n = m.Selection.SelectedRowCount;
                    return n == 0 ? "false" : n >= m.LeafCount ? "true" : "mixed";
                }),
                _host is null ? OnClick(() => Press("x", -1, -1, GridMods.None)) : Spread()));
    }

    private int VisibleIndex(GridColumn<TRow> c) => IndexIn(_layout.Value.Visible, c);

    private Node HeaderCell(GridColumn<TRow> c)
    {
        var m = _m;
        return Div(
            Attr("role", "columnheader"),
            Attr("id", HeaderId(c.Id)),
            Attr("data-col", c.Id),
            Attr("aria-colindex", () => Px.I(VisibleIndex(c) + 1 + _layout.Value.ColOffset)),
            Attr("aria-sort", () => SortOf(c.Id) is { } s ? (s.Descending ? "descending" : "ascending") : null),
            Class(() =>
            {
                var cls = "bz-grid-hcell a-" + c.EffectiveAlign;
                if (SortOf(c.Id) is not null)
                {
                    cls += " is-sorted";
                }

                if (m.FilterOf(c.Id) is not null)
                {
                    cls += " is-filtered";
                }

                if (c.Reorderable)
                {
                    cls += " is-movable";
                }

                return cls;
            }),
            Style(() =>
            {
                var l = _layout.Value;
                var i = VisibleIndex(c);
                if (i < 0)
                {
                    return "display:none";
                }

                var (_, x, w) = l.Place(i);
                return "left:" + Px.F(x) + "px;width:" + Px.F(w) + "px";
            }),
            _host is null ? OnClick(() => Press("h", -1, VisibleIndex(c), GridMods.None)) : Spread(),
            Div(
                Class("bz-grid-htop"),
                Span(Class("bz-grid-htitle"), Attr("title", c.Title), c.Title),
                Span(Class("bz-grid-hsort"), Attr("aria-hidden", "true"), Text(() => SortGlyph(c.Id))),
                Span(
                    Class("bz-grid-hstale"),
                    Attr("title", "Edited rows stay where they are until the next sort or filter"),
                    Attr("hidden", () => m.Editing.Stale.Value > 0 && SortOf(c.Id) is not null ? null : "")),
                c.Filterable ? FilterButton(c) : Spread(),
                MenuButton(c)),
            c.HeaderExtra is { } extra ? Div(Class("bz-grid-hextra"), extra(new GridHeaderContext<TRow>(m, c))) : Spread(),
            c.Resizable ? Div(Class("bz-grid-resize"), Attr("data-resize", ""), Attr("aria-hidden", "true")) : Spread());
    }

    /// <summary>When a column's menu or filter closes, the grid takes the keyboard back (not the header's hidden button).</summary>
    private void ReturnFocus(bool open)
    {
        if (!open)
        {
            After(0, () => _surface?.Focus());
        }
    }

    private GridSort? SortOf(string id)
    {
        foreach (var s in _m.Sorts.Value)
        {
            if (s.ColumnId == id)
            {
                return s;
            }
        }

        return null;
    }

    private string SortGlyph(string id)
    {
        var sorts = _m.Sorts.Value;
        for (var i = 0; i < sorts.Count; i++)
        {
            if (sorts[i].ColumnId == id)
            {
                var arrow = sorts[i].Descending ? "↓" : "↑";
                return sorts.Count > 1 ? arrow + Px.I(i + 1) : arrow;
            }
        }

        return "";
    }

    private static Node Glyph(string d) =>
        SvgEl("svg",
            Attr("viewBox", "0 0 24 24"),
            Attr("width", "14"),
            Attr("height", "14"),
            Attr("fill", "none"),
            Attr("stroke", "currentColor"),
            Attr("stroke-width", "2"),
            Attr("stroke-linecap", "round"),
            Attr("stroke-linejoin", "round"),
            Attr("aria-hidden", "true"),
            SvgEl("path", Attr("d", d)));

    internal const string FunnelPath = "M4 4h16v2.2a2 2 0 0 1 -.6 1.4l-4.4 4.4v7l-6 2v-8.5l-4.5 -4.9a2 2 0 0 1 -.5 -1.3z";
    internal const string DotsPath = "M12 5h.01M12 12h.01M12 19h.01";

    private Content FilterButton(GridColumn<TRow> c) =>
        new BzPopover
        {
            Open = FilterSignal(c.Id),
            OnOpenChange = open => ReturnFocus(open),
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Attr("type", "button"),
                        Class("bz-grid-hbtn bz-grid-hfilter"),
                        Attr("data-grid-ui", ""),
                        Attr("aria-label", "Filter " + c.Title),
                        Attr("tabindex", "-1"),
                        Splat(p.Attributes),
                        Glyph(FunnelPath))),
                },
                new BzPopoverContent
                {
                    Align = Align.Start,
                    Attributes = [Class("bz-grid-pop"), Attr("data-slot", "grid-filter"), Attr("data-grid-ui", "")],
                    ChildContent = new Slot(() => FilterForm(c)),
                },
            }),
        };

    private Content MenuButton(GridColumn<TRow> c)
    {
        var m = _m;
        var groupable = c.Groupable || c.Kind is GridColumnKind.Status or GridColumnKind.Boolean;
        return new BzDropdownMenu
        {
            Open = MenuSignal(c.Id),
            OnOpenChange = open => ReturnFocus(open),
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Attr("type", "button"),
                        Class("bz-grid-hbtn bz-grid-hmenu"),
                        Attr("data-grid-ui", ""),
                        Attr("aria-label", c.Title + " column menu"),
                        Attr("tabindex", "-1"),
                        Splat(p.Attributes),
                        Glyph(DotsPath))),
                },
                new BzDropdownMenuContent
                {
                    Attributes = [Class("bz-grid-menu"), Attr("data-slot", "grid-column-menu"), Attr("data-grid-ui", "")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDropdownMenuLabel { ChildContent = new Slot(() => c.Title) },
                        c.Sortable ? Item("Sort ascending", () => m.Sorts.Value = [new GridSort(c.Id, false)]) : Spread(),
                        c.Sortable ? Item("Sort descending", () => m.Sorts.Value = [new GridSort(c.Id, true)]) : Spread(),
                        c.Sortable ? Item("Clear sort", () => m.Sorts.Value = RemoveSort(m.Sorts.Peek(), c.Id)) : Spread(),
                        new BzDropdownMenuSeparator(),
                        c.Filterable ? Item("Filter…", () => After(0, () => FilterSignal(c.Id).Value = true)) : Spread(),
                        c.Filterable ? Item("Clear filter", () => m.SetFilter(c.Id, null)) : Spread(),
                        groupable ? Item("Group by " + c.Title, () => m.ToggleGroupBy(c.Id)) : Spread(),
                        new BzDropdownMenuSeparator(),
                        Item("Pin left", () => m.SetPin(c.Id, GridPin.Left)),
                        Item("Pin right", () => m.SetPin(c.Id, GridPin.Right)),
                        Item("Unpin", () => m.SetPin(c.Id, GridPin.None)),
                        Item("Autosize", () => m.AutoSize(c.Id)),
                        Item("Hide column", () => m.SetHidden(c.Id, true)),
                    }),
                },
            }),
        };
    }

    private static IReadOnlyList<GridSort> RemoveSort(IReadOnlyList<GridSort> sorts, string id)
    {
        var list = new List<GridSort>();
        foreach (var s in sorts)
        {
            if (s.ColumnId != id)
            {
                list.Add(s);
            }
        }

        return list;
    }

    private static Content Item(string label, Action run) =>
        new BzDropdownMenuItem { OnSelect = _ => run(), ChildContent = new Slot(() => label) };

    // ---- the filter form ---------------------------------------------------------------------------

    private static readonly (GridFilterOp Op, string Label)[] TextOps =
    [
        (GridFilterOp.Contains, "Contains"), (GridFilterOp.Equals, "Equals"), (GridFilterOp.NotEquals, "Does not equal"),
        (GridFilterOp.StartsWith, "Starts with"), (GridFilterOp.EndsWith, "Ends with"), (GridFilterOp.IsEmpty, "Is empty"),
    ];

    private static readonly (GridFilterOp Op, string Label)[] NumberOps =
    [
        (GridFilterOp.Equals, "="), (GridFilterOp.NotEquals, "≠"), (GridFilterOp.Less, "<"), (GridFilterOp.LessOrEqual, "≤"),
        (GridFilterOp.Greater, ">"), (GridFilterOp.GreaterOrEqual, "≥"), (GridFilterOp.Between, "Between"), (GridFilterOp.IsEmpty, "Is empty"),
    ];

    private Content[] FilterForm(GridColumn<TRow> c)
    {
        var m = _m;
        var now = m.FilterOf(c.Id);
        var close = new Action(() => FilterSignal(c.Id).Value = false);

        if (c.IsBool)
        {
            var choice = new Signal<string>(now?.Op == GridFilterOp.IsTrue ? "yes" : now?.Op == GridFilterOp.IsFalse ? "no" : "any");
            return
            [
                Div(Class("bz-grid-pop-title"), "Filter " + c.Title),
                Div(Class("bz-grid-pop-radios"), Attr("role", "radiogroup"), Attr("aria-label", c.Title),
                    Radio(choice, "any", "Any"), Radio(choice, "yes", "Yes"), Radio(choice, "no", "No")),
                Div(Class("bz-grid-pop-actions"),
                    PopButton("Clear", false, () => { m.SetFilter(c.Id, null); close(); }),
                    PopButton("Apply", true, () =>
                    {
                        m.SetFilter(c.Id, choice.Peek() switch
                        {
                            "yes" => new GridFilter(c.Id, GridFilterOp.IsTrue),
                            "no" => new GridFilter(c.Id, GridFilterOp.IsFalse),
                            _ => null,
                        });
                        close();
                    })),
            ];
        }

        var options = c.Options is { Count: > 0 } o ? o : c.Kind == GridColumnKind.Status ? m.DistinctValues(c, 200) : null;
        if (options is not null)
        {
            var chosen = new HashSet<string>(StringComparer.Ordinal);
            if (now is { Op: GridFilterOp.In, Value: IEnumerable<string> picked })
            {
                foreach (var s in picked)
                {
                    chosen.Add(s);
                }
            }
            else
            {
                foreach (var s in options)
                {
                    chosen.Add(s);
                }
            }

            var version = new Signal<int>(0);
            var boxes = new List<Content>();
            foreach (var opt in options)
            {
                var value = opt;
                boxes.Add(Label(
                    Class("bz-grid-pop-check"),
                    Input(
                        Attr("type", "checkbox"),
                        Checked(() =>
                        {
                            _ = version.Value;
                            return chosen.Contains(value);
                        }),
                        OnChange(e =>
                        {
                            if (e.Checked)
                            {
                                chosen.Add(value);
                            }
                            else
                            {
                                chosen.Remove(value);
                            }

                            version.Value++;
                        })),
                    Span(value.Length == 0 ? "(blank)" : value)));
            }

            return
            [
                Div(Class("bz-grid-pop-title"), "Filter " + c.Title),
                Div(Class("bz-grid-pop-row"),
                    PopButton("All", false, () => { foreach (var s in options) { chosen.Add(s); } version.Value++; }),
                    PopButton("None", false, () => { chosen.Clear(); version.Value++; })),
                Div([Class("bz-grid-pop-list"), .. boxes]),
                Div(Class("bz-grid-pop-actions"),
                    PopButton("Clear", false, () => { m.SetFilter(c.Id, null); close(); }),
                    PopButton("Apply", true, () =>
                    {
                        m.SetFilter(c.Id, chosen.Count == options.Count ? null : new GridFilter(c.Id, GridFilterOp.In, new List<string>(chosen)));
                        close();
                    })),
            ];
        }

        var numeric = GridFilters.IsNumericFor(c);
        var ops = numeric ? NumberOps : TextOps;
        var op = new Signal<GridFilterOp>(now?.Op ?? (numeric ? GridFilterOp.Greater : GridFilterOp.Contains));
        var v1 = new Signal<string>(FormatFilterValue(c, now?.Value));
        var v2 = new Signal<string>(FormatFilterValue(c, now?.Value2));
        var type = c.IsDate ? "date" : numeric ? "number" : "text";
        var apply = new Action(() =>
        {
            var o2 = op.Peek();
            if (o2 != GridFilterOp.IsEmpty && v1.Peek().Trim().Length == 0)
            {
                m.SetFilter(c.Id, null);
            }
            else
            {
                m.SetFilter(c.Id, new GridFilter(c.Id, o2, ParseFilterValue(c, v1.Peek()), o2 == GridFilterOp.Between ? ParseFilterValue(c, v2.Peek()) : null));
            }

            close();
        });

        var opItems = new List<Content>
        {
            Class("bz-grid-pop-select"),
            Attr("aria-label", "Condition"),
            OnChange(e =>
            {
                foreach (var (o3, label) in ops)
                {
                    if (label == e.Value)
                    {
                        op.Value = o3;
                    }
                }
            }),
        };
        foreach (var (o4, label) in ops)
        {
            opItems.Add(El("option", Attr("value", label), o4 == op.Peek() ? Attr("selected", "") : Spread(), label));
        }

        Content Field(Signal<string> v, string aria) => Input(
            Class("bz-grid-pop-input"),
            Attr("type", type),
            Attr("aria-label", aria),
            Attr("step", "any"),
            Value(v.Peek()),
            OnInput(e => v.Value = e.Value ?? ""),
            OnKeyDown(e =>
            {
                if (e.Key == "Enter")
                {
                    apply();
                }
            }));

        return
        [
            Div(Class("bz-grid-pop-title"), "Filter " + c.Title),
            Select(opItems.ToArray()),
            When(() => op.Value != GridFilterOp.IsEmpty, () => Div(Class("bz-grid-pop-field"), Field(v1, "Value"))),
            When(() => op.Value == GridFilterOp.Between, () => Div(Class("bz-grid-pop-field"), Field(v2, "And"))),
            Div(Class("bz-grid-pop-actions"),
                PopButton("Clear", false, () => { m.SetFilter(c.Id, null); close(); }),
                PopButton("Apply", true, apply)),
        ];
    }

    private static Content Radio(Signal<string> choice, string value, string label) =>
        Label(
            Class("bz-grid-pop-check"),
            Input(Attr("type", "radio"), Attr("name", "bz-grid-bool"), Checked(() => choice.Value == value), OnChange(_ => choice.Value = value)),
            Span(label));

    private static Content PopButton(string label, bool primary, Action run) =>
        Button(Attr("type", "button"), Class(primary ? "bz-grid-btn is-primary" : "bz-grid-btn"), OnClick(run), label);

    private static string FormatFilterValue(GridColumn<TRow> c, object? v)
    {
        if (v is null)
        {
            return "";
        }

        if (c.IsDate)
        {
            return v is DateTime d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : v is double t && !double.IsNaN(t) ? new DateTime((long)t).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : GridFilters.ToText(v);
        }

        if (c.Kind == GridColumnKind.Percent && v is double p)
        {
            return GridFormat.Raw(Math.Round(p * 100, 10));
        }

        return GridFilters.ToText(v);
    }

    private static object? ParseFilterValue(GridColumn<TRow> c, string text)
    {
        text = text.Trim();
        if (c.IsDate)
        {
            return GridFormat.TryParseDate(text, out var d) ? d : null;
        }

        if (GridFilters.IsNumericFor(c))
        {
            // A percent column's filter is typed as a percentage: 50 means 0.5.
            return GridFormat.TryParseNumber(text, c.Kind == GridColumnKind.Percent ? GridColumnKind.Percent : GridColumnKind.Number, out var n) && !double.IsNaN(n) ? n : null;
        }

        return text;
    }
}
