using System.ComponentModel.DataAnnotations;

using Order.Api.Features.Orders;

using Shared.Contracts;

namespace Order.Api.Features.Manage;

public sealed record OrderItemSummary(string Name, int Quantity);

// One row of the admin order list. Status as in OrderStatus.
public sealed record ManagedOrderSummary(
    int OrderNumber,
    Guid OrderId,
    DateTime CreatedOn,
    string Status,
    string CustomerName,
    string Email,
    string ShippingAddress,
    IReadOnlyList<OrderItemSummary> Items,
    decimal Total
);

// The admin order page. OrderId opens the customer's page in the Store.
public sealed record ManagedOrder(
    int OrderNumber,
    Guid OrderId,
    DateTime CreatedOn,
    string Status,
    string? FailureReason,
    string? TrackingNumber,
    DateTime? ShippedOn,
    DateTime? CompletedOn,
    ShippingAddressRequest Customer,
    IReadOnlyList<CartLine> Items,
    decimal Subtotal,
    decimal GstTax,
    decimal ShippingFee,
    decimal Total
);

public sealed record ShipOrderRequest([Required(ErrorMessage = "Tracking number is required"), MaxLength(100)] string TrackingNumber);

// Published when a paid order first ships; OrderShippedEmailConsumer emails the customer.
public sealed record OrderShipped(Guid OrderId) : IOrderMessage;
