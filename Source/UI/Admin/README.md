# Admin

Admin pages of the shop (Angular 18, Bulma), ported from custom-electrical's manager pages. Every page except `/login`
needs the Admin role; a signed-in user without it sees `/no-access`.

```
src/app/
  app.routes.ts       /login (shared login page), /no-access, and the manager pages at /
  features/
    manager/
      orders/         search, ship (tracking number, emailed once), mark done, fix the address, hide  ↔ Order.Api /api/manager/orders
      revenue/        paid orders per month of a year (Chart.js)  ↔ Order.Api /api/manager/revenue
      products/ tags/ list, create, edit with the Markdown editor and image uploads (@pdminh/ui-kit attachment panel)
                      ↔ Product.Api /api/manager, /api/manager/files
      inventory/      units on hand per product (reserved and available read only)  ↔ Inventory.Api /api/manager/stock
```

`pnpm start:admin` from `UI/` serves https://localhost:4201. `proxy.conf.mjs` sends `/api/auth` to Identity.Api (:5180),
`/api/manager/orders`, `/api/manager/revenue` and `/api/countries` to Order.Api (:5269), `/api/manager/products` and
`/api/manager/tags` and `/api/manager/files` to Product.Api (:5065), `/api/manager/stock` to Inventory.Api (:5252), and
`/devstoreaccount1` (uploaded images) to azurite (:10000). Sign in with `admin@shop.test` / `Admin123!`. "Forgot your password?"
opens the Store's page, because Identity.Api's emails link to the Store.

The Toast UI editor, its CSS and Chart.js are only loaded with the manager pages, not with the sign-in page.
