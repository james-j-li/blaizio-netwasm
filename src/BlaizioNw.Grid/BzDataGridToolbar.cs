using System;
using System.Collections.Generic;
using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Grid;

// The toolbar (search, filters, grouping, columns, density, undo, export) and the status bar.
public sealed partial class BzDataGrid<TRow>
{
    private const string SearchPath = "M10 10m-7 0a7 7 0 1 0 14 0a7 7 0 1 0 -14 0M21 21l-6 -6";
    private const string ColumnsPath = "M4 4h16v16h-16zM10 4v16M15 4v16";
    private const string GroupPath = "M4 6h16M8 12h12M12 18h8M4 6v12";
    private const string UndoPath = "M9 14l-4 -4l4 -4M5 10h11a4 4 0 1 1 0 8h-1";
    private const string RedoPath = "M15 14l4 -4l-4 -4M19 10h-11a4 4 0 1 0 0 8h1";
    private const string DownloadPath = "M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2 -2v-2M7 11l5 5l5 -5M12 4v12";
    private const string CloseX = "M18 6l-12 12M6 6l12 12";

    private Node RenderToolbar()
    {
        var m = _m;
        var groupable = new List<GridColumn<TRow>>();
        foreach (var c in m.Columns)
        {
            if (c.Groupable || c.Kind is GridColumnKind.Status)
            {
                groupable.Add(c);
            }
        }

        return Div(
            Class("bz-grid-toolbar"),
            Attr("role", "toolbar"),
            Attr("aria-label", "Grid tools"),
            Attr("data-slot", "grid-toolbar"),
            SearchBox(),
            When(() => m.Filters.Value.Count > 0, () => Button(
                Attr("type", "button"),
                Class("bz-grid-chip"),
                Attr("data-slot", "grid-clear-filters"),
                Attr("aria-label", "Clear all filters"),
                OnClick(() => m.Filters.Value = Array.Empty<GridFilter>()),
                Glyph(FunnelPath),
                Text(() => Px.I(m.Filters.Value.Count) + (m.Filters.Value.Count == 1 ? " filter" : " filters")),
                Glyph(CloseX))),
            groupable.Count > 0 ? GroupMenu(groupable) : Spread(),
            ColumnsMenu(),
            Density(),
            Div(Class("bz-grid-spacer")),
            ToolButton("Undo", "Ctrl+Z", UndoPath, () => m.Editing.Undo(), () => !m.Editing.CanUndo.Value),
            ToolButton("Redo", "Ctrl+Y", RedoPath, () => m.Editing.Redo(), () => !m.Editing.CanRedo.Value),
            ToolButton("Export CSV", null, DownloadPath, () => m.ExportCsv(FileName()), () => m.LeafCount == 0, "Export"),
            ToolbarExtra is not null ? Div(Class("bz-grid-toolbar-extra"), ToolbarExtra) : Spread());
    }

    private string FileName() => (AriaLabel is { Length: > 0 } a ? Slug(a) : "grid") + ".csv";

    private static string Slug(string s)
    {
        var chars = new List<char>();
        foreach (var ch in s)
        {
            var c = GridFormat.Lower(ch);
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
            {
                chars.Add(c);
            }
            else if (chars.Count > 0 && chars[chars.Count - 1] != '-')
            {
                chars.Add('-');
            }
        }

        return new string(chars.ToArray()).Trim('-');
    }

    private Node SearchBox()
    {
        var m = _m;
        var typed = new Signal<string>(m.Search.Peek());
        var version = 0;
        Element input = null!;
        input = Input(
            Attr("type", "search"),
            Class("bz-grid-search-input"),
            Attr("data-slot", "grid-search"),
            Attr("placeholder", "Search"),
            Attr("aria-label", "Search rows"),
            Value(() => typed.Value),
            OnInput(e =>
            {
                var text = e.Value ?? "";
                typed.Value = text;
                var mine = ++version;
                Timers.After(m.Source.Count > 200_000 ? 180 : 90, () =>
                {
                    if (mine == version)
                    {
                        m.Search.Value = text;
                    }
                });
            }),
            OnKeyDown(e =>
            {
                if (e.Key == "Enter")
                {
                    version++;
                    m.Search.Value = typed.Peek();
                }
            }));

        // Clearing the filters elsewhere clears the box.
        _ = new Effect(() =>
        {
            var s = m.Search.Value;
            if (s.Length == 0 && typed.Peek().Length > 0)
            {
                typed.Value = "";
            }
        });

        return Div(
            Class("bz-grid-search"),
            Glyph(SearchPath),
            input,
            Span(Class("bz-grid-search-count"), Attr("aria-live", "polite"), Text(() => m.Search.Value.Length > 0 ? m.LeafCount.ToString("N0", CultureInfo.InvariantCulture) : "")));
    }

    private Node ToolButton(string label, string? shortcut, string path, Action run, Func<bool> disabled, string? text = null) =>
        Button(
            Attr("type", "button"),
            Class(text is null ? "bz-grid-tool is-icon" : "bz-grid-tool"),
            Attr("aria-label", label),
            Attr("title", shortcut is null ? label : label + " (" + shortcut + ")"),
            shortcut is null ? Spread() : Attr("aria-keyshortcuts", shortcut.Replace("Ctrl", "Control")),
            Disabled(disabled),
            OnClick(run),
            Glyph(path),
            text is null ? Spread() : Span(text));

    private Content GroupMenu(List<GridColumn<TRow>> groupable)
    {
        var m = _m;
        var items = new List<Content>
        {
            new BzDropdownMenuLabel { ChildContent = new Slot(() => "Group rows by") },
        };
        foreach (var c in groupable)
        {
            var col = c;
            var on = new Signal<bool>(false);
            _ = new Effect(() => on.Value = System.Linq.Enumerable.Contains(m.GroupBy.Value, col.Id));
            items.Add(new BzDropdownMenuCheckboxItem
            {
                Checked = on,
                OnCheckedChange = _ => m.ToggleGroupBy(col.Id),
                ChildContent = new Slot(() => col.Title),
            });
        }

        items.Add(new BzDropdownMenuSeparator());
        items.Add(Item("Expand all", () => m.ExpandAll()));
        items.Add(Item("Collapse all", () => m.CollapseAll()));
        items.Add(Item("Ungroup", () => m.GroupBy.Value = Array.Empty<string>()));

        return new BzDropdownMenu
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Attr("type", "button"),
                        Class("bz-grid-tool"),
                        Splat(p.Attributes),
                        Attr("data-slot", "grid-group-menu"),
                        Glyph(GroupPath),
                        Span(Text(() => m.GroupBy.Value.Count == 0 ? "Group" : "Group (" + Px.I(m.GroupBy.Value.Count) + ")")))),
                },
                new BzDropdownMenuContent
                {
                    Attributes = [Class("bz-grid-menu"), Attr("data-grid-ui", "")],
                    ChildContent = new Slot(() => items.ToArray()),
                },
            }),
        };
    }

    private Content ColumnsMenu()
    {
        var m = _m;
        var items = new List<Content>
        {
            new BzDropdownMenuLabel { ChildContent = new Slot(() => "Show columns") },
        };
        foreach (var c in m.Columns)
        {
            var col = c;
            var on = new Signal<bool>(!m.IsHidden(col));
            _ = new Effect(() =>
            {
                _ = m.LayoutVersion.Value;
                on.Value = !m.IsHidden(col);
            });
            items.Add(new BzDropdownMenuCheckboxItem
            {
                Checked = on,
                OnCheckedChange = v => m.SetHidden(col.Id, !v),
                ChildContent = new Slot(() => col.Title),
            });
        }

        items.Add(new BzDropdownMenuSeparator());
        items.Add(Item("Show all", () =>
        {
            Scheduler.Batch(() =>
            {
                foreach (var c in m.Columns)
                {
                    m.SetHidden(c.Id, false);
                }
            });
        }));

        return new BzDropdownMenu
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => Button(
                        Attr("type", "button"),
                        Class("bz-grid-tool"),
                        Splat(p.Attributes),
                        Attr("data-slot", "grid-columns-menu"),
                        Glyph(ColumnsPath),
                        Span("Columns"))),
                },
                new BzDropdownMenuContent
                {
                    Attributes = [Class("bz-grid-menu bz-grid-menu-scroll"), Attr("data-grid-ui", "")],
                    ChildContent = new Slot(() => items.ToArray()),
                },
            }),
        };
    }

    private Node Density()
    {
        var m = _m;
        Node Choice(GridDensity d, string label, string bars) => Button(
            Attr("type", "button"),
            Class("bz-grid-seg"),
            Attr("aria-pressed", () => m.Density.Value == d ? "true" : "false"),
            Attr("aria-label", label + " rows"),
            Attr("title", label),
            OnClick(() => m.Density.Value = d),
            Glyph(bars));
        return Div(
            Class("bz-grid-segs"),
            Attr("role", "group"),
            Attr("aria-label", "Row density"),
            Attr("data-slot", "grid-density"),
            Choice(GridDensity.Compact, "Compact", "M4 5h16M4 9h16M4 13h16M4 17h16M4 21h16"),
            Choice(GridDensity.Normal, "Normal", "M4 6h16M4 12h16M4 18h16"),
            Choice(GridDensity.Comfy, "Comfortable", "M4 7h16M4 17h16"));
    }

    // ---- the status bar ------------------------------------------------------------------------------

    private Node RenderStatusBar()
    {
        var m = _m;
        var summary = new Computed<string>(() => RangeSummary());
        return Div(
            Class("bz-grid-status"),
            Attr("data-slot", "grid-status"),
            Span(Class("bz-grid-status-rows"), Text(() =>
            {
                var leaves = m.LeafCount;
                var total = m.Source.Count;
                var text = leaves == total
                    ? total.ToString("N0", CultureInfo.InvariantCulture) + (total == 1 ? " row" : " rows")
                    : leaves.ToString("N0", CultureInfo.InvariantCulture) + " of " + total.ToString("N0", CultureInfo.InvariantCulture) + " rows";
                if (m.GroupBy.Value.Count > 0)
                {
                    text += " in " + m.Display.Leaves.Groups.Count.ToString("N0", CultureInfo.InvariantCulture) + " groups";
                }

                return text;
            })),
            Span(Class("bz-grid-status-sel"), Text(() =>
            {
                _ = m.Selection.RowsVersion.Value;
                _ = m.ViewVersion.Value;
                var n = m.Selection.SelectedRowCount;
                return n == 0 ? "" : n.ToString("N0", CultureInfo.InvariantCulture) + " selected";
            })),
            Div(Class("bz-grid-spacer")),
            Span(Class("bz-grid-status-agg"), Attr("data-slot", "grid-aggregates"), Text(() => summary.Value)),
            When(() => m.PageSize.Value > 0, () => Pager()));
    }

    private Node Pager()
    {
        var m = _m;
        return Div(
            Class("bz-grid-pager"),
            Attr("role", "navigation"),
            Attr("aria-label", "Pages"),
            Button(Attr("type", "button"), Class("bz-grid-tool is-icon"), Attr("aria-label", "Previous page"), Disabled(() => m.Page.Value <= 0),
                OnClick(() => m.Page.Value = Math.Max(0, m.Page.Peek() - 1)), "‹"),
            Span(Text(() => "Page " + Px.I(Math.Min(m.Page.Value, m.PageCount - 1) + 1) + " of " + Px.I(m.PageCount))),
            Button(Attr("type", "button"), Class("bz-grid-tool is-icon"), Attr("aria-label", "Next page"), Disabled(() => m.Page.Value >= m.PageCount - 1),
                OnClick(() => m.Page.Value = Math.Min(m.PageCount - 1, m.Page.Peek() + 1)), "›"));
    }

    /// <summary>Sum, average and count of the numbers in the selected range (count only when it is huge).</summary>
    private string RangeSummary()
    {
        var m = _m;
        if (m.Selection.Range.Value is not { } r)
        {
            return "";
        }

        _ = m.DataVersion.Value;
        var cols = _layout.Value.Visible;
        var rows = Math.Min(m.RowCount - 1, r.Row1) - r.Row0 + 1;
        var numeric = new List<double[]>();
        for (var c = r.Col0; c <= r.Col1 && c < cols.Count; c++)
        {
            if (m.NumbersOf(cols[c]) is { } nums && !cols[c].IsDate && !cols[c].IsBool)
            {
                numeric.Add(nums);
            }
        }

        var cells = (long)rows * (r.Col1 - r.Col0 + 1);
        var countText = "Count " + cells.ToString("N0", CultureInfo.InvariantCulture);
        if (numeric.Count == 0 || (long)rows * numeric.Count > 4_000_000)
        {
            return countText;
        }

        double sum = 0, min = double.PositiveInfinity, max = double.NegativeInfinity;
        long n = 0;
        var d = m.Display;
        for (var row = r.Row0; row < r.Row0 + rows; row++)
        {
            var src = d.At(row);
            if (src < 0)
            {
                continue;
            }

            foreach (var nums in numeric)
            {
                var v = nums[src];
                if (double.IsNaN(v))
                {
                    continue;
                }

                n++;
                sum += v;
                min = Math.Min(min, v);
                max = Math.Max(max, v);
            }
        }

        if (n == 0)
        {
            return countText;
        }

        return "Sum " + Short(sum) + " · Avg " + Short(sum / n) + " · Min " + Short(min) + " · Max " + Short(max) + " · " + countText;
    }

    private static string Short(double v)
    {
        var a = Math.Abs(v);
        return a >= 1e9 ? (v / 1e9).ToString("0.##", CultureInfo.InvariantCulture) + "B"
            : a >= 1e6 ? (v / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + "M"
            : a >= 1e4 ? (v / 1e3).ToString("0.#", CultureInfo.InvariantCulture) + "k"
            : v.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
