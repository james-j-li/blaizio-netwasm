// Prepares Blaizio's style sources for a library build (run by `pnpm build` before Tailwind):
//   - the "ember" style (Blaizio's default) is scoped under .style-ember on <html> upstream, so an
//     app picks one of eight at runtime; BlaizioNw ships one, so it applies from :root;
//   - dark mode is Blaizio's .dark class on <html> OR data-theme="dark", the convention apps built
//     on NetWasm.UI templates use, so either switch works;
//   - dark fills of --primary are not deepened toward black: upstream darkens them so a white label
//     clears AA, but BlaizioNw's dark --primary carries a dark label (see upstream-tokens-nova.css),
//     which the deepening would sink below 4.5:1.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

mkdirSync('generated', { recursive: true });

const undeepen = (css) => css.replaceAll('color-mix(in_oklab,var(--primary)_85%,black)', 'var(--primary)');
const style = undeepen(readFileSync('../upstream/styles/style-ember.css', 'utf8'))
  .replace(/^\.style-ember \{/m, ':root {');
writeFileSync('generated/style-ember.css', style);
writeFileSync('generated/shared.css', undeepen(readFileSync('../upstream/styles/shared.css', 'utf8')));

const tokens = readFileSync('upstream-tokens-nova.css', 'utf8')
  .replace(/:root,\s*\n\.bz-theme-base \{/, ':root {')
  .replace(/\.dark,\s*\n\.dark \.bz-theme-base \{/, ':root.dark,\n:root[data-theme="dark"] {')
  .replace(/\.bz-theme-base \{[^}]*\}/g, '');
writeFileSync('generated/tokens.css', tokens);
console.log('prepared generated/style-ember.css, generated/shared.css and generated/tokens.css');
