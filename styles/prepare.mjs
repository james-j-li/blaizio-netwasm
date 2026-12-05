// Prepares Blaizio's style sources for a library build (run by `pnpm build` before Tailwind):
//   - the "ember" style (Blaizio's default) is scoped under .style-ember on <html> upstream, so an
//     app picks one of eight at runtime; BlaizioNw ships one, so it applies from :root;
//   - dark mode is Blaizio's .dark class on <html> OR data-theme="dark", the convention apps built
//     on NetWasm.UI templates use, so either switch works.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

mkdirSync('generated', { recursive: true });

const style = readFileSync('../upstream/styles/style-ember.css', 'utf8')
  .replace(/^\.style-ember \{/m, ':root {');
writeFileSync('generated/style-ember.css', style);

const tokens = readFileSync('upstream-tokens-nova.css', 'utf8')
  .replace(/:root,\s*\n\.bz-theme-base \{/, ':root {')
  .replace(/\.dark,\s*\n\.dark \.bz-theme-base \{/, ':root.dark,\n:root[data-theme="dark"] {')
  .replace(/\.bz-theme-base \{[^}]*\}/g, '');
writeFileSync('generated/tokens.css', tokens);
console.log('prepared generated/style-ember.css and generated/tokens.css');
