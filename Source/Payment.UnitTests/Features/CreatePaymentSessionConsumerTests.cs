using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using Payment.Api.Features.Payments;

using Shared.Contracts;

using Shouldly;

namespace Payment.UnitTests.Features;

[TestClass]
public sealed class CreatePaymentSessionConsumerTests
{
    private readonly CreatePaymentSession request = new (Guid.NewGuid(), "a@shop.test", 50m);
    private readonly Mock<IPaymentService> paymentService = new ();

    [TestMethod]
    public async Task Consume_ShouldPublishSessionUrl()
    {
        // Arrange
        paymentService.Setup(s => s.CreateSessionAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync("https://checkout.stripe.test/cs_1");

        // Act
        var harness = await ConsumeAsync();

        // Assert
        (await harness.Published.Any<PaymentSessionCreated>(m =>
            m.Context.Message == new PaymentSessionCreated(request.OrderId, "https://checkout.stripe.test/cs_1"))).ShouldBeTrue();
    }

    [TestMethod]
    public async Task Consume_ShouldFault_WhenStripeFails()
    {
        // Arrange
        paymentService.Setup(s => s.CreateSessionAsync(request, It.IsAny<CancellationToken>())).ThrowsAsync(new Stripe.StripeException("down"));

        // Act
        var harness = await ConsumeAsync();

        // Assert
        (await harness.Published.Any<Fault<CreatePaymentSession>>()).ShouldBeTrue();
        (await harness.Published.Any<PaymentSessionCreated>()).ShouldBeFalse();
    }

    private async Task<ITestHarness> ConsumeAsync()
    {
        var provider = new ServiceCollection()
            .AddSingleton(paymentService.Object)
            .AddMassTransitTestHarness(bus =>
                {
                    bus.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromMilliseconds(500));
                    bus.AddConsumer<CreatePaymentSessionConsumer>();
                }
            )
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        await harness.Bus.Publish(request);
        (await harness.GetConsumerHarness<CreatePaymentSessionConsumer>().Consumed.Any<CreatePaymentSession>()).ShouldBeTrue();

        return harness;
    }
}
