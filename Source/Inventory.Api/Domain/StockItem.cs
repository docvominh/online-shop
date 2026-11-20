namespace Inventory.Api.Domain;

// Stock of one product. Reserved units belong to orders waiting for payment and can't be sold to anyone else.
public class StockItem
{
    public StockItem(Guid productId, int onHand)
    {
        ProductId = productId;
        SetOnHand(onHand);
    }

    public Guid ProductId { get; private init; }

    public int OnHand { get; private set; }

    public int Reserved { get; private set; }

    public int Available => OnHand - Reserved;

    // Two orders reserving the same product at once: the second save fails and its message is retried with fresh numbers.
    // Mapped to PostgreSQL's xmin system column, which changes on every update.
    public uint Version { get; private set; }

    public void SetOnHand(int onHand)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(onHand);

        if (onHand < Reserved)
        {
            throw new InvalidOperationException($"{Reserved} units are reserved for unpaid orders, so on hand can't go below that.");
        }

        OnHand = onHand;
    }

    public void Reserve(int quantity)
    {
        if (quantity <= 0 || quantity > Available)
        {
            throw new InvalidOperationException($"Can't reserve {quantity} units: {Available} available.");
        }

        Reserved += quantity;
    }

    // The order was paid: the units leave the warehouse.
    public void Commit(int quantity)
    {
        Reserved -= quantity;
        OnHand -= quantity;
    }

    // The order was cancelled: the units can be sold again.
    public void Release(int quantity) => Reserved -= quantity;
}

public class Reservation
{
    public Reservation(Guid orderId, Guid productId, int quantity)
    {
        OrderId = orderId;
        ProductId = productId;
        Quantity = quantity;
    }

    public Guid OrderId { get; private init; }

    public Guid ProductId { get; private init; }

    public int Quantity { get; private init; }
}
