# UI

Angular 18 (Bulma) front ends in one pnpm workspace:

| Package                    | What                                                                                                   | Dev URL                |
| -------------------------- | ------------------------------------------------------------------------------------------------------ | ---------------------- |
| [Store/](Store/README.md)  | the customer shop: catalog, cart, checkout, account pages                                              | https://localhost:4200 |
| [Admin/](Admin/README.md)  | admin pages: products, tags (Admin role only)                                                          | https://localhost:4201 |
| `Shared/` (`@shop/shared`) | what both apps use: sign-in session and guards, HTTP setup, login page, page titles, price pipe, theme | –                      |

## Run

Start the APIs first (`scripts/shop up`, see `../README.md`), then from `UI/`:

```bash
pnpm install
pnpm cert            # once: exports the .NET dev certificate to .cert/ for https (both apps use it)
pnpm start:store     # https://localhost:4200
pnpm start:admin     # https://localhost:4201
```

Or start both in the background with `scripts/shop ui up` (logs in `.shop/logs/Store.log` and `Admin.log`) and stop them
with `scripts/shop ui down`.

Each app's `proxy.conf.mjs` sends its `/api` paths to the service that owns them until the API gateway exists, so the
browser only talks to the app's own origin. Locally both apps share one sign-in, because cookies ignore the port.

## Scripts (from `UI/`)

```bash
pnpm test            # every package, headless
pnpm build           # Store → Store/dist/store, Admin → Admin/dist/admin
pnpm lint
pnpm format
pnpm --filter store test:watch
```

## Shared

- `@shop/shared` is a source package: `Shared/src/index.ts` is its public API, and the apps compile it as part of their
  own build (`tsconfig.base.json` maps the name to the source). There is no build step; a change shows up straight away.
- Put something in Shared only when both apps need it. App-specific code stays in the app.
- `provideShopCore({ apiBaseUrl })` sets up HTTP (loading, API base URL and auth interceptors), page titles and the
  session restore; each app's `app.config.ts` calls it with its environment.
- `@import '@shop/shared/styles/theme.scss';` at the top of an app's `styles.scss` gives the Bulma theme and the loading
  spinner.
- Dependency versions shared by several packages live once in `pnpm-workspace.yaml` (`catalog:`).

## Deploying

Not set up yet. Admin will need its own origin behind the API gateway; set `storeUrl` in
`Admin/src/environments/environment.production.ts` and `adminUrl` in the Store's production environment then.
