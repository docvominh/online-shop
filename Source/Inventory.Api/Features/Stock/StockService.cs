using Inventory.Api.Domain;

using MassTransit;

using Microsoft.EntityFrameworkCore;

using Shared.Contracts;

namespace Inventory.Api.Features.Stock;

public interface IStockService
{
    // Reserves every line or none. Returns why it couldn't, or null when the order's stock is reserved.
    public Task<string?> ReserveAsync(Guid orderId, IReadOnlyList<StockLine> lines, CancellationToken cancellationToken);

    // Turns the order's reservation into a sale. Does nothing if the order has no reservation.
    public Task ConfirmAsync(Guid orderId, CancellationToken cancellationToken);

    // Makes the order's reserved units available again. Does nothing if the order has no reservation.
    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);

    public Task<List<StockItem>> GetAllAsync(CancellationToken cancellationToken);

    public Task<StockItem?> GetAsync(Guid productId, CancellationToken cancellationToken);

    public Task<StockItem> SetOnHandAsync(Guid productId, int onHand, CancellationToken cancellationToken);
}

// Every change to a product's available units publishes StockChanged. The publish goes to the outbox and is saved with
// the change, from the admin's page (bus outbox) and from the saga's commands (consumer outbox) alike.
public sealed class StockService(
    InventoryDbContext db,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<StockService> logger
) : IStockService
{
    public async Task<string?> ReserveAsync(Guid orderId, IReadOnlyList<StockLine> lines, CancellationToken cancellationToken)
    {
        // Already reserved: a repeated request gets the same answer.
        if (await db.Reservations.AnyAsync(r => r.OrderId == orderId, cancellationToken))
        {
            return null;
        }

        var items = await FindItemsAsync(lines.Select(l => l.ProductId), cancellationToken);

        // Checked before reserving anything, so a failed order leaves no partial reservation behind.
        var shortLine = lines.FirstOrDefault(l => !items.TryGetValue(l.ProductId, out var item) || item.Available < l.Quantity);

        if (shortLine is not null)
        {
            logger.LogInformation("Stock not reserved: product {ProductId} has too few units for {Quantity}", shortLine.ProductId, shortLine.Quantity);

            return $"Not enough stock for product {shortLine.ProductId}.";
        }

        foreach (var line in lines)
        {
            items[line.ProductId].Reserve(line.Quantity);
            db.Reservations.Add(new Reservation(orderId, line.ProductId, line.Quantity));
        }

        await PublishAsync(items.Values, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Stock reserved: {Units} unit(s) of {Products} product(s)", lines.Sum(l => l.Quantity), lines.Count);

        return null;
    }

    // Reserved units leave on hand too, so what's available doesn't change: nothing to publish.
    public Task ConfirmAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (item, quantity) => item.Commit(quantity), false, "left the warehouse", cancellationToken);

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (item, quantity) => item.Release(quantity), true, "released", cancellationToken);

    public Task<List<StockItem>> GetAllAsync(CancellationToken cancellationToken) => db.StockItems.AsNoTracking().ToListAsync(cancellationToken);

    public Task<StockItem?> GetAsync(Guid productId, CancellationToken cancellationToken) =>
        db.StockItems.AsNoTracking().FirstOrDefaultAsync(i => i.ProductId == productId, cancellationToken);

    public async Task<StockItem> SetOnHandAsync(Guid productId, int onHand, CancellationToken cancellationToken)
    {
        var item = await db.StockItems.FindAsync([productId], cancellationToken);

        if (item is null)
        {
            item = new StockItem(productId, onHand);
            db.StockItems.Add(item);
        }
        else
        {
            item.SetOnHand(onHand);
        }

        await PublishAsync([item], cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return item;
    }

    private async Task SettleAsync(Guid orderId, Action<StockItem, int> apply, bool availableChanges, string done, CancellationToken cancellationToken)
    {
        var reservations = await db.Reservations.Where(r => r.OrderId == orderId).ToListAsync(cancellationToken);
        var items = await FindItemsAsync(reservations.Select(r => r.ProductId), cancellationToken);

        foreach (var reservation in reservations)
        {
            apply(items[reservation.ProductId], reservation.Quantity);
        }

        db.Reservations.RemoveRange(reservations);

        if (availableChanges)
        {
            await PublishAsync(items.Values, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Reserved stock {Done}: {Units} unit(s)", done, reservations.Sum(r => r.Quantity));
    }

    private async Task PublishAsync(IEnumerable<StockItem> items, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        foreach (var item in items)
        {
            await publishEndpoint.Publish(new StockChanged(item.ProductId, item.Available, now), cancellationToken);
        }
    }

    private Task<Dictionary<Guid, StockItem>> FindItemsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.ToList();

        return db.StockItems.Where(i => ids.Contains(i.ProductId)).ToDictionaryAsync(i => i.ProductId, cancellationToken);
    }
}
