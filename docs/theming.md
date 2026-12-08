# Theming and the app layer

`blaizio.css` is linked into the page automatically. Its colours are CSS variables (`--primary`,
`--background`, `--radius`, …). To restyle, override them after it. Dark mode applies under
`.dark` or `[data-theme="dark"]` on `<html>`. There is no CSS reset: the host page's own
styles stay as they are.

Two colour presets ship in it. **Nova**, Blaizio's purple palette, is the default. **Nova Calm**
is opt-in: the same purple with near-neutral grays, a sidebar a step dimmer than the page and
softer borders, in the manner of today's product dashboards. Turn it on with
`class="preset-calm"` on `<html>`, or at runtime with `ThemePresets.Set("calm")` or a
`BzPresetSwitcher` (the choice is remembered; `site/wwwroot/index.html` shows the pre-paint line
that re-applies it).

The family's scheduler timeline (under `BlaizioNw.Scheduler`) takes both presets with nothing to set:
its `--tl-*` tokens default to these variables. `styles/preset-calm.css` gives it Calm's quieter grid,
lines and shadows, and `styles/scheduler.css` deepens the time ranges' label colours
(`--tl-range-<tone>-text`) so that a range's name keeps 4.5:1 over its tint and hatching, light and
dark, and sets the grid's group rows, badge, load and minimap tokens (`--tl-group`, `--tl-badge-*`,
`--tl-load-*`, `--tl-minimap-*`) so that badge and avatar columns read like `BzBadge` and `BzAvatar`. Both only assign tokens on `.tl-viewport`, in plain colours.

## App layer

Beyond the ported families, BlaizioNw adds the pieces an app is assembled from, built on them and
styled the same way:

| Area | Components |
|---|---|
| Frame | `BzAppShell` (sidebar, top bar, page, phone bar), `BzTopBar`, `BzPageHeader` |
| Navigation | `BzSidebarNavItem` and `BzNavLink` (mark the open page from the router), `BzNavTabs` (tabs that are routes), `BzBreadcrumbTrail`, `BzBottomNav`, `BzStepper` |
| Commands | `BzCommandPalette` (Ctrl/Cmd+K, commands as data, recent first), `BzSearchTrigger`, `BzShortcutsDialog` (`?`) |
| Account | `BzScopeSwitcher` (workspace / team), `BzUserMenu`, `BzNotificationCenter` |
| Dashboard | `BzStatCard` (figure, change, sparkline), `BzStatus` / `BzStatusDot`, `BzBanner`, `BzDescriptionList`, `BzTimeline`, `BzSegmentedControl`, `BzFilterBar` |
| Theme | `BzPresetSwitcher`, `ThemePresets` |

The website's **[example app](https://james-j-li.github.io/blaizio-netwasm/examples/dashboard)**
(`site/Pages/Examples`) puts them together: a routed dashboard with issues, projects, activity and
settings, on a desktop and on a phone.
