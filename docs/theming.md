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
