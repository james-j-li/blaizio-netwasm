// Bundles the two competitor pages that need it (TanStack, and Glide with React) into dist/.
// The other libraries are served straight from node_modules by bench/grid.mjs.
import { build } from 'esbuild';

await build({
  entryPoints: { tanstack: 'pages/tanstack.js', glide: 'pages/glide.js' },
  bundle: true, format: 'esm', minify: true, outdir: 'dist', target: 'es2022',
  define: { 'process.env.NODE_ENV': '"production"' },
  logLevel: 'info',
});
