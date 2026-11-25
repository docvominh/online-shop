namespace Shared.Contracts;

// A message about one order. Its OrderId is the purchase's correlation id: Shared.Messaging puts it in MassTransit's
// CorrelationId header and in the log scope of whoever consumes it, so one id finds the purchase in every service's logs.
public interface IOrderMessage
{
    Guid OrderId { get; }
}

// Messages of the checkout saga. Every one carries the OrderId, which is also the saga's correlation id.
// See docs/Architect.md for the flow.

public sealed record StockLine(Guid ProductId, int Quantity);

// Order.Api → saga: the customer checked out.
public sealed record OrderSubmitted(Guid OrderId, string CustomerEmail, decimal Total, IReadOnlyList<StockLine> Lines) : IOrderMessage;

// Order.Api → saga: the customer chose to pay by card on the order page; Payment opens (or reuses) a Stripe session.
public sealed record PayByCard(Guid OrderId) : IOrderMessage;

// Order.Api → saga: the admin checked the bank account and the customer's transfer has arrived.
public sealed record MarkOrderPaid(Guid OrderId) : IOrderMessage;

// Order.Api → saga: the shop deleted the order. Cancels it if it isn't paid yet; a paid order is kept.
public sealed record CancelOrder(Guid OrderId) : IOrderMessage;

// Saga → Inventory.
public sealed record ReserveStock(Guid OrderId, IReadOnlyList<StockLine> Lines) : IOrderMessage;

public sealed record ConfirmStock(Guid OrderId) : IOrderMessage;

public sealed record ReleaseStock(Guid OrderId) : IOrderMessage;

// Inventory → saga.
public sealed record StockReserved(Guid OrderId) : IOrderMessage;

public sealed record StockReservationFailed(Guid OrderId, string Reason) : IOrderMessage;

// Saga → Payment.
public sealed record CreatePaymentSession(Guid OrderId, string CustomerEmail, decimal Amount) : IOrderMessage;

// Close the order's Stripe session so it can't be paid (the shop cancelled the order, or marked it paid by bank
// transfer), then report PaymentFailed; PaymentCompleted instead if the customer had already paid by card.
public sealed record CancelPaymentSession(Guid OrderId) : IOrderMessage;

// Payment → saga.
public sealed record PaymentSessionCreated(Guid OrderId, string Url) : IOrderMessage;

public sealed record PaymentCompleted(Guid OrderId, string PaymentIntentId) : IOrderMessage;

// The Stripe session expired unpaid, or a delayed payment method (e.g. direct debit) failed.
public sealed record PaymentFailed(Guid OrderId, string Reason) : IOrderMessage;

// Saga → anyone: the order was paid. Published once, on the move to Paid, even if Stripe repeats its webhook.
public sealed record OrderPaid(Guid OrderId) : IOrderMessage;

// Product → Order: Order keeps its own copy of what checkout needs, so it never calls Product.Api.
// UnitPrice is what the customer pays: the discounted price when there is one. LargeItem raises the shipping fee.
// Unpublished products can't be bought.
public sealed record ProductUpdated(
    Guid ProductId,
    string Name,
    decimal UnitPrice,
    string FriendlyUrl,
    string ProductImage,
    bool LargeItem,
    bool Published
);

// Inventory → Product and Order: units a customer can buy now (on hand minus reserved). Sent whenever that changes, so
// the store can show it and Order can check a cart without calling Inventory. ChangedOn lets a copy ignore an older
// message that arrives late. The saga's ReserveStock is still the final check.
public sealed record StockChanged(Guid ProductId, int Available, DateTimeOffset ChangedOn);
