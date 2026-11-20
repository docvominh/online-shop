using MassTransit;

using Order.Api.Domain;

using Shared.Contracts;

namespace Order.Api.Features.Products;

// Keeps Order's copy of product names and prices in step with Product.Api. Orders already placed keep their own prices.
public sealed class ProductUpdatedConsumer(OrderDbContext db) : IConsumer<ProductUpdated>
{
    public async Task Consume(ConsumeContext<ProductUpdated> context)
    {
        var message = context.Message;
        var product = await db.Products.FindAsync([message.ProductId], context.CancellationToken);

        if (product is null)
        {
            db.Products.Add(new Product(message.ProductId, message.Name, message.UnitPrice));
        }
        else
        {
            product.Update(message.Name, message.UnitPrice);
        }

        await db.SaveChangesAsync(context.CancellationToken);
    }
}
