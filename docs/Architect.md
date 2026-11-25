# Online Shop – Microservice Architecture (Saga)

## Context
The monolith (API + Angular store, hosted on Azure, Stripe for payment) is being split into microservices using the Saga pattern. This document defines the service boundaries, how services communicate, and how the checkout saga works.

## Services (start with 4 + gateway)
| Service | Owns (own DB) | Notes |
|---|---|---|
| **Product** | products, tags (= categories), prices | Read-heavy; public catalog + admin create/update (Admin role) |
| **Order** | orders, order lines, order status, **saga state** | Saga orchestrator lives here |
| **Inventory** | stock levels, reservations (with expiry) | Reserve → confirm / release |
| **Payment** | payment records, Stripe IDs, webhook handling | Only service that talks to Stripe |
| **Identity** | users, roles, refresh tokens | ASP.NET Core Identity; issues RS256 access tokens, publishes its public key (JWKS) |
| **API Gateway / BFF** | none | Single entry for Angular (not built yet; the dev proxy routes by path) |

- Identity is our own small service (Entra External ID was too heavy here): email + password, short-lived access tokens,
  rotated refresh tokens in an HttpOnly cookie. Services validate tokens with its public key and never call it.
- Add Notification (email) and Cart/Basket later, only when needed.
- Don't split further until there is a real scaling or team reason.

## Communication: hybrid
- **HTTP REST (synchronous)**: Angular → Gateway → services for queries and starting actions:
  - browse products (public) and manage them (admin)
  - `POST /orders` → `202 Accepted` + `orderId`
  - `GET /orders/{id}` for status
  - Stripe → Payment webhook
- **RabbitMQ (asynchronous)**: all service-to-service traffic inside the saga (commands + events). Services never call each other over HTTP during checkout, so one service being down doesn't fail the chain; messages wait in the queue.
- **Product → Order**: every admin save publishes `ProductUpdated` (name, price the customer pays, URL, image, large item, published); Order keeps a local copy instead of calling Product at checkout, and prices the cart from it (`POST /orders/quote`).
- **Inventory → Product, Order**: every change to a product's available units (admin count, reserve, release) publishes `StockChanged`. Product keeps a copy for the store (product cards and pages show the count; Add to cart is disabled at 0). Order keeps a copy and refuses a checkout asking for more than is available (`400`), still without calling Inventory. The saga's `ReserveStock` stays the final check, for two customers buying the last unit at once.

## Checkout saga (orchestrated by Order service)
Orchestration over choreography: with 3+ participants and compensation steps, a central state machine is easier to read, test and debug.
Implemented in `Order.Api/Saga/OrderStateMachine.cs`; messages in `Shared.Contracts/Messages.cs`.

The customer pays from the order page, as in custom-electrical, by:
- **Card**: a **Stripe Checkout Session** (hosted page, redirect), opened only when they click Pay by card. One that
  expires or fails leaves the order waiting; they can try again, also later from the link in their email.
- **Bank transfer**: the page shows the shop's account and the order number as reference. The admin checks the bank
  account and clicks Mark as paid.

Stock is reserved before the customer pays and stays reserved, also once paid, until the order ships (the units then
leave on hand, so it matches the shelf) or the shop deletes it.

```
Angular ──POST /api/orders──▶ Order.Api ──202 {orderId}      (order row + OrderSubmitted in one transaction, outbox)
saga: Submitted ──ReserveStock──▶ Inventory
   ├─ StockReservationFailed ──▶ Rejected (end, nothing to undo)
   └─ StockReserved ──▶ AwaitingPayment                      (the order page offers card or bank transfer)

Card: Angular ──POST /api/orders/{id}/pay-by-card──▶ PayByCard ──▶ saga ──CreatePaymentSession──▶ Payment
   Payment reuses the order's open session or opens a new one (expires in 30 min) ──PaymentSessionCreated(url)──▶ saga
   Angular polls GET /api/orders/{id} and redirects to url
   Stripe webhook ──▶ Payment
   ├─ checkout.session.completed / async_payment_succeeded ──PaymentCompleted──▶ saga: Paid
   ├─ checkout.session.expired / async_payment_failed ──PaymentFailed──▶ saga: stays AwaitingPayment (try again)
   └─ Fault<CreatePaymentSession> (Stripe down) ──▶ saga: stays AwaitingPayment, says to retry or transfer

Bank transfer: Admin ──POST /api/manager/orders/{n}/mark-paid──▶ MarkOrderPaid ──▶ saga: Paid
   (also CancelPaymentSession, so a card session left open can't be paid as well)

Paid: ──OrderPaid──▶ payment confirmation email (either way); the units stay reserved
Admin marks it shipped ──ConfirmStock──▶ Inventory (reserved → sold, on hand down), ──OrderShipped──▶ tracking email
Admin deletes a paid order not shipped yet ──ReleaseStock──▶ Inventory (the parcel never left; refund by hand)

Admin deletes the order ──CancelOrder──▶ saga (always; a Paid, Rejected or Cancelled order ignores it)
   ├─ Submitted: Cancelled ──ReleaseStock──▶ Inventory (again if StockReserved arrives late)
   └─ AwaitingPayment: Cancelling ──CancelPaymentSession──▶ Payment: expires any open session
         ├─ ──PaymentFailed──▶ saga: Cancelled ("Cancelled by the shop.") ──ReleaseStock──▶ Inventory
         └─ Stripe says it's already paid: Payment records it ──PaymentCompleted──▶ saga: Paid (the webhook may have
               been missed), and the deleted order is put back on the admin list
```

- Payment keeps one row per order, reopened with each new session; webhooks for an older session no longer match it.
  Before reopening, a session past its expiry with no webhook is checked with Stripe, and settled if it was paid.
- No refund step is needed for a cancel: Payment closes the session first, and if the customer had paid the order
  stands. Paying by card *and* by transfer would need a manual refund; marking paid closes any open session to make
  it unlikely.
- Duplicate deliveries (Stripe retries, RabbitMQ redelivery) are absorbed by the inbox, `Payment.MarkPaid/MarkFailed`, and `Ignore(...)` in the saga.
- Order IDs are GUIDs, so Stripe events from another environment can't match an order here (custom-electrical's int order numbers could).
- Not done yet: a deadline for unpaid orders; they wait until paid or deleted by the shop.

## Reliability must-haves
- **Database per service** (separate DBs, or separate schemas to start).
- **Transactional outbox** so the DB write and message publish are atomic.
- **Idempotent consumers**: dedupe by message ID; Stripe idempotency keys; store processed webhook event IDs.
- **Correlation ID = OrderId** for a whole purchase: every message about an order implements `IOrderMessage` and
  carries it in MassTransit's `CorrelationId` header, and every log line about the order, in every service, carries it as
  `CorrelationId` (a log scope opened by the consume filter and by the order endpoints). Logs go to Loki with
  OpenTelemetry (Grafana dashboard "Order purchase"); Application Insights in Azure later.
- Retries with backoff + dead-letter queues.

## Technology
| Concern | Choice |
|---|---|
| Runtime | .NET 10, ASP.NET Core controllers, vertical slices (`Features/*`) |
| Messaging + saga | **MassTransit 8.5** (pinned: v9 needs a commercial license) |
| Outbox / inbox | MassTransit EF Core transactional outbox on PostgreSQL |
| Data | PostgreSQL (Azure Database for PostgreSQL), one database per service, schema by DbUp scripts |
| Payment | Stripe.net, Checkout Session + webhook |
| Gateway | YARP or Azure API Management (not built yet) |
| Identity | Identity.Api: ASP.NET Core Identity + RS256 JWT, JWKS for the other services (Inventory's stock endpoint is still open) |

- Broker: Azure Service Bus (Standard tier) in Azure, RabbitMQ locally. `ConnectionStrings:ServiceBus` picks Service Bus; without it, MassTransit uses RabbitMQ.
- Hosting: Azure Container Apps (simplest) or AKS.
- Before MassTransit 8's free support ends, choose between buying a v9 license and moving to Wolverine (MIT).

## Migration path (strangler fig)
1. Put the gateway in front of the monolith; route by path so the Angular app doesn't change.
2. Extract **Payment** first (clear boundary around Stripe + webhooks).
3. Extract **Inventory**.
4. Extract **Order** and introduce the saga.
5. Extract **Product**: products and tags with the admin pages; product comments and sold counts to follow.

## Verification
Run locally as described in `Source/README.md`, then check:
- Happy path: order → `Paid`, stock on hand decremented.
- Out of stock: order → `Rejected`, no payment session created.
- Session expires unpaid: order → `Cancelled`, stock released.
- Stripe unavailable: order → `Cancelled` after retries, stock released.
- Stop Payment mid-saga: `CreatePaymentSession` waits in RabbitMQ and is processed when Payment restarts.
- Same webhook delivered twice: stock is committed once.
