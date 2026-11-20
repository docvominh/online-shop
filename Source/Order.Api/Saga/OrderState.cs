using MassTransit;

namespace Order.Api.Saga;

// One row per order, owned by OrderStateMachine. MassTransit sets these properties itself, so unlike domain entities
// they have public setters; only the state machine changes them.
public class OrderState : SagaStateMachineInstance
{
    // The OrderId.
    public Guid CorrelationId { get; set; }

    public string CurrentState { get; set; } = null!;

    public string CustomerEmail { get; set; } = null!;

    public decimal Total { get; set; }

    // Stripe Checkout page, while the order is waiting for payment.
    public string? PaymentUrl { get; set; }

    public string? FailureReason { get; set; }
}
