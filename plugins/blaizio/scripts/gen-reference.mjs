// Regenerates the component reference the blaizio-components skill reads:
//   skills/blaizio-components/references/index.md          one line per component page
//   skills/blaizio-components/references/components/*.md   API (from src/) + live demo source (from the gallery)
//   site/wwwroot/llms.txt                                  the website's map for language models (llmstxt.org)
// Run from the repository root after adding or changing a component:
//   node plugins/blaizio/scripts/gen-reference.mjs
// The output is committed; `--check` exits 1 when it is out of date (for CI).
import { readFileSync, writeFileSync, readdirSync, mkdirSync, existsSync, rmSync, statSync } from "node:fs";
import { join, relative } from "node:path";

const root = process.cwd();
const check = process.argv.includes("--check");
const outDir = join(root, "plugins/blaizio/skills/blaizio-components/references");
const uiDir = join(root, "src/BlaizioNw.Ui");
const sectionsDir = join(root, "samples/Gallery/Sections");
const siteBase = "https://james-j-li.github.io/blaizio-netwasm";

if (!existsSync(uiDir) || !existsSync(join(root, "site/Catalog.cs"))) {
  console.error("Run from the blaizio-netwasm repository root.");
  process.exit(2);
}

const walk = (dir) => readdirSync(dir).flatMap((n) => {
  const p = join(dir, n);
  if (statSync(p).isDirectory()) return n === "bin" || n === "obj" ? [] : walk(p);
  return p.endsWith(".cs") ? [p] : [];
});
// Projects outside Ui and Base whose public types a page documents: a demo that uses one of their
// types gets the whole project's public API (BzDataGrid needs GridModel, GridColumns, ...).
const extraProjects = ["src/BlaizioNw.Grid", "src/BlaizioNw.Grid.Charts"].map((d) => join(root, d)).filter((d) => existsSync(d));

// ---- 1. Public types and members of BlaizioNw.Ui, by file --------------------------------------
const clean = (s) => s.replace(/<see cref="([^"]+)"\s*\/>/g, "`$1`").replace(/<c>(.*?)<\/c>/g, "`$1`")
  .replace(/<paramref name="([^"]+)"\s*\/>/g, "`$1`").replace(/<see langword="([^"]+)"\s*\/>/g, "`$1`")
  .replace(/<\/?(para|summary|list|item|description|b|i)[^>]*>/g, " ").replace(/&lt;/g, "<").replace(/&gt;/g, ">")
  .replace(/&amp;/g, "&").replace(/\s+/g, " ").trim();

function parseFile(file) {
  const lines = readFileSync(file, "utf8").split("\n");
  const types = [];
  let doc = [];
  let current = null;
  for (const raw of lines) {
    const line = raw.trim();
    if (line.startsWith("///")) { doc.push(line.slice(3)); continue; }
    const summary = clean(doc.join(" "));
    doc = line.startsWith("[") ? doc : [];
    const t = raw.match(/^public (?:sealed |static |abstract |readonly |partial )*(class|enum|record struct|record|struct|interface|delegate) ([^\s:({;]+(?:<[^>]+>)?)(.*)$/);
    if (t) {
      current = { kind: t[1], name: t[2], summary, members: [], file };
      if (t[1] === "enum") {
        const inline = t[3].match(/\{([^}]*)\}/);
        current.values = inline ? inline[1].split(",").map((v) => v.trim()).filter(Boolean) : [];
        current.closed = !!inline;
      }
      if (t[1] === "record" || t[1] === "record struct") current.signature = (t[2] + t[3]).replace(/\s*[;{].*$/, "");
      if (t[1] === "delegate") current.signature = raw.replace(/^public delegate /, "").replace(/;\s*$/, "").trim();
      types.push(current);
      continue;
    }
    if (!current) continue;
    if (current.kind === "enum" && !current.closed) {
      if (line.startsWith("}")) { current.closed = true; continue; }
      if (/^[A-Z]\w*(\s*=\s*[^,]+)?,?$/.test(line)) { current.values.push(line.replace(/,$/, "")); continue; }
      continue;
    }
    const p = raw.match(/^    public (?!override|sealed|class|enum|record)(?:static |virtual |required )*([^=(]+?) ([A-Z]\w*) \{ get; (?:set|init); \}(?:\s*=\s*(.+);)?/);
    if (p) { current.members.push({ type: p[1].trim(), name: p[2], def: p[3]?.trim(), summary }); continue; }
    const m = raw.match(/^    public (?!override|sealed|class|enum|record|const)(static )?([^=(]+?) ([A-Z]\w*)\(([^)]*)\)/);
    if (m && !raw.includes(" Build(")) { current.members.push({ method: true, type: m[2].trim(), name: m[3], args: m[4], isStatic: !!m[1], summary }); continue; }
  }
  return types;
}

const typesByFile = new Map(); // BlaizioNw.Ui, plus Base's public services (Base* headless types are left out)
const fileOfType = new Map();
for (const f of [...walk(uiDir), ...walk(join(root, "src/BlaizioNw.Base")), ...extraProjects.flatMap(walk)]) {
  const types = parseFile(f);
  typesByFile.set(f, types);
  for (const t of types) fileOfType.set(t.name.replace(/<.*/, ""), f);
}

// ---- 2. Catalog entries (site/Catalog.cs) --------------------------------------------------------
const catalog = readFileSync(join(root, "site/Catalog.cs"), "utf8");
const entries = [...catalog.matchAll(/new\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)", \[([^\]]*)\]\)/g)].map((m) => ({
  slug: m[1], label: m[2], blurb: m[3], category: m[4],
  sections: [...m[5].matchAll(/"([A-Za-z]+)"\)/g)].map((s) => s[1]),
}));

// ---- 3. One file per entry -----------------------------------------------------------------------
function renderType(t) {
  const out = [];
  const rel = relative(root, t.file);
  if (t.kind === "enum") {
    out.push(`- \`enum ${t.name}\`: ${t.values.join(", ")}${t.summary ? `. ${t.summary}` : ""}`);
    return out.join("\n");
  }
  if (t.signature) {
    out.push(`- \`${t.kind} ${t.signature}\`${t.summary ? `: ${t.summary}` : ""}`);
    return out.join("\n");
  }
  out.push(`### ${t.name}`, "", `${t.kind} in \`${rel}\`${t.summary ? `. ${t.summary}` : ""}`, "");
  for (const m of t.members) {
    if (m.method) out.push(`- \`${m.isStatic ? "static " : ""}${m.type} ${m.name}(${m.args})\`${m.summary ? `: ${m.summary}` : ""}`);
    else out.push(`- \`${m.type} ${m.name}\`${m.def ? ` = \`${m.def}\`` : ""}${m.summary ? `: ${m.summary}` : ""}`);
  }
  if (t.members.length === 0) out.push("- (no public settable properties)");
  return out.join("\n");
}

const files = new Map();
for (const e of entries) {
  const sources = e.sections.map((s) => ({ name: s, path: join(sectionsDir, `${s}Section.cs`) })).filter((s) => existsSync(s.path));
  // The API: the family folder of each demo, else the files that declare the Bz types the demos use.
  // Services and options the demos name (ToastService, ThemeService, ...) come from Base or Ui.
  const apiFiles = new Set();
  const used = sources.flatMap((s) => [...readFileSync(s.path, "utf8").matchAll(/\b([A-Z]\w+)\b/g)].map((m) => m[1]));
  for (const s of e.sections) {
    const dir = join(uiDir, "Components", s);
    if (existsSync(dir)) for (const f of walk(dir)) apiFiles.add(f);
  }
  const projects = extraProjects.filter((project) => used.some((n) => fileOfType.get(n)?.startsWith(project + "/")));
  for (const project of projects) for (const f of walk(project)) apiFiles.add(f);
  const from = projects.length ? projects.map((d) => `\`${relative(root, d)}\``).join(", ") : "`src/BlaizioNw.Ui`";
  // Shared helpers every page uses are documented in the skill itself, not repeated per page.
  const shared = new Set(["BzGlyphs", "BzIcon", "Primitive", "Contents", "BzRenderProps"]);
  if (apiFiles.size === 0) for (const n of used) if (/^(Bz|Base)/.test(n) && !shared.has(n) && fileOfType.has(n)) apiFiles.add(fileOfType.get(n));
  for (const n of used) if (/(Service|Options)$/.test(n) && fileOfType.has(n)) apiFiles.add(fileOfType.get(n));
  // Headless Base* types only where the demo itself builds on them (Color Area); elsewhere the Bz* wrapper is the API.
  const types = [...apiFiles].sort().flatMap((f) => typesByFile.get(f) ?? [])
    .filter((t) => !t.name.startsWith("Base") || used.includes(t.name.replace(/<.*/, "")));
  const comps = types.filter((t) => t.kind !== "enum" && !t.signature);
  const small = types.filter((t) => t.kind === "enum" || t.signature);

  const md = [
    `# ${e.label}`,
    "",
    `${e.blurb} Category: ${e.category}. Live page: ${siteBase}/components/${e.slug}`,
    "",
    `Generated by \`plugins/blaizio/scripts/gen-reference.mjs\` from ${from} and the gallery. Do not edit by hand.`,
    "",
    "## API",
    "",
    ...(small.length ? ["Enums and records:", "", ...small.map(renderType), ""] : []),
    ...comps.map((t) => renderType(t) + "\n"),
    "## Demo source",
    "",
    "The live demo on the component page, verbatim (it compiles and is checked by tests/e2e).",
    "",
    ...sources.flatMap((s) => [`### ${relative(root, s.path)}`, "", "```csharp", readFileSync(s.path, "utf8").trimEnd(), "```", ""]),
  ].join("\n");
  files.set(`components/${e.slug}.md`, md.replace(/\n{3,}/g, "\n\n"));
}

const byCat = new Map();
for (const e of entries) (byCat.get(e.category) ?? byCat.set(e.category, []).get(e.category)).push(e);
const index = [
  "# BlaizioNw components",
  "",
  `Every component page on the site, by category. Read \`components/<slug>.md\` for the API and a working demo. Generated by \`plugins/blaizio/scripts/gen-reference.mjs\`; ${entries.length} pages.`,
  "",
  ...[...byCat].flatMap(([cat, es]) => [`## ${cat}`, "", ...es.map((e) => `- **${e.label}** (\`${e.slug}\`): ${e.blurb}`), ""]),
].join("\n");
files.set("index.md", index);

// The website's llms.txt (https://llmstxt.org): what BlaizioNw is, where the docs are, and every
// component page, linked to the reference above as raw Markdown that a model can read.
const repo = "https://github.com/james-j-li/blaizio-netwasm";
const raw = "https://raw.githubusercontent.com/james-j-li/blaizio-netwasm/claude/charming-dirac-nf3ecn";
const llms = [
  "# BlaizioNw",
  "",
  "> A port of Blaizio, a Blazor component library, to NetWasm.UI: C# UI components compiled to WebAssembly, with no Blazor and no Razor. Also an app layer (app shell, navigation, command palette, dashboard parts), BzPlot (a WebGL2 chart for millions of points), BzDataGrid (a virtualized data grid for a million rows, with sparklines and a chart panel) and a resource scheduler.",
  "",
  "Components are C# classes (`new BzButton { ... }`), not Razor markup. State is signals (`Signal<T>`), children are slots (`ChildContent = new Slot(() => ...)`), and `Build()` runs once. Start an app with `BrowserApp.Start(new App(), new Services().AddBlaizio(), \"#app\")`. Only the parameters in the reference exist: do not borrow them from Blazor, Blaizio or shadcn/ui docs.",
  "",
  "Packages: `BlaizioNw.Base` (headless behaviour and ARIA), `BlaizioNw.Browser` (the browser scripts), `BlaizioNw.Ui` (styled components and `blaizio.css`), `BlaizioNw.Syntax` (code highlighting), `BlaizioNw.Plot` and `BlaizioNw.Plot.Browser` (BzPlot, `services.AddBlaizioPlot()`), `BlaizioNw.Grid` and `BlaizioNw.Grid.Browser` (BzDataGrid, `services.AddBlaizioGrid()`), `BlaizioNw.Grid.Charts` (sparkline columns, header histograms and a chart panel for the grid).",
  "",
  "## Docs",
  "",
  `- [README](${raw}/README.md): quick start, packages and benchmarks`,
  `- [How BzPlot and BzDataGrid are built](${raw}/docs/architecture.md): their APIs, design and tests`,
  `- [Theming and the app layer](${raw}/docs/theming.md): presets, CSS variables and the app-layer components`,
  `- [AI components and the MCP server](${raw}/docs/ai-components.md): a chat panel for any model, its parts, and \`dnx BlaizioNw.Mcp\`, an MCP server with this reference for coding assistants`,
  `- [Markdown and the rich text editor](${raw}/docs/markdown-and-editor.md): Markdown in C# (parse, write, render safely) and the editor built on it`,
  `- [Communication: release notes, What's new and mail](${raw}/docs/communication.md): a Keep a Changelog file as release notes people can filter and search, a What's new button, and mail components (mailbox, list, thread, composer)`,
  `- [Component index](${raw}/plugins/blaizio/skills/blaizio-components/references/index.md): every component page by category`,
  `- [Building UI with BlaizioNw](${raw}/plugins/blaizio/skills/blaizio-components/SKILL.md): how the code is shaped, and the rules that matter`,
  `- [Theming](${raw}/plugins/blaizio/skills/blaizio-theming/SKILL.md): CSS variables, dark mode, the Nova Calm preset, Tailwind in app markup`,
  `- [App setup](${raw}/plugins/blaizio/skills/blaizio-app-setup/SKILL.md): a new NetWasm.UI app with BlaizioNw`,
  `- [PORTING.md](${raw}/PORTING.md): what is ported, what is partial, and what is new here`,
  "",
  "## Pages",
  "",
  `- [Home](${siteBase}/): the landing page`,
  `- [Components](${siteBase}/components): every component with live demos and their source`,
  `- [Plot](${siteBase}/plot): BzPlot with 10 million points, a million scatter points, a live stream and bars`,
  `- [Data Grid](${siteBase}/grid): BzDataGrid with 100,000 to a million rows, editing with undo, 200 columns, sparklines, a chart panel and a benchmark against other grids`,
  `- [Scheduler](${siteBase}/scheduler): the NetWasm.UI resource scheduler (Gantt timeline), from netwasm-scheduler, with BlaizioNw.Scheduler's toolbar (zoom, row filter, grouping, layout, footer), grid columns, context menu, event and link editors, and toasts with Undo`,
  `- [Team calendar](${siteBase}/scheduler/calendar): the scheduler's week, day and month views with BlaizioNw.Scheduler.Calendar's chrome (title, previous / today / next, date jump, view switcher, resource picker, the "+n more" list) and the chrome's editor, menus, quick form and toasts; also List, Year, By person, Print and Split (the timeline beside it, events dragged between them)`,
  `- [Full event editor](${siteBase}/scheduler/event-dialog): BlaizioNw.Scheduler.EventDialog, everything about an event in one dialog (details, time with what moved and why, people with load and a free time, rules, links, checklist, files and notes, activity, custom fields), Save as one undo step, templates`,
  `- [Ask the schedule](${siteBase}/scheduler/assistant): BlaizioNw.Scheduler.Assistant, an Ask panel beside the timeline (a sheet on a phone) that answers questions about the schedule as cards (events, free time, load, conflicts, critical path, what changed, why) and previews proposed changes as ghosts until the person accepts; rule-based with no model, or your own model through a ChatResponder and the schedule's tools`,
  `- [My schedule](${siteBase}/scheduler/my): BlaizioNw.Scheduler.MySchedule, a person's own schedule as a phone app (today, week, month, requests; start and finish work, notes, swaps, time off, a bell of changes) and the planner's requests inbox`,
  `- [Everything together](${siteBase}/scheduler/showcase): the planner's timeline and calendar with Ask, My schedule in a phone frame and the requests inbox, over one schedule`,
  `- [Agent Flow](https://james-j-li.github.io/Pawtrace/flow): from Pawtrace (https://github.com/james-j-li/Pawtrace), the family's AI agent UI kit on BlaizioNw, on its own site: a scripted support agent's chat beside its live flow, waterfall and replay, with an approval and guardrails`,
  `- [Ask Your Data](https://james-j-li.github.io/Pawtrace/data): from Pawtrace, on its own site: a scripted analyst whose replies are views (a chart over 1,000,000 rows, a bar chart and a table, figures, a timeline)`,
  `- [AI Usage](https://james-j-li.github.io/Pawtrace/usage): from Pawtrace, on its own site: the AI usage dashboard (tokens, cost, errors and latency by model, notable runs, every run with its waterfall) over 100,000 runs made in the browser`,
  `- [Example app](${siteBase}/examples/dashboard): a routed dashboard built from the app layer, on a desktop and a phone`,
  `- [Source](${repo}): the repository`,
  "",
  ...[...byCat].flatMap(([cat, es]) => [`## ${cat}`, "", ...es.map((e) =>
    `- [${e.label}](${raw}/plugins/blaizio/skills/blaizio-components/references/components/${e.slug}.md): ${e.blurb} Live: ${siteBase}/components/${e.slug}`), ""]),
].join("\n");
files.set(relative(outDir, join(root, "site/wwwroot/llms.txt")), llms);

// ---- 4. Write or check ---------------------------------------------------------------------------
let stale = [];
const compDir = join(outDir, "components");
const existing = existsSync(compDir) ? readdirSync(compDir).map((n) => `components/${n}`) : [];
for (const [name, text] of files) {
  const p = join(outDir, name);
  if (!existsSync(p) || readFileSync(p, "utf8") !== text) stale.push(name);
}
const orphans = existing.filter((n) => !files.has(n));
if (check) {
  if (stale.length || orphans.length) {
    console.error(`Component reference is out of date (${[...stale, ...orphans].join(", ")}). Run: node plugins/blaizio/scripts/gen-reference.mjs`);
    process.exit(1);
  }
  console.log("Component reference is up to date.");
} else {
  mkdirSync(compDir, { recursive: true });
  for (const n of orphans) rmSync(join(outDir, n));
  for (const [name, text] of files) writeFileSync(join(outDir, name), text);
  console.log(`Wrote ${files.size} files (${stale.length} changed, ${orphans.length} removed).`);
}
