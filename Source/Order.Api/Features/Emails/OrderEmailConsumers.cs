using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Features.Manage;

using Shared.Contracts;

namespace Order.Api.Features.Emails;

// Each email is sent from the saved order, so it shows the current details. An order that is gone sends nothing.

public sealed class OrderSubmittedEmailConsumer(OrderDbContext db, OrderEmails emails) : IConsumer<OrderSubmitted>
{
    public Task Consume(ConsumeContext<OrderSubmitted> context) =>
        OrderEmailSending.SendAsync(db, context.Message.OrderId, emails.SendThankYouAsync, context.CancellationToken);
}

public sealed class OrderPaidEmailConsumer(OrderDbContext db, OrderEmails emails) : IConsumer<OrderPaid>
{
    public Task Consume(ConsumeContext<OrderPaid> context) =>
        OrderEmailSending.SendAsync(db, context.Message.OrderId, emails.SendPaymentReceivedAsync, context.CancellationToken);
}

public sealed class OrderShippedEmailConsumer(OrderDbContext db, OrderEmails emails) : IConsumer<OrderShipped>
{
    public Task Consume(ConsumeContext<OrderShipped> context) =>
        OrderEmailSending.SendAsync(db, context.Message.OrderId, emails.SendShippedAsync, context.CancellationToken);
}

internal static class OrderEmailSending
{
    public static async Task SendAsync(
        OrderDbContext db,
        Guid orderId,
        Func<Domain.Order, CancellationToken, Task> send,
        CancellationToken cancellationToken)
    {
        if (await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken) is { } order)
        {
            await send(order, cancellationToken);
        }
    }
}
