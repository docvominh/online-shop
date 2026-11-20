using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Domain;

using Shared.Contracts;

namespace Order.Api.Features.Orders;

public interface IOrderService
{
    // Saves the order and starts the checkout saga. Throws UnavailableProductsException for unknown products.
    public Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken);

    // Null when there is no such order.
    public Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken);
}

public sealed class OrderService(OrderDbContext db, IPublishEndpoint publishEndpoint) : IOrderService
{
    public async Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken)
    {
        // A product added to the cart twice becomes one line.
        var quantities = request.Items
            .GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));

        var products = await db.Products.Where(product => quantities.Keys.Contains(product.Id)).ToListAsync(cancellationToken);

        if (products.Count != quantities.Count)
        {
            throw new UnavailableProductsException();
        }

        var order = new Domain.Order(
            Guid.NewGuid(),
            request.CustomerEmail.Trim(),
            products.Select(product => new OrderLine(product.Id, product.Name, product.UnitPrice, quantities[product.Id])).ToList()
        );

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

        // The saga row appears a moment after checkout, once RabbitMQ delivers OrderSubmitted.
        var state = await db.OrderStates.AsNoTracking().FirstOrDefaultAsync(s => s.CorrelationId == orderId, cancellationToken);

        return new OrderResponse(
            order.Id,
            state?.CurrentState ?? "Submitted",
            state?.PaymentUrl,
            state?.FailureReason,
            order.Total,
            order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.Name, l.UnitPrice, l.Quantity)).ToList()
        );
    }
}
