namespace Order.Api.Domain;

// Order's copy of a Product.Api product, kept up to date from ProductUpdated events, so checkout never has to call it.
public class Product
{
    public Product(Guid id, string name, decimal unitPrice)
    {
        Id = id;
        Name = name;
        UnitPrice = unitPrice;
    }

    public Guid Id { get; private init; }

    public string Name { get; private set; }

    public decimal UnitPrice { get; private set; }

    public void Update(string name, decimal unitPrice)
    {
        Name = name;
        UnitPrice = unitPrice;
    }
}
