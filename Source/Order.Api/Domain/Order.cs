namespace Order.Api.Domain;

// What the customer bought, with names and prices as they were at checkout. Payment progress lives in the saga
// (OrderState), which ends at Paid; shipping a paid order is recorded here by the admin (Ship, Complete).
public class Order
{
    private Order() { } // For EF Core.

    public Order(Guid id, ShippingAddress customer, IReadOnlyList<OrderLine> lines)
    {
        if (lines.Count == 0)
        {
            throw new ArgumentException("An order needs at least one line.", nameof(lines));
        }

        var totals = OrderTotals.Calculate(lines.Select(line => line.Priced).ToList());

        Id = id;
        Customer = customer;
        CustomerEmail = customer.Email;
        Lines = [.. lines];
        Subtotal = totals.Subtotal;
        GstTax = totals.GstTax;
        ShippingFee = totals.ShippingFee;
        Total = totals.Total;
        CreatedOn = DateTime.UtcNow;
    }

    // Random and unguessable: it is also what lets a guest view their order.
    public Guid Id { get; private init; }

    public string CustomerEmail { get; private init; } = null!;

    public ShippingAddress Customer { get; private set; } = null!;

    public decimal Subtotal { get; private init; }

    public decimal GstTax { get; private init; }

    public decimal ShippingFee { get; private init; }

    // What the customer pays: subtotal + GST + shipping.
    public decimal Total { get; private init; }

    public DateTime CreatedOn { get; private init; }

    public List<OrderLine> Lines { get; private init; } = [];

    // Short number for people (admin search, emails, phone calls), assigned by the database from 1000.
    public int OrderNumber { get; private init; }

    // Australia Post tracking number, set when the order ships.
    public string? TrackingNumber { get; private set; }

    public DateTime? ShippedOn { get; private set; }

    public DateTime? CompletedOn { get; private set; }

    // Hidden from the admin list; the customer's link still works.
    public bool Deleted { get; private set; }

    public void ChangeShippingAddress(ShippingAddress customer)
    {
        if (ShippedOn is not null)
        {
            throw new InvalidOperationException("The order has shipped, so its address can't be changed.");
        }

        Customer = customer;
    }

    // Returns true the first time, when the customer should be told; later calls only correct the tracking number.
    public bool Ship(string trackingNumber, DateTime now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);

        if (CompletedOn is not null)
        {
            throw new InvalidOperationException("The order is done, so it can't be changed.");
        }

        TrackingNumber = trackingNumber.Trim();

        if (ShippedOn is not null)
        {
            return false;
        }

        ShippedOn = now;

        return true;
    }

    public void Complete(DateTime now)
    {
        if (ShippedOn is null)
        {
            throw new InvalidOperationException("Only a shipped order can be marked done.");
        }

        CompletedOn ??= now;
    }

    public void Delete() => Deleted = true;

    // Back on the admin list: the customer paid while the shop was deleting the order.
    public void Restore() => Deleted = false;
}

public class OrderLine
{
    private OrderLine() { } // For EF Core.

    public OrderLine(Product product, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        ProductId = product.Id;
        Name = product.Name;
        UnitPrice = product.UnitPrice;
        FriendlyUrl = product.FriendlyUrl;
        ProductImage = product.ProductImage;
        LargeItem = product.LargeItem;
        Quantity = quantity;
    }

    public Guid ProductId { get; private init; }

    public string Name { get; private init; } = null!;

    public decimal UnitPrice { get; private init; }

    public string FriendlyUrl { get; private init; } = null!;

    public string ProductImage { get; private init; } = null!;

    public bool LargeItem { get; private init; }

    public int Quantity { get; private init; }

    public decimal Subtotal => UnitPrice * Quantity;

    public PricedLine Priced => new (UnitPrice, Quantity, LargeItem);
}
