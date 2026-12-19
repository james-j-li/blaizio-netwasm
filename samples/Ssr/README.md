# Server rendering sample

BlaizioNw components rendered per request on ASP.NET Core with NwUi.Server, then hydrated in the browser.
Not hosted; see "Server rendering" in the main README for the two modes.

```
Ssr.Shared/   net10.0: AppRoot, the pages (home: button, dialog, card; orders: a data grid), IOrderSource
Ssr.Client/   net10.0-netwasm: starts the app (it hydrates #app), HttpOrderSource for later loads
Ssr.Server/   net10.0 ASP.NET Core: /api/orders, then MapNetWasmUI<AppRoot>() for every other path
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
