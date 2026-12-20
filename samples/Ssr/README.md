# Server rendering sample

BlaizioNw components rendered per request on ASP.NET Core with NwUi.Server, then hydrated in the browser.
Not hosted; see "Server rendering" in the main README for the two modes.

```
Ssr.Shared/   net10.0: AppRoot, the pages (home: button, dialog, card; orders: a data grid; schedule: the
              scheduler with BlaizioNw's chrome and a week calendar), IOrderSource, ICrewScheduleSource
Ssr.Client/   net10.0-netwasm: starts the app (it hydrates #app), HttpOrderSource for later loads
Ssr.Server/   net10.0 ASP.NET Core: /api/orders, /api/schedule, /schedule/csr (the client's bare shell),
              then MapNetWasmUI<AppRoot>() for every other path
```

```sh
dotnet run --project samples/Ssr/Ssr.Server --urls http://127.0.0.1:5190
node samples/Ssr/smoke.mjs http://127.0.0.1:5190   # the CI check
```

The orders page loads through a keyed `Resource` ("orders"): the server reads `OrderStore` directly and
writes the value into the page, so the browser hydrates without calling `/api/orders`. The data grid's
rows are rendered without the browser's scroll window on the server, so hydration replaces them (one
console warning). The server targets net10.0 (`NwUi.AspNetCore` is net10.0; the `netwasm-ui-hosted
--ssr` template's server uses net11.0, which is not needed here).

The schedule page (`/schedule?team=N`, ten teams of ten) renders `BlaizioNw.Scheduler`'s chrome (toolbar, menus,
editors, toasts) around the timeline and `BlaizioNw.Scheduler.Calendar`'s week calendar for each request, from
`CrewStore` (`--events`, 20,000 by default, shared over 100 people across a year). Ssr.Shared gets the `net10.0` build of
the chrome and the scheduler, Ssr.Client the browser's. The timeline opens on the server's today at 08:00
(`TimelineViewport.Start`), so the HTML has the bars the page shows. `/schedule/csr?team=N` is the same page rendered in
the browser only, for comparison (bench/results). See "Rendered per request on a server" in
docs/website-and-scheduler.md for what the chrome does differently on a server.
