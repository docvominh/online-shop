using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Order.Api;
using Order.Api.Features.Products;

using Shared.Contracts;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class ProductUpdatedConsumerTests
{
    [TestMethod]
    public async Task Consume_ShouldAddProduct_SeenForTheFirstTime()
    {
        // Arrange
        var db = NewDb();
        var productId = Guid.NewGuid();

        // Act
        await ConsumeAsync(db, new ProductUpdated(productId, "Cable", 25m, "cable", "https://img/cable.png", true, true));

        // Assert
        var product = await db.Products.FindAsync(productId);
        product.ShouldNotBeNull();
        product.Name.ShouldBe("Cable");
        product.UnitPrice.ShouldBe(25m);
        product.FriendlyUrl.ShouldBe("cable");
        product.ProductImage.ShouldBe("https://img/cable.png");
        product.LargeItem.ShouldBeTrue();
        product.Published.ShouldBeTrue();
    }

    [TestMethod]
    public async Task Consume_ShouldUpdateKnownProduct_IncludingUnpublishing()
    {
        // Arrange
        var db = NewDb();
        var productId = Guid.NewGuid();
        db.Products.Add(NewProduct(productId));
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(db, new ProductUpdated(productId, "Cable 10m", 30m, "cable-10m", "https://img/new.png", false, false));

        // Assert
        var product = db.Products.Single();
        product.Name.ShouldBe("Cable 10m");
        product.UnitPrice.ShouldBe(30m);
        product.FriendlyUrl.ShouldBe("cable-10m");
        product.Published.ShouldBeFalse();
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
