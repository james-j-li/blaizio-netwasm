// AG Grid Community, from its UMD bundle (window.agGrid, every community module registered).
import { data, adapter, domVisibleIds, blankAtCentre, click, ROW, COL } from './common.js';

const { rows, columns } = data();
const api = agGrid.createGrid(document.getElementById('grid'), {
  rowData: rows,
  columnDefs: columns.map(([field, headerName]) => ({
    field, headerName,
    filter: field === 'price' ? 'agNumberColumnFilter' : field === 'name' ? 'agTextColumnFilter' : false,
  })),
  defaultColDef: { width: COL, sortable: true, resizable: true },
  rowHeight: ROW, headerHeight: ROW,
  animateRows: false,
  getRowId: (p) => String(p.data.id),
});
// One element scrolls both ways (it holds the sticky header, too).
const body = () => document.querySelector('#grid .ag-grid-viewport');
adapter({
  has: () => !!document.querySelector('#grid .ag-row[row-id]'),
  scroller: body,
  sortClick: (field) => click(document.querySelector(`#grid .ag-header-cell[col-id="${field}"] .ag-header-cell-label`)),
  filter: (specs) => api.setFilterModel(Object.fromEntries(specs.map((s) => [s.field, s.op === 'contains'
    ? { filterType: 'text', type: 'contains', filter: s.value }
    : { filterType: 'number', type: 'greaterThan', filter: s.value }]))),
  visibleIds: () => domVisibleIds(body, '#grid .ag-row[row-id]', (r) => r.getAttribute('row-id')),
  rowCount: () => api.getDisplayedRowCount(),
  blank: () => blankAtCentre(body, '.ag-cell'),
});
