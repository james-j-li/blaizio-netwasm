# Additions to the planned public API

Everything in the plan's contract is present with its planned signature. These are additions only.

## Types
- `GridEditSession(GridCell Cell, string Text, string? Error)` is a public record (the plan named it in a comment).
- `GridRange.Between(a, b)`, `Rows`, `Cols`, `Contains(row, col)`.
- `GridViewRow.IsGroup`.

## GridColumn<TRow>
- A copy constructor `GridColumn(GridColumn<TRow> other, string? id = null, string? title = null)`, because
  `init` properties cannot be set on a column returned by `GridColumns`:
  `new GridColumn<Row>(GridColumns.Number<Row>("price", "Price", r => r.Price)) { Width = 90 }`.
- `Max` (default 100): the full value of a Progress column (what `GridColumns.Progress(max:)` sets).

## GridModel<TRow>
- `TotalRowCount` (display rows across all pages) and `PageCount`.
- `GroupsStartExpanded` (default false: a new grouping shows its group rows collapsed).
- `SetGroupExpanded(groupId, bool)`, `ToggleGroupBy(columnId)`.
- `FilterOf(columnId)`: the filter on a column, or null.
- `DisplayRowOf(sourceIndex)`: -1 when not shown.
- `CustomRowHeight` (`Signal<double>`, 0 = from `Density`): a row height in pixels (the benchmark uses 32).
- `Refresh()`: re-sorts and re-filters now (an edited row otherwise stays where it is until the next sort or filter change).

## GridSelection
- `AllSelected`, `SetRowSelected(sourceIndex, bool)`.

## GridEditing<TRow>
- `CanEdit(GridCell)`, `Update(string text)` (the editor's text as it is typed).

## IGridSurface
- `Measure(int visibleCol)`: autosize asks the browser to measure the rendered text; it answers `a,col,width`.

## Messages from grid.mjs
- `p,kind,row,col,mods` kinds: `d` down, `c` double click, `m` context menu, `h` header click, `g` group toggle, `x` checkbox.
- `a,col,width`: a measured autosize width.
