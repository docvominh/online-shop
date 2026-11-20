# Store

The Angular 18 web store (Bulma, pnpm), ported from custom-electrical's `UI` feature by feature. So far: the product pages
(home, product, category, search), sign-in and account pages, and the manager's product and tag pages. Cart page, orders
and posts come later.

## Run

Start Identity.Api and Product.Api first (see `../README.md`), then:

```bash
pnpm install
pnpm cert     # once: exports the .NET dev certificate to .cert/ for https (macOS asks for Keychain access)
pnpm start    # https://localhost:4200
```

`proxy.conf.mjs` sends each `/api` path to the service that owns it (Identity.Api on :5180, Product.Api on :5065) until
the API gateway exists.

## Structure: vertical slices

```
src/app/
  core/       app-wide, loaded once: interceptors, auth session and guards, title strategy, cart, layout
  shared/     small pieces used by 2+ features: price pipe, business details, categories, form errors
  features/
    catalog/  home, product, category, search  ↔ Product.Api Features/Catalog
    account/  login, register, confirm email, forgot / reset password  ↔ Identity.Api /api/auth
    manager/  products, tags (lazy loaded, Admin only)  ↔ Product.Api Features/Manage
```

- A feature owns its routes (`*.routes.ts`), pages, models and its one HTTP service; pages never call `HttpClient`.
- Features don't import from each other. Something two features need moves to `shared/` (or `core/` if it's app state,
  like the cart).
- A new feature is a new folder plus one line in `app.routes.ts`.

## Sign-in

Sign in at `/login` with a seeded account (`admin@shop.test` / `Admin123!` opens `/manager`). The access token lives only in
memory (`core/auth/auth.service.ts`); on start-up and before it expires the store calls `/api/auth/refresh`, which uses
the HttpOnly refresh cookie. `authInterceptor` adds the token to our own `/api` calls only, and retries once after a 401.
Locally, the confirmation and password-reset emails are printed in Identity.Api's console.

## Other scripts

```bash
pnpm test --watch=false --browsers=ChromeHeadless   # no extra `--`: pnpm would pass it on to ng
pnpm lint
pnpm format
pnpm build    # dist/app
```
