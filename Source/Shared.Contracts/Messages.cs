namespace Shared.Contracts;

// Messages of the checkout saga. Every one carries the OrderId, which is also the saga's correlation id.
// See docs/Architect.md for the flow.

public sealed record StockLine(Guid ProductId, int Quantity);

// Order.Api → saga: the customer checked out.
public sealed record OrderSubmitted(Guid OrderId, string CustomerEmail, decimal Total, IReadOnlyList<StockLine> Lines);

// Saga → Inventory.
public sealed record ReserveStock(Guid OrderId, IReadOnlyList<StockLine> Lines);

public sealed record ConfirmStock(Guid OrderId);

public sealed record ReleaseStock(Guid OrderId);

// Inventory → saga.
public sealed record StockReserved(Guid OrderId);

public sealed record StockReservationFailed(Guid OrderId, string Reason);

// Saga → Payment.
public sealed record CreatePaymentSession(Guid OrderId, string CustomerEmail, decimal Amount);

// Payment → saga.
public sealed record PaymentSessionCreated(Guid OrderId, string Url);

public sealed record PaymentCompleted(Guid OrderId, string PaymentIntentId);

// The Stripe session expired unpaid, or a delayed payment method (e.g. direct debit) failed.
public sealed record PaymentFailed(Guid OrderId, string Reason);

// Saga → anyone: the order was paid. Published once, on the move to Paid, even if Stripe repeats its webhook.
public sealed record OrderPaid(Guid OrderId);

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
