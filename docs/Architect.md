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

## Checkout saga (orchestrated by Order service)
Orchestration over choreography: with 3+ participants and compensation steps, a central state machine is easier to read, test and debug.
Implemented in `Order.Api/Saga/OrderStateMachine.cs`; messages in `Shared.Contracts/Messages.cs`.

Payment uses **Stripe Checkout Session** (hosted page, redirect), as in custom-electrical, not PaymentIntent + Elements.
Stock is reserved *before* the session is opened, and the session's expiry is the reservation's timeout.

```
Angular ──POST /api/orders──▶ Order.Api ──202 {orderId}
   (order row + OrderSubmitted saved in one transaction via the outbox)
saga: Submitted ──ReserveStock──▶ Inventory
   ├─ StockReservationFailed ──▶ Rejected (end, nothing to undo)
   └─ StockReserved
saga: AwaitingPayment ──CreatePaymentSession──▶ Payment ──▶ Stripe Checkout (expires in 30 min)
   ◀── PaymentSessionCreated(url)     Angular polls GET /api/orders/{id}, redirects to url
   Stripe webhook ──▶ Payment
   ├─ checkout.session.completed / async_payment_succeeded ──▶ PaymentCompleted
   │     saga: Paid ──ConfirmStock──▶ Inventory (reserved → sold)
   ├─ checkout.session.expired / async_payment_failed ──▶ PaymentFailed
   │     saga: Cancelled ──ReleaseStock──▶ Inventory
   └─ Fault<CreatePaymentSession> (Stripe down after retries)
         saga: Cancelled ──ReleaseStock──▶ Inventory
```

- No refund step is needed: a session can't be both paid and expired, so a cancelled order was never charged.
- Duplicate deliveries (Stripe retries, RabbitMQ redelivery) are absorbed by the inbox, `Payment.MarkPaid/MarkFailed`, and `Ignore(...)` in the saga.
- Order IDs are GUIDs, so Stripe events from another environment can't match an order here (custom-electrical's int order numbers could).
- Not done yet: an `OrderPaid` event for notifications (email), and a saga-side timeout as a backstop if Stripe's `expired` webhook never arrives.

## Reliability must-haves
- **Database per service** (separate DBs, or separate schemas to start).
- **Transactional outbox** so the DB write and message publish are atomic.
- **Idempotent consumers**: dedupe by message ID; Stripe idempotency keys; store processed webhook event IDs.
- **Correlation ID = OrderId** on every message; distributed tracing via OpenTelemetry → Application Insights.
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
