using System.ComponentModel.DataAnnotations;

using Product.Api.Domain;

namespace Product.Api.Features.Manage;

public sealed record SaveProductRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(200), RegularExpression("^[a-zA-Z0-9]+(-[a-zA-Z0-9]+)*$", ErrorMessage = "Use letters, digits and single dashes only.")]
    string FriendlyUrl,
    [Required(ErrorMessage = "Product Image is required"), MaxLength(500)] string ProductImage,
    [MaxLength(500)] string? ShortDescription,
    string? Description,
    ProductSize ProductSize,
    [Range(0, 1_000_000)] decimal Price,
    [Range(0, 1_000_000)] decimal? PriceDiscounted,
    [Range(0, 1_000_000)] decimal? PricePartner,
    bool Publish,
    [Required, MinLength(1, ErrorMessage = "Tag is required")] IReadOnlyList<Guid> SelectedTagIds,
    // Files uploaded while creating the product, linked to it once it is saved.
    IReadOnlyList<Guid>? FileIds = null
)
{
    public ProductDetails ToDetails() =>
        new (Name, FriendlyUrl, ProductImage, ShortDescription, Description, ProductSize, Price, PriceDiscounted, PricePartner, Publish);
}

public sealed record SaveTagRequest(
    [Required, StringLength(50, ErrorMessage = "Name is too long, max 50 chars only")] string Name,
    [MaxLength(500)] string? Description,
    [MaxLength(200)] string? Path
);

public sealed record TagSummary(Guid Id, string Name, string? Description);

// Manager list row: unlike the public summaries it includes partner pricing.
public sealed record ManagedProduct(
    Guid Id,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    string? ShortDescription,
    decimal Price,
    decimal? PriceDiscounted,
    decimal? PricePartner,
    bool Publish,
    DateTimeOffset? PublishedDate,
    IReadOnlyList<TagSummary> Tags
)
{
    public static ManagedProduct From(Domain.Product product) =>
        new (
            product.Id,
            product.FriendlyUrl,
            product.Name,
            product.ProductImage,
            product.ShortDescription,
            product.Price,
            product.PriceDiscounted,
            product.PricePartner,
            product.Published,
            product.PublishedOn,
            product.Tags.Select(tag => new TagSummary(tag.Id, tag.Name, tag.Description)).ToList()
        );
}

// Manager edit form: description stays Markdown.
public sealed record ProductForm(
    Guid Id,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    string? ShortDescription,
    string? Description,
    ProductSize ProductSize,
    decimal Price,
    decimal? PriceDiscounted,
    decimal? PricePartner,
    bool Publish,
    IReadOnlyList<Guid> TagIds
)
{
    public static ProductForm From(Domain.Product product) =>
        new (
            product.Id,
            product.FriendlyUrl,
            product.Name,
            product.ProductImage,
            product.ShortDescription,
            product.Description,
            product.ProductSize,
            product.Price,
            product.PriceDiscounted,
            product.PricePartner,
            product.Published,
            product.Tags.Select(tag => tag.Id).ToList()
        );
}

public sealed record ManagedTag(Guid Id, string Name, string? Description, string? Path)
{
    public static ManagedTag From(Tag tag) => new (tag.Id, tag.Name, tag.Description, tag.Path);
}

// A request that is well-formed but can't be applied, e.g. a URL another product already uses. Answered with 400.
public sealed class ValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
