using MassTransit;

using Shared.Contracts;

namespace Payment.Api.Features.Payments;

// The customer clicked Pay by card. If Stripe keeps failing, MassTransit gives up after the retries and publishes
// Fault<CreatePaymentSession>; the saga then tells the customer to try again or pay by bank transfer.
public sealed class CreatePaymentSessionConsumer(IPaymentService paymentService) : IConsumer<CreatePaymentSession>
{
    public async Task Consume(ConsumeContext<CreatePaymentSession> context)
    {
        // The message id identifies the click: a redelivery of it gets the same Stripe session.
        var url = await paymentService.CreateSessionAsync(context.Message, context.MessageId ?? Guid.NewGuid(), context.CancellationToken);

        // Null when the order turned out to be paid already; PaymentCompleted was published instead.
        if (url is not null)
        {
            await context.Publish(new PaymentSessionCreated(context.Message.OrderId, url));
        }
    }
}
