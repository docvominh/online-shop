# Admin

Admin pages of the shop (Angular 18, Bulma), ported from custom-electrical's manager pages. Every page except `/login`
needs the Admin role; a signed-in user without it sees `/no-access`.

```
src/app/
  app.routes.ts       /login (shared login page), /no-access, and the manager pages at /
  features/
    manager/          products (list, create, edit with the Markdown editor), tags  ↔ Product.Api /api/manager
```

`pnpm start:admin` from `UI/` serves https://localhost:4201. `proxy.conf.mjs` sends `/api/auth` to Identity.Api (:5180)
and `/api/manager` to Product.Api (:5065). Sign in with `admin@shop.test` / `Admin123!`. "Forgot your password?"
opens the Store's page, because Identity.Api's emails link to the Store.

The Toast UI editor and its CSS are only loaded with the manager pages, not with the sign-in page.
