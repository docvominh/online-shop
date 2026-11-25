using MassTransit;

using Shared.Contracts;

namespace Order.Api.Features.Manage;

// The customer paid while the shop was deleting the order, so the cancel came too late (see OrderStateMachine): put
// the paid order back on the admin list rather than hide money received. OrderPaid is published once, on the move to
// Paid, so an order deleted after it was paid stays hidden.
public sealed class PaidOrderRestoreConsumer(OrderDbContext db) : IConsumer<OrderPaid>
{
    public async Task Consume(ConsumeContext<OrderPaid> context)
    {
        if (await db.Orders.FindAsync([context.Message.OrderId], context.CancellationToken) is { Deleted: true } order)
        {
            order.Restore();
            await db.SaveChangesAsync(context.CancellationToken);
        }
    }
}
