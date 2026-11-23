using MassTransit;

using Shared.Contracts;

namespace Order.Api.Saga;

// The checkout saga:
//   Submitted        ReserveStock sent to Inventory
//   AwaitingPayment  stock reserved; Payment opens a Stripe Checkout session (expires after 30 minutes)
//   Paid             reservation turned into a sale; OrderPaid published (payment email)
//   Rejected         not enough stock; nothing to undo
//   Cancelled        payment failed, expired or could not start; the reservation is released
public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public const string PaymentNotCompleted = "Payment was not completed.";

    public const string PaymentNotStarted = "Payment could not be started.";

    public OrderStateMachine()
    {
        InstanceState(order => order.CurrentState);

        Event(() => OrderSubmitted, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => StockReserved, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => StockReservationFailed, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentSessionCreated, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentCompleted, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentFailed, e => e.CorrelateById(context => context.Message.OrderId));
        // Published by MassTransit when Payment's consumer gives up, e.g. Stripe is down.
        Event(() => PaymentSessionFaulted, e => e.CorrelateById(context => context.Message.Message.OrderId));

        Initially(
            When(OrderSubmitted)
                .Then(context =>
                    {
                        context.Saga.CustomerEmail = context.Message.CustomerEmail;
                        context.Saga.Total = context.Message.Total;
                    }
                )
                .Publish(context => new ReserveStock(context.Message.OrderId, context.Message.Lines))
                .TransitionTo(Submitted)
        );

        During(
            Submitted,
            When(StockReserved)
                .Publish(context => new CreatePaymentSession(context.Saga.CorrelationId, context.Saga.CustomerEmail, context.Saga.Total))
                .TransitionTo(AwaitingPayment),
            When(StockReservationFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .TransitionTo(Rejected)
        );

        During(
            AwaitingPayment,
            When(PaymentSessionCreated)
                .Then(context => context.Saga.PaymentUrl = context.Message.Url),
            When(PaymentCompleted)
                .Then(context => context.Saga.PaymentUrl = null)
                .Publish(context => new ConfirmStock(context.Saga.CorrelationId))
                .Publish(context => new OrderPaid(context.Saga.CorrelationId))
                .TransitionTo(Paid),
            When(PaymentFailed)
                .Then(context => Fail(context.Saga, PaymentNotCompleted))
                .Publish(context => new ReleaseStock(context.Saga.CorrelationId))
                .TransitionTo(Cancelled),
            When(PaymentSessionFaulted)
                .Then(context => Fail(context.Saga, PaymentNotStarted))
                .Publish(context => new ReleaseStock(context.Saga.CorrelationId))
                .TransitionTo(Cancelled)
        );

        // Late or repeated messages (e.g. a webhook Stripe delivers twice) are acknowledged and change nothing.
        // Anything else arriving in the wrong state is unexpected and goes to the error queue to be looked at.
        DuringAny(Ignore(OrderSubmitted));
        During(Paid, Ignore(PaymentCompleted), Ignore(PaymentSessionCreated));
        During(Cancelled, Ignore(PaymentFailed), Ignore(PaymentSessionCreated), Ignore(PaymentSessionFaulted));
    }

    public State Submitted { get; private set; } = null!;

    public State AwaitingPayment { get; private set; } = null!;

    public State Paid { get; private set; } = null!;

    public State Rejected { get; private set; } = null!;

    public State Cancelled { get; private set; } = null!;

    public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;

    public Event<StockReserved> StockReserved { get; private set; } = null!;

    public Event<StockReservationFailed> StockReservationFailed { get; private set; } = null!;

    public Event<PaymentSessionCreated> PaymentSessionCreated { get; private set; } = null!;

    public Event<PaymentCompleted> PaymentCompleted { get; private set; } = null!;

    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;

    public Event<Fault<CreatePaymentSession>> PaymentSessionFaulted { get; private set; } = null!;

    private static void Fail(OrderState order, string reason)
    {
        order.PaymentUrl = null;
        order.FailureReason = reason;
    }
}
