using MassTransit;

using Order.Api.Domain;

using Shared.Contracts;

namespace Order.Api.Features.Products;

// Keeps Order's copy of each product's available units, so checkout can check the cart without calling Inventory.
// Named for this service on purpose: MassTransit names the queue after the consumer class, and Product.Api also consumes
// StockChanged. With the same class name both services would share one queue and each get only some of the messages.
public sealed class OrderStockChangedConsumer(OrderDbContext db) : IConsumer<StockChanged>
{
    public async Task Consume(ConsumeContext<StockChanged> context)
    {
        var m = context.Message;
        var stock = await db.Stocks.FindAsync([m.ProductId], context.CancellationToken);

        if (stock is null)
        {
            db.Stocks.Add(new ProductStock(m.ProductId, m.Available, m.ChangedOn));
        }
        else
        {
            stock.Update(m.Available, m.ChangedOn);
        }

        await db.SaveChangesAsync(context.CancellationToken);
    }
}
