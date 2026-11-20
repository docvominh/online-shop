using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Products;

using Shared.Contracts;

using Shouldly;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class ProductUpdatedConsumerTests
{
    [TestMethod]
    public async Task Consume_ShouldAddProduct_SeenForTheFirstTime()
    {
        // Arrange
        var db = TestDb.Create();
        var productId = Guid.NewGuid();

        // Act
        await ConsumeAsync(db, new ProductUpdated(productId, "Cable", 25m));

        // Assert
        var product = await db.Products.FindAsync(productId);
        product.ShouldNotBeNull();
        product.Name.ShouldBe("Cable");
        product.UnitPrice.ShouldBe(25m);
    }

    [TestMethod]
    public async Task Consume_ShouldUpdateNameAndPrice_OfKnownProduct()
    {
        // Arrange
        var db = TestDb.Create();
        var productId = Guid.NewGuid();
        db.Products.Add(new Product(productId, "Cable", 25m));
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(db, new ProductUpdated(productId, "Cable 10m", 30m));

        // Assert
        var product = db.Products.Single();
        product.Name.ShouldBe("Cable 10m");
        product.UnitPrice.ShouldBe(30m);
    }

    private static async Task ConsumeAsync(OrderDbContext db, ProductUpdated message)
    {
        await using var provider = new ServiceCollection()
            .AddSingleton(db)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<ProductUpdatedConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message);

        (await harness.GetConsumerHarness<ProductUpdatedConsumer>().Consumed.Any<ProductUpdated>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<ProductUpdated>>()).ShouldBeFalse();
        await harness.Stop();
    }
}
