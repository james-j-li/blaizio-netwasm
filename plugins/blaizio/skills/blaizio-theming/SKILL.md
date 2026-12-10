---
name: blaizio-theming
description: Restyle or theme a BlaizioNw app - brand colours, dark mode, radius, fonts, chart colours, a theme switcher, styling one component instance, and using Tailwind utility classes in app markup. Use when the request is about how Blaizio components look rather than what they do.
---

# Theming BlaizioNw

The look is one stylesheet, `blaizio.css`, which NetWasm.UI links into the page from the
`BlaizioNw.Ui` package. It is plain CSS built from Blaizio's Tailwind styles, with every colour and
the radius read from CSS variables. **Restyle by setting variables; do not edit `blaizio.css`.**
It has no CSS reset, so the host page's own styles are left alone.

## Brand colours and radius

Link your own stylesheet after it and override the variables:

```css
:root {
  --primary: oklch(0.55 0.2 250);
  --primary-foreground: oklch(0.99 0 0);
  --ring: oklch(0.55 0.2 250);
  --radius: 0.5rem;
}
.dark {
  --primary: oklch(0.7 0.16 250);
  --primary-foreground: oklch(0.15 0.02 250);
}
```

The variables (light values on `:root`, dark on `.dark`):

| Group | Variables |
|---|---|
| Surfaces | `--background` `--foreground` `--card` `--card-foreground` `--popover` `--popover-foreground` |
| Actions | `--primary` `--primary-foreground` `--secondary` `--secondary-foreground` `--accent` `--accent-foreground` |
| Quiet | `--muted` `--muted-foreground` |
| Lines | `--border` `--input` `--ring` |
| Status | `--destructive` `--success` `--warning` `--info` (each with `-foreground`) |
| Charts | `--chart-1` ... `--chart-5` (also the scheduler's bar colours) |
| Sidebar | `--sidebar` `--sidebar-foreground` `--sidebar-primary` `--sidebar-primary-foreground` `--sidebar-accent` `--sidebar-accent-foreground` `--sidebar-border` `--sidebar-ring` |
| Code | `--code` `--code-foreground` `--code-keyword` `--code-string` `--code-number` `--code-comment` `--code-function` `--code-attr` `--code-tag` `--code-line` |
| Shape and type | `--radius` `--font-heading` |

The defaults are Blaizio's "Nova" palette in `styles/upstream-tokens-nova.css`; copy that file's
structure when writing a full theme. Status colours double as text on soft tints, so keep light
values dark enough for AA contrast on white.

## Presets: Nova and Nova Calm

`blaizio.css` ships two colour presets. **Nova** (the variables above) is the default. **Nova Calm**
is opt-in: the same purple primary with near-neutral grays, a sidebar a step dimmer than the page,
softer borders and a slightly tighter radius (0.625rem), in the manner of today's product
dashboards. It keeps every token name, the status colours and the chart palette, so components and
apps need no change. Its values are in `styles/preset-calm.css`.

- Static: `class="preset-calm"` on `<html>`.
- At runtime: `ThemePresets.Set(ThemePresets.Calm)` (or `"nova"` to go back), or put a
  `BzPresetSwitcher` in the UI. The choice is remembered; copy the pre-paint line from
  `site/wwwroot/index.html` into your `index.html` so the page does not flash Nova first.
- Presets and light/dark are independent: Nova Calm has its own dark values (`.dark.preset-calm`).
- Your own variable overrides still apply on top; scope them to `.preset-calm` to change only Calm.

## Big-data plots (BzPlot)

`BzPlot` (`BlaizioNw.Plot`) draws with WebGL, but reads its colours from the same variables when it
starts and whenever `<html>`'s class or `data-theme` changes: series take `--chart-1` ...
`--chart-5` in order, the axes `--muted-foreground`, the grid `--border`, the navigator's shade
`--background`, and the legend and tooltip (plain HTML, `bz-plot.css`) `--foreground` and `--popover`. Set a
series' own colour with `new PlotSeries("Name") { Color = "#0ea5e9" }`. The plot fills its parent's
height, so give the parent one (`h-96` or plain CSS).

## Data grids (BzDataGrid)

`BzDataGrid` (`BlaizioNw.Grid`, `bz-grid.css`) is plain CSS on the same variables: `--background`,
`--foreground`, `--border`, `--muted-foreground` and `--radius` for the frame and text, `--primary` for the
active cell, the range and selected rows, and `--success`, `--destructive`, `--warning` and `--info` for
the tones a column's `Tone` returns (`positive`, `negative`, `warning`, `info`) and for status badges.
Its tints are variables on `.bz-grid` that you can set yourself, on the grid or an element around it:
`--bz-grid-sel` (selected rows), `--bz-grid-range`, `--bz-grid-hover`, `--bz-grid-odd` (zebra rows),
`--bz-grid-head-bg`, `--bz-grid-group-bg`, `--bz-grid-pos` / `--bz-grid-neg` (number tones) and
`--bz-grid-bar` (progress bars). `grid.mjs` turns them into plain colours once per theme change, so rows
never compute `color-mix()` while scrolling; a theme switch is picked up at once. Sparklines and the
chart panel (`BlaizioNw.Grid.Charts`) draw in `--chart-1` to `--chart-5`. Row height follows
`model.Density` (28, 36 or 44 px), not CSS.

## Dark mode

Dark applies when `<html>` has the `dark` class or `data-theme="dark"`. Use the theme service
rather than toggling the class yourself, so the stored choice and the switcher stay in step:

```csharp
var theme = ThemeService.Current;   // call while building
theme.Follow();                     // once, in the root component
theme.SetTheme("dark");             // "light", "dark" or "system"; stored as localStorage "blaizio-theme"
Text(() => theme.Resolved.Value ?? "")   // what is on screen: "light" or "dark" (null until known)
```

Ready-made controls: `BzThemeToggle` (one button), `BzThemeSwitcher`, `BzThemeMenu`. See
`references/components/theme-switcher.md` in the `blaizio-components` skill. Add the small inline
script from the `blaizio-app-setup` skill to `index.html` so the page does not flash light first.

## One component instance

Pass classes or inline styles through `Attributes`; they merge with the component's own classes:

```csharp
new BzButton { Attributes = [Class("my-wide-button")], ChildContent = new Slot(() => "Save") }
new BzDialogContent { Attributes = [Style("max-width:24rem")], ChildContent = ... }
```

Components expose `data-slot`, `data-state`, `data-variant` and `data-size` attributes. Select on
them in your CSS for broader changes, for example `[data-slot="button"][data-variant="outline"] { ... }`.
Prefer a variant (`ButtonVariant.Outline`, `BadgeVariant.Secondary`, ...) over custom CSS when
one fits.

## Tailwind classes in your own markup

`blaizio.css` contains only the utilities the components use. A utility you write in app markup
(`grid-cols-3`, `max-w-7xl`) works only if it happens to be in there. Two options:

1. Plain CSS classes in your own stylesheet. Simplest; no Node.
2. Compile Tailwind over the library and your sources together, as the BlaizioNw site does
   (`styles/site.input.css`):
   ```css
   @import "../external/blaizio-netwasm/styles/input.css";
   @source "../MyApp/**/*.cs";
   ```
   Build with `@tailwindcss/cli` and `tw-animate-css` (see `styles/package.json`) and link the output
   instead of relying on `blaizio.css` alone. Compiling everything in one sheet keeps Tailwind's
   utility order, so a plain class in your sheet cannot override a library variant by accident.

Class names must appear as literal strings in the `.cs` files for Tailwind to find them. An
interpolated class (`$"bg-{color}-500"`) will not be generated.

## Scheduler colours

The scheduler's timeline (`Scheduling.Timeline`, `scheduler-timeline.css`) is coloured by `--tl-*`
tokens on `.tl-viewport`. They default to the theme's own (`--background`, `--foreground`,
`--border`, `--primary`, `--ring`, `--destructive`, `--popover`, `--radius`, `--chart-1` ... `--chart-5`),
so it follows a Blaizio theme with nothing to set. **Dark mode is in the timeline's own stylesheet**
(under `.dark` or `[data-theme="dark"]` on any ancestor): do not add dark shades of your own.

| Token | What |
|---|---|
| `--tl-surface` `--tl-text` `--tl-muted` `--tl-border` `--tl-grid` | page, text, row borders and grid lines |
| `--tl-accent` `--tl-ring` `--tl-line` `--tl-line-focus` | the selection, dependency lines idle and focused |
| `--tl-step-0` ... `--tl-step-7` | bar colours (the first five from `--chart-*`) |
| `--tl-step-0-soft` ... `--tl-step-7-soft` | soft bars' tints, plain colours for light and dark |
| `--tl-night` `--tl-weekend` `--tl-hover` `--tl-zebra` `--tl-today` | row and column shading |
| `--tl-conflict` `--tl-critical` `--tl-now` `--tl-bar-text` `--tl-card` | overlaps, the critical path, the now line, solid bars' labels, the hover card |
| `--tl-shadow` | the colour of the shadows (dragged bar, hover, hover card) |
| `--tl-bar-radius` | bar corners |
| `--tl-link-broken` `--tl-constraint` `--tl-constraint-violated` `--tl-deadline` `--tl-deadline-missed` `--tl-pin` | a broken link, a date rule's mark met and not, a deadline flag met and missed, a pin |
| `--tl-holiday` `--tl-holiday-hatch` `--tl-worked-edge` `--tl-buffer` `--tl-sibling` | holidays, a worked day's edge, buffer tails, an event's bars on other rows |

`--tl-row-height` and `--tl-bar-height` come from the model's density: never set them.

**Nova Calm** maps the timeline in `styles/preset-calm.css`: a tighter `--tl-bar-radius`, a hairline
`--tl-grid`, lighter neutral `--tl-line` and row shading, and a faint `--tl-shadow`, in
`.preset-calm .tl-viewport` and again in `.dark.preset-calm .tl-viewport` (set every token in both:
otherwise the light value outranks the timeline's own dark one). Calm keeps Nova's chart palette, so
the soft tints stay. A theme whose `--chart-*` differ should set `--tl-step-N-soft` to matching tints,
light and dark, with bar labels at 4.5:1 or more.

Write plain colours in these tokens, not `color-mix()` or relative colours: the timeline reads them
per row and per bar while dragging, and `color-mix()` there made dragging slow in Chromium.

The scheduler's calendar (`Scheduling.Calendar`) adds `--cal-*` tokens on `.cal-viewport` (which also
carries `.tl-tokens`, so every `--tl-*` above applies). `BlaizioNw.Scheduler.Calendar`'s
`bz-scheduler-calendar.css` maps them from the theme: `--cal-today-disc` / `--cal-today-text` the primary,
`--cal-draft`, `--cal-draft-edge` and `--cal-picked` tints of it, `--cal-strip`, `--cal-quiet` and
`--cal-quiet-text` the muted surface and text, `--cal-skip` and `--cal-half` from the muted text and border;
Nova Calm's `--tl-*` values are repeated for `.cal-viewport`, light and dark. The year's five load steps
`--cal-load-1`..`--cal-load-5` are tints of the primary and `--cal-load-ink` the text on the darkest. The full
event editor (`bz-scheduler-event-dialog.css`) uses the theme's own tokens and the `--tl-step-*` colours for
its swatches. 0.9.0's proposal ghosts use `--tl-proposal`, `--tl-proposal-fill` and `--tl-proposal-quiet`
(`styles/scheduler.css`, the primary in Nova, teal in Nova Calm, light and dark), and the assistant panel
(`bz-scheduler-assistant.css`) and My schedule's shell (`bz-my-schedule.css`) use the theme's own tokens. Here `color-mix()` is fine: these
are read once per paint, not per bar while dragging.

The scheduler chrome (`BlaizioNw.Scheduler`: toolbar, menus, editors, conflict dialog, toasts, skeleton) is Blaizio
components and `bz-scheduler.css`, layout on the theme's variables, so it needs no theming of its own.
`styles/scheduler.css` darkens the timeline's `--tl-neutral`, `--tl-accent` and `--tl-danger` on Nova
and Nova Calm (light and dark) so time-range labels keep 4.5:1 over their tints and hatching. It also
sets the grid's tokens in plain colours for both presets, light and dark: `--tl-group` (group header
rows), `--tl-badge-<tone>` and `--tl-badge-<tone>-text` (badge columns, drawn like `BzBadge`, labels at
4.5:1 or more), `--tl-load-track`, `--tl-load-fill`, `--tl-load-1` ... `--tl-load-4`, `--tl-load-over`
(the load column and histograms) and `--tl-minimap-bg`, `--tl-minimap-fill`, `--tl-minimap-over`,
`--tl-minimap-frame`; avatars match `BzAvatar` (no ring on Calm). The minimap and summary are canvases
that read their colours when they redraw, so a theme switched at runtime shows there after the next
change to the data or the view.
