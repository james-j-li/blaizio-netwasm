// Tabulator, from its UMD bundle (window.Tabulator), with virtual rows and virtual columns.
import { data, adapter, domVisibleIds, blankAtCentre, click, ROW, COL } from './common.js';

const { rows, columns } = data();
const table = new Tabulator('#grid', {
  data: rows,
  index: 'id',
  height: 600,
  layout: 'fitData',
  renderVertical: 'virtual',
  renderHorizontal: 'virtual',
  columns: columns.map(([field, title]) => ({ field, title, width: COL, headerSort: true, sorter: field === 'name' ? 'string' : undefined })),
  headerSortTristate: false,
  rowHeight: ROW,
});
const holder = () => document.querySelector('#grid .tabulator-tableholder');
adapter({
  has: () => !!document.querySelector('#grid .tabulator-row'),
  scroller: holder,
  sortClick: (field) => click(document.querySelector(`#grid .tabulator-col[tabulator-field="${field}"] .tabulator-col-content`)),
  filter: (specs) => table.setFilter(specs.map((s) => ({ field: s.field, type: s.op === 'contains' ? 'like' : '>', value: s.value }))),
  visibleIds: () => domVisibleIds(holder, '#grid .tabulator-row', (r) => r.querySelector('[tabulator-field="id"]')?.textContent),
  rowCount: () => table.getDataCount('active'),
  blank: () => blankAtCentre(holder, '.tabulator-cell'),
});
