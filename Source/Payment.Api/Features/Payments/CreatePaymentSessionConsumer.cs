using MassTransit;

using Shared.Contracts;

namespace Payment.Api.Features.Payments;

// If Stripe keeps failing, MassTransit gives up after the retries and publishes Fault<CreatePaymentSession>;
// the saga then cancels the order and releases its stock.
public sealed class CreatePaymentSessionConsumer(IPaymentService paymentService) : IConsumer<CreatePaymentSession>
{
    public async Task Consume(ConsumeContext<CreatePaymentSession> context)
    {
        var url = await paymentService.CreateSessionAsync(context.Message, context.CancellationToken);

        await context.Publish(new PaymentSessionCreated(context.Message.OrderId, url));
    }
}
