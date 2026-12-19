# Contributing to BlaizioNw

Thanks for helping. BlaizioNw is MIT licensed and open to everyone: bug reports, docs fixes, demos,
benchmarks, new components and ports of the remaining Blaizio pieces are all welcome. You don't need
to ask before opening a small pull request.

By taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Ways to help

- **Report a bug** with the [bug form](https://github.com/james-j-li/blaizio-netwasm/issues/new?template=bug_report.yml).
  A minimal snippet (the C# that renders the component) and the browser you saw it in help most.
- **Suggest a feature** with the [feature form](https://github.com/james-j-li/blaizio-netwasm/issues/new?template=feature_request.yml).
  For a large change (a new package, a new public API, a rewrite), open an issue first so the design
  can be agreed before you spend the time.
- **Ask a question** in [Discussions](https://github.com/james-j-li/blaizio-netwasm/discussions) if
  they are enabled, or in an issue otherwise.
- **Pick up work**: issues labelled `good first issue` or `help wanted`, and the gaps named in
  [PORTING.md](PORTING.md).
- **Report a security problem privately**, never in a public issue: see [SECURITY.md](SECURITY.md).

## Set up

You need the .NET SDK 10.0.303 or later (`global.json`), and Node 22 with Playwright for the browser
checks.

```sh
git clone --recurse-submodules https://github.com/james-j-li/blaizio-netwasm
cd blaizio-netwasm
dotnet build && dotnet test
```

The scheduler is a submodule (`external/netwasm-scheduler`). In an existing clone run
`git submodule update --init`. Changes to the scheduler itself go to
[its repository](https://github.com/james-j-li/netwasm-scheduler).

### Building everything

Requires .NET SDK 10.0.303 or later (NetWasm's minimum; pinned in `global.json`).

```sh
dotnet build && dotnet test
dotnet publish samples/Gallery -c Debug -o artifacts/gallery
for t in tests/e2e/*.mjs; do case "${t##*/}" in site.mjs|hydration.mjs|example.mjs|erp.mjs|grid.mjs|scheduler.mjs|scheduler-demos.mjs|scheduler-data.mjs|scheduler-calendar.mjs|scheduler-event-dialog.mjs|scheduler-assistant.mjs|scheduler-my.mjs|pawtrace.mjs) ;; *) node $t artifacts/gallery || break ;; esac; done   # needs playwright
```

Node is a development-only dependency, used in two places:
- `src/BlaizioNw.Browser/lib`: `pnpm install && pnpm build` rebuilds the behaviour bundle.
- `styles/`: `pnpm install && pnpm build` regenerates `blaizio.css` after a ported component
  adds classes, and `site/wwwroot/site.tw.css` (the library sheet plus the site's own classes,
  built together so utilities keep Tailwind's order).

Both outputs are committed, so a consumer never needs Node.

The website and its checks are described in [docs/website-and-scheduler.md](docs/website-and-scheduler.md).

## Making a change

1. Fork the repository and branch from the default branch.
2. Make the change. Where things go and how a Blazor component translates to NetWasm.UI is in
   [PORTING.md](PORTING.md); the full checklist for a component (gallery section, site page,
   styles, generated reference) is in
   [`plugins/blaizio/skills/blaizio-contributing`](plugins/blaizio/skills/blaizio-contributing/SKILL.md).
3. Add or update tests:
   - unit tests in `tests/BlaizioNw.Tests` (NwUi.Testing, no browser needed);
   - a browser check in `tests/e2e/` when behaviour depends on the browser (focus, scrolling, drags).
4. Run what CI runs before you push:

   ```sh
   dotnet build BlaizioNw.slnx && dotnet test tests/BlaizioNw.Tests --no-build
   node --test tests/js/*.test.mjs
   node plugins/blaizio/scripts/gen-reference.mjs --check   # run it without --check to regenerate
   node tools/scheduler-sync.mjs check
   ```

5. Open a pull request and fill in the template. CI builds, tests, publishes the gallery and the site
   and runs the Playwright checks on every pull request.

### Rules that keep the library consistent

- **Keep upstream's contract** for ported components: element types, `role` and `aria-*`,
  `data-state` and `data-slot` values and the class strings. Name anything you leave out in a comment
  at the top of the file and in PORTING.md.
- **Class strings are literals.** The CSS build scans `.cs` files, so an interpolated class is never
  generated. After adding classes, run `cd styles && pnpm install && pnpm build` and commit the
  output.
- **Accessibility is not optional**: keyboard support, visible focus, labels, and contrast in light
  and dark mode. The browser checks test several of these.
- **Performance claims need numbers.** A change to `BzPlot`, `BzDataGrid` or the scheduler page
  that may affect speed should include a run of `bench/plot.mjs` or `bench/grid.mjs` before and after,
  on the same machine.
- Keep pull requests focused: one fix or feature per PR is easier to review and to revert.
- Commit messages: a short summary line in the imperative ("Fix menu focus on close"), then a body
  saying why, if it isn't obvious.

## Versions and the changelog

All packages share one version, `<Version>` in `Directory.Build.props`. Add a line under
`## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md) for any change a user would notice.

## Releasing

A maintainer releases from GitHub: **Actions > Publish > Run workflow** on the default branch.

- **version**: `X.Y.Z`, or empty to release the version already in `Directory.Build.props`.
- **prerelease** (ticked by default): publishes `X.Y.Z-preview.N`, numbered on from the last
  preview of that version. Untick it for the stable `X.Y.Z`, which also moves the `[Unreleased]`
  notes in CHANGELOG.md under a dated `X.Y.Z` heading.

The run commits the new version (`Directory.Build.props`, the README badge, CHANGELOG.md) when it
changed, packs every package at that commit, pushes them to nuget.org through Trusted Publishing,
then creates the tag and a GitHub release (marked as a prerelease for a preview) with the packages
attached. A version that is already tagged is refused.

**The scheduler first.** The `BlaizioNw.Scheduler*` packages depend on `NetWasmScheduler.*` at the
version pinned by the `external/netwasm-scheduler` submodule. Release that version of the scheduler
(from its repository) to nuget.org before releasing BlaizioNw, or the scheduler chrome packages will
not restore. Only `src/*` is packed here; the scheduler's projects are never pushed from this repository. Pull requests that touch the packaging run
the same workflow's pack step, so a broken package shows up before a release.

## Review

A maintainer reviews every pull request. Expect questions; they are about the code, not about you.
Once CI is green and the review is approved, the pull request is squash-merged. If nobody has
responded within a week, a polite ping on the PR is welcome.

## Licence of contributions

BlaizioNw is under the [MIT licence](LICENSE.md). By submitting a contribution you agree that it is
licensed under the same terms (inbound = outbound); there is no separate contributor agreement to sign.
Only submit work you have the right to license this way. Code copied from another project must have
an MIT-compatible licence and keep its notice.
