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
node tests/e2e/scheduler.mjs artifacts/site                # the scheduler page and its chrome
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

## Scheduler chrome

`src/BlaizioNw.Scheduler` (namespace `BlaizioNw.Scheduler`) puts BlaizioNw around the family's
[scheduler](https://github.com/james-j-li/netwasm-scheduler) timeline: a toolbar, a context menu and an
event editor, made of Blaizio components and wired through the timeline's hooks. Live at
[`/scheduler`](https://james-j-li.github.io/blaizio-netwasm/scheduler).

```csharp
var chrome = new BzSchedulerChrome();
var model = new TimelineModel(schedule, chrome.Options(new TimelineOptions { ColourOf = e => e.Id % 4 }));

Div(chrome.Toolbar(model),                                   // BzSchedulerToolbar
    Div(Class("flex h-[34rem] flex-col"), chrome.View(model)), // the TimelineView; give it a height
    chrome.Overlays(model));                                  // BzSchedulerMenu + BzSchedulerEventEditor
```

- **`BzSchedulerToolbar`**: Earlier / Today / Later, Hours | Days | Weeks, find (Enter for the next
  match), Undo and Redo named after the edit, Level, and a View popover (dependency lines Off / Focus /
  All, density, soft or solid bars, zebra rows, critical path). `Show*` hides a part, `Trailing` takes
  your own controls, `IdPrefix` gives the controls ids. Undo, Redo and Level hide while read-only.
- **`BzSchedulerMenu`**: right-click, long-press, the Menu key or Shift+F10. On an event: Edit…,
  Rename, previous / next on its resource, Delete; on empty space: New event here (four hours, then its
  name), Go to today. Edits go the keyboard's way, so `CanEdit` is asked.
- **`BzSchedulerEventEditor`**: Shift+Enter, Enter twice, or Edit… in the menu. A popover at the bar
  (a dialog below 640 px): name, resource (a combobox that lists at most 50 matches, for thousands of
  resources), start no earlier than, work in hours, what the schedule made of it, and Delete, Cancel,
  Save. Save goes through the model's edit methods, so it animates and undoes; it takes one undo step
  per kind of change (place, work, name), since the model has no edit that changes several at once.

The chrome's hooks only set two signals (`chrome.Menu`, `chrome.Editor`); the components can be used
on their own with your own signals. It is not on NuGet yet (`IsPackable=false`), because the scheduler
is not: reference the project, with the scheduler as a submodule. It targets `net10.0-netwasm`, as the
timeline does. One snag: in code whose namespace is under `BlaizioNw` (say `BlaizioNw.MyApp`), the
namespace `BlaizioNw.Scheduler` hides NetWasm.UI's `Scheduler` class; write
`NetWasm.UI.Reactive.Scheduler` there.
