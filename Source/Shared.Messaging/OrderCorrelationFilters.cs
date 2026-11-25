using MassTransit;

using Microsoft.Extensions.Logging;

using Shared.Contracts;
using Shared.Observability;

namespace Shared.Messaging;

// Consuming a message about an order: every log line written while it is handled, in this service, carries the order's
// CorrelationId (see Shared.Observability.CorrelationLogging). A fault of one (e.g. Fault<CreatePaymentSession>) is found by the
// CorrelationId header that OrderCorrelationPublishFilter put on the original.
public sealed class OrderCorrelationConsumeFilter<T>(ILogger<OrderCorrelationConsumeFilter<T>> logger) : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var orderId = (context.Message as IOrderMessage)?.OrderId ?? context.CorrelationId;

        if (orderId is not { } id)
        {
            await next.Send(context);

            return;
        }

        using (logger.BeginCorrelationScope(id))
        {
            await next.Send(context);
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("orderCorrelation");
}

// Publishing or sending a message about an order: MassTransit's CorrelationId header is the order's id, so the message
// can be told apart in the broker, in MassTransit's own logs, and in faults.
public sealed class OrderCorrelationPublishFilter<T> : IFilter<PublishContext<T>>, IFilter<SendContext<T>>
    where T : class
{
    public Task Send(PublishContext<T> context, IPipe<PublishContext<T>> next) => Correlate(context, next.Send);

    public Task Send(SendContext<T> context, IPipe<SendContext<T>> next) => Correlate(context, next.Send);

    public void Probe(ProbeContext context) => context.CreateFilterScope("orderCorrelation");

    private static Task Correlate<TContext>(TContext context, Func<TContext, Task> next)
        where TContext : SendContext<T>
    {
        if (context.Message is IOrderMessage message)
        {
            context.CorrelationId ??= message.OrderId;
        }

        return next(context);
    }
}
