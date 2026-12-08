// TanStack Table (headless: sorting and filtering) with TanStack Virtual (rows and columns), and the
// minimal DOM renderer a vanilla app has to write itself, which is part of what is measured: a sticky
// header and absolutely placed rows and cells, rebuilt for the visible window on every change.
// Bundled by build.mjs into dist/tanstack.js.
import {
  constructTable, tableFeatures, rowSortingFeature, columnFilteringFeature, createSortedRowModel, createFilteredRowModel,
  sortFn_basic, sortFn_text, filterFn_includesString, filterFn_greaterThan,
} from '@tanstack/table-core';
import { storeReactivityBindings } from '@tanstack/table-core/store-reactivity-bindings';
import { Virtualizer, observeElementRect, observeElementOffset, elementScroll } from '@tanstack/virtual-core';
import { data, adapter, domVisibleIds, blankAtCentre, ROW, COL } from './common.js';

const { rows, columns } = data();
const features = tableFeatures({
  coreReactivityFeature: storeReactivityBindings(),
  columnFilteringFeature,
  rowSortingFeature,
  filteredRowModel: createFilteredRowModel(),
  sortedRowModel: createSortedRowModel(),
  sortFns: { basic: sortFn_basic, text: sortFn_text },
  filterFns: { includesString: filterFn_includesString, greaterThan: filterFn_greaterThan },
});
const table = constructTable({
  features,
  data: rows,
  columns: columns.map(([field, title]) => ({
    accessorKey: field, header: title, id: field,
    sortFn: typeof rows[0]?.[field] === 'string' ? 'text' : 'basic',
    sortDescFirst: false,
    filterFn: field === 'price' ? 'greaterThan' : 'includesString',
  })),
  getRowId: (r) => String(r.id),
});

// The DOM: #grid > .scroller (overflow auto) > .header (sticky) + .body (the full size, rows inside).
const host = document.getElementById('grid');
host.innerHTML = `<style>
  .ts-scroller { width: 1200px; height: 600px; overflow: auto; position: relative; border: 1px solid #ddd; box-sizing: border-box; }
  .ts-header { position: sticky; top: 0; z-index: 1; height: ${ROW}px; background: #f5f5f5; border-bottom: 1px solid #ddd; }
  .ts-th { position: absolute; top: 0; height: ${ROW}px; line-height: ${ROW}px; width: ${COL}px; padding: 0 8px; box-sizing: border-box; font-weight: 600; cursor: pointer; overflow: hidden; white-space: nowrap; }
  .ts-body { position: relative; }
  .ts-tr { position: absolute; left: 0; height: ${ROW}px; border-bottom: 1px solid #eee; box-sizing: border-box; }
  .ts-td { position: absolute; top: 0; height: ${ROW}px; line-height: ${ROW}px; width: ${COL}px; padding: 0 8px; box-sizing: border-box; overflow: hidden; white-space: nowrap; text-overflow: ellipsis; }
</style><div class="ts-scroller"><div class="ts-header"></div><div class="ts-body"></div></div>`;
const scroller = host.querySelector('.ts-scroller');
const header = host.querySelector('.ts-header');
const body = host.querySelector('.ts-body');

let model = table.getRowModel().rows;
let scheduled = false;
const schedule = () => { if (!scheduled) { scheduled = true; queueMicrotask(() => { scheduled = false; render(); }); } };
const rowsV = new Virtualizer({
  count: model.length, getScrollElement: () => scroller, estimateSize: () => ROW, overscan: 6,
  scrollToFn: elementScroll, observeElementRect, observeElementOffset, onChange: schedule,
  scrollPaddingStart: ROW, paddingStart: 0,
});
const colsV = new Virtualizer({
  horizontal: true, count: columns.length, getScrollElement: () => scroller, estimateSize: () => COL, overscan: 2,
  scrollToFn: elementScroll, observeElementRect, observeElementOffset, onChange: schedule,
});
rowsV._didMount();
colsV._didMount();

function render() {
  rowsV._willUpdate();
  colsV._willUpdate();
  const leaf = table.getVisibleLeafColumns ? table.getVisibleLeafColumns() : table.getAllLeafColumns();
  const width = colsV.getTotalSize();
  const cols = colsV.getVirtualItems();
  header.style.width = width + 'px';
  body.style.height = rowsV.getTotalSize() + 'px';
  body.style.width = width + 'px';
  const h = document.createDocumentFragment();
  for (const c of cols) {
    const col = leaf[c.index];
    const th = document.createElement('div');
    th.className = 'ts-th';
    th.dataset.field = col.id;
    th.style.left = c.start + 'px';
    const s = col.getIsSorted();
    th.textContent = col.columnDef.header + (s === 'asc' ? ' ▲' : s === 'desc' ? ' ▼' : '');
    h.append(th);
  }
  header.replaceChildren(h);
  const f = document.createDocumentFragment();
  for (const r of rowsV.getVirtualItems()) {
    const row = model[r.index];
    if (!row) continue;
    const tr = document.createElement('div');
    tr.className = 'ts-tr';
    tr.style.transform = `translateY(${r.start}px)`;
    tr.style.width = width + 'px';
    for (const c of cols) {
      const td = document.createElement('div');
      td.className = 'ts-td';
      td.style.left = c.start + 'px';
      const v = row.getValue(leaf[c.index].id);
      td.textContent = v == null ? '' : String(v);
      if (c.index === 0) td.dataset.id = '';
      tr.append(td);
    }
    f.append(tr);
  }
  body.replaceChildren(f);
}

function refresh() {
  model = table.getRowModel().rows;
  rowsV.setOptions({ ...rowsV.options, count: model.length });
  render();
}

header.addEventListener('click', (e) => {
  const th = e.target.closest('.ts-th');
  if (!th) return;
  table.setSorting([{ id: th.dataset.field, desc: false }]);
  refresh();
});
render();

adapter({
  has: () => !!body.querySelector('.ts-td'),
  scroller: () => scroller,
  sortClick: (field) => header.querySelector(`.ts-th[data-field="${field}"]`).click(),
  filter: (specs) => { table.setColumnFilters(specs.map((s) => ({ id: s.field, value: s.value }))); refresh(); },
  visibleIds: () => domVisibleIds(() => body.parentElement, '.ts-tr', (r) => r.querySelector('[data-id]')?.textContent),
  rowCount: () => model.length,
  blank: () => blankAtCentre(() => scroller, '.ts-td'),
});
