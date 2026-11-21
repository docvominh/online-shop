using MassTransit;

using Order.Api.Domain;

using Shared.Contracts;

namespace Order.Api.Features.Products;

// Keeps Order's copy of products in step with Product.Api. Orders already placed keep their own copy of each line.
public sealed class ProductUpdatedConsumer(OrderDbContext db) : IConsumer<ProductUpdated>
{
    public async Task Consume(ConsumeContext<ProductUpdated> context)
    {
        var m = context.Message;
        var product = await db.Products.FindAsync([m.ProductId], context.CancellationToken);

        if (product is null)
        {
            db.Products.Add(new Product(m.ProductId, m.Name, m.UnitPrice, m.FriendlyUrl, m.ProductImage, m.LargeItem, m.Published));
        }
        else
        {
            product.Update(m.Name, m.UnitPrice, m.FriendlyUrl, m.ProductImage, m.LargeItem, m.Published);
        }

        await db.SaveChangesAsync(context.CancellationToken);
    }
}
