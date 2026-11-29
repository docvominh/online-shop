# Online Shop – services

Checkout runs as a saga across Order, Inventory and Payment, connected by RabbitMQ locally and Azure Service Bus in Azure (MassTransit 8). Design: [docs/Architect.md](../docs/Architect.md).

| Service | Port (http) | Database | Owns |
|---|---|---|---|
| Identity.Api | 5180 | IdentityDb | users, roles, refresh tokens; issues access tokens (ASP.NET Core Identity) |
| Order.Api | 5269 | OrderDb | orders, product price copy, **checkout saga**; admin order pages (ship, address, revenue) |
| Inventory.Api | 5252 | InventoryDb | stock and reservations; admin stock page |
| Payment.Api | 5281 | PaymentDb | Stripe Checkout sessions, Stripe webhook |
| Product.Api | 5065 | ProductDb + Blob | products, tags and their uploaded images; public catalog and admin pages; publishes `ProductUpdated` |

Shared projects: `Shared.Contracts` (saga messages), `Shared.Messaging` (broker + transactional outbox setup), `Shared.Database` (DbUp runner),
`Shared.Web` (HTTP setup such as CORS), tested in `Shared.UnitTests`.

The Angular front ends are in [UI/](UI/README.md): the customer Store, the Admin app and their Shared package (a pnpm workspace).

## Run locally

`scripts/shop` (PowerShell 7, `scripts/shop.ps1`) runs the dev loop on macOS, Linux and Windows. Use `scripts/shop` on
macOS/Linux, and `scripts\shop` in Windows cmd or PowerShell. It works from any folder.

```bash
docker compose up -d --wait postgres rabbitmq   # RabbitMQ UI: http://localhost:15672 (guest / guest)

scripts/shop setup           # once per clone: a git-ignored appsettings.Local.json per *.Api, copied from appsettings.Development.json;
                             # Identity.Api's gets its own token signing key. Then fill in Payment.Api's Stripe keys (docs/Stripe.md)

scripts/shop build           # dotnet build OnlineShop.slnx
scripts/shop migrate -Seed   # every *.Database project; -Seed adds admin@shop.test / Admin123!, customer@shop.test / Customer123!, sample products and stock
scripts/shop up              # builds, then starts every *.Api in the background (launch profile "Local" or "http", see below); logs in .shop/logs/
scripts/shop status          # each service's state and /health/ready (ready, degraded: messaging, unhealthy: database, ...)
scripts/shop down            # stops what `shop up` started
scripts/shop ui up           # ng serve for every app in UI/ (Store https://localhost:4200, Admin https://localhost:4201)
scripts/shop ui down         # stops them with their child processes; `shop ui status` lists them
```

`shop up` runs `dotnet run --no-build --launch-profile Local --project X.Api` for each service that has an
`appsettings.Local.json`, and `--launch-profile http` (environment Development) for the others. Under `Local` .NET
reads `appsettings.json` + `appsettings.Local.json` only: no `appsettings.Development.json`, no user secrets, and no
Development-only code (Identity.Api then needs `Jwt:SigningKey`, a PEM private key, in its Local file; in Development
it makes one itself). `shop status` shows each service's profile. To debug one service in
your IDE, first stop its copy (its PID is in `scripts/shop status`). New `*.Api` and `*.Database` projects are picked up automatically.

Stripe can't reach `localhost`, so forward its webhooks with the [Stripe CLI](https://docs.stripe.com/stripe-cli):

```bash
scripts/shop stripe up       # stripe listen with Payment.Api's Stripe:SecretKey; says if Stripe:WebhookSecret needs the CLI's whsec_...
```

Setup, test cards, expiring a session, replaying events, troubleshooting and the staging/prod endpoint are in
[docs/Stripe.md](../docs/Stripe.md).

### Message broker

Each service uses Azure Service Bus when `ConnectionStrings:ServiceBus` is set, otherwise RabbitMQ
(`ConnectionStrings:RabbitMq`, set in `appsettings.Development.json`). Service Bus needs the Standard tier or higher,
because published events go through topics. MassTransit creates the queues, topics and subscriptions on start-up, so the
connection string needs the Manage right. Consumers and the saga don't change.

## Products

Public, open to guests:

```bash
curl http://localhost:5065/api/products                      # published products, newest first
curl 'http://localhost:5065/api/products?search=cable'       # every word must match the name or short description
curl 'http://localhost:5065/api/products?tag=cable'          # category page: products with that tag
curl http://localhost:5065/api/products/sample-cable-10m     # product page; description rendered from Markdown
```

Admin, at `/api/manager/products` and `/api/manager/tags` (GET list, POST create, PUT update; products also GET by id),
need an access token from Identity.Api with the `Admin` role:

```bash
curl -X POST http://localhost:5180/api/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"admin@shop.test","password":"Admin123!"}'       # → {"accessToken":"...","expiresAt":"..."}
curl -H "Authorization: Bearer <accessToken>" http://localhost:5065/api/manager/products
```

Product images are uploaded from the Admin app to `/api/manager/files` (JPEG, PNG, GIF, WebP or PDF, 20 MB per
request) and stored in Blob storage, container `product` (`ConnectionStrings:BlobStorage`; azurite from `compose.yaml`
locally). Their URLs start with `Storage:PublicUrl`: the storage account or a CDN in production, `/devstoreaccount1`
locally, which the Store's and Admin's dev servers proxy to azurite so images load on their https pages.

Every create or update publishes `ProductUpdated` with what checkout needs: the price a customer pays
(`PriceDiscounted ?? Price`), friendly URL, image, whether it is large (shipping) and whether it is published. Order keeps
its own copy for checkout. The partner price never leaves the admin endpoints.

## Sign-in (Identity.Api)

ASP.NET Core Identity with email + password, under `/api/auth`: `login`, `refresh`, `revoke`, `register`, `confirm-email`,
`forgot-password`, `reset-password`.

- **Access token**: a JWT (RS256, 15 min) with `sub`, `email`, `name` and `roles`. The store keeps it in memory only.
- **Refresh token**: an HttpOnly, Secure, SameSite=Strict cookie on `/api/auth`, valid 14 days. Only its SHA-256 hash is
  stored (`RefreshTokens` table), and every refresh replaces it, so each one works once.
- **Other services** set `Authentication:Schemes:Bearer:Authority` to Identity.Api's URL and fetch its public key from
  `/.well-known/jwks.json`; only Identity.Api holds the private key, so no other service can create tokens.
- **Signing key**: `Jwt:SigningKey` (RSA private key, PEM) from user secrets or Key Vault. Development may leave it out:
  a key is created once in your local app data (`~/Library/Application Support/online-shop/` on macOS) and reused.
- **Register** needs no email confirmation: a new user can sign in right away (`RequireConfirmedAccount` is off).
  Confirming is optional; forgot-password only works for confirmed emails.
- **Emails** (confirm email, reset password) are never sent, only logged by Identity.Api: `Email '<subject>' sent to
  <address>` at Information, and the body with its link at Debug. `Email:ClientUrl` is the store origin used in the links.
- Forgot-password is limited to 5 calls per client IP every 15 minutes. Register is not limited, so automation tests can
  create many users.

## Try a checkout

In the store: add products, open the cart (`/order/cart`), fill in the shipping address and press Checkout. The order
page (`/order/{orderId}`) waits for the stock, then offers **Pay by card** (opens a Stripe page) or **Bank transfer**
(shows the shop's account and the order number as reference; the admin marks the order paid once the money arrives).
Its link, also in the confirmation email, is how a guest gets back to the order and can still pay later.

```bash
curl -X POST http://localhost:5269/api/orders/quote -H 'Content-Type: application/json' \
  -d '{"items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":2}]}'
# → lines, subtotal, gstTax, shippingFee, total; unknown or unpublished products are left out

curl http://localhost:5269/api/countries   # AU, NZ, US with states and phone prefixes, for the address form

curl -X POST http://localhost:5269/api/orders -H 'Content-Type: application/json' \
  -d '{"items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":1}],
       "customer":{"firstName":"Ann","lastName":"Lee","phone":"481 815 959","email":"a@shop.test","address":"1 Main St",
                   "location":"Avondale Heights","country":"AU","state":"VIC","postCode":"3034"}}'
# → 202 {"orderId":"..."}; 400 with errors keyed Customer.<Field> for a bad address, or Items for unavailable products

curl -X POST http://localhost:5269/api/orders/{orderId}/pay-by-card   # 202; paymentUrl appears on the order a moment later

curl http://localhost:5269/api/orders/{orderId}
# Status: Submitted → AwaitingPayment → Paid (card, or marked paid by the admin for a bank transfer)
#         or Rejected (out of stock)
#         or Cancelled (deleted by the admin before it was paid; stock released)
#         then Shipped and Done, set by the admin. The stock stays reserved until the order ships.
#         A card session that expires or fails leaves the order AwaitingPayment, to try again.

# Admin (Admin access token): orders newest first (?search= number, name, email, phone, address), one by number,
# POST …/mark-paid (bank transfer arrived; 409 unless AwaitingPayment), PUT …/address,
# POST …/ship {"trackingNumber"} (paid orders; the stock leaves and the customer is emailed, once), POST …/complete,
# DELETE (hides; cancels an unpaid order and releases the stock of one not shipped yet)
curl -H "Authorization: Bearer <admin accessToken>" http://localhost:5269/api/manager/orders?search=1000
curl -X POST -H "Authorization: Bearer <admin accessToken>" -H 'Content-Type: application/json' \
  -d '{"trackingNumber":"33ABC0001"}' http://localhost:5269/api/manager/orders/1000/ship   # 409 unless Paid
curl -H "Authorization: Bearer <admin accessToken>" 'http://localhost:5269/api/manager/revenue?year=2026'   # 12 months, Melbourne time

curl -H "Authorization: Bearer <admin accessToken>" http://localhost:5252/api/manager/stock   # every stock record
curl -X PUT -H "Authorization: Bearer <admin accessToken>" -H 'Content-Type: application/json' -d '{"onHand":10}' \
  http://localhost:5252/api/manager/stock/22222222-2222-2222-2222-222222222222   # 400 below reserved, 409 if an order changed it meanwhile
```

Order emails (`Order.Api/Features/Emails`) go to the customer at checkout ("thank you"), on payment (sent once, from
the saga's `OrderPaid`) and when the admin ships the order. Each is copied to the shop: `OrderEmail:Cc`, `Bcc` and
`ReplyTo`, set to `owner@shop.test` in development. Like Identity.Api's emails they are only logged, with the body at Debug.

Pricing (`Order.Api/Domain/OrderTotals.cs`, as in custom-electrical): GST 10% on every order, rounded to the cent;
shipping AU$14, or AU$20 when any item is large, and free when the subtotal is over AU$300. Stripe charges the total.

Open `paymentUrl` and pay with test card `4242 4242 4242 4242`. The session expires after 30 minutes, the shortest
Stripe allows; the order then waits again and Pay by card opens a new session.

## Logs and a purchase's correlation id

`docker compose up -d loki grafana`, then open Grafana at http://localhost:3000 (admin / admin). Every API sends its
logs to Loki when `OpenTelemetry:LogsEndpoint` is set (`appsettings.Development.json`; console only otherwise), set up
by `builder.AddObservability()` from `Shared.Observability`.

A purchase's correlation id is its **order id**, the GUID in the customer's order link (`/order/{orderId}`) and on
the Admin order page. Every log line about the order, in every service, carries it as `CorrelationId`:
- the API calls (checkout, pay by card, the Stripe webhook, the admin's actions);
- the saga's state changes, Inventory's reservations and Payment's sessions;
- the emails.

Open the dashboard **Online shop → Order purchase** and paste the order id, or query Explore directly:
`{service_name=~".+"} | CorrelationId="<orderId>"`. Messages about an order also carry it in MassTransit's
`CorrelationId` header (`Shared.Messaging/OrderCorrelationFilters.cs`).

## Health checks

Every API answers `GET /health/live` (no checks: the process is up) and `GET /health/ready` (every registered check),
both anonymous, with `{status, durationMs, checks: [{name, status, durationMs}]}` and never an error message:

| Check | Services | Down means |
|---|---|---|
| `database` (`AddDatabase`) | all | Unhealthy, 503: it can't serve requests |
| `messaging` (MassTransit) | all but Identity | Degraded, still 200: the outbox keeps the messages until the broker is back |
| `blob-storage` | Product | Unhealthy, 503 |

`shop up` waits until every API is ready, and `shop status` shows it. The Admin app's **Health** tab shows all five
through `/api/health/<service>` (`UI/Admin/proxy.conf.mjs`), refreshing every 30 seconds. Kubernetes probes:
[infrastructure/README.md](infrastructure/README.md#prod-setup-in-order).

## Database changes

Each `*.Database` project runs its `Migrations/*.sql` once, in name order (DbUp). `0001_InitialSchema.sql` was generated
from the service's DbContext, including MassTransit's outbox tables (`InboxState`, `OutboxState`, `OutboxMessage`).
After changing a DbContext, add a new numbered script with the matching change.

## Tests

```bash
dotnet test OnlineShop.slnx
```

The saga is tested with MassTransit's in-memory test harness, so no RabbitMQ or PostgreSQL is needed.
