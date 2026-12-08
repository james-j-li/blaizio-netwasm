# How BzPlot and BzDataGrid are built

The [README's benchmarks](../README.md#performance) come from these designs: C# owns the data and
decides what is on screen, and a small JavaScript module does only what must run every frame.

Base and Ui do not reference the browser. They call scripts through `IBzScripts`, so they run under
`NwUi.Testing` in a plain .NET test project.

## BzPlot

`BzPlot` (`src/BlaizioNw.Plot`) is a chart for big data: line, area, scatter and bar series with
smooth zoom and pan, a navigator, live appends and a tooltip, in the theme's colours. It is new
here, not a port; Blaizio's own `BzChart` (SVG, for a few thousand points) is unchanged.

```csharp
new Services().AddBlaizio().AddBlaizioPlot();

var plot = new PlotModel { X = new PlotAxis { Kind = PlotAxisKind.Time }, Navigator = true };
plot.Add(new PlotSeries("Sensor")).SetData(times, values);   // or Take(x, y) to keep the arrays
Div(Class("h-96"), new BzPlot { Model = plot }.Render());
```

How it divides the work:

- **C# owns the data** as doubles, and a level-of-detail pyramid per sorted series: buckets of 4,
  16, 64… points, each kept as its lowest and highest point in x order. Drawn at a level whose
  bucket fits in a pixel, that is the line's envelope with every spike kept, at 2 to 8 vertices a
  pixel whatever the size of the data. It costs about a third more memory than the points, and an
  append only recomputes the buckets it touched.
- **The GPU gets float32 vertices once** (relative to each series' first x, so precision holds),
  passed as spans: a view of .NET's memory that `plot.mjs` copies straight into a buffer. Small
  levels go up at once; the big ones (the points themselves and the finest levels) go up a chunk at
  a time when a view first draws them, so the first frame of ten million points uploads about a
  megabyte. Appends upload only what changed.
- **The first frame doesn't wait for WebGL.** A WebGL canvas is slow to show its first frame (the
  browser makes the context, compiles the shaders for the GPU and sets up the canvas), so the first
  frames draw with Canvas 2D; WebGL starts after the first one and takes over once a fence says its
  work is done.
- **Big series build their finest levels later.** From a million points, one pass over the points
  checks their order, finds the y range and builds the buckets of 64; the coarser levels come from
  those, and the buckets of 4 and 16, which only close zooms draw, are built after the first frame
  (a view that needs them sooner draws the points themselves). Zooming that starts at once meets most
  of BzPlot's slow frames in that first second.
- **`plot.mjs` does what runs per frame**: gestures, easing, axes, and the draw calls. When the view
  changes it tells C# once per frame; C# answers in the same call with the level and the vertex range
  for each series and the y range to fit, by binary search, so a frame costs microseconds of C# and
  never draws stale ranges.
- **Hover** is answered in C#: the nearest x by binary search for lines, a grid index for scatter.

`site/Pages/PlotPage.cs` is the demo (`/plot` on the website): 10 million points, a million scatter
points, a live stream and twenty years of bars. Tests: `tests/BlaizioNw.Tests/PlotTests.cs`,
`node --test tests/js/*.test.mjs`, and the `plot` step of `tests/e2e/site.mjs`.

Reproduce the benchmark: `cd bench/plot && npm ci`, publish the site to `artifacts/site`, then `node bench/plot.mjs artifacts/site`.

## BzDataGrid

`BzDataGrid` (`src/BlaizioNw.Grid`) is a data grid for large tables: a million rows by hundreds of
columns, with multi-column sort, typed filters (text, number, date, boolean, set) and quick search,
grouping with sum, average, min, max and count, pinned, resizable, reorderable and hidden columns, row
and range selection with TSV copy, editing with typed editors, validation and undo, CSV export,
pagination, three densities, and the ARIA grid keyboard model. It is new here; the ported `BzDataTable`
stays the small, read-only table.

```csharp
new Services().AddBlaizio().AddBlaizioGrid();

var model = new GridModel<Stock>(new GridListSource<Stock>(stocks),
[
    new(GridColumns.Text<Stock>("symbol", "Symbol", s => s.Symbol)) { Pin = GridPin.Left },
    new(GridColumns.Currency<Stock>("price", "Price", s => s.Price)) { Aggregate = GridAggregate.Avg },
    GridColumns.Status<Stock>("status", "Status", s => s.Status, v => v == "Halted" ? "negative" : null),
    GridCharts.Sparkline<Stock>("trend", "30 days", s => s.History),      // BlaizioNw.Grid.Charts
]);
Div(Class("h-[32rem]"), new BzDataGrid<Stock> { Model = model }.Render());   // fills its parent's height
```

How it divides the work:

- **C# owns the data and the pipeline.** Columns are read once into typed caches (numbers as doubles,
  text with few distinct values as dictionary codes); sorts are radix and counting sorts over them,
  stable from the last key to the first; filters are one pass, and a search that extends the last one
  narrows the last result. Grouping, aggregates, selection (select-all is a flag, not a set), editing
  and undo are in the model, which is what the unit tests drive.
- **The DOM is a fixed pool.** Rows and cells are kept instances reused as the window moves in chunks;
  scrolling changes their text and position, and no element is created after the first paint. Past 8
  million pixels the scroll space is scaled, so a million rows scroll the same way as a thousand.
- **`grid.mjs` does what runs per frame**: the scroll window, column resize and reorder drags, the range
  drag with auto-scroll, FLIP on sort and filter (off with reduced motion), the clipboard and downloads.
- **The graph add-on** (`src/BlaizioNw.Grid.Charts`) draws sparklines as one SVG path per cell, a
  histogram under a header, and a panel that charts the selected range or chosen columns, with `BzChart`
  for small data and `BzPlot` for large; it follows every sort, filter and edit.

`site/Pages/GridPage.cs` is the demo (`/grid` on the website): a market of 100,000 rows (up to a
million) with sparklines, histograms, grouping and the chart panel, 2,000 editable orders, and 10,000
rows by 200 columns. Tests: `GridTests`, `GridPipelineTests` and `GridChartsTests`,
`node --test tests/js/*.test.mjs`, and `tests/e2e/grid.mjs` on the website.

Reproduce the benchmark: `cd bench/grid && npm ci && npm run build`, publish the site to `artifacts/site`, then
`node bench/grid.mjs artifacts/site`.
