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
    IReadOnlyList<Guid>? FileIds = null,
    // Null for a product that is not a laptop.
    SaveLaptopSpecRequest? Spec = null,
    // Markdown: who took the photo and its licence.
    [MaxLength(500)] string? ImageCredit = null
)
{
    public ProductDetails ToDetails() =>
        new (Name, FriendlyUrl, ProductImage, ShortDescription, Description, ProductSize, Price, PriceDiscounted, PricePartner, Publish,
            Spec?.ToDetails(), ImageCredit);
}

// A laptop's specification on the admin form, also what the form gets back (ProductForm.Spec).
public sealed record SaveLaptopSpecRequest(
    Guid ManufacturerId,
    Guid ProcessorId,
    ProductLine ProductLine,
    [Required, MaxLength(200)] string ModelName,
    DateOnly ReleaseDate,
    DateOnly? DiscontinuedDate,
    [Range(typeof(decimal), "1", "30")] decimal ScreenInches,
    [Range(1, 20_000)] int ResolutionWidth,
    [Range(1, 20_000)] int ResolutionHeight,
    [Range(typeof(decimal), "0.1", "20")] decimal WeightKg,
    [Range(1, int.MaxValue)] int RamMb,
    [Range(1, int.MaxValue)] int StorageMb,
    StorageType StorageType,
    [Range(typeof(decimal), "0.1", "100")] decimal? BatteryHours,
    [Required, MinLength(1, ErrorMessage = "Colour is required")] IReadOnlyList<string> Colors,
    IReadOnlyList<LaptopFeatures>? Features = null
)
{
    public LaptopSpecDetails ToDetails() =>
        new (ManufacturerId, ProcessorId, ProductLine, ModelName, ReleaseDate, DiscontinuedDate, ScreenInches, ResolutionWidth,
            ResolutionHeight, WeightKg, RamMb, StorageMb, StorageType, BatteryHours, Colors, (Features ?? []).Combine());

    public static SaveLaptopSpecRequest From(LaptopSpec spec) =>
        new (spec.ManufacturerId, spec.ProcessorId, spec.ProductLine, spec.ModelName, spec.ReleaseDate, spec.DiscontinuedDate,
            spec.ScreenInches, spec.ResolutionWidth, spec.ResolutionHeight, spec.WeightKg, spec.RamMb, spec.StorageMb, spec.StorageType,
            spec.BatteryHours, spec.Colors, spec.Features.Split());
}

// Choices for the admin form's laptop section.
public sealed record ManufacturerOption(Guid Id, string Name);

public sealed record ProcessorOption(Guid Id, string Name, string Manufacturer, CpuArchitecture Architecture);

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
    IReadOnlyList<Guid> TagIds,
    SaveLaptopSpecRequest? Spec,
    string? ImageCredit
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
            product.Tags.Select(tag => tag.Id).ToList(),
            product.Spec is null ? null : SaveLaptopSpecRequest.From(product.Spec),
            product.ImageCredit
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
