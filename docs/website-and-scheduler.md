# The website and the scheduler

`site/` is the project's website: a landing page with live demos, a searchable index of every
component, and one page per component with its live examples and the C# that renders them (the
gallery's sections, shown in a Code tab). It is itself a NetWasm.UI app built on BlaizioNw.

**Live: https://james-j-li.github.io/blaizio-netwasm/**

`.github/workflows/pages.yml` publishes it to GitHub Pages on every push. In the repository's
Settings > Pages, set the Source to "GitHub Actions" once.

```sh
dotnet publish site -c Release -o artifacts/site
cp artifacts/site/index.html artifacts/site/404.html     # deep links, as the workflow does
node tests/e2e/site.mjs artifacts/site                     # SITE_BASE=/blaizio-netwasm tests it under a path
node tests/e2e/example.mjs artifacts/site                  # the example app
```

`.github/workflows/ci.yml` builds and tests every pull request and `claude/*` branch, and keeps the
published gallery and site as artifacts to run these checks against.

The site also hosts the family's **[scheduler](https://github.com/james-j-li/netwasm-scheduler)**
at `/scheduler`: its timeline component, live and in this theme. It is a git submodule in
`external/netwasm-scheduler`, so clone with `--recurse-submodules` (or run
`git submodule update --init` in an existing clone) before building the site or the solution.

**The two are kept in step.** The scheduler's CI builds this site against every scheduler change,
so a change that would break it fails there first. After a push to the scheduler's default branch,
`.github/workflows/scheduler-sync.yml` here moves the submodule to it, checks that the site builds,
commits the new pin and redeploys the site. It runs at once when the scheduler has a
`FAMILY_SYNC_TOKEN` secret (a fine-grained token for this repository, Contents: read and write),
and every six hours regardless. Both repositories must use the same .NET SDK, NetWasm.Sdk and
NetWasm.UI: CI and the Pages build run `node tools/scheduler-sync.mjs check`, which names any that
differ, so upgrade them in both together. By hand:

```sh
node tools/scheduler-sync.mjs update        # the scheduler's latest commit (or: update <ref>)
git add external/netwasm-scheduler && git commit -m "Sync the scheduler"
```

A new component needs a gallery section (`samples/Gallery/Sections`) and an entry in
`site/Catalog.cs`. The pages are client-rendered for now; `site/BlaizioNw.Site.csproj` says what
stops NetWasm.UI's prerendering.
