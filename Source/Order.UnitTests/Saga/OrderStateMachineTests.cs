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
    public async Task StockReserved_ShouldAwaitPayment_WithoutOpeningACardSession()
    {
        // Arrange
        await SubmitAsync();

        // Act
        await harness.Bus.Publish(new StockReserved(orderId));

        // Assert
        await InStateAsync(machine => machine.AwaitingPayment);
        (await PublishedAsync<CreatePaymentSession>()).ShouldBeEmpty();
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
    public async Task PayByCard_ShouldRequestASessionForTheOrderTotal_AndClearAnOldOne()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/old"));
        (await saga.Consumed.Any<PaymentSessionCreated>()).ShouldBeTrue();

        // Act
        await harness.Bus.Publish(new PayByCard(orderId));

        // Assert
        (await saga.Consumed.Any<PayByCard>()).ShouldBeTrue();
        (await PublishedAsync<CreatePaymentSession>()).Single().ShouldBe(new CreatePaymentSession(orderId, "a@shop.test", 50m));
        (await InStateAsync(machine => machine.AwaitingPayment)).PaymentUrl.ShouldBeNull();
    }

    [TestMethod]
    public async Task PaymentSessionCreated_ShouldKeepPaymentUrl()
    {
        // Arrange
        await PayByCardAsync();

        // Act
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/cs_1"));

        // Assert
        await saga.Consumed.Any<PaymentSessionCreated>();
        (await InStateAsync(machine => machine.AwaitingPayment)).PaymentUrl.ShouldBe("https://checkout.stripe.test/cs_1");
    }

    [TestMethod]
    public async Task PaymentCompleted_ShouldMarkPaid_AndKeepTheStockReservedUntilShipped()
    {
        // Arrange
        await PayByCardAsync();
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/cs_1"));

        // Act
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));

        // Assert
        (await InStateAsync(machine => machine.Paid)).PaymentUrl.ShouldBeNull();
        (await PublishedAsync<ConfirmStock>()).ShouldBeEmpty();
        (await PublishedAsync<OrderPaid>()).Single().ShouldBe(new OrderPaid(orderId));
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentCompleted_Twice_ShouldAnnouncePaymentOnce()
    {
        // Arrange
        await PayByCardAsync();
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));
        await InStateAsync(machine => machine.Paid);

        // Act
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));

        // Assert
        (await saga.Consumed.SelectAsync<PaymentCompleted>().Count()).ShouldBe(2);
        (await PublishedAsync<ConfirmStock>()).ShouldBeEmpty();
        (await PublishedAsync<OrderPaid>()).Count.ShouldBe(1);
        (await harness.Published.Any<Fault<PaymentCompleted>>()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task PaymentFailed_ShouldKeepTheOrderAndItsStock_SoTheCustomerCanTryAgain()
    {
        // Arrange
        await PayByCardAsync();
        await harness.Bus.Publish(new PaymentSessionCreated(orderId, "https://checkout.stripe.test/cs_1"));
        (await saga.Consumed.Any<PaymentSessionCreated>()).ShouldBeTrue();

        // Act
        await harness.Bus.Publish(new PaymentFailed(orderId, "checkout.session.expired"));

        // Assert
        (await saga.Consumed.Any<PaymentFailed>()).ShouldBeTrue();
        var order = await InStateAsync(machine => machine.AwaitingPayment);
        order.PaymentUrl.ShouldBeNull();
        order.FailureReason.ShouldBeNull();
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentSessionFault_ShouldKeepTheOrder_AndSayCardPaymentCouldNotStart()
    {
        // Arrange
        await PayByCardAsync();

        // Act
        await PublishSessionFaultAsync();

        // Assert
        (await saga.Consumed.Any<Fault<CreatePaymentSession>>()).ShouldBeTrue();
        (await InStateAsync(machine => machine.AwaitingPayment)).FailureReason.ShouldBe(OrderStateMachine.PaymentNotStarted);
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PayByCard_AfterAFault_ShouldClearTheReason_AndTryAgain()
    {
        // Arrange
        await PayByCardAsync();
        await PublishSessionFaultAsync();
        (await saga.Consumed.Any<Fault<CreatePaymentSession>>()).ShouldBeTrue();

        // Act
        await harness.Bus.Publish(new PayByCard(orderId));

        // Assert
        (await saga.Consumed.SelectAsync<PayByCard>().Count()).ShouldBe(2);
        (await PublishedAsync<CreatePaymentSession>()).Count.ShouldBe(2);
        (await InStateAsync(machine => machine.AwaitingPayment)).FailureReason.ShouldBeNull();
    }

    [TestMethod]
    public async Task MarkOrderPaid_ShouldMarkPaid_KeepTheStockReserved_AndCloseAnyCardSession()
    {
        // Arrange
        await AwaitPaymentAsync();

        // Act
        await harness.Bus.Publish(new MarkOrderPaid(orderId));

        // Assert
        await InStateAsync(machine => machine.Paid);
        (await PublishedAsync<ConfirmStock>()).ShouldBeEmpty();
        (await PublishedAsync<OrderPaid>()).Single().ShouldBe(new OrderPaid(orderId));
        (await PublishedAsync<CancelPaymentSession>()).Single().ShouldBe(new CancelPaymentSession(orderId));
    }

    [TestMethod]
    public async Task PaymentFailed_AfterMarkedPaid_ShouldBeIgnored()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new MarkOrderPaid(orderId));
        await InStateAsync(machine => machine.Paid);

        // Act
        await harness.Bus.Publish(new PaymentFailed(orderId, "cancelled"));

        // Assert
        (await saga.Consumed.Any<PaymentFailed>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<PaymentFailed>>()).ShouldBeFalse();
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
        await InStateAsync(machine => machine.Paid);
    }

    [TestMethod]
    public async Task MarkOrderPaid_ShouldBeIgnored_BeforeStockIsReserved()
    {
        // Arrange
        await SubmitAsync();

        // Act
        await harness.Bus.Publish(new MarkOrderPaid(orderId));

        // Assert
        (await saga.Consumed.Any<MarkOrderPaid>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<MarkOrderPaid>>()).ShouldBeFalse();
        (await PublishedAsync<OrderPaid>()).ShouldBeEmpty();
        await InStateAsync(machine => machine.Submitted);
    }

    [TestMethod]
    public async Task CancelOrder_WhileReservingStock_ShouldReleaseStock_AndCancel()
    {
        // Arrange
        await SubmitAsync();

        // Act
        await harness.Bus.Publish(new CancelOrder(orderId));

        // Assert
        (await InStateAsync(machine => machine.Cancelled)).FailureReason.ShouldBe(OrderStateMachine.CancelledByShop);
        (await PublishedAsync<ReleaseStock>()).Single().ShouldBe(new ReleaseStock(orderId));
        (await PublishedAsync<CreatePaymentSession>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task StockReserved_AfterCancel_ShouldReleaseTheReservationAgain()
    {
        // Arrange
        await SubmitAsync();
        await harness.Bus.Publish(new CancelOrder(orderId));
        await InStateAsync(machine => machine.Cancelled);

        // Act
        await harness.Bus.Publish(new StockReserved(orderId));

        // Assert
        (await saga.Consumed.Any<StockReserved>()).ShouldBeTrue();
        (await PublishedAsync<ReleaseStock>()).Count.ShouldBe(2);
        await InStateAsync(machine => machine.Cancelled);
    }

    [TestMethod]
    public async Task CancelOrder_WhileAwaitingPayment_ShouldCloseTheCardSession_AndWait()
    {
        // Arrange
        await AwaitPaymentAsync();

        // Act
        await harness.Bus.Publish(new CancelOrder(orderId));

        // Assert
        await InStateAsync(machine => machine.Cancelling);
        (await PublishedAsync<CancelPaymentSession>()).Single().ShouldBe(new CancelPaymentSession(orderId));
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task PaymentFailed_WhileCancelling_ShouldReleaseStock_AndCancel()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new CancelOrder(orderId));
        await InStateAsync(machine => machine.Cancelling);

        // Act
        await harness.Bus.Publish(new PaymentFailed(orderId, "cancelled"));

        // Assert
        (await InStateAsync(machine => machine.Cancelled)).FailureReason.ShouldBe(OrderStateMachine.CancelledByShop);
        (await PublishedAsync<ReleaseStock>()).Single().ShouldBe(new ReleaseStock(orderId));
    }

    [TestMethod]
    public async Task PaymentCompleted_WhileCancelling_ShouldStillMarkPaid()
    {
        // Arrange
        await PayByCardAsync();
        await harness.Bus.Publish(new CancelOrder(orderId));
        await InStateAsync(machine => machine.Cancelling);

        // Act
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));

        // Assert
        (await InStateAsync(machine => machine.Paid)).FailureReason.ShouldBeNull();
        (await PublishedAsync<ConfirmStock>()).ShouldBeEmpty();
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
    }

    [TestMethod]
    public async Task CancelOrder_ShouldBeIgnored_OncePaid()
    {
        // Arrange
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new PaymentCompleted(orderId, "pi_1"));
        await InStateAsync(machine => machine.Paid);

        // Act
        await harness.Bus.Publish(new CancelOrder(orderId));

        // Assert
        (await saga.Consumed.Any<CancelOrder>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<CancelOrder>>()).ShouldBeFalse();
        (await PublishedAsync<CancelPaymentSession>()).ShouldBeEmpty();
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
        await InStateAsync(machine => machine.Paid);
    }

    [TestMethod]
    public async Task CancelOrder_ShouldBeIgnored_WhenRejected()
    {
        // Arrange
        await SubmitAsync();
        await harness.Bus.Publish(new StockReservationFailed(orderId, "Out of stock"));
        await InStateAsync(machine => machine.Rejected);

        // Act
        await harness.Bus.Publish(new CancelOrder(orderId));

        // Assert
        (await saga.Consumed.Any<CancelOrder>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<CancelOrder>>()).ShouldBeFalse();
        (await PublishedAsync<ReleaseStock>()).ShouldBeEmpty();
        (await InStateAsync(machine => machine.Rejected)).FailureReason.ShouldBe("Out of stock");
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

    private async Task PayByCardAsync()
    {
        await AwaitPaymentAsync();
        await harness.Bus.Publish(new PayByCard(orderId));
        (await saga.Consumed.Any<PayByCard>()).ShouldBeTrue();
    }

    private Task PublishSessionFaultAsync() =>
        harness.Bus.Publish<Fault<CreatePaymentSession>>(new
            {
                Message = new CreatePaymentSession(orderId, "a@shop.test", 50m),
                FaultId = Guid.NewGuid(),
                Timestamp = DateTime.UtcNow,
                Exceptions = Array.Empty<ExceptionInfo>()
            }
        );

    private async Task<OrderState> InStateAsync(Func<OrderStateMachine, State> state)
    {
        var id = await saga.Exists(orderId, state);
        id.ShouldNotBeNull($"Order did not reach state {state(saga.StateMachine).Name}");

        return saga.Sagas.Contains(id.Value);
    }

    private async Task<List<T>> PublishedAsync<T>() where T : class =>
        await harness.Published.SelectAsync<T>().Select(message => message.Context.Message).ToListAsync();
}
