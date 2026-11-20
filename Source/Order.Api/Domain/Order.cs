namespace Order.Api.Domain;

// What the customer bought, with names and prices as they were at checkout. Its progress lives in the saga (OrderState).
public class Order
{
    private Order() { } // For EF Core.

    public Order(Guid id, string customerEmail, IReadOnlyList<OrderLine> lines)
    {
        if (lines.Count == 0)
        {
            throw new ArgumentException("An order needs at least one line.", nameof(lines));
        }

        Id = id;
        CustomerEmail = customerEmail;
        Lines = [.. lines];
        Total = lines.Sum(line => line.UnitPrice * line.Quantity);
        CreatedOn = DateTime.UtcNow;
    }

    // Random and unguessable: for now it is also what lets a guest view their order.
    public Guid Id { get; private init; }

    public string CustomerEmail { get; private init; } = null!;

    public decimal Total { get; private init; }

    public DateTime CreatedOn { get; private init; }

    public List<OrderLine> Lines { get; private init; } = [];
}

public class OrderLine
{
    private OrderLine() { } // For EF Core.

    public OrderLine(Guid productId, string name, decimal unitPrice, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        ProductId = productId;
        Name = name;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid ProductId { get; private init; }

    public string Name { get; private init; } = null!;

    public decimal UnitPrice { get; private init; }

    public int Quantity { get; private init; }
}
