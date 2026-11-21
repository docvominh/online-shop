using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Domain;

using Shared.Contracts;

namespace Order.Api.Features.Orders;

public interface IOrderService
{
    // Prices the cart; unknown and unpublished products are left out.
    public Task<CartQuote> QuoteAsync(IReadOnlyList<CartItem> items, CancellationToken cancellationToken);

    // Saves the order and starts the checkout saga. Throws UnavailableProductsException for unknown or unpublished products.
    public Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken);

    // Null when there is no such order.
    public Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken);
}

public sealed class OrderService(OrderDbContext db, IPublishEndpoint publishEndpoint) : IOrderService
{
    public async Task<CartQuote> QuoteAsync(IReadOnlyList<CartItem> items, CancellationToken cancellationToken)
    {
        var lines = await PriceAsync(items, cancellationToken);
        var totals = OrderTotals.Calculate(lines.Select(line => line.Priced).ToList());

        return new CartQuote(lines.Select(CartLine.From).ToList(), totals.Subtotal, totals.GstTax, totals.ShippingFee, totals.Total);
    }

    public async Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken)
    {
        var lines = await PriceAsync(request.Items, cancellationToken);

        if (lines.Count != request.Items.Select(item => item.ProductId).Distinct().Count())
        {
            throw new UnavailableProductsException();
        }

        var order = new Domain.Order(Guid.NewGuid(), request.Customer.ToDomain(), lines);

        db.Orders.Add(order);

        // Goes to the outbox and is saved with the order below, so the saga starts if and only if the order exists.
        await publishEndpoint.Publish(
            new OrderSubmitted(order.Id, order.CustomerEmail, order.Total, order.Lines.Select(l => new StockLine(l.ProductId, l.Quantity)).ToList()),
            cancellationToken
        );

        await db.SaveChangesAsync(cancellationToken);

        return order.Id;
    }

    public async Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        // The saga row appears a moment after checkout, once the broker delivers OrderSubmitted.
        var state = await db.OrderStates.AsNoTracking().FirstOrDefaultAsync(s => s.CorrelationId == orderId, cancellationToken);
        var customer = order.Customer;

        return new OrderResponse(
            order.Id,
            state?.CurrentState ?? "Submitted",
            state?.PaymentUrl,
            state?.FailureReason,
            order.CreatedOn,
            new OrderCustomer(customer.FullName, customer.FullPhone, customer.Email, customer.Formatted),
            order.Lines.Select(CartLine.From).ToList(),
            order.Subtotal,
            order.GstTax,
            order.ShippingFee,
            order.Total
        );
    }

    // One line per published product at its current price, in cart order; a product added twice becomes one line.
    private async Task<List<OrderLine>> PriceAsync(IReadOnlyList<CartItem> items, CancellationToken cancellationToken)
    {
        var ids = items.Select(item => item.ProductId).Distinct().ToList();

        var products = await db.Products
            .Where(product => ids.Contains(product.Id) && product.Published)
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        return ids
            .Where(products.ContainsKey)
            .Select(id => new OrderLine(products[id], items.Where(item => item.ProductId == id).Sum(item => item.Quantity)))
            .ToList();
    }
}
