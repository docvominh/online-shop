using MassTransit;

using Shared.Contracts;

namespace Order.Api.Saga;

// The checkout saga:
//   Submitted        ReserveStock sent to Inventory
//   AwaitingPayment  stock reserved, and kept until the order is paid or the shop deletes it. The customer pays from the
//                    order page: by card (PayByCard opens a Stripe Checkout session; one that expires or fails leaves
//                    the order waiting, to try again) or by bank transfer, which the admin checks and marks paid
//                    (MarkOrderPaid).
//   Cancelling       the shop deleted the unpaid order (CancelOrder); Payment closes any card session first, as the
//                    customer may be paying at that moment, and answers PaymentFailed, or PaymentCompleted if they paid
//   Paid             OrderPaid published (payment email). The units stay reserved until the admin ships the order
//                    (ConfirmStock then, from the order manager), so on hand matches the shelf
//   Rejected         not enough stock; nothing to undo
//   Cancelled        deleted by the shop; the reservation is released
public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public const string PaymentNotStarted = "Card payment could not be started. Please try again or pay by bank transfer.";

    public const string CancelledByShop = "Cancelled by the shop.";

    public OrderStateMachine(ILogger<OrderStateMachine> logger)
    {
        InstanceState(order => order.CurrentState);
        ConnectStateObserver(new OrderStateLogger(logger));

        Event(() => OrderSubmitted, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => StockReserved, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => StockReservationFailed, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => PayByCard, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => MarkOrderPaid, e => e.CorrelateById(context => context.Message.OrderId));
        Event(() => CancelOrder, e => e.CorrelateById(context => context.Message.OrderId));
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
                .TransitionTo(AwaitingPayment),
            When(StockReservationFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .TransitionTo(Rejected),
            // The reservation may still be on its way: released now if it's there, and again if StockReserved follows.
            When(CancelOrder)
                .Then(context => Fail(context.Saga, CancelledByShop))
                .Publish(context => new ReleaseStock(context.Saga.CorrelationId))
                .TransitionTo(Cancelled)
        );

        During(
            AwaitingPayment,
            // Payment reuses a session that is still open, or opens a new one; the page waits for PaymentUrl.
            When(PayByCard)
                .Then(context =>
                    {
                        context.Saga.PaymentUrl = null;
                        context.Saga.FailureReason = null;
                    }
                )
                .Publish(context => new CreatePaymentSession(context.Saga.CorrelationId, context.Saga.CustomerEmail, context.Saga.Total)),
            When(PaymentSessionCreated)
                .Then(context => context.Saga.PaymentUrl = context.Message.Url),
            // The session expired unpaid, or a delayed payment failed: the customer can try again or pay by transfer.
            When(PaymentFailed)
                .Then(context => context.Saga.PaymentUrl = null),
            When(PaymentSessionFaulted)
                .Then(context => Fail(context.Saga, PaymentNotStarted)),
            When(PaymentCompleted)
                .Then(context => context.Saga.PaymentUrl = null)
                .Publish(context => new OrderPaid(context.Saga.CorrelationId))
                .TransitionTo(Paid),
            // The admin saw the bank transfer arrive. Any card session still open is closed, so it can't be paid too.
            When(MarkOrderPaid)
                .Then(context =>
                    {
                        context.Saga.PaymentUrl = null;
                        context.Saga.FailureReason = null;
                    }
                )
                .Publish(context => new CancelPaymentSession(context.Saga.CorrelationId))
                .Publish(context => new OrderPaid(context.Saga.CorrelationId))
                .TransitionTo(Paid),
            When(CancelOrder)
                .Then(context => context.Saga.PaymentUrl = null)
                .Publish(context => new CancelPaymentSession(context.Saga.CorrelationId))
                .TransitionTo(Cancelling)
        );

        During(
            Cancelling,
            When(PaymentFailed)
                .Then(context => Fail(context.Saga, CancelledByShop))
                .Publish(context => new ReleaseStock(context.Saga.CorrelationId))
                .TransitionTo(Cancelled),
            // The customer paid before the session could be closed: the order stands.
            When(PaymentCompleted)
                .Then(context => context.Saga.FailureReason = null)
                .Publish(context => new OrderPaid(context.Saga.CorrelationId))
                .TransitionTo(Paid),
            Ignore(PaymentSessionCreated),
            Ignore(PaymentSessionFaulted),
            Ignore(PayByCard),
            Ignore(MarkOrderPaid),
            Ignore(CancelOrder)
        );

        // Late or repeated messages (e.g. a webhook Stripe delivers twice, or the session closed after marking paid)
        // are acknowledged and change nothing. Anything else arriving in the wrong state goes to the error queue.
        DuringAny(Ignore(OrderSubmitted));
        During(Submitted, Ignore(PayByCard), Ignore(MarkOrderPaid));
        During(
            Paid,
            Ignore(PaymentCompleted),
            Ignore(PaymentFailed),
            Ignore(PaymentSessionCreated),
            Ignore(PaymentSessionFaulted),
            Ignore(PayByCard),
            Ignore(MarkOrderPaid),
            Ignore(CancelOrder)
        );
        During(Rejected, Ignore(CancelOrder), Ignore(PayByCard), Ignore(MarkOrderPaid));
        During(
            Cancelled,
            Ignore(PaymentFailed),
            Ignore(PaymentSessionCreated),
            Ignore(PaymentSessionFaulted),
            Ignore(CancelOrder),
            Ignore(PayByCard),
            Ignore(MarkOrderPaid),
            Ignore(StockReservationFailed),
            // Cancelled while the reservation was on its way: give the units back.
            When(StockReserved).Publish(context => new ReleaseStock(context.Saga.CorrelationId))
        );
    }

    public State Submitted { get; private set; } = null!;

    public State AwaitingPayment { get; private set; } = null!;

    public State Cancelling { get; private set; } = null!;

    public State Paid { get; private set; } = null!;

    public State Rejected { get; private set; } = null!;

    public State Cancelled { get; private set; } = null!;

    public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;

    public Event<StockReserved> StockReserved { get; private set; } = null!;

    public Event<StockReservationFailed> StockReservationFailed { get; private set; } = null!;

    public Event<PayByCard> PayByCard { get; private set; } = null!;

    public Event<MarkOrderPaid> MarkOrderPaid { get; private set; } = null!;

    public Event<CancelOrder> CancelOrder { get; private set; } = null!;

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
