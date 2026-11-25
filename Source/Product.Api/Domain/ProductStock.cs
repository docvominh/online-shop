namespace Product.Api.Domain;

// This service's copy of a product's available units, kept up to date from Inventory's StockChanged events. Its own
// table, not a column on the product, so a count that arrives before the product does is kept.
public class ProductStock
{
    public ProductStock(Guid productId, int available, DateTimeOffset changedOn)
    {
        ProductId = productId;
        Available = available;
        ChangedOn = changedOn;
    }

    public Guid ProductId { get; private init; }

    public int Available { get; private set; }

    public DateTimeOffset ChangedOn { get; private set; }

    // A message older than the count we have (a retry or a late delivery) changes nothing.
    public void Update(int available, DateTimeOffset changedOn)
    {
        if (changedOn < ChangedOn)
        {
            return;
        }

        Available = available;
        ChangedOn = changedOn;
    }
}
