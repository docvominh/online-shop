using Order.Api.Saga;

namespace Order.Api.Features.Orders;

// What the customer and the admin see: the saga's state (Submitted, AwaitingPayment, Paid, Rejected, Cancelled), then
// Shipped and Done once the admin records them on a paid order.
public static class OrderStatus
{
    public const string Paid = nameof(Paid);

    public static string Of(Domain.Order order, OrderState? saga) => saga?.CurrentState switch
    {
        // The saga row appears a moment after checkout, once the broker delivers OrderSubmitted.
        null => "Submitted",
        // Lasts a moment while Payment closes the card session; the order may still turn out paid.
        "Cancelling" => "AwaitingPayment",
        Paid when order.CompletedOn is not null => "Done",
        Paid when order.ShippedOn is not null => "Shipped",
        var state => state
    };
}
