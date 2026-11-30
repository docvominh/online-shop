namespace Product.Api.Domain;

public enum ProductSize
{
    Small,
    Medium,
    Large
}

// The editable fields of a product, as an admin submits them.
public sealed record ProductDetails(
    string Name,
    string FriendlyUrl,
    string ProductImage,
    string? ShortDescription,
    string? Description,
    ProductSize ProductSize,
    decimal Price,
    decimal? PriceDiscounted,
    decimal? PricePartner,
    bool Published,
    // Null for a product that is not a laptop.
    LaptopSpecDetails? Spec = null,
    // Markdown, e.g. Photo: [Author](https://commons.wikimedia.org/wiki/File:…) · CC BY-SA 4.0
    string? ImageCredit = null
);

public class Product
{
    private Product() { } // For EF Core.

    public Product(Guid id, ProductDetails details, IReadOnlyList<Tag> tags, string actor, DateTimeOffset now)
    {
        Id = id;
        CreatedBy = actor;
        CreatedOn = now;
        Apply(details, tags, actor, now);
    }

    public Guid Id { get; private init; }

    // Unique; the product's address in the store, e.g. /product/fuse-box-12-way.
    public string FriendlyUrl { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? ShortDescription { get; private set; }

    public string ProductImage { get; private set; } = null!;

    // Who took the photo and its licence (Markdown); free licences such as CC BY-SA require it to be shown.
    public string? ImageCredit { get; private set; }

    // Markdown.
    public string? Description { get; private set; }

    // Large products cost more to ship.
    public ProductSize ProductSize { get; private set; }

    public decimal Price { get; private set; }

    public decimal? PriceDiscounted { get; private set; }

    // For trade partners; never shown in the public store.
    public decimal? PricePartner { get; private set; }

    // What a customer pays.
    public decimal UnitPrice => PriceDiscounted ?? Price;

    public bool Published { get; private set; }

    // When and by whom the product was first published; unpublishing and republishing keeps them.
    public string? PublishedBy { get; private set; }

    public DateTimeOffset? PublishedOn { get; private set; }

    public List<Tag> Tags { get; private set; } = [];

    // Null for a product that is not a laptop.
    public LaptopSpec? Spec { get; private set; }

    public string CreatedBy { get; private init; } = null!;

    public DateTimeOffset CreatedOn { get; private init; }

    public string? ModifiedBy { get; private set; }

    public DateTimeOffset? ModifiedOn { get; private set; }

    public void Update(ProductDetails details, IReadOnlyList<Tag> tags, string actor, DateTimeOffset now)
    {
        Apply(details, tags, actor, now);
        ModifiedBy = actor;
        ModifiedOn = now;
    }

    private void Apply(ProductDetails details, IReadOnlyList<Tag> tags, string actor, DateTimeOffset now)
    {
        if (tags.Count == 0)
        {
            throw new ArgumentException("A product needs at least one tag.", nameof(tags));
        }

        if (details.PriceDiscounted > details.Price)
        {
            throw new ArgumentException("The discounted price can't be higher than the price.", nameof(details));
        }

        Name = details.Name.Trim();
        FriendlyUrl = details.FriendlyUrl.Trim().ToLowerInvariant();
        ProductImage = details.ProductImage;
        ImageCredit = string.IsNullOrWhiteSpace(details.ImageCredit) ? null : details.ImageCredit.Trim();
        ShortDescription = details.ShortDescription;
        Description = details.Description;
        ProductSize = details.ProductSize;
        Price = details.Price;
        PriceDiscounted = details.PriceDiscounted;
        PricePartner = details.PricePartner;
        Published = details.Published;
        Tags = [.. tags];
        Spec = details.Spec is null ? null : new LaptopSpec(details.Spec);

        if (Published && PublishedOn is null)
        {
            PublishedOn = now;
            PublishedBy = actor;
        }
    }
}
