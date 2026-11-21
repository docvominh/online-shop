namespace Order.Api.Domain;

// What the customer bought, with names and prices as they were at checkout. Its progress lives in the saga (OrderState).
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

    public ShippingAddress Customer { get; private init; } = null!;

    public decimal Subtotal { get; private init; }

    public decimal GstTax { get; private init; }

    public decimal ShippingFee { get; private init; }

    // What the customer pays: subtotal + GST + shipping.
    public decimal Total { get; private init; }

    public DateTime CreatedOn { get; private init; }

    public List<OrderLine> Lines { get; private init; } = [];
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
