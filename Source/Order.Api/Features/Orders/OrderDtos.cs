using System.ComponentModel.DataAnnotations;

namespace Order.Api.Features.Orders;

public sealed record CheckoutRequest(
    [Required, EmailAddress, MaxLength(320)] string CustomerEmail,
    [Required, MinLength(1)] IReadOnlyList<CartItem> Items
);

public sealed record CartItem(Guid ProductId, [Range(1, 1000)] int Quantity);

public sealed record CheckoutResponse(Guid OrderId);

// Status is the saga state: Submitted, AwaitingPayment, Paid, Rejected or Cancelled.
// The UI polls this after checkout and sends the customer to PaymentUrl once it appears.
public sealed record OrderResponse(
    Guid OrderId,
    string Status,
    string? PaymentUrl,
    string? FailureReason,
    decimal Total,
    IReadOnlyList<OrderLineResponse> Lines
);

public sealed record OrderLineResponse(Guid ProductId, string Name, decimal UnitPrice, int Quantity);

public sealed class UnavailableProductsException() : Exception("Some products in your cart are no longer available. Please review your cart.");
