// Moves the preload of the lazily loaded scheduler piece (SchedulerPiece.cs) to the pages that use it.
// NetWasm.UI's publish step links every browser/*.wasm from index.html, which every prerendered page copies, so
// every page would fetch the 1.6 MB (gzip) piece at start-up and gain nothing from the split.
//   node tools/site-piece-preload.mjs drop <publish dir>/index.html   before the routes are prerendered
//   node tools/site-piece-preload.mjs add <publish dir>/index.html    after: links the piece from its own pages
// Run by BlaizioNw.Site.csproj (SiteDropPiecePreload, SiteAddPiecePreload).
import { readFile, readdir, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';

const [mode, index] = process.argv.slice(2);
if (!['drop', 'add'].includes(mode) || !index) {
  console.error('usage: node tools/site-piece-preload.mjs drop|add <publish dir>/index.html');
  process.exit(2);
}
const root = dirname(index);

// The piece's pages, relative to the publish folder, as the prerender writes them (route -> route.html).
const pieces = {
  scheduler: [/^scheduler\.html$/, /^scheduler\/.+\.html$/, /^examples\/dashboard\.html$/, /^examples\/dashboard\/.+\.html$/],
};

const preloadOf = /^[ \t]*<link rel="preload"[^>]*href="([^"]*?)([^"/]+)\.lazy\.wasm"[^>]*>\r?\n/gm;
const mainPreload = /^([ \t]*<link rel="preload"[^>]*href="[^"]*?)([^"/.]+)\.wasm("[^>]*>)\r?\n/m;

if (mode === 'drop') {
  const html = await readFile(index, 'utf8');
  const kept = html.replace(preloadOf, '');
  if (kept !== html) await writeFile(index, kept);
  console.log(`piece-preload: ${kept === html ? 'no piece preload in' : 'dropped the piece preloads from'} ${index}`);
} else {
  const files = await list(root);
  let linked = 0;
  for (const [piece, pages] of Object.entries(pieces)) {
    for (const file of files.filter(f => pages.some(p => p.test(f)))) {
      const path = join(root, file);
      const html = await readFile(path, 'utf8');
      const main = mainPreload.exec(html);
      if (!main || html.includes(`.${piece}.lazy.wasm"`)) continue;
      const link = `${main[1]}${main[2]}.${piece}.lazy.wasm${main[3]}\n`;
      await writeFile(path, html.replace(main[0], main[0] + link));
      linked++;
    }
  }
  console.log(`piece-preload: linked the piece from ${linked} page(s)`);
}

async function list(dir, prefix = '') {
  const out = [];
  for (const entry of await readdir(dir, { withFileTypes: true })) {
    const rel = prefix + entry.name;
    if (entry.isDirectory()) out.push(...await list(join(dir, entry.name), rel + '/'));
    else if (entry.name.endsWith('.html')) out.push(rel);
  }
  return out;
}
