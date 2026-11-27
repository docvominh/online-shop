using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Domain;

using Shared.Contracts;
using Shared.Observability;

namespace Order.Api.Features.Orders;

public interface IOrderService
{
    // Prices the cart; unknown and unpublished products are left out. Each line says how many units are available.
    public Task<CartQuote> QuoteAsync(IReadOnlyList<CartItem> items, CancellationToken cancellationToken);

    // Saves the order and starts the checkout saga. Throws UnavailableProductsException for unknown or unpublished products,
    // and OutOfStockException when a line wants more than is available (Order's copy of Inventory's stock; the saga's
    // reservation is still the final check).
    public Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken);

    // The customer chose to pay by card: the saga has Payment open a Stripe session, whose URL then appears on the order
    // (GetAsync). Only for an order awaiting payment; anything else (paid, shipped, cancelled) is refused, not logged.
    public Task<PayByCardResult> PayByCardAsync(Guid orderId, CancellationToken cancellationToken);

    // Null when there is no such order.
    public Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken);
}

public enum PayByCardResult
{
    Requested,
    NotFound,

    // Still reserving stock, or already paid, shipped or cancelled.
    NotAwaitingPayment
}

public sealed class OrderService(OrderDbContext db, IPublishEndpoint publishEndpoint, ILogger<OrderService> logger) : IOrderService
{
    public async Task<CartQuote> QuoteAsync(IReadOnlyList<CartItem> items, CancellationToken cancellationToken)
    {
        var lines = await PriceAsync(items, cancellationToken);
        var available = await AvailableAsync(lines, cancellationToken);
        var totals = OrderTotals.Calculate(lines.Select(line => line.Priced).ToList());

        return new CartQuote(
            lines.Select(line => CartLine.From(line) with { Available = available[line.ProductId] }).ToList(),
            totals.Subtotal,
            totals.GstTax,
            totals.ShippingFee,
            totals.Total
        );
    }

    public async Task<Guid> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken)
    {
        var lines = await PriceAsync(request.Items, cancellationToken);

        if (lines.Count != request.Items.Select(item => item.ProductId).Distinct().Count())
        {
            throw new UnavailableProductsException();
        }

        var available = await AvailableAsync(lines, cancellationToken);
        var outOfStock = lines.Where(line => line.Quantity > available[line.ProductId]).Select(line => line.Name).ToList();

        if (outOfStock.Count > 0)
        {
            throw new OutOfStockException(outOfStock);
        }

        var order = new Domain.Order(Guid.NewGuid(), request.Customer.ToDomain(), lines);
        using var scope = logger.BeginCorrelationScope(order.Id);

        db.Orders.Add(order);

        // Goes to the outbox and is saved with the order below, so the saga starts if and only if the order exists.
        await publishEndpoint.Publish(
            new OrderSubmitted(order.Id, order.Customer.Email, order.Total, order.Lines.Select(l => new StockLine(l.ProductId, l.Quantity)).ToList()),
            cancellationToken
        );

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Order {OrderNumber} placed: {Lines} line(s), total {Total}", order.OrderNumber, order.Lines.Count, order.Total);

        return order.Id;
    }

    public async Task<PayByCardResult> PayByCardAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (!await db.Orders.AnyAsync(o => o.Id == orderId, cancellationToken))
        {
            return PayByCardResult.NotFound;
        }

        var state = await db.OrderStates.AsNoTracking().Where(s => s.CorrelationId == orderId).Select(s => s.CurrentState).FirstOrDefaultAsync(cancellationToken);

        if (state != "AwaitingPayment")
        {
            return PayByCardResult.NotAwaitingPayment;
        }

        // Through the outbox, so a click is never lost between the request and the broker.
        await publishEndpoint.Publish(new PayByCard(orderId), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer chose to pay by card");

        return PayByCardResult.Requested;
    }

    public async Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        var state = await db.OrderStates.AsNoTracking().FirstOrDefaultAsync(s => s.CorrelationId == orderId, cancellationToken);
        var customer = order.Customer;

        return new OrderResponse(
            order.Id,
            order.OrderNumber,
            OrderStatus.Of(order, state),
            order.TrackingNumber,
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

    // Units available per line's product; 0 for a product Inventory has no stock for.
    private async Task<Dictionary<Guid, int>> AvailableAsync(List<OrderLine> lines, CancellationToken cancellationToken)
    {
        var ids = lines.Select(line => line.ProductId).ToList();
        var stocks = await db.Stocks.Where(stock => ids.Contains(stock.ProductId)).ToDictionaryAsync(stock => stock.ProductId, stock => stock.Available, cancellationToken);

        return ids.ToDictionary(id => id, id => stocks.GetValueOrDefault(id));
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
