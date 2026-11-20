using MassTransit;

using Shared.Contracts;

namespace Inventory.Api.Features.Stock;

// The saga's commands to Inventory. Each runs in one transaction with the reply it publishes (see Shared.Messaging).

public sealed class ReserveStockConsumer(IStockService stockService) : IConsumer<ReserveStock>
{
    public async Task Consume(ConsumeContext<ReserveStock> context)
    {
        var orderId = context.Message.OrderId;
        var failure = await stockService.ReserveAsync(orderId, context.Message.Lines, context.CancellationToken);

        if (failure is null)
        {
            await context.Publish(new StockReserved(orderId));
        }
        else
        {
            await context.Publish(new StockReservationFailed(orderId, failure));
        }
    }
}

public sealed class ConfirmStockConsumer(IStockService stockService) : IConsumer<ConfirmStock>
{
    public Task Consume(ConsumeContext<ConfirmStock> context) => stockService.ConfirmAsync(context.Message.OrderId, context.CancellationToken);
}

public sealed class ReleaseStockConsumer(IStockService stockService) : IConsumer<ReleaseStock>
{
    public Task Consume(ConsumeContext<ReleaseStock> context) => stockService.ReleaseAsync(context.Message.OrderId, context.CancellationToken);
}
