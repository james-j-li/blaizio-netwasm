// RevoGrid, the web component, from its lazy-loading ES module build (custom element <revo-grid>).
import { data, adapter, domVisibleIds, blankAtCentre, click, ROW, COL } from './common.js';

const { rows, columns } = data();
await customElements.whenDefined('revo-grid');
const grid = document.createElement('revo-grid');
grid.style.cssText = 'display:block;width:1200px;height:600px';
grid.rowSize = ROW;
grid.colSize = COL;
grid.readonly = true;
grid.filter = true;
grid.columns = columns.map(([prop, name]) => ({ prop, name, size: COL, sortable: true }));
grid.source = rows;
document.getElementById('grid').append(grid);
let visible = rows.length;
grid.addEventListener('afterfilterapply', async () => { visible = (await grid.getVisibleSource()).length; });
// The rows scroll in .vertical-inner, which sits inside the element that scrolls sideways.
const vertical = () => grid.querySelector('revogr-viewport-scroll.rgCol .vertical-inner');
const horizontal = () => grid.querySelector('revogr-viewport-scroll.rgCol');
adapter({
  has: () => !!grid.querySelector('.rgRow .rgCell'),
  scroll: (top, left) => { vertical().scrollTop = top; horizontal().scrollLeft = left; },
  range: () => ({ top: vertical().scrollHeight - vertical().clientHeight, left: horizontal().scrollWidth - horizontal().clientWidth }),
  sortClick: (field) => {
    const i = columns.findIndex(([f]) => f === field);
    click(grid.querySelector(`revogr-header .rgHeaderCell[data-rgcol="${i}"]`) ?? [...grid.querySelectorAll('revogr-header .rgHeaderCell')].find((h) => h.textContent.trim() === columns[i][1]));
  },
  filter: (specs) => { grid.filter = { collection: Object.fromEntries(specs.map((s) => [s.field, { type: s.op === 'contains' ? 'contains' : 'gt', value: s.value }])) }; },
  visibleIds: () => domVisibleIds(vertical, 'revogr-data[type="rgRow"] .rgRow', (r) => r.querySelector('.rgCell[data-rgcol="0"]')?.textContent),
  rowCount: () => visible,
  blank: () => blankAtCentre(horizontal, '.rgCell'),
});
