using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Order.Api.Saga;

using Shared.Contracts;

using Shouldly;

namespace Order.UnitTests.Saga;

[TestClass]
public sealed class OrderStateMachineTests
{
    private readonly Guid orderId = Guid.NewGuid();
    private readonly StockLine[] lines = [new (Guid.NewGuid(), 2)];
    private ServiceProvider provider = null!;
    private ITestHarness harness = null!;
    private ISagaStateMachineTestHarness<OrderStateMachine, OrderState> saga = null!;

    [TestInitialize]
    public async Task StartAsync()
    {
        provider = new ServiceCollection()
            .AddMassTransitTestHarness(bus =>
                {
                    bus.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromMilliseconds(500));
                    bus.AddSagaStateMachine<OrderStateMachine, OrderState>();
                }
            )
            .BuildServiceProvider(true);

        harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
    }

    [TestCleanup]
    public async Task StopAsync()
    {
        await harness.Stop();
        await provider.DisposeAsync();
    }

    [TestMethod]
    public async Task OrderSubmitted_ShouldReserveStock()
    {
        // Arrange
        var submitted = new OrderSubmitted(orderId, "a@shop.test", 50m, lines);

        // Act
        await harness.Bus.Publish(submitted);

        // Assert
        var order = await InStateAsync(machine => machine.Submitted);
        order.CustomerEmail.ShouldBe("a@shop.test");
        order.Total.ShouldBe(50m);
        var reserve = (await PublishedAsync<ReserveStock>()).Single();
        reserve.Lines.ShouldBe(lines);
    }

    [TestMethod]
    public async Task StockReserved_ShouldRequestPaymentSession_ForOrderTotal()
    {
        // Arrange
        await SubmitAsync();

        // Act
        await harness.Bus.Publish(new StockReserved(orderId));

        // Assert
        await InStateAsync(machine => machine.AwaitingPayment);
        (await PublishedAsync<CreatePaymentSession>()).Single().ShouldBe(new CreatePaymentSession(orderId, "a@shop.test", 50m));
    }

    [TestMethod]
    public async Task StockReservationFailed_ShouldRejectOrder_WithoutPayment()
    {
        // Arrange
        await SubmitAsync();

        // Act
        await harness.Bus.Publish(new StockReservationFailed(orderId, "Out of stock"));

        // Assert
        (await InStateAsync(machine => machine.Rejected)).FailureReason.ShouldBe("Out of stock");
        (await PublishedAsync<CreatePaymentSession>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentSessionCreated_ShouldKeepPaymentUrl()
    {
        // Arrange
        await AwaitPaymentAsync();

        // Act
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/cs_1"));

        // Assert
        await saga.Consumed.Any<PaymentSessionCreated>();
        (await InStateAsync(machine => machine.AwaitingPayment)).PaymentUrl.ShouldBe("https://checkout.stripe.test/cs_1");
    }

    [TestMethod]
    public async Task PaymentCompleted_ShouldConfirmStock_AndMarkPaid()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/cs_1"));

        // Act
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));

        // Assert
        (await InStateAsync(machine => machine.Paid)).PaymentUrl.ShouldBeNull();
        (await PublishedAsync<ConfirmStock>()).Single().ShouldBe(new ConfirmStock(orderId));
        (await PublishedAsync<OrderPaid>()).Single().ShouldBe(new OrderPaid(orderId));
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentCompleted_Twice_ShouldConfirmStockAndAnnouncePaymentOnce()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));
        await InStateAsync(machine => machine.Paid);

        // Act
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));

        // Assert
        (await saga.Consumed.SelectAsync<PaymentCompleted>().Count()).ShouldBe(2);
        (await PublishedAsync<ConfirmStock>()).Count.ShouldBe(1);
        (await PublishedAsync<OrderPaid>()).Count.ShouldBe(1);
        (await harness.Published.Any<Fault<PaymentCompleted>>()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task PaymentFailed_ShouldReleaseStock_AndCancel()
    {
        // Arrange
        await AwaitPaymentAsync();

        // Act
        await harness.Bus.Publish(new PaymentFailed(orderId, "checkout.session.expired"));

        // Assert
        (await InStateAsync(machine => machine.Cancelled)).FailureReason.ShouldBe(OrderStateMachine.PaymentNotCompleted);
        (await PublishedAsync<ReleaseStock>()).Single().ShouldBe(new ReleaseStock(orderId));
        (await PublishedAsync<ConfirmStock>()).ShouldBeEmpty();
        (await PublishedAsync<OrderPaid>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentSessionFault_ShouldReleaseStock_AndCancel()
    {
        // Arrange
        await AwaitPaymentAsync();

        // Act
        await harness.Bus.Publish<Fault<CreatePaymentSession>>(new
            {
                Message = new CreatePaymentSession(orderId, "a@shop.test", 50m),
                FaultId = Guid.NewGuid(),
                Timestamp = DateTime.UtcNow,
                Exceptions = Array.Empty<ExceptionInfo>()
            }
        );

        // Assert
        (await InStateAsync(machine => machine.Cancelled)).FailureReason.ShouldBe(OrderStateMachine.PaymentNotStarted);
        (await PublishedAsync<ReleaseStock>()).Single().ShouldBe(new ReleaseStock(orderId));
    }

    private async Task SubmitAsync()
    {
        await harness.Bus.Publish(new OrderSubmitted(orderId, "a@shop.test", 50m, lines));
        await InStateAsync(machine => machine.Submitted);
    }

    private async Task AwaitPaymentAsync()
    {
        await SubmitAsync();
        await harness.Bus.Publish(new StockReserved(orderId));
        await InStateAsync(machine => machine.AwaitingPayment);
    }

    private async Task<OrderState> InStateAsync(Func<OrderStateMachine, State> state)
    {
        var id = await saga.Exists(orderId, state);
        id.ShouldNotBeNull($"Order did not reach state {state(saga.StateMachine).Name}");

        return saga.Sagas.Contains(id.Value);
    }

    private async Task<List<T>> PublishedAsync<T>() where T : class =>
        await harness.Published.SelectAsync<T>().Select(message => message.Context.Message).ToListAsync();
}
