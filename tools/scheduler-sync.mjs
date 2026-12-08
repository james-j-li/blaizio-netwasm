// Keeps the family's scheduler (the submodule in external/netwasm-scheduler) in step with this
// repository. No dependencies: Node and git only.
//
//   node tools/scheduler-sync.mjs check     both repositories build with the same toolchain
//   node tools/scheduler-sync.mjs update    move the submodule to the scheduler's latest commit, then check
//   node tools/scheduler-sync.mjs update <ref>   ... or to a branch, tag or commit
//
// "The same toolchain" is what the site needs to compile the scheduler's timeline beside BlaizioNw:
// the .NET SDK and NetWasm.Sdk pinned in global.json, and the NwUi.Browser (NetWasm.UI) version range
// in Directory.Packages.props. Upgrade them in both repositories together; this says which differ.
//
// In GitHub Actions, `update` writes changed, sha, short and subject to $GITHUB_OUTPUT for the
// scheduler-sync workflow.
import { execFileSync } from 'node:child_process';
import { appendFileSync, existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const here = process.cwd();
const sub = join(here, 'external', 'netwasm-scheduler');
const git = (...args) => execFileSync('git', ['-C', sub, ...args], { encoding: 'utf8' }).trim();

function toolchain(root) {
  const global = JSON.parse(readFileSync(join(root, 'global.json'), 'utf8'));
  const packages = readFileSync(join(root, 'Directory.Packages.props'), 'utf8');
  const nwui = /<PackageVersion\s+Include="NwUi\.Browser"\s+Version="([^"]+)"/.exec(packages)?.[1];
  return {
    '.NET SDK (global.json sdk.version)': global.sdk?.version,
    'NetWasm.Sdk (global.json msbuild-sdks)': global['msbuild-sdks']?.['NetWasm.Sdk'],
    'NetWasm.UI (NwUi.Browser in Directory.Packages.props)': nwui,
  };
}

function check() {
  if (!existsSync(join(sub, 'global.json'))) {
    console.error('external/netwasm-scheduler is empty: run `git submodule update --init` first.');
    return false;
  }
  const ours = toolchain(here), theirs = toolchain(sub);
  let same = true;
  for (const name of Object.keys(ours)) {
    const ok = ours[name] === theirs[name];
    same &&= ok;
    console.log(`${ok ? 'same     ' : 'DIFFERENT'} ${name}: blaizio-netwasm ${ours[name]}, netwasm-scheduler ${theirs[name]}`);
  }
  if (!same) console.error('Upgrade both repositories together: the site compiles the scheduler beside BlaizioNw.');
  return same;
}

function output(values) {
  if (!process.env.GITHUB_OUTPUT) return;
  appendFileSync(process.env.GITHUB_OUTPUT, Object.entries(values).map(([k, v]) => `${k}=${String(v).replace(/\r?\n/g, ' ')}\n`).join(''));
}

function update(ref) {
  if (!existsSync(join(sub, '.git'))) {
    execFileSync('git', ['submodule', 'update', '--init', 'external/netwasm-scheduler'], { stdio: 'inherit' });
  }
  // Without a ref, the scheduler's default branch, whatever it is called.
  ref ??= /ref: refs\/heads\/(\S+)\s+HEAD/.exec(git('ls-remote', '--symref', 'origin', 'HEAD'))?.[1];
  if (!ref) throw new Error('Could not find the scheduler repository\'s default branch.');
  const before = git('rev-parse', 'HEAD');
  git('fetch', '--quiet', 'origin', ref);
  git('checkout', '--quiet', '--detach', 'FETCH_HEAD');
  const sha = git('rev-parse', 'HEAD');
  const short = sha.slice(0, 7);
  const subject = git('log', '-1', '--format=%s');
  const changed = sha !== before;
  console.log(changed ? `Scheduler moved ${before.slice(0, 7)} -> ${short} (${ref}): ${subject}` : `Scheduler already at ${short} (${ref}).`);
  output({ changed, sha, short, subject });
  return check();
}

const [command, ref] = process.argv.slice(2);
let ok;
if (command === 'check') ok = check();
else if (command === 'update') ok = update(ref);
else {
  console.error('Usage: node tools/scheduler-sync.mjs check | update [ref]');
  ok = false;
}
process.exitCode = ok ? 0 : 1;
