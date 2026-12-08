// The grid benchmark's dataset: n rows of a made-up stock market, 16 columns, from a seeded generator.
// Every row has its own mulberry32 stream seeded from its index, so any row can be made on its own and
// the same row comes out of this file and of site/Pages/GridDemoData.cs. Only integer arithmetic and
// one division per number is used (no Math.log or Math.cos), so C# and JavaScript agree bit for bit;
// checksum(1000) is what bench/grid.mjs compares between the two before it measures anything.
//
// Used by node (the harness computes the expected results with it) and by the competitor pages
// (served as /data.js, imported as a module).

const PRE = ['B', 'C', 'D', 'F', 'G', 'H', 'K', 'L', 'M', 'N', 'P', 'R', 'S', 'T', 'V', 'Z']
  .flatMap((c) => ['a', 'e', 'i', 'o'].map((v) => c + v));
const MID = ['b', 'c', 'd', 'f', 'g', 'k', 'l', 'm', 'n', 'p', 'r', 's', 't', 'v', 'x', 'z']
  .flatMap((c) => ['an', 'er', 'ix', 'on'].map((v) => c + v));
const KIND = ['Labs', 'Systems', 'Holdings', 'Group', 'Partners', 'Works', 'Capital', 'Energy', 'Foods', 'Motors', 'Media', 'Health',
  'Logistics', 'Retail', 'Bio', 'Robotics', 'Mining', 'Telecom', 'Software', 'Foundry', 'Air', 'Marine', 'Textiles', 'Games'];
export const SECTORS = ['Technology', 'Healthcare', 'Financials', 'Energy', 'Industrials', 'Utilities', 'Materials', 'Real Estate',
  'Consumer Staples', 'Consumer Discretionary', 'Communication', 'Transport'];
export const COUNTRIES = ['United States', 'Canada', 'Mexico', 'Brazil', 'Argentina', 'Chile', 'Colombia', 'Peru', 'United Kingdom', 'Ireland',
  'France', 'Germany', 'Netherlands', 'Belgium', 'Switzerland', 'Austria', 'Italy', 'Spain', 'Portugal', 'Sweden',
  'Norway', 'Denmark', 'Finland', 'Poland', 'Czechia', 'Greece', 'Turkey', 'Israel', 'Saudi Arabia', 'United Arab Emirates',
  'South Africa', 'Nigeria', 'Egypt', 'India', 'China', 'Japan', 'South Korea', 'Singapore', 'Australia', 'New Zealand'];
export const STATUSES = ['Open', 'Closed', 'Pre-market', 'Halted'];

/** The 16 columns, in order: [field, title]. */
export const COLUMNS = [
  ['id', 'ID'], ['name', 'Name'], ['symbol', 'Symbol'], ['sector', 'Sector'], ['country', 'Country'], ['price', 'Price'],
  ['change', 'Change %'], ['volume', 'Volume'], ['mcap', 'Market cap'], ['pe', 'P/E'], ['listed', 'Listed'], ['updated', 'Updated'],
  ['active', 'Active'], ['rating', 'Rating'], ['status', 'Status'], ['score', 'Score'],
];

/** The extra numeric columns of the wide case (c16 to c99): a cheap hash of the id, no generator. */
export const extra = (id, k) => (Math.imul(id, Math.imul(k + 7, 0x9E3779B1) | 1) >>> 0) % 100000 / 100;

const names = new Array(PRE.length * MID.length * KIND.length);
const days = new Array(9500);
const DAY = 86400000, EPOCH_2000 = 946684800000, DEC_2026 = 1796083200000;
const pad = (v) => (v < 10 ? '0' : '') + v;
const ymd = (d) => `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())}`;

/** The seeded stream of row i: mulberry32, returning unsigned 32-bit integers. */
export function rowRng(i) {
  let s = Math.imul(i + 1, 0x9E3779B1) ^ 0x2545F491;
  return () => {
    s = s + 0x6D2B79F5 | 0;
    let t = Math.imul(s ^ s >>> 15, 1 | s);
    t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
    return (t ^ t >>> 14) >>> 0;
  };
}

/** Row i (0-based); its id is i + 1. */
export function row(i) {
  const r = rowRng(i);
  const ni = r() % names.length;
  const name = names[ni] ??= `${PRE[ni % 64]}${MID[(ni >>> 6) % 64]} ${KIND[(ni >>> 12) % 24]}`;
  const k = r() % 500, v = Math.imul(k, 7919) % 17576;
  const symbol = String.fromCharCode(65 + (v % 26), 65 + ((v / 26 | 0) % 26), 65 + ((v / 676 | 0) % 26));
  const sector = SECTORS[r() % 12];
  const country = COUNTRIES[r() % 40];
  const cents = 100 + r() % 99900;
  const change = ((r() % 2001) - 1000) / 100;
  const volume = r() % 5000000;
  const shares = 1000000 + r() % 999000000;
  const pv = r();
  const pe = pv % 20 === 0 ? null : (100 + (pv >>> 5) % 6000) / 100;
  const di = r() % 9500;
  const listed = days[di] ??= ymd(new Date(EPOCH_2000 + di * DAY));
  const sec = r() % (7 * 86400);
  const u = new Date(DEC_2026 + sec * 1000);
  const updated = `${ymd(u)} ${pad(u.getUTCHours())}:${pad(u.getUTCMinutes())}`;
  const active = r() % 5 !== 0;
  const rating = 1 + r() % 5;
  const sv = r() % 10;
  const status = STATUSES[sv < 6 ? 0 : sv < 8 ? 1 : sv < 9 ? 2 : 3];
  const score = r() % 101;
  return { id: i + 1, name, symbol, sector, country, price: cents / 100, change, volume, mcap: cents * shares / 100, pe, listed, updated, active, rating, status, score };
}

/** n rows; with wide > 16, also the columns c16 … c(wide-1). */
export function rows(n, wide = 16) {
  const out = new Array(n);
  for (let i = 0; i < n; i++) {
    const o = row(i);
    for (let k = 16; k < wide; k++) o['c' + k] = extra(o.id, k);
    out[i] = o;
  }
  return out;
}

/** The columns of the wide case: the 16, then c16 … c(wide-1). */
export const columns = (wide = 16) => [...COLUMNS, ...Array.from({ length: Math.max(0, wide - 16) }, (_, j) => ['c' + (j + 16), 'C' + (j + 16)])];

/** The line of a row that the checksum hashes: every field, numbers as integers. */
export function line(o) {
  return [o.id, o.name, o.symbol, o.sector, o.country, Math.round(o.price * 100), Math.round(o.change * 100), o.volume,
    Math.round(o.mcap * 100), o.pe === null ? -1 : Math.round(o.pe * 100), o.listed, o.updated, o.active ? 1 : 0, o.rating, o.status, o.score].join('|');
}

/** FNV-1a (32-bit) over the UTF-16 code units of the first n lines, each followed by "\n", as 8 hex digits. */
export function checksum(n = 1000) {
  let h = 0x811C9DC5;
  for (let i = 0; i < n; i++) {
    const s = line(row(i)) + '\n';
    for (let j = 0; j < s.length; j++) { h ^= s.charCodeAt(j); h = Math.imul(h, 16777619); }
  }
  return (h >>> 0).toString(16).padStart(8, '0');
}
