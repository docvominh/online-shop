namespace Order.Api.Domain;

// Order's copy of a Product.Api product, kept up to date from ProductUpdated events, so checkout never has to call it.
public class Product
{
    public Product(Guid id, string name, decimal unitPrice, string friendlyUrl, string productImage, bool largeItem, bool published)
    {
        Id = id;
        Name = name;
        UnitPrice = unitPrice;
        FriendlyUrl = friendlyUrl;
        ProductImage = productImage;
        LargeItem = largeItem;
        Published = published;
    }

    public Guid Id { get; private init; }

    public string Name { get; private set; }

    public decimal UnitPrice { get; private set; }

    public string FriendlyUrl { get; private set; }

    public string ProductImage { get; private set; }

    // Raises the shipping fee.
    public bool LargeItem { get; private set; }

    // Only published products can be bought.
    public bool Published { get; private set; }

    public void Update(string name, decimal unitPrice, string friendlyUrl, string productImage, bool largeItem, bool published)
    {
        Name = name;
        UnitPrice = unitPrice;
        FriendlyUrl = friendlyUrl;
        ProductImage = productImage;
        LargeItem = largeItem;
        Published = published;
    }
}
