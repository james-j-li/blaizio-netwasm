// Handsontable, from its UMD bundle (window.Handsontable), main theme, column sorting and filters on.
import { data, adapter, domVisibleIds, blankAtCentre, click, ROW, COL } from './common.js';

const { rows, columns } = data();
const fields = columns.map(([f]) => f);
const hot = new Handsontable(document.getElementById('grid'), {
  data: rows,
  columns: fields.map((f) => ({ data: f, readOnly: true })),
  colHeaders: columns.map(([, t]) => t),
  width: 1200, height: 600,
  rowHeights: ROW, colWidths: COL, columnHeaderHeight: ROW,
  columnSorting: true,
  filters: true,
  wordWrap: false, autoRowSize: false, autoColumnSize: false,
  themeName: 'ht-theme-main',
  licenseKey: 'non-commercial-and-evaluation',
});
const holder = () => document.querySelector('#grid .ht_master .wtHolder');
const filters = hot.getPlugin('filters');
adapter({
  has: () => !!document.querySelector('#grid .ht_master .htCore tbody tr td'),
  scroller: holder,
  sortClick: (field) => {
    const col = fields.indexOf(field);
    const th = [...document.querySelectorAll('#grid .ht_clone_top .htCore thead th')].find((t) => hot.getColHeader(col) === t.textContent.trim() || t.querySelector('.colHeader')?.textContent === hot.getColHeader(col));
    click(th.querySelector('.columnSorting') ?? th);
  },
  filter: (specs) => {
    filters.clearConditions();
    for (const s of specs) filters.addCondition(fields.indexOf(s.field), s.op === 'contains' ? 'contains' : 'gt', [s.value]);
    filters.filter();
  },
  visibleIds: () => domVisibleIds(holder, '#grid .ht_master .htCore tbody tr', (r) => r.querySelector('td')?.textContent),
  rowCount: () => hot.countRows(),
  blank: () => blankAtCentre(holder, 'td'),
});
