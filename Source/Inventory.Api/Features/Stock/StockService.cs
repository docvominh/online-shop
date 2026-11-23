using Inventory.Api.Domain;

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

public sealed class StockService(InventoryDbContext db) : IStockService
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
            return $"Not enough stock for product {shortLine.ProductId}.";
        }

        foreach (var line in lines)
        {
            items[line.ProductId].Reserve(line.Quantity);
            db.Reservations.Add(new Reservation(orderId, line.ProductId, line.Quantity));
        }

        await db.SaveChangesAsync(cancellationToken);

        return null;
    }

    public Task ConfirmAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (item, quantity) => item.Commit(quantity), cancellationToken);

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (item, quantity) => item.Release(quantity), cancellationToken);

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

        await db.SaveChangesAsync(cancellationToken);

        return item;
    }

    private async Task SettleAsync(Guid orderId, Action<StockItem, int> apply, CancellationToken cancellationToken)
    {
        var reservations = await db.Reservations.Where(r => r.OrderId == orderId).ToListAsync(cancellationToken);
        var items = await FindItemsAsync(reservations.Select(r => r.ProductId), cancellationToken);

        foreach (var reservation in reservations)
        {
            apply(items[reservation.ProductId], reservation.Quantity);
        }

        db.Reservations.RemoveRange(reservations);
        await db.SaveChangesAsync(cancellationToken);
    }

    private Task<Dictionary<Guid, StockItem>> FindItemsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.ToList();

        return db.StockItems.Where(i => ids.Contains(i.ProductId)).ToDictionaryAsync(i => i.ProductId, cancellationToken);
    }
}
