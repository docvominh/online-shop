# Stripe webhook – local development with the Stripe CLI

Payment.Api opens a Stripe Checkout session for each order. Stripe reports the result by calling the webhook
`POST /api/stripe/webhook` (`Source/Payment.Api/Features/Payments/StripeWebhookController.cs`). Stripe can't reach
`localhost`, so locally the [Stripe CLI](https://docs.stripe.com/stripe-cli) receives the events and forwards them to
Payment.Api.

```
Store ─checkout─▶ Stripe Checkout ─event─▶ stripe listen (CLI) ─POST─▶ http://localhost:5281/api/stripe/webhook
                                                                             │ signature checked with Stripe:WebhookSecret
                                                                             ▼
                                                   PaymentCompleted / PaymentFailed ─▶ checkout saga (Order.Api)
```

## Events handled

| Event | Result |
|---|---|
| `checkout.session.completed` | `PaymentCompleted` when the session is `complete` and `paid` (card payments) → order **Paid** |
| `checkout.session.async_payment_succeeded` | `PaymentCompleted` (delayed payment methods) → order **Paid** |
| `checkout.session.expired` | `PaymentFailed` → order **Cancelled**, stock released |
| `checkout.session.async_payment_failed` | `PaymentFailed` → order **Cancelled**, stock released |

- Any other event, or a session this service didn't open (its `client_reference_id` isn't one of our order ids), gets
  200 and is ignored, so Stripe doesn't keep retrying it.
- A bad or missing `Stripe-Signature`, or an empty `Stripe:WebhookSecret`, gets 400 and a log line
  `Stripe webhook rejected: …`.
- Redelivered events are safe: a payment is marked paid or failed only once, the message goes out through the
  transactional outbox, and the saga ignores late repeats.

## One-time setup

1. Install the CLI:

   ```bash
   brew install stripe/stripe-cli/stripe   # macOS
   scoop bucket add stripe https://github.com/stripe/scoop-stripe-cli.git && scoop install stripe   # Windows
   ```

   Linux: see the [install page](https://docs.stripe.com/stripe-cli#install).

2. Use a Stripe **sandbox** (test mode, `sk_test_...`) meant only for local development. Never use a live key here.

3. Put the secret key in `Source/Payment.Api/appsettings.Local.json` (git-ignored; `scripts/shop setup` creates it).
   `scripts/shop up` runs Payment.Api with the `Local` launch profile when that file exists:

   ```json
   "Stripe": {
     "SecretKey": "sk_test_...",
     "WebhookSecret": "whsec_..."
   }
   ```

   Without a Local file, Payment.Api runs as Development and reads them from user secrets instead
   (`dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."` in `Source/Payment.Api`).

4. Run `scripts/shop stripe up` (see below). If `Stripe:WebhookSecret` isn't the CLI's signing secret yet, it says
   `Please update Payment.Api Stripe:WebhookSecret (appsettings.Local.json) with whsec_...`. Put that value in, the same
   way as the key, and restart Payment.Api. (By hand: `stripe listen --api-key sk_test_... --print-secret`.)

   The secret stays the same for your machine and sandbox across `stripe listen` runs, so you set it once. Repeat this
   step if you switch to another sandbox or account.

   Instead of passing `--api-key` every time, you can run `stripe login` once and drop the flag from the commands below.

## Each dev session

Start the services (`scripts/shop up`) and the UI (`scripts/shop ui up`), then keep this running in its own terminal
(Ctrl+C stops it):

```bash
scripts/shop stripe up
```

It reads `Stripe:SecretKey` from `Payment.Api/appsettings.Local.json` (only a `sk_test_` key), checks
`Stripe:WebhookSecret` against the CLI's secret, then runs:

```bash
stripe listen --api-key sk_test_... \
  --events checkout.session.completed,checkout.session.async_payment_succeeded,checkout.session.expired,checkout.session.async_payment_failed \
  --forward-to http://localhost:5281/api/stripe/webhook
```

It prints `Ready! ... Your webhook signing secret is whsec_...`, which must match `Stripe:WebhookSecret`. Each forwarded
event shows as `--> checkout.session.completed [evt_...]` followed by `<-- [200] POST http://localhost:5281/api/stripe/webhook`.

Payment.Api reads its settings at start-up, so restart it after changing them (`scripts/shop down && scripts/shop up`).

## Testing a payment end to end

1. In the Store (https://localhost:4200), add a product to the cart and check out. You land on Stripe's hosted page.
2. Pay with a [test card](https://docs.stripe.com/testing#cards), any future expiry date and any CVC:

   | Card | Behaviour |
   |---|---|
   | `4242 4242 4242 4242` | Succeeds |
   | `4000 0025 0000 3155` | Asks for 3D Secure, then succeeds |
   | `4000 0000 0000 9995` | Declined (insufficient funds); the session stays open, so you can retry |

3. Stripe sends you back to `/order/{id}?payment=success`. The `stripe listen` terminal shows
   `checkout.session.completed` with `[200]`, and the order turns **Paid** in the Store and in Admin → Orders.

### Expired session (payment failed)

A Checkout session expires on its own after 24 hours. To test it now, expire it yourself. Find the order's session id in
`payment_db`:

```sql
SELECT "SessionId" FROM "Payments" WHERE "OrderId" = '<order id>';
```

```bash
stripe checkout sessions expire cs_test_... --api-key sk_test_...
```

`stripe listen` forwards `checkout.session.expired`, and the order turns **Cancelled** with its stock released.

### Replaying an event

To check that a redelivery doesn't pay an order twice, resend an event id from the `stripe listen` output:

```bash
stripe events resend evt_... --api-key sk_test_...
```

It should get `[200]` and change nothing.

### `stripe trigger`

`stripe trigger checkout.session.completed` creates a session of its own, without one of our order ids. Payment.Api
answers 200 and ignores it. That checks the forwarding and the signing secret, but it doesn't pay any order; use the
Store for that.

## Troubleshooting

| Symptom | Fix |
|---|---|
| `[400]`, log says `Stripe:WebhookSecret is not configured` | Set it (setup step 4) and restart Payment.Api. `scripts/shop status` shows whether it runs as `Local` (Local file) or `http` (user secrets). |
| `[400]`, log says `No signatures found matching the expected signature` | The secret isn't the `whsec_...` that `stripe listen` printed (another account or sandbox). Set it again. |
| `connect: connection refused` in `stripe listen` | Payment.Api isn't running on port 5281: check `scripts/shop status`. |
| `[200]` but the order stays **Awaiting payment** | Look for `does not match a payment of order` in the Payment.Api log (the session belongs to another checkout). Otherwise check RabbitMQ and the Order.Api log. |
| Nothing appears in `stripe listen` | It listens on another account or sandbox than the key that created the session, or it started after the payment; resend the event. |

Service logs are in `Source/.shop/logs/`.

## Staging and production

`stripe listen` is for local development only. For a deployed environment:

1. In that environment's Stripe account (its own sandbox; the live account for prod), open
   **Developers → Webhooks → Add endpoint**.
2. URL `https://<payment api host>/api/stripe/webhook`, with the four events in the table above.
3. Put the endpoint's signing secret (`whsec_...`) in that environment's `Stripe:WebhookSecret` and its key in
   `Stripe:SecretKey`, from the environment's secret store, not appsettings.
