# Scheduler chrome on phones: audit

The website's scheduler pages (`/scheduler`, the demos index and all 67 demo pages; 90 since parts 2 and 3, below) with BlaizioNw.Scheduler's
chrome (toolbar, menus, editors, link editor, level options, View, conflict dialog, row menu, toasts), opened
on two emulated phones in Playwright's Chromium: `devices['iPhone 13']` (390 x 664) and `devices['Pixel 7']`
(412 x 839), both with touch, portrait. Gestures were played by touch through CDP (`Input.dispatchTouchEvent`,
so pointer events say `pointerType: 'touch'`), never with a mouse. Timeline 0.7.0 part 1 (6c1612d), chrome
as of the step-1 commit (every option passed through). The scheduler's own audit is
[external/netwasm-scheduler/docs/phone-audit.md](../external/netwasm-scheduler/docs/phone-audit.md): this one
is about what the chrome and the site put around the timeline.

## Before the fixes

### Layout, measured on both phones

| Check | Before |
|---|---|
| Sideways page scroll | None at 390 and 412 px on any page (the scheduler's 0.6.1 fixes held); 360 px was not checked by any test. |
| Toolbar | Wraps to three rows (112 px) of ten controls, every one 32 px tall (Earlier, Today, Later, the zoom menu, Find, Undo, Redo, Level, Level options, View): none reaches 44 px. |
| Demo page controls | 4 to 13 controls per page under 44 px (Reset, Previous, Next, the demo select, switches, segmented choices, buttons). |
| Timeline | On screen on every page: 316 px wide in the demo box, 142 to 430 px tall; `/scheduler` 356 x 542. |
| Code block | Scrolls inside itself (no overflow). |
| Console | No errors on any page. |

### The chrome's surfaces by touch (`/scheduler`, iPhone 13)

| Surface | What fails | Fix |
|---|---|---|
| Toolbar | Three wrapped rows of 32 px controls; the row filter, find and zoom crowd the bars off the first screen. | One row that scrolls sideways with a fade at its edge; Undo, Redo, Level and a "More" button stay; Level options, View, the filter, find and the zoom presets live in a "More" sheet; 44 px under `(pointer: coarse)`. |
| Zoom menu | A point menu with 32 px rows (388-629 px). | Presets as 44 px rows in the More sheet. |
| View popover | Opens above the toolbar, 8-296 x 9-348 px: a 339 px tall scroll box; switches 20 px tall. | View sheet: drag handle, title, scrolling body. |
| Level options | Opens above (9-348 px); its Level button lies at 659-691 px on a 664 px screen: out of view until the popover is scrolled. | Level sheet; Cancel and Level in a footer that is always in view (sticky footer on desktop too). |
| Event editor | A centred dialog (16-374 x 82-582 px). On the Schedule tab Save is at 663-695 px of 664: out of view. Inputs are 14 px, so iOS zooms the page when one takes the focus. Tabs fit only because each is squeezed. | Editor sheet with its footer pinned; inputs 16 px on phones; the tab strip scrolls sideways. |
| Link editor | A 280 px popover at the line; with the lag field focused, the on-screen keyboard covers its Save. Only reachable by a double tap on a 12 px line. | Link editor sheet that follows `visualViewport`, footer pinned. |
| Conflict dialog | A centred dialog; its buttons stack (fine), but the dialog can be taller than the screen when several fixes are offered; Apply scrolls with the rest. | Conflict sheet, Apply pinned. |
| Context menu | A point menu (62-307 x 195-642 px) of twelve 32 px items; no "Select several", no next-drop pin, no "Move all parts": what `ContextMenuArgs.Actions` offers a finger is not in it. | Menu sheet of 44 px rows, one item per flag in `Actions` (plain words), merged with the items it had. |
| Row menu | Long press on a row's name: a point menu with 32 px items. | Row menu sheet. |
| Selection mode | A long press released on a bar starts selection mode; the chrome shows nothing ("5 selected" appears only from two, with an x), so there is no Done. | Selection bar: "N selected", Delete, Copy, Done; at the bottom above the safe area on phones, in the toolbar on desktop. |
| Toasts | At the bottom (640 px), several stacked; they would sit over a bottom bar or a sheet's footer. | One at a time on phones, above the selection bar and the safe area; none over a sheet's footer. |
| Compact grid | The timeline's own › handle (44 px) opens it: enough, no chrome toggle needed. | - |
| Hover-only | The toolbar's tooltips (names and keys) only on hover; every button also has a visible label or an `aria-label`, so nothing depends on them. | - |
| Right-click-only | Nothing in the chrome once the long press opens the menu; the row menu is a long press on a row's name. | - |
| Keyboard-only | Delete, Copy, Cut, Paste, F2 and Shift+Enter had no touch route in the chrome but the point menu. Undo and Redo are buttons. | Menu sheet and selection bar. |
| Safe areas | The site's viewport tag has no `viewport-fit=cover`, and no surface pads for the home indicator or a landscape notch. | `viewport-fit=cover` and `env(safe-area-inset-bottom)` on sheets, the selection bar and toasts. |
| Page text | `/scheduler`'s instructions speak of right-click, keys and the wheel only. | A short touch paragraph under `(hover: none) and (pointer: coarse)`. |

### Every demo page (both phones)

Codes used in the table: **T** the toolbar wraps to three rows of 32 px controls; **M** the context and row menus
are point menus with 32 px items and without the touch actions; **E** the editors, level options, View and
conflict dialog are popovers or centred dialogs whose Save can be out of view and whose inputs make iOS zoom;
**W (n of m)** the steps show their desktop wording although n of the demo's m steps have touch wording
(`DemoStep.Touch`); **C n** n controls on the page under 44 px. The box is the timeline's size on an
iPhone 13. "By code" means the fixes of those codes and nothing else.

| Demo | Chrome | Sideways | Timeline | What fails | Fix |
|---|---|---|---|---|---|
| create-delete | Full | none | 316 x 214 | T, M, E, W (3 of 3), C 6 | By code (below) |
| rename | Full | none | 316 x 178 | T, M, E, W (3 of 3), C 7 | By code (below) |
| move-resize | Full | none | 316 x 214 | T, M, E, W (3 of 3), C 8 | By code (below) |
| keyboard | Full | none | 316 x 178 | T, M, E, W (3 of 3), C 9; Steps name keys; the demo's own key buttons work, but its steps read "press →" | Touch wording |
| undo-redo | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 6 | By code (below) |
| read-only-veto | Overlays | none | 316 x 178 | M, E, W (2 of 2), C 6; Menu is a point menu with 32 px items | Menu sheet |
| hooks | None | none | 316 x 142 | W (2 of 3), C 4; (chrome off) its own popup: fine | - |
| bar-styles | Full | none | 316 x 358 | T, M, E, C 6 | By code (below) |
| density | Full | none | 316 x 358 | T, M, E, C 8 | By code (below) |
| dependency-modes | Full | none | 316 x 214 | T, M, E, W (1 of 3), C 7 | By code (below) |
| theming | None | none | 316 x 178 | C 13; (chrome off) dark box: the timeline's lines took the light page's --border (fixed in step 1) | Dark island tokens |
| bar-content | Full | none | 316 x 206 | T, M, E, W (1 of 2), C 8 | By code (below) |
| link-drag | Full | none | 316 x 178 | T, M, E, W (3 of 3), C 9; Link editor popover (as above) | Link editor sheet |
| link-types | Full | none | 316 x 206 | T, M, E, W (3 of 3), C 8; Link editor: a 280 px popover at the line; its Save under the keyboard when the lag field takes the focus | Link editor sheet |
| link-select | None | none | 316 x 142 | W (3 of 3), C 7 | By code (below) |
| loop-refusal | Full | none | 316 x 178 | T, M, E, W (2 of 3), C 8 | By code (below) |
| critical-path | Full | none | 316 x 214 | T, M, E, W (2 of 3), C 7 | By code (below) |
| conflict-prompts | None | none | 316 x 142 | W (3 of 3), C 6 | By code (below) |
| constraints | Full | none | 316 x 178 | T, M, E, W (2 of 3), C 10; Editor: on the Schedule tab Save sits at 663-695 px of 664 (out of view) | Editor sheet, footer pinned |
| deadlines | Full | none | 316 x 142 | T, M, E, W (2 of 3), C 7; Editor Schedule tab: Save out of view | Editor sheet |
| pinned | Full | none | 316 x 178 | T, M, E, W (2 of 3), C 8; Alt-drag pin: the chrome's menu offers only "Pin here" (pins where it is), not the next-drop pin | "Pin here" (`TouchActions.PinHere`) in the menu sheet; the old item reads "Pin where it is" |
| backward | Full | none | 316 x 178 | T, M, E, W (1 of 2), C 8 | By code (below) |
| alap | Full | none | 316 x 142 | T, M, E, W (1 of 2), C 8 | By code (below) |
| time-ranges | Full | none | 316 x 178 | T, M, E, C 8 | By code (below) |
| progress | Full | none | 316 x 178 | T, M, E, W (2 of 2), C 7 | By code (below) |
| milestones | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 7; Two menus at once on a long press (the demo's own and the chrome's) | The chrome's menu sheet only (`OwnMenuReplaced`); "Make milestone" |
| multi-select | Full | none | 316 x 214 | T, M, E, W (3 of 3), C 10; Selection mode has no "N selected · Done" in the chrome (the badge shows from two, with an x only) | Selection bar |
| clipboard | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 9; Two menus at once on a long press | The chrome's menu sheet only; Copy, Cut, Paste in it |
| assignments | Full | none | 316 x 242 | T, M, E, W (3 of 3), C 9; Editor Resources tab: Save scrolls with the body | Editor sheet |
| effort-driven | Full | none | 316 x 178 | T, M, E, C 10 | By code (below) |
| split-events | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 9; Shift-drag: no "move all parts" in the chrome's menu | "Move all parts" (`TouchActions.MoveWhole`) |
| buffers | Full | none | 316 x 170 | T, M, E, C 10 | By code (below) |
| work-hours | Full | none | 316 x 142 | T, M, E, W (2 of 3), C 9 | By code (below) |
| holidays | Full | none | 316 x 178 | T, M, E, W (1 of 3), C 8 | By code (below) |
| calendars | Full | none | 316 x 178 | T, M, E, W (2 of 2), C 6 | By code (below) |
| levelling | Full | none | 316 x 262 | T, M, E, C 7; Level options out of view (as above) | Level sheet |
| change-log | Full | none | 316 x 142 | T, M, E, W (2 of 3), C 6 | By code (below) |
| server | Full | none | 316 x 142 | T, M, E, W (1 of 2), C 5 | By code (below) |
| level-options | Full | none | 316 x 226 | T, M, E, C 12; Level options: the Level button 659-691 px on a 664 px screen (out of view) | Level sheet with its footer pinned |
| columns | Full | none | 316 x 314 | T, M, E, W (2 of 3), C 5 | By code (below) |
| filter | Full | none | 316 x 314 | T, M, E, C 10; Row filter in the View popover (opens above the toolbar, 339 px tall) | View in the More sheet |
| groups | Full | none | 316 x 398 | T, M, E, W (1 of 2), C 9; Row menu (long press on a group header) is a point menu, 32 px items | Row menu sheet |
| tree | Full | none | 316 x 430 | T, M, E, W (1 of 2), C 6; Row menu, as above | Row menu sheet |
| row-menu | None | none | 316 x 398 | W (2 of 3), C 4; (chrome off) its own popup | - |
| layouts | Full | none | 316 x 346 | T, M, E, C 7 | By code (below) |
| zoom | Full | none | 316 x 250 | T, M, E, W (1 of 3), C 10; Zoom menu items 32 px; slider hidden under 1024 px | More sheet; presets as 44 px rows |
| minimap | Full | none | 316 x 342 | T, M, E, C 5 | By code (below) |
| summary | Full | none | 316 x 272 | T, M, E, W (1 of 2), C 9 | By code (below) |
| histograms | Full | none | 316 x 238 | T, M, E, W (1 of 2), C 8; Row menu, as above | Row menu sheet |
| find | Full | none | 316 x 250 | T, M, E, C 7; Find field 32 px tall in a wrapped toolbar | Find in the More sheet, 44 px |
| big-data | None | none | - | C 4; (no timeline) links only | - |
| touch-gestures | Full | none | 316 x 242 | T, M, E, W (3 of 3), C 6; Two menus at once on a long press; selection mode with no way out but a tap on empty space | Menu sheet only; selection bar |
| long-press-settings | Full | none | 316 x 206 | T, M, E, W (1 of 3), C 12; The chrome dropped the long press delays (fixed in step 1) | Options copied |
| compact-grid | Full | none | 316 x 242 | T, M, E, W (1 of 3), C 6 | A "Grid" toggle is not needed: the timeline's own › handle is 44 px |
| multi-select-mode | Full | none | 316 x 242 | T, M, E, W (3 of 3), C 9; No "N selected · Done" from the chrome (the demo's own Done only) | Selection bar |
| click-hover | None | none | 316 x 178 | W (3 of 3), C 5 | By code (below) |
| date-click | Overlays | none | 316 x 178 | M, E, W (3 of 3), C 5 | By code (below) |
| range-select | None | none | 316 x 178 | W (2 of 3), C 4 | By code (below) |
| drag-lifecycle | Overlays | none | 316 x 178 | M, E, W (2 of 3), C 5 | By code (below) |
| selection-range | None | none | 316 x 178 | W (3 of 3), C 4 | By code (below) |
| resources | Full | none | 316 x 178 | T, M, E, W (1 of 3), C 8 | By code (below) |
| edit-flags | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 5; No lock in the editor: a locked event's editor still offers every field; Save is refused with no reason shown | Locks group and a lock badge in the editor title |
| no-overlap | Full | none | 316 x 142 | T, M, E, W (3 of 3), C 5; The chrome dropped `AllowOverlap` defaults (fixed in step 1) | Options copied |
| constrain-to | Full | none | 316 x 178 | T, M, E, W (2 of 3), C 5; No "Only between" in the editor | "Only between" dates in the editor's Schedule tab |
| valid-range | Full | none | 316 x 178 | T, M, E, W (1 of 3), C 7; The chrome dropped `ValidRange` (fixed in step 1) | Options copied |
| hidden-days | Full | none | 316 x 142 | T, M, E, W (2 of 3), C 7; Opened with the weekend shown: the chrome dropped `HiddenDays` (fixed in step 1) | Options copied; "Hide weekends" in the View sheet |
| visible-hours | Full | none | 316 x 142 | T, M, E, W (2 of 3), C 10; The chrome dropped `VisibleHours` (fixed in step 1) | Options copied; "Working hours only" in the View sheet |

The demos index: no sideways scroll, one card per demo; nothing under 44 px but the breadcrumb links (text
links in a sentence, left as they are).

## After the fixes

Measured again by the same probe on the same two phones (chrome and site as of step 8), and played by
touch by `tests/e2e/lib/scheduler-phone.mjs` (from `scheduler.mjs`) and the phone pass of
`scheduler-demos.mjs`, which now fail if any of this comes back.

### Layout, measured on both phones

| Check | Before | After |
|---|---|---|
| Sideways page scroll | None at 390 and 412 px; 360 px unchecked | None at 360, 390 and 412 px on `/scheduler`, the index and all 67 demos |
| Toolbar | Three rows, 112 px; 10 controls at 32 px | One row, 44 px tall, that scrolls sideways; 8 controls, none under 44 px |
| Demo page controls | 4 to 13 under 44 px per page | None: buttons, segmented choices, selects, Reset, Previous and Next are 44 px; switches keep their size with a 44 px hit area |
| Timeline | 316 px wide, 142 to 430 px tall; `/scheduler` 356 x 542 | Unchanged |
| Step wording | Desktop words on a touch screen | The touch words (`DemoStep.Touch`) on every step that has them |
| Console | No errors | No errors |

### The chrome's surfaces by touch (`/scheduler`, iPhone 13 and Pixel 7)

| Surface | After | Checked by |
|---|---|---|
| Toolbar | One row; a swipe scrolls it and not the page; Undo, Redo, Level, More | phone step 1 |
| More | A sheet: find, Filter rows, zoom presets as 44 px rows, Level options, View | phone steps 6, 7 |
| Event editor | A sheet; the close button has the focus, so no keyboard comes up; every tab scrolls with Save in view; inputs 16 px; Priority + by tap; one undo step | phone step 2 |
| Link editor | A sheet from a double tap on the line; type and lag; footer in view; follows the keyboard | phone step 4 |
| Conflict | A sheet (`alertdialog`) after a drag by touch; a fix, Apply in view; one undo step named after the fix; a toast | phone step 5 |
| Level options | A sheet; Level in the footer, in view | phone step 6 |
| View | A sheet; Hide weekends and Working hours only (0.7.0) | phone step 7 |
| Menu | A sheet of 44 px rows after a long press; each touch action once (`TouchActions`) | phone step 3 |
| Row menu | A sheet of 44 px rows after a long press on a row's name | phone step 8 |
| Selection mode | Select several, then a selection bar at the bottom: "2 selected" after a second tap, Delete, Copy, Done | phone step 3 |
| Toasts | One at a time, above the selection bar and the safe area; at the top while a sheet is open | phone steps 3, 5 |
| Landscape | Sheets fit a short screen (`(pointer: coarse) and (max-height: 520px)`) | phone step 9 |
| Safe areas | `viewport-fit=cover`; sheets, the selection bar and toasts pad for them | screenshots |
| Close | Swipe down from the handle, a tap on the backdrop, Escape, Back (one history entry, given back when the last sheet closes; it carries the page's own token, so an entry left by an earlier load is never taken for it) | phone step 8 |

### Demo pages

Every row of the table above marked **T**, **M**, **E**, **W** or **C** is fixed by its code: the toolbar
(T), the menu sheet with the touch actions (M), the sheets (E), the touch wording (W) and 44 px controls
(C). The rows with their own fix: Pin here, Move all parts, Make milestone, Copy / Cut / Paste and Select
several in the menu sheet; the selection bar in multi-select, touch-gestures and multi-select-mode; the
long press, overlap, valid range, hidden days and visible hours options copied (step 1); Hide weekends
and Working hours only in View for hidden-days and visible-hours; Locks and Only between in the editor
for edit-flags, no-overlap, constrain-to and valid-range (`EditRules`). The phone pass plays one step
of each of the twelve groups by touch on both phones.

Not changed: the breadcrumb's text links (inside a sentence) and the timeline's own sizes.

## Timeline 0.7.0 parts 2 and 3

The 23 new demos (Sources, Drag in, Import and export, Repeating, Time and language: 90 in 17 groups) and the
chrome's optional parts, on the same two phones by touch. Every demo page has no sideways scroll at 360 px,
its timeline whole on screen and no control under 44 px; the phone pass plays one step of each of the
seventeen groups (the new five: Deliveries off in several-sources, a job carried from the list onto a crew
by a long press in drag-from-list, Rows as shown in export-csv, Tue and Thu in weekly-pattern, Week starts
Sunday in first-day-and-clock).

| Surface | Found | Fix | Checked by |
|---|---|---|---|
| Export, Import | Menus and dialogs from a toolbar that has no room on a phone. | Export in More; the chooser, each format and Import are sheets; the calendar text box is 16 px; Add in view. | phone step 10 |
| Unplanned work | A column beside the chart has no room at 390 px. Open, the drawer covered the chart's rows; lifting a job low in the drawer put the finger in the chart's bottom scroll edge (the chart is taller than the room above the drawer), so the rows scrolled away under it and the job was refused on another crew. | A pill at the foot of the screen; open, a drawer over the lower half that brings the chart's top up under the header and keeps the chart to the room above it; it slides away while a job is carried; rows 44 px; Undo puts the job back. | phone step 11 |
| Repeating events | The which-ones question was a dialog. | A sheet with This one, This and following, All of them and Cancel; Edit series in the menu sheet; the Repeat section's day buttons are 44 px. | phone step 12 |
| Language and zones | Long zone lists in a popover. | View sheet: the language list and the zone list with search open in place, 44 px rows. | phone step 13 |
| Right to left | - | Toolbar, sheets and drawer mirrored with `dir="rtl"`; checked in screenshots at 360 px (German, Japanese, Arabic). | screenshots |

Found in the scheduler, left to it: the external drag scrolls the chart near its edges by geometry alone, so a
point over something that covers the chart (a drawer) still scrolls it; and the "Now" flag is drawn over the
week label in the header's first row on a narrow screen.

## The calendar views

The ten calendar demos (100 in 18 groups), `/scheduler/calendar` and the Timeline / Calendar switch on
`/scheduler`, on the same two phones by touch (`tests/e2e/scheduler-calendar.mjs`, and the Calendars group's
step in the phone pass of `scheduler-demos.mjs`). The phone's week is three days (`DaysOnPhone`); the month
shows dots. No sideways scroll at 360 px in English, German, Japanese or Arabic, and no word clipped.

| Surface | Found | Fix | Checked by |
|---|---|---|---|
| Calendar toolbar | Title, navigation, date jump, three view segments, resources and Hide weekends do not fit one row. | The title on a row of its own; navigation and the date jump; the views as a select; resources, Hide weekends and Undo / Redo on a second row that wraps. Every button 44 px; the switch's hit area grows to 44 px, its look stays. | `scheduler-calendar.mjs` |
| Go to date | A popover month by a 44 px button. | A sheet with Blaizio's month picker. | `scheduler-calendar.mjs` |
| A month day | A day's events are dots: no way to see them or open the day. | A tap lists the day in a sheet (rows 44 px); its title opens the day. | `scheduler-calendar.mjs` |
| Editing | A long press lifts and draws, but nothing opened the editor (no double click by finger). | A second tap on the selected event opens the editor sheet, as on the timeline. | `scheduler-calendar.mjs` |
| Quick create | The calendar gives no rectangle for a drawn range. | The form is a sheet on a phone; on a wide screen it sits where the pointer let go. | `scheduler-calendar.mjs` |
| "All day" | German's "Ganztägig" ran out of the corner under the days at 360 px. | It breaks in the corner (smaller type, hyphens). | `scheduler-calendar.mjs` |
| Timeline / Calendar | The switch was another toolbar button off screen in the toolbar's sideways row. | The switch group comes first on a phone; the calendar's toolbar stands inside the timeline's frame. | `scheduler-calendar.mjs` |

## The newer calendar views, Split and the full event editor

The eight newer calendar demos (108 in 18 groups), `/scheduler/calendar` with List, Year, By person, Print and
Split, and `/scheduler/event-dialog`, on the same two phones by touch (`scheduler-demos.mjs`,
`scheduler-calendar.mjs`, `scheduler-event-dialog.mjs`).

| Surface | Before | After | Checked by |
|---|---|---|---|
| View settings | List span, empty days, the year's tint and legend, By person and Print had no place in a phone toolbar. | A View sheet (the sliders icon) holds them, with the resources and Hide weekends; Print opens its dialog from it. | `scheduler-calendar.mjs`, `scheduler-demos.mjs` |
| Split | Two views side by side do not fit 390 px. | One over the other, each half its own scroller; a long press lifts a block or a bar and carries it into the other; no sideways scroll. | `scheduler-calendar.mjs` |
| Full event editor | A wide dialog with a rail. | A full-height sheet: the rail scrolls sideways as pills, a sticky header and Save bar that stay above the on-screen keyboard (`visualViewport`), one column of fields, 44 px fields, number boxes and segments, switches and list buttons with a 44 px hit area. | `scheduler-event-dialog.mjs` |
| Its description | The rich text toolbar is wider than the sheet. | It scrolls inside its own box with arrows (the component's phone behaviour); nothing passes the sheet's edge. | `scheduler-event-dialog.mjs` |
| Person rows | The share box took the row's width; the remove button went past the edge. | The share box is 4.75 rem; the row fits 360 px. | `scheduler-event-dialog.mjs` |

Found in the scheduler's calendar, left to it: it ignores the timeline's event and row filters (the chrome
wraps `EventFilter`); a range drawn in `SelectMode.Report` carries no rectangle and its draft goes when the
range is kept; with a timeline on the same page, the calendar's Ctrl+Z also reaches the timeline's window
listener (the chrome stops it at the calendar); a finger cannot open the editor (the chrome adds a second
tap); the all-day corner's width does not follow its word.

## Ask the schedule and My schedule (0.9.0)

The twenty Assistant and My schedule demos (120 in 20 groups), `/scheduler/assistant` and `/scheduler/my`, on
the same two phones by touch (`scheduler-demos.mjs`, `scheduler-assistant.mjs`, `scheduler-my.mjs`), and at
360 px in German, Japanese and Arabic.

| Surface | Before | After | Checked by |
|---|---|---|---|
| Ask panel | A 400 px panel beside the chart does not fit a phone. | Below 640 px it is a bottom sheet (`BzSchedulerSheet`); a panel left open on a wide screen steps aside. | `scheduler-assistant.mjs` |
| The prompt | The prompt input's field (36 px) and Send (32 px) are mouse-sized. | 44 px under a finger; the sheet keeps the prompt and Send above the on-screen keyboard. | `scheduler-assistant.mjs` |
| Sheet close | The chrome's sheets closed with a 32 px button. | 44 px under a finger, for every sheet of the chrome. | `scheduler-assistant.mjs` |
| Answer cards | Rows, chips and card buttons are small; long names would push the card wider. | Rows, chips, Select all, Show only these, Use this slot, Show, Propose a fix, Accept and Reject are 44 px; names wrap. | `scheduler-assistant.mjs` |
| A proposal's ghosts | The moved bar may leave a narrow chart. | The card names the change and its before and after; Accept's toast names it with Undo. | `scheduler-assistant.mjs` |
| My schedule's tabs | The view's own tabs and head sit in a desktop-sized frame. | The shell's bottom tabs (52 px) and app bar, sized by the shell's own width (a container query), so the desktop's phone frame is a phone too; safe-area padding. | `scheduler-my.mjs` |
| Event and time off sheets | The view's own panels. | Blaizio sheets inside the shell, kept to the room above the keyboard (`--bz-my-room` from `visualViewport`); fields 44 px and 16 px type. | `scheduler-my.mjs` |
| Refresh | No way to fetch again on a phone. | Pull to refresh from the top of a page (`OnRefresh`), and a Refresh button. | `scheduler-my.mjs` |

Found in the scheduler, left to it: `ScheduleTools` does not preview a proposal itself (the panel calls
`timeline.Preview` or `calendar.Preview`); `AssistantOptions` has no way to swap the calendar it previews on
after it is made (the panel takes a `Func`); `QuickAsk` reads English only, and its "Tuesday" is the next one
after today; `MyScheduleView` draws its own head and tabs with no option to leave them out (the shell hides
them with CSS); a `MyScheduleModel` is made per person, so switching people makes a new one.
