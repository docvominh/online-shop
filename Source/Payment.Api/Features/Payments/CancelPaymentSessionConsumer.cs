using MassTransit;

using Shared.Contracts;

namespace Payment.Api.Features.Payments;

// The saga's request when the shop deletes an unpaid order. Retried while the session is still being opened.
public sealed class CancelPaymentSessionConsumer(IPaymentService paymentService) : IConsumer<CancelPaymentSession>
{
    public Task Consume(ConsumeContext<CancelPaymentSession> context) =>
        paymentService.CancelSessionAsync(context.Message.OrderId, context.CancellationToken);
}
