using MassTransit;

namespace Order.Api.Saga;

// One log line per state change of a purchase. It runs while the saga consumes a message about the order, so the line
// carries the order's CorrelationId (Shared.Messaging.OrderCorrelationConsumeFilter).
public sealed class OrderStateLogger(ILogger logger) : IStateObserver<OrderState>
{
    public Task StateChanged(BehaviorContext<OrderState> context, State currentState, State previousState)
    {
        // A new saga first enters Initial from nothing: not a step of the purchase.
        if (previousState is null)
        {
            return Task.CompletedTask;
        }

        logger.LogInformation(
            "Order {OrderId} is {State} (was {PreviousState}) after {Event}",
            context.Saga.CorrelationId,
            currentState.Name,
            previousState.Name,
            context.Event.Name
        );

        return Task.CompletedTask;
    }
}
