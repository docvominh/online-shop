# Store

The customer web store (Angular 18, Bulma), ported from custom-electrical's `UI` feature by feature: the product pages
(home, product, category, search), cart and checkout, and sign-in and account pages. Posts come later. Admin pages are
in [../Admin](../Admin/README.md); code both apps use is in `@shop/shared` (see [../README.md](../README.md)).

## Run

Start the APIs first (`scripts/shop up`, see `../../README.md`), then from `UI/`: `pnpm install`, `pnpm cert` once, and
`pnpm start:store` (https://localhost:4200).

`proxy.conf.mjs` sends each `/api` path to the service that owns it (Identity.Api :5180, Product.Api :5065, Order.Api
:5269) until the API gateway exists.

## Structure: vertical slices

```
src/app/
  core/       app-wide, loaded once: cart, layout (navbar, footer)
  shared/     small pieces used by 2+ features of this app: categories
  features/
    catalog/  home, product, category, search  ↔ Product.Api Features/Catalog
    order/    cart, checkout, order page  ↔ Order.Api /api/orders, /api/countries
    account/  register, confirm email, forgot / reset password (login is @shop/shared's)  ↔ Identity.Api /api/auth
```

- A feature owns its routes (`*.routes.ts`), pages, models and its one HTTP service; pages never call `HttpClient`.
- Features don't import from each other. Something two features need moves to `shared/` (or `core/` if it's app state,
  like the cart); something the Admin app needs too moves to `@shop/shared`.
- A new feature is a new folder plus one line in `app.routes.ts`.

## Sign-in

Sign in at `/login` with a seeded account (`customer@shop.test` / `Customer123!`; an admin also gets a Manager link to the
Admin app). The access token lives only in memory (`AuthService` in `@shop/shared`); on start-up and before it expires the store calls `/api/auth/refresh`, which uses
the HttpOnly refresh cookie. `authInterceptor` adds the token to our own `/api` calls only, and retries once after a 401.
Locally, the confirmation and password-reset emails are printed in Identity.Api's console.

## Other scripts

From `UI/`: `pnpm --filter store test`, `pnpm --filter store build` (dist/store), and `pnpm lint` / `pnpm format` for the
whole workspace.
