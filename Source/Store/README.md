# Store

The Angular 18 web store (Bulma, pnpm), ported from custom-electrical's `UI` feature by feature. So far: the product pages
(home, product, category, search) and the manager's product and tag pages. Login, cart page, orders and posts come later.

## Run

Start Product.Api first (see `../README.md`), then:

```bash
pnpm install
pnpm cert     # once: exports the .NET dev certificate to .cert/ for https (macOS asks for Keychain access)
pnpm start    # https://localhost:4200
```

`proxy.conf.mjs` sends each `/api` path to the service that owns it (Product.Api on :5065) until the API gateway exists.

## Structure: vertical slices

```
src/app/
  core/       app-wide, loaded once: interceptors, title strategy, cart, layout (navbar, footer)
  shared/     small pieces used by 2+ features: price pipe, business details, categories, form errors
  features/
    catalog/  home, product, category, search  ↔ Product.Api Features/Catalog
    manager/  products, tags (lazy loaded)     ↔ Product.Api Features/Manage
```

- A feature owns its routes (`*.routes.ts`), pages, models and its one HTTP service; pages never call `HttpClient`.
- Features don't import from each other. Something two features need moves to `shared/` (or `core/` if it's app state,
  like the cart).
- A new feature is a new folder plus one line in `app.routes.ts`.

## Manager pages without login

The store has no login yet, but Product.Api only lets the Admin role in to `/api/manager`. To use `/manager` locally,
create a token and give it to the dev server, which adds it to manager calls only:

```bash
cd ../Product.Api && dotnet user-jwts create --name admin --claim name=admin --claim roles=Admin --output token
cd ../Store && MANAGER_TOKEN=<token> pnpm start
```

## Other scripts

```bash
pnpm test --watch=false --browsers=ChromeHeadless   # no extra `--`: pnpm would pass it on to ng
pnpm lint
pnpm format
pnpm build    # dist/app
```
