# Changelog

All notable changes to BlaizioNw are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/).

Every package (`BlaizioNw.Base`, `.Browser`, `.Ui`, `.Syntax`, `.Plot`, `.Plot.Browser`, `.Grid`,
`.Grid.Browser`, `.Grid.Charts`, `.Mcp`) shares one version, set in `Directory.Build.props`. Until 1.0, a
minor release (0.**x**.0) may change public APIs and a patch release (0.x.**y**) only fixes bugs.

## [Unreleased]

## [0.2.0] - 2026-12-21

The second release. NetWasm.UI 0.22 with server-safe start-up (the website is now prerendered and
hydrated), the scheduler chrome as packages, Markdown and writing components, mail and release notes,
richer AI chat, BzDataTable editing and column sizing, and the scheduler's Blaizio chrome grown to
calendars, an assistant and a phone app.

**Upgrading from 0.1.0:**

- Set `"NetWasm.Sdk": "0.17.0"` under `msbuild-sdks` in `global.json`; if you reference NetWasm.UI
  yourself, use `[0.22.0, 0.23.0)`.
- `ThemeService.Shared`, `ToastStore.Shared` and `ToastService.Shared` are now static properties instead
  of fields (binary-breaking, source-compatible): recompile code that uses them.
- The chat's run states are additive: a stopped tool call now ends as `Cancelled`, not as an error.

### Highlights

- **NetWasm.UI 0.22 and NetWasm.Sdk 0.17.0**: the site's WebAssembly is 10 % smaller, with no slowdowns.
- **Server rendering**: the library starts safely without a page, so apps can prerender or render per
  request; the website is prerendered and hydrated, timelines included.
- **Scheduler packages**: `BlaizioNw.Scheduler` and its optional parts are on NuGet, with calendar views
  and Split, a full event editor, "Ask the schedule", My schedule for phones, sources, repeats, time zones
  and eleven languages.
- **Data**: BzDataTable cell editing, column sizing, pinning and moving; `GridLabels` for the grid's words.
- **Writing and communication**: a Markdown parser, `BzMarkdown`, `BzRichTextEditor`, a mailbox and
  release notes (`BzReleaseNotes`, `BzWhatsNew`).
- **AI chat**: run states (stopped, skipped, rejected, guardrails), labels in any language, kept suggestions.
- **Examples**: an ERP example app with a scripted assistant, and links to Pawtrace's AI demos.

### Added

#### Components

- **Grid**: `GridLabels`, every word the grid and its chart add-on show or read out (toolbar, column menu, filters,
  status bar, context menu, edit errors, screen reader announcements, chart panel and header charts), English by
  default. Give it to `BzDataGrid.Labels`; `BzGridChartPanel.Labels` and the Chart button follow the grid's unless
  set. The model's `GridModel.Labels` says which words its grid uses.
- **BzDataTable**: column sizing, pinning and moving, ported from upstream with its API names
  (`ResizableColumns`, `ReorderableColumns`, `LiveReorder`, `ColumnWidths` / `DefaultColumnWidths` /
  `OnColumnWidthsChange`, `ColumnOrder` / `DefaultColumnOrder` / `OnColumnOrderChange`, `ColumnAnnouncement`, and
  `Width`, `MinWidth`, `MaxWidth`, `Fill`, `Pinned`, `Resizable`, `Reorderable` on a column). Drag a header's edge
  or press Alt+Shift+Left/Right to size it, drag a header or press Ctrl+Shift+Left/Right to move it; pinned
  columns stay at their edge while the rows scroll sideways. On a touch screen each header has a column menu
  (Move earlier, Move later, Wider, Narrower, Reset width), as a touch on a header scrolls.
- **BzDataTable**: cell editing, ported from upstream with its API names. `EditMode` picks one of four modes:
  `Cell` (spreadsheet keys, typing over a cell, Delete, paste a block copied from a spreadsheet), `Row` (the row's
  editors in place), `Dialog` and `Drawer` (the row as a form; the drawer's Previous and Next save and move on).
  `Editable`, `Editor`, `Options`, `NoneLabel`, `Validate` and `EditorContent` on `BzPropertyColumn`;
  `BzEditActionsColumn` (Edit, Save, Cancel); `OnEdit` with `DataTableEditEventArgs` (`Reject`), `EditOnClick`,
  `EditorLabels` (`DataTableEditorLabels`), the `EditForm*` labels and messages, `EditParseErrorMessage`,
  `EditDialogContent` / `EditDrawerContent` (`DataTableEditForm`), and `BeginEditAsync`, `CommitEditAsync`,
  `CancelEditAsync`, `IsEditing`. Differences from upstream: a column writes through its `Setter` (new), rules
  come from `Validate` rather than DataAnnotations, dates and times edit as `DateTime` and `TimeSpan`, and
  `OnEdit` is a `Func<DataTableEditEventArgs<TItem>, Task>`. On a touch screen a double tap edits a cell and the
  row buttons and form fields are 44px. A gallery section, a demo on the site's Table page and
  `tests/e2e/table-edit.mjs`.
- **Interop**: `BzCallbacks.WithAsyncResult` (`IBzAsyncCallbacks`), a script callback whose answer is a task:
  the script's promise waits for it.
- **ColorPicker**: the Image surface (`ShowImage`, `Image`, `OnImageChange`, `OnImageExportChange`,
  `BzColorImage`, `ImageFillValue`, `ImageFillFit`): choose or drop a picture, fit it (Fill, Fit, Crop, Tile),
  rotate it and grade it (exposure, contrast, saturation, temperature, tint, highlights, shadows). The picture
  stays in the browser; nothing is fetched unless the app hands in a source.
- **Markdown** (`BlaizioNw.Base`): a hand-written parser and writer with no dependency
  (`Markdown.Parse`, `Write`, `Normalize`, `ToPlainText`), CommonMark blocks and inlines plus GFM
  tables, task lists, strikethrough and bare URLs. `Parse` never throws and handles text cut off
  anywhere (streaming replies); raw HTML and link definitions are kept as `MdRaw` and shown as text.
  `MdUrl.IsSafe` is the link allow-list; `MdJson` writes the tree as compact JSON.
- **`BzMarkdown`** renders Markdown with the theme's typography: syntax-highlighted code with Copy,
  tables that scroll on their own, task lists, a streaming caret with `aria-busy`, and links that are
  checked (unsafe ones show as text). Each block is keyed by its content, so a streaming reply
  re-renders only its last block. `ChatMessage.TextStreaming` says whether a reply's text part is still
  being written, for a `ReplyContent` slot's caret. The gallery's chat demos now render replies as
  Markdown.
- **`BzRichTextEditor`**: write formatted text, keep Markdown. Markdown input rules (`# `, `- `,
  `**bold**`...), shortcuts, a toolbar that scrolls on phones and keeps the keyboard up, a link
  popover, HTML and Markdown paste, task boxes, and the browser's own undo and IME. `Source` and
  `Split` views edit the Markdown itself. `AppendText` streams an AI draft in, `InsertMarkdown` and
  `Exec` drive it from code, and `State` tracks the caret for a custom toolbar. The surface is a
  small script (`richText.js`, about 7 KB gzipped); the Markdown is C#'s, so the editor saves
  canonical Markdown. New gallery section and Rich Text Editor page; `tests/e2e/editor.mjs` checks it
  on desktop and on phones.
- **Release notes**: `ReleaseNotesParser` reads a Keep a Changelog file; `BzReleaseNotes` shows it
  as a timeline or cards with filter chips by kind of change, search, "New" on releases since the
  last one seen, and "Show older"; `BzReleaseNote` gives each release an anchor; `BzChangeTag` labels
  a kind of change; `BzWhatsNew` is a header button with a dot that opens the notes in a sheet. New
  gallery section, Release Notes page and [docs/communication.md](docs/communication.md).
- **Mail**: `MailboxModel` holds a mailbox's threads, folder, label, search, checked and open
  threads, with `MarkRead`, `ToggleStar`, `Archive`, `Delete`, `ApplyLabel`, `Send` and `SaveDraft`
  (plain C#, unit tested). `BzMailbox` lays out a folder rail, `BzMailList` (a listbox with search, a
  bulk bar, arrow keys, Enter and Space, virtualized past 300 threads) and `BzMailThread` (collapsible
  `BzMailMessage` cards with Markdown bodies and attachments, Reply / Reply all / Forward and an
  `Actions` slot) side by side, or in turns with a 44px Back on a phone; its widths follow its own
  box (container queries). `BzMailComposer` writes a message: address chips that flag bad emails, a
  subject, a `BzRichTextEditor` body, attachments, Send / Save draft / Discard. New gallery section,
  Mail page, [docs/communication.md](docs/communication.md#mail) and `tests/e2e/mail.mjs`.
- **BzSlider** / **BaseSlider**: `LargeStep`, what PageUp and PageDown move by (ten steps by default).

#### AI chat

- **`ChatLabels`** and `BzChat.Labels`: every word the chat shows or reads out (greeting, Retry, Copy reply,
  Stopped, the tool call and approval states, the run summary, the prompt's Send, Stop and Attach, the view
  card) in one object, so an app can put the whole chat in its own language. Defaults stay English.
  `BzToolCall.NoneLabel` replaces a hard-coded "None".
- **Chat run states** (issue 30), all additive: a stopped reply ends its running tool calls and run
  steps as the new `ToolCallStatus.Cancelled` / `ChatRunStepStatus.Cancelled` (no longer as errors) at
  the stop time, and `ChatRun.Outcome` (`ChatRunOutcome`: Running, Done, Stopped, Error) and
  `ChatRun.Stopped` say how the run ended. A rejected approval's step is `ChatRunStepStatus.Rejected`
  (output still "Rejected"); `ChatUpdate.ApprovalAsked(id, title, detail, callId)` names the tool call
  it gates, which a Reject ends as `ToolCallStatus.Skipped` / `ChatRunStepStatus.Skipped`, and
  `ChatUpdate.ToolSkipped(callId, reason)` says the same from the responder. A new
  `ChatRunStepKind.Guardrail` with `ChatUpdate.GuardrailStarted` / `GuardrailEnded` records a check that
  passed (Done) or blocked (`ChatRunStepStatus.Blocked`), apart from one that crashed (Error).
- **BzToolCall** shows a stopped call neutral with a stop icon and "Stopped", a skipped one "Skipped",
  and a call gated by a waiting approval "Awaiting approval" (`AwaitingApproval`, set by `BzChat`).
  **BzRunSummary** leads with "Stopped" and shows the guardrails with a shield, "passed" or "blocked".
- **BzChat**: an `AbovePrompt` slot between the transcript and the prompt box, and
  `SuggestionsMode = ChatSuggestionsMode.Keep`, which keeps the suggestions after the first message as
  a row of chips above the prompt that scrolls sideways (disabled while a reply streams).

#### Scheduler chrome

- **Scheduler chrome rendered per request on a server**: `BlaizioNw.Scheduler` and `BlaizioNw.Scheduler.Calendar` build
  for `net10.0` too (beside `net10.0-netwasm`, whose build and size are unchanged), like the scheduler's own views since
  0.10.0. On a server the page-reading lines do nothing, shared words and cultures are locked, and the calendar's Print
  and Split's cross-view drag are left out. `.Data`, `.Zones`, `.Assistant` and `.MySchedule` stay browser-only (their
  scheduler parts are). [samples/Ssr](samples/Ssr) adds `/schedule` (and `/schedule/csr`, the same page browser-only),
  checked by its smoke script.
- The scheduler chrome is packed: `BlaizioNw.Scheduler`, `.Assistant`, `.Calendar`, `.Data`,
  `.EventDialog`, `.MySchedule`, `.Repeat` and `.Zones`, each depending on the `NetWasmScheduler.*`
  packages it uses at the scheduler submodule's version (0.9.2, `>=`). **Release note: publish that
  scheduler release to nuget.org first**, or these packages cannot be restored.
- **Scheduler 0.9.2** (submodule at `75f2a7b`): the feature demos are 120 in twenty groups, with the new
  Assistant and My schedule groups (the assistant demos' answers as buttons under the chart, the My schedule
  demos in a phone-wide frame on a desktop, both played by touch in `scheduler-demos.mjs`). `--tl-proposal`,
  `--tl-proposal-fill` and `--tl-proposal-quiet` are mapped for Nova and Nova Calm, light and dark.
- **Scheduler chrome for Timeline 0.6.0** (`BlaizioNw.Scheduler`): the event editor has four tabs
  (General; Schedule: date rule, deadline, pinned, calendar, priority, buffers; Resources: several
  resources with units, effort-driven; Links: waits for / followed by with type and lag); the link
  editor picks the link type and takes a lead (negative lag); a new `BzSchedulerConflictDialog` asks
  what to do when an edit breaks a rule (`chrome.Conflict`, `chrome.ConflictPrompts`); Level is a
  split button with options (`SchedulerLevelControl`: dates, selected only, resources, priority,
  splits, longest delay) and a Details list of the moves; a new `BzSchedulerRowMenu` on grid rows and
  group headers (histogram, collapse / expand, level this row); the bar menu adds Pin here / Unpin,
  Split here and Add deadline here. `chrome.Calendars` names the calendars the editor offers. The
  timeline's new tokens (broken links, rules, deadlines, pins, holidays, buffers) are themed for Nova
  and Nova Calm, light and dark. The `/scheduler` page's first week shows one of each rule, with a
  legend.
- **Scheduler chrome on phones, for Timeline 0.7.0** (`BlaizioNw.Scheduler`): below 640 px (and on a
  short touch screen in landscape) the editors, Level options, View, the conflict question and both
  menus are bottom sheets (`BzSchedulerSheet`) with a pinned footer, a close button that takes the
  focus, swipe / backdrop / Escape / Back to close, and room for the on-screen keyboard; the toolbar
  is one row that scrolls, with a More sheet; 44 px controls under a coarse pointer and 16 px inputs.
  After a long press the menu offers the timeline's `TouchActions` (Select several, Pin here, Move all
  parts, Make milestone, Paste, Copy, Cut, Delete ...) once each. A selection bar (N selected, Delete,
  Copy, Done) shows in selection mode. `chrome.EditRules` adds Locks (`SetEditFlags`) and Only between
  (`SetConstrainTo`) to the editor and a Locked badge; `chrome.SelectMode = SelectMode.Report` opens a
  quick New event form (`BzSchedulerQuickCreate`) over a dragged range; the toolbar's
  `ShowHideWeekends` and `ShowWorkingHours` add Hide weekends and Working hours only to View. The
  chrome copies the long press, overlap, valid range, hidden days and visible hours options it used
  to drop. Demo pages show touch wording on touch screens, have 44 px controls and no sideways scroll
  at 360 px. `/scheduler` gains a locked event in its legend and `?select=report`.
- **Scheduler chrome for Timeline 0.7.0 parts 2 and 3**: optional parts, each in its own project and
  added with one call, so an app on the base chrome alone pulls in none of their scheduler assemblies.
  `BlaizioNw.Scheduler.Data`: `UseSources` (a Sources popover with a switch, a count and Load again per
  source, a loading line under the toolbar, a failed-load toast with Retry, Save changes with a badge of
  unsaved edits), `UseBacklog` (an Unplanned-work list beside the chart, a drawer on a phone, dragged in
  by mouse, a long press or the keyboard, with the reason a place is refused and one undo that puts it
  back) and `UseExport` (an Export menu: CSV, a picture with a preview, print or PDF with a page
  preview, a calendar file; Import a calendar file with a review of what it found).
  `BlaizioNw.Scheduler.Repeat`: `UseRepeats` (a Repeat section in the editor with a one-line summary,
  Edit series and Detach in the menu, and This one / This and following / All of them / Cancel when an
  occurrence changes, a sheet on a phone). `BlaizioNw.Scheduler.Zones`: `UseZones` (View's time zone and
  second zone pickers). In the base chrome, `UseLanguages` (View's language picker) and the chrome's words
  in eleven languages (`SchedulerChromeText`, with a completeness test), mirrored right to left. The new
  `--tl-*` tokens (loading, drop, refused drop, repeat, daylight saving) are themed for Nova and Nova Calm,
  light and dark. `/scheduler` gains Export, Import, the unplanned jobs, a weekly safety walk, the language
  and zone pickers and `?lang=`; `/scheduler/data` shows sources from a server; the feature demos are 90
  in 17 groups.
- **Scheduler chrome for the calendar views** (`BlaizioNw.Scheduler.Calendar`, its own project over
  `Scheduling.Calendar`): `BzSchedulerCalendar` shows the scheduler's day, week and month views with
  `BzSchedulerCalendarToolbar` (also usable alone: title, Previous / Today / Next with their shortcuts in
  the tooltips, Go to date in a popover or a sheet on a phone, the view switcher, a select on a phone, a
  resource picker and Hide weekends), wired to the same menus, event editor with Repeat, quick New event,
  conflict and recurring dialogs, toasts with Undo and selection bar as the timeline. "+n more" lists the
  day in a popover (a sheet on a phone) whose title opens the day; a finger's second tap on the selected
  event opens the editor; empty and loading states. `chrome.UseCalendar(SchedulerCalendarMode.Switch)` adds
  a Timeline / Calendar switch to the timeline's toolbar: both views share the model, selection, undo and
  filters, and switching keeps the date. The `--cal-*` tokens are mapped from Blaizio's theme (Nova and
  Nova Calm, light and dark); the calendar's words are in `SchedulerChromeText` (eleven languages, right to
  left mirrored). `ISchedulerView` and `SchedulerChromePart.ActiveView` / `WrapView` let a part show
  another view in the chrome's place. New page `/scheduler/calendar` (a team calendar with language and
  zone pickers); `/scheduler` gains the switch (`?view=calendar`); the feature demos show all 100 in 18
  groups, the calendar demos with the calendar toolbar. Checked by `tests/e2e/scheduler-calendar.mjs`.
- **Scheduler: the newer calendar views and Split** (`BlaizioNw.Scheduler.Calendar`, Timeline 0.8.0 part 2,
  scheduler pinned at 9f295a4 with 108 demos): the view switcher offers List, Year and custom spans ("4
  days", "2 weeks") when the host lists them; the list's span and "Show empty days", the year's tint (hours
  or count) with a legend of the five steps, and "By person" (a column per resource) with the resource
  picker sit in a second row, or a View sheet on a phone; Print (`part.UsePrint`) with paper, orientation
  and a preview of the pages. **Split** (`part.AllowSplit`) shows the timeline and the calendar together
  (stacked on a phone), on the same dates, with events dragged between them by mouse or long press; a move
  offers one Undo, a refusal says why. `/scheduler/calendar` gains List, Year, By person, Print and Split;
  `/scheduler`'s switch gains Split. The eight newer demos get the calendar chrome and touch plays.
- **Scheduler: the full event editor** (`BlaizioNw.Scheduler.EventDialog`, `chrome.UseEventDialog`,
  `BzSchedulerEventDialog.Open` / `OpenNew`): a wide dialog with a section rail (a full-height sheet on a
  phone) for Details, Time (what moved and why), People (load hints, find a free time), Rules, Links,
  Checklist, Files and notes, Activity and custom fields; validated, one undo step, Cancel asks, Duplicate,
  Delete, templates. Opened from the quick editor's More options, the event menu and the host. New page
  `/scheduler/event-dialog`. Checked by `tests/e2e/scheduler-event-dialog.mjs`.
- **Ask the schedule** (`BlaizioNw.Scheduler.Assistant`, `chrome.UseAssistant()`): an Ask button (and
  Ctrl+/) that opens a resizable panel beside the chart that keeps its width, or a bottom sheet on a phone;
  suggestion chips from the schedule's names, question history, Clear; answers as cards (events with Select
  all and Show only these, free time with Use this slot, load per person, conflicts grouped with Show and
  Propose a fix, the critical path with slack, what changed, why); tool calls as `BzToolCall`; proposals as a
  `BzApproval` card with before and after, what they clear and make, ghosts on the timeline or calendar while
  open, and Accept as one undo step with a toast's Undo. Rule-based (`QuickAsk`) with no model; a host's model
  plugs in through `SchedulerAssistantOptions.Responder` and `SchedulerAssistantTools` (`DescribeJson`,
  `Invoke`, `Call`; `RequireHumanAccept` on). Its words are in `SchedulerChromeText` in eleven languages.
  `/scheduler/assistant`, with a clearly labelled scripted demo model; Ask on `/scheduler` and
  `/scheduler/calendar`.
- **My schedule** (`BlaizioNw.Scheduler.MySchedule`): `BzMySchedule`, the person's schedule as a phone app
  (app bar with a bell of changes, bottom tabs or a side rail, pull to refresh, event and time off sheets
  with progress, Start, Done, a note, Got it, Ask to swap and the calendar file, a Requests tab, reminders as
  toasts), and the planner's `BzSchedulerRequests` inbox (Approve, Decline), sharing a `SchedulerRequests`.
  `/scheduler/my` and `/scheduler/showcase` ("Everything together").

#### Website

- **ERP example on the website** (`/examples/erp`, `site/Pages/Examples/Erp/`): a second example app,
  an ERP for a made-up wholesaler (overview, general ledger, profit and loss, balance sheet, cash flow,
  invoices, budget vs actual, statistics on up to a million postings with charts and grid filtering each
  other, settings), with its data generated in the browser and a phone layout with a bottom bar and More.
  Checked by `tests/e2e/erp.mjs`.
- **ERP example: a scripted assistant, Mail, Notes and What's new** (site only): an Ask AI panel
  (`BzChat` in a sheet, Markdown replies, chart views, approvals, guardrails, usage) runs nine fixed
  workflows with no model (explain a variance, draft a dunning email that opens the composer on approval,
  summarize the close and save it to Notes, a 13-week forecast, unusual postings shown in the statistics
  grid, a blocked export), opened from buttons on the pages. New pages: a finance mailbox with summaries
  and drafted replies, Markdown notes with scripted writing actions and export, and release notes with
  a What's new button and a drafted release previewed. Mail takes the Ledger's place in the phone's bottom bar.
- **Website: Pawtrace's demos** (site only, no package changes): the AI category lists three demos
  of [Pawtrace](https://github.com/james-j-li/Pawtrace), the family's AI agent UI kit: Agent Flow (a
  scripted support agent beside its live flow, waterfall, replay, approval and guardrails), Ask Your
  Data (an analyst answering with a chart over 1,000,000 rows, a bar chart and a table, figures and a
  timeline) and AI Usage (tokens, cost, errors and latency over 100,000 runs). They run on Pawtrace's
  own site; nothing of Pawtrace is built into this one. In the components index, the sidebar and the
  phone menu, search (a click or Enter) and the landing page each is a link that opens the live demo in
  a new tab, marked with an external-link glyph and "opens in a new tab" for screen readers.
  `/components/agent-flow`, `/components/ask-your-data` and `/components/ai-usage` are short pages
  about each demo: a picture, "Open the live demo", its guide, things to try and the code.

### Changed

- **Scheduler 0.10.1** (submodule at `d3c45b3`): a timeline that opens on a time keeps that time when it is zoomed before
  the page has it, and a phone's first names column is a third of the timeline's box. The site's two workarounds for
  these (`SchedulerOpening`, a rule in `bz-scheduler.css`) are removed.
- **Scheduler 0.10.0** (submodule at `899c355`): `TimelineViewport.Start`, `Today` and `At` (the first render opens
  on a time), and a `net10.0` build of the timeline, the calendar and the locales for rendering per request on a
  .NET server. `BzSchedulerChrome.Options` copies the viewport whole, so the new fields come with it; the feature
  demos are still 122.
- **Website**: the prerendered timelines (`/scheduler`, `/scheduler/event-dialog`, `/scheduler/my`,
  `/scheduler/assistant`, `/scheduler/showcase`, `/examples/dashboard`) open on today in their HTML
  (`TimelineViewport.Start`) instead of at the start of the axis, and no longer scroll there smoothly when the app
  starts; hydration keeps every bar where it was (tests/e2e/hydration.mjs now checks that bars are in the visible box
  before start, and that none moves, leaves or appears). On phones the timeline's first layout uses its box's 34%
  for the labels column, as the app does, instead of 34vw (it moved 12 px on start). The Scheduler page's Performance
  table has three columns: browser only, prerendered (the site) and rendered per request (the Ssr sample's schedule,
  labelled as such), from bench/results/scheduler-rendering-2026-12-20-today.md and ssr-schedule-2026-12-20.md.
- **Website**: the scheduler pages and the dashboard example are a separate download
  (`NetWasmCodeSplitting`, `site/SchedulerPiece.cs`), and the site no longer links `blaizio.css` beside
  `site.tw.css`, which already holds it. Every other page downloads 2,900 KB instead of 4,400 KB before it is
  interactive and is interactive about 1.4 s sooner on 4G; scheduler pages are unchanged
  (bench/results/site-download-2026-12-19.md).
- **ColorPicker**: the Solid / Gradient / Image tabs are 44 px tall on a touch screen.
- **Scheduler 0.9.3** (submodule at `0ef74f3`): the feature demos are 122 (`initial-viewport` among them).
  `BzSchedulerChrome.Options` copies the new `TimelineOptions.InitialViewport` with the other options.
- **Website**: the prerendered timelines have their rows, header and bars in the HTML: `/scheduler`,
  `/scheduler/event-dialog`, `/scheduler/my`, `/scheduler/assistant`, `/scheduler/showcase` and the dashboard example
  set `InitialViewport` (1280 px wide, their box's height), and hydration keeps every one of those bars. On 4G the
  timeline on `/scheduler` shows bars at 0.51 s instead of 4.99 s (0.60 s instead of 5.91 s on a slowed phone); the
  Scheduler page's Performance section and the README have the new numbers
  (bench/results/scheduler-rendering-2026-12-19-initial-viewport.md). The HTML's timeline is at the start of its axis;
  the pages still scroll to today when the app starts. `/scheduler/data` does not set it: its events come from its
  sources after the start, and the loader's shimmer would be in the snapshot only. `tests/e2e/hydration.mjs` fails a
  prerendered timeline page with no bars in its HTML or whose bars hydration does not keep, and the scheduler checks
  wait for the app's timeline (`.tl-viewport:not([data-initial])`) rather than the prerendered one.
- **Website**: the Scheduler page has a Performance section: the scheduler's stress benchmark, and the scheduler
  pages' first paint rendered in the browser only against prerendered (bench/results/scheduler-rendering-2026-12-19.md).
  `bench/firstpaint.mjs` can also time a page's real content (`FP_CONTENT`) and emulate a phone (`FP_VIEWPORT`, `FP_CPU`).
  The README's scheduler numbers are today's (0.9.2), and the page's "Use it" names the `BlaizioNw.Scheduler` package.
- **Server-safe start-up** (for publish-time prerendering and NwUi.Server rendering): the library's
  behind-the-scenes state is per render on a server (`RenderLocal<T>`): the default theme service,
  toast store and service, the hover card coordinator, and the counters behind chat message, part and
  run ids and the scheduler calendar's and assistant's ids (they now start at 1 in each render, as in
  the browser, so hydration matches). `BrowserReadings.MatchMedia` and `.Cookie` set during a server
  render apply to that render only. The theme, media and cookie readings go through `bridge.mjs`, which
  answers defaults where there is no page (Node), instead of raw `globalThis.document`/`localStorage`
  imports that could not be bound there. The theme is still read on mount only, so the first render
  is the same on the server and in the browser.
- Without a page (publish-time prerendering in Node), `BrowserScripts` behaves as `BzScripts.None`, and
  `BzDataGrid`'s and `BzPlot`'s browser halves make surfaces that do nothing; the browser starts the
  real ones when the app hydrates.
- The website is prerendered at publish time and hydrated (`NetWasmUIPrerender`, `NetWasmUIHydrate`):
  the landing page, the components index and every component page, /plot, /grid, every scheduler page
  and the examples show their content from the first response (the scheduler pages since netwasm-scheduler
  PR 26, which makes its scripts and views prerender-safe; the site's Node `Element` stub is gone).
- **API (binary-breaking, source-compatible):** `ThemeService.Shared`, `ToastStore.Shared` and
  `ToastService.Shared` are now static properties instead of static readonly fields. Recompile code
  that uses them.
- `publish.yml` packs a release with `-p:BlaizioPackVersion` instead of `-p:Version`, so the version
  does not leak into the scheduler's project references.
- **NetWasm.UI 0.22**: the packages now need `NwUi` / `NwUi.Browser` 0.22.x and NetWasm.Sdk **0.17.0**.
  Set `"NetWasm.Sdk": "0.17.0"` under `msbuild-sdks` in your `global.json`. The site's WebAssembly is
  smaller with the new SDK (19.4 → 17.4 MB raw); see
  [the before and after benchmark](bench/results/nwui-0.22-upgrade-2026-12-18.md).
- **Ask the schedule**: `propose_level`, `propose_resolve` and `propose_fit` now run through the scheduler's
  `ScheduleTools.InvokeAsync` (0.9.1), so a proposal over hundreds of events is worked out a slice a frame
  instead of blocking the page for one long frame. `SchedulerToolFlow` gains `CallAsync` and an optional async
  invoke; `Call` and `Invoke` keep their synchronous answers.
- Scheduler chrome: choosing another Group by takes the rows back to the top; an event made by Quick
  New event over time its calendar does not work is brought into view where it starts; the zone button
  names the place alone; on a phone the open Unplanned drawer keeps the chart to the room above it.
- On touch screens the chat's Copy and Retry buttons and BzApproval's Approve and Reject are 44px tall.
- The Chat page's Agent run demo shows a guardrail (passed and blocked), a tool that waits for
  approval (Skipped on Reject, Stopped on Stop), kept suggestions, the above-prompt slot and a run
  details sheet.

### Security

- **Rich text editor**: a pasted remote image (from HTML or Markdown) no longer loads at once, so a pasted mail's
  tracking pixel stays quiet. It is parked like an unsafe link (`data-src`, kept in the Markdown) and shows as a
  dashed placeholder; tapping or clicking it loads it. Images in a document the app sets load as before.
- **Workflows**: every action is pinned by commit SHA (the tag in a comment), `.github/dependabot.yml` proposes
  weekly updates for the actions and the NuGet packages, and `publish.yml` and `pages.yml` pass run values
  (the version, the NuGet key, the branch and repository names) to the shell as environment variables instead of
  pasting them into the script.

### Fixed

- **Select**: a `BzSelect` / `BaseSelect` open from its first render (`DefaultOpen`, or `Open` true) threw while
  mounting; its listbox behaviour now attaches once the listbox exists.
- **Scheduler, repeating events in server HTML**: a calendar or timeline with repeating events drew its first range of
  occurrences under a time budget, so a slow prerender could hold one occurrence fewer than the browser's first render
  (a block replaced at hydration on `/scheduler/calendar`). The first range is now expanded whole (scheduler submodule
  at `78f59e3`).
- **Menus**: a menu is focused in the same frame it becomes visible. Under reduced motion the positioning script's
  0.01 ms transition held `visibility: hidden` for a frame and the menu's focus retried on a 16 ms timer, so a menu was
  on screen for 18 to 53 ms before it had the focus, and an Escape pressed then went to the page (the scheduler's
  timeline) and left the menu open. Showing a surface now finishes its transitions at once on first placement, and
  the menu takes the focus when its style turns visible. tests/e2e/scheduler.mjs checks it.
- **Tests**: the browser TypeScript has Node unit tests (`tests/js`, run in CI): the rich text editor's URL checks,
  HTML reader, writer and paste cleaning, fed hostile input, on a small DOM of the tests' own. The editor's document
  code moved to `lib/ts/richText/doc.ts` so Node can load it.
- **Chat**: a view card's Expand button is 44px on touch screens, like the other chat buttons.
- **Chat**: a `ReplyEnded` or `RunEnded` handler that throws no longer ends the reply a second time or throws out of
  `Stop()`: each handler runs on its own, the others still run, and the exception is written to `Console.Error`.
- **Chat**: `ChatRequest.WaitForApprovalAsync` fails at once (`InvalidOperationException`) for an approval id the
  reply never asked, and the end of a reply cancels every approval still waiting, so a wait can no longer hang.
- **Chat**: streamed text grows in a builder and chunks that arrive together are shown as one update. Each chunk
  used to copy the whole reply twice, so a long reply slowed down as it grew.
- **Scheduler import**: closing the file picker without choosing a file no longer leaves a hidden `<input>` in
  `<body>` (the `cancel` event, with a focus fallback for older browsers). The site's demo picker got the same fix.
- **Scheduler sources**: the Sources popover and the phone's Sources sheet share each source's switch, so turning a
  source off in one shows in the other (and when the app calls `SourceLoader.SetEnabled` itself).
- **Hydration**: a prerendered or server-rendered page is adopted node for node by the client's first render, where
  these components used to differ (NetWasm.UI then throws the page's nodes away and builds them again, with a
  visible jump at times):
  - **Select**: the trigger's label and chevron are in the first render. The trigger is built before the listbox
    whose options register the labels, so they came one update later; `SelectContext.AddOnceBuilt` adds such
    parts once the whole select is built.
  - **Virtualizer**: the seed rows are in the first render (the window was seeded by an effect made after them),
    and an `ItemsProvider` that answers at once fills it (its seed request is made before the rows are built).
  - **Color picker**: the eye dropper button comes on mount (whether the browser has the API was read while
    building).
  - **Input text**: a textarea starts with its value as its text, as a prerendered page writes it.
  - **Sidebar**: whether the viewport is a phone's is read on mount.
  - **Grid charts**: a chart panel open from the start draws its chart in the first render, not after the debounce.
  - **Scheduler assistant**: a panel open from the start (`StartOpen`) closes on a phone on mount, instead of the
    phone being read when the assistant is made.
- **Website**: every prerendered page now hydrates without a replaced node, at desktop size and on a phone
  (`tests/e2e/hydration.mjs`, run in CI): also the Scheduler page (its grid columns no longer depend on the
  viewport; the minimap comes on mount) and the dashboard example (its timeline is in the first render when the app
  starts on that page). The site is rebuilt every morning (`pages.yml`), so the scheduler pages' prerendered
  schedules, built around the build's day, stay current.
- **Chat**: Retry shows only under the last reply. Retrying an older one rewrote the conversation from the end
  while the button sat on an earlier answer.
- **Ask the schedule**: a proposal card stops watching its proposal once it is approved, declined or gone, and
  the tools forget it, so a long session no longer keeps every card and its subscription alive.
- **Event dialog**: if the host's `OnAttach` task throws, the dialog shows "Could not attach the file" as a
  toast (in all eleven languages) instead of the exception escaping an `async void`.
- **Release workflow**: `publish.yml` runs the unit tests at the commit it packs, so a tag pushed by hand
  can no longer publish packages that fail them.
- Scheduler on a phone: while a scheduler sheet is open, a toast at the bottom (an Undo) shows at the top
  of the screen instead of off it, and a toast's action is 44 px tall under a finger; the sheet's close
  button is 44 px too.
- A closing BzSheet or BzDrawer that holds a code block (or anything with a scroll-driven animation)
  now leaves the page; its backdrop used to stay and take every press. NetWasm.UI's `AnimateExit`
  waits for every animation in the closing subtree, so `blaizio.css` stops the descendants' animations
  of a surface that is leaving (`[data-state=closed][inert]`).

## [0.1.0] - 2026-12-08

The first stable release on NuGet. `0.1.0-preview.1` came before it; everything under "Since
0.1.0-preview.1" is new since then.

### Added

- **Components**: all 77 of Blaizio's component families ported to NetWasm.UI, headless
  (`BlaizioNw.Base`) and styled (`BlaizioNw.Ui`, `blaizio.css`), with dark mode. ColorPicker and
  BzDataTable are partial; [PORTING.md](PORTING.md) names the gaps.
- **App layer**: `BzAppShell`, routed navigation, `BzCommandPalette`, account and dashboard parts,
  and the Nova Calm colour preset.
- **BzPlot** (`BlaizioNw.Plot`): a WebGL2 chart for millions of points, with line, area, scatter and
  bar series, zoom and pan, a navigator and live appends.
- **BzDataGrid** (`BlaizioNw.Grid`): a virtualized grid for a million rows, with sorting, filtering,
  grouping, editing with undo, selection, CSV export and the ARIA grid keyboard model; a charts
  add-on (`BlaizioNw.Grid.Charts`).
- **Syntax highlighting** for CodeBlock (`BlaizioNw.Syntax`), 19 languages.
- **Website** with a page per component, live demos and their source, the scheduler and an
  example app.
- **Benchmarks** for the plot (against uPlot, ECharts, Chart.js, Plotly) and the grid (against six
  grids), and a Claude Code plugin with skills for the library.
- Contribution guide, code of conduct, security policy, and issue and pull request templates.

### Since 0.1.0-preview.1

- **Scheduler feature demos on the website**: [`/scheduler/demos`](https://james-j-li.github.io/blaizio-netwasm/scheduler/demos)
  lists the scheduler's 55 feature demos (its `Scheduling.Demos` catalog) by group, and
  `/scheduler/demos/<id>` shows each one with `BlaizioNw.Scheduler`'s chrome around the live timeline
  (toolbar, menu, editors, toasts; bare where the demo is about the raw hooks or theming), its things to
  try ticking themselves, its controls as Blaizio components, its code, and Reset, Previous and Next.
  The `/scheduler` page links to them. Checked by `tests/e2e/scheduler-demos.mjs`.
- **AI building blocks**: `BzChat`, a chat panel for any model (streaming replies, Stop, Retry, Copy,
  attachments, suggested prompts), over `ChatSession` and a `ChatResponder` you wire to your own
  server; and its parts `BzPromptInput`, `BzThinking`, `BzReasoning` and `BzStreamingText`. A new AI
  category on the site holds them and Trace. See [docs/ai-components.md](docs/ai-components.md).
- **Agent replies in `BzChat`**: a reply is now an ordered list of parts (`ChatMessage.Parts`: text,
  reasoning, tool calls, approvals, views) with a run record (`ChatMessage.Run`: model, tokens,
  timings, steps). New `ChatUpdate` factories (`ToolStarted`, `ToolArgs`, `ToolEnded`, `ApprovalAsked`,
  `View`, `Usage`, `StepStarted`, `StepEnded`), `ChatSession.Approve`/`Reject`,
  `ChatRequest.WaitForApprovalAsync`, `ChatSession.RunEnded`, and an app-supplied `ChatPricing`. New
  components: `BzToolCall`, `BzApproval`, `BzChatView` with the `ChatViews` registry, and
  `BzRunSummary` (`BzChat.UsageDetail`, `Pricing`, `OnRunOpen`). Plain-text responders work and look as
  before. A new "Agent run" demo on the Chat page and a Tool Call page.
- **`BlaizioNw.Mcp`**: an MCP server (a .NET tool, `dnx BlaizioNw.Mcp`) that gives coding assistants
  the component reference, demo source and guides, offline.
- Install from NuGet: the README, Getting started, the app-setup skill and the website (a new
  section on the home page, and the Plot, Grid and Scheduler pages) use the packages instead of a
  submodule.
- **Scheduler chrome** (`BlaizioNw.Scheduler`, for netwasm-scheduler 0.4.0): `BzSchedulerLinkEditor`
  (lag and Remove for a dependency), `BzSchedulerToasts` (Undo after deletes, Level, paste and unlink),
  `BzSchedulerSkeleton`, an empty state in `chrome.View`, Milestone and progress in the event editor
  (now one undo step per Save), Copy, Cut, Paste, Mark as done and New milestone in the menu, and time
  ranges and a selection badge in the toolbar (`ToneLabels`, `ShowSelection`).
- **Scheduler chrome for netwasm-scheduler 0.5.0** (the submodule now pins it): the toolbar's zoom is
  a logarithmic slider between − and + with a preset menu (Hours to Quarters, Fit project, Fit
  selection; the menu alone below 1024 px), and Earlier / Later page by 80% of what is on screen at any
  scale; a **Filter rows** field with the row count (`ShowFilter`, in the View popover on a phone); the
  View popover gains Group by (`GroupOptions`, Collapse all, Expand all), Layout (Stack, Pack,
  Overlap), Filtered events (Hide, Dim), Summary, Minimap and Histograms, and scrolls when taller than
  the screen. `SchedulerColumns` (`Name`, `Text`, `Number`, `Badge`, `Avatar`, `Load`) builds grid
  columns. The menu has Zoom to fit and Zoom to selection. `BzSchedulerChrome.TopInset` keeps the
  event and link editors below a sticky header and never taller than the room they have.
  `BzSchedulerChrome.Options` copies the new options (`Columns`, `GroupBy`, `ParentOf`, `Layout`,
  `Minimap`, `Summary`).
- `BzSlider.AriaValueText`: the thumb's spoken value (`aria-valuetext`) from its number.
- The website's Scheduler page shows the crews with avatars, status badges and load, grouped by
  department, with an event filter (All, Critical, Overlapping, Unfinished), the minimap and the
  summary row; the example dashboard has a read-only schedule card.
- The scheduler's range-label colours on Nova and Nova Calm keep 4.5:1 over their tints
  (`styles/scheduler.css`).
- The timeline's grid, group headers, load bars and minimap take Blaizio's colours on Nova and Nova
  Calm, light and dark (`styles/scheduler.css`); its badges and avatars look like `BzBadge` and
  `BzAvatar`, and every badge keeps 4.5:1 (5.8:1 and up) on its tint.
- Removed since the preview: `SchedulerFormat.PageStep` (the toolbar pages by the visible span now:
  `SchedulerFormat.PageHours`).

### Requires

- .NET SDK 10.0.303 or later, NetWasm.Sdk 0.16.0, NetWasm.UI (NwUi) 0.20.x.

[Unreleased]: https://github.com/james-j-li/blaizio-netwasm/compare/v0.2.0...HEAD
[0.2.0]: https://github.com/james-j-li/blaizio-netwasm/releases/tag/v0.2.0
[0.1.0]: https://github.com/james-j-li/blaizio-netwasm/releases/tag/v0.1.0
