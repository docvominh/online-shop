namespace Product.Api.Domain;

public enum ProductLine
{
    MacintoshPortable,
    PowerBook,
    PowerBookDuo,
    IBook,
    MacBook,
    MacBookAir,
    MacBookPro,
    MacBookNeo,
    Xps,
    Latitude,
    Inspiron,
    Precision,
    Alienware,
    Vostro,
    ThinkPad,
    Yoga,
    Legion,
    IdeaPad,
    ThinkBook,
    Spectre,
    Envy,
    Pavilion,
    Omen,
    EliteBook,
    ZBook,
    OmniBook,
    Zenbook,
    Vivobook,
    Rog,
    Tuf,
    ProArt,
    ExpertBook,
    Swift,
    Aspire,
    Predator,
    Nitro,
    TravelMate,
    Titan,
    Raider,
    Stealth,
    Katana,
    Prestige,
    Modern,
    GalaxyBook,
    GalaxyBookPro,
    GalaxyBookUltra,
    GalaxyBookEdge,
    SurfaceLaptop,
    SurfaceLaptopGo,
    SurfaceLaptopStudio,
    Blade,
    Aorus,
    Aero,
    GigabyteGaming
}

public enum StorageType
{
    Hdd,
    Ssd
}

[Flags]
public enum LaptopFeatures
{
    None = 0,
    Backlit = 1,
    Retina = 2,
    MagSafe = 4,
    Thunderbolt = 8,
    UsbC = 16,
    TouchId = 32,
    TouchBar = 64,
    ProMotion = 128,
    Touchscreen = 256,
    Oled = 512,
    Fingerprint = 1024,
    HighRefresh = 2048
}

public static class LaptopFeaturesExtensions
{
    public static LaptopFeatures Combine(this IEnumerable<LaptopFeatures> features) =>
        features.Aggregate(LaptopFeatures.None, (all, feature) => all | feature);

    public static List<LaptopFeatures> Split(this LaptopFeatures features) =>
        Enum.GetValues<LaptopFeatures>().Where(f => f != LaptopFeatures.None && features.HasFlag(f)).ToList();
}

// A laptop's specification, as an admin submits it. Sizes are in MB so the 1989 Macintosh Portable (1 MB RAM, 40 MB
// disk) fits next to an 8 TB MacBook Pro.
public sealed record LaptopSpecDetails(
    Guid ManufacturerId,
    Guid ProcessorId,
    ProductLine ProductLine,
    string ModelName,
    DateOnly ReleaseDate,
    DateOnly? DiscontinuedDate,
    decimal ScreenInches,
    int ResolutionWidth,
    int ResolutionHeight,
    decimal WeightKg,
    int RamMb,
    int StorageMb,
    StorageType StorageType,
    decimal? BatteryHours,
    IReadOnlyList<string> Colors,
    LaptopFeatures Features
);

// The laptop part of a product, in its own table (LaptopSpecs). Owned by the product: a product without one (a cable)
// is not a laptop.
public class LaptopSpec
{
    private LaptopSpec() { } // For EF Core.

    public LaptopSpec(LaptopSpecDetails details)
    {
        var colors = details.Colors.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();

        if (string.IsNullOrWhiteSpace(details.ModelName))
        {
            throw new ArgumentException("A laptop needs a model name.", nameof(details));
        }

        if (details.ScreenInches <= 0 || details.WeightKg <= 0 || details.RamMb <= 0 || details.StorageMb <= 0
            || details.ResolutionWidth <= 0 || details.ResolutionHeight <= 0 || details.BatteryHours <= 0)
        {
            throw new ArgumentException("Sizes, weight, memory, storage and battery life must be positive.", nameof(details));
        }

        if (details.DiscontinuedDate < details.ReleaseDate)
        {
            throw new ArgumentException("A laptop can't be discontinued before it is released.", nameof(details));
        }

        if (colors.Count == 0)
        {
            throw new ArgumentException("A laptop needs at least one colour.", nameof(details));
        }

        ManufacturerId = details.ManufacturerId;
        ProcessorId = details.ProcessorId;
        ProductLine = details.ProductLine;
        ModelName = details.ModelName.Trim();
        ReleaseDate = details.ReleaseDate;
        DiscontinuedDate = details.DiscontinuedDate;
        ScreenInches = details.ScreenInches;
        ResolutionWidth = details.ResolutionWidth;
        ResolutionHeight = details.ResolutionHeight;
        WeightKg = details.WeightKg;
        RamMb = details.RamMb;
        StorageMb = details.StorageMb;
        StorageType = details.StorageType;
        BatteryHours = details.BatteryHours;
        Colors = colors;
        Features = details.Features;
    }

    // The laptop's maker; its processor has a maker of its own (an Apple laptop with an Intel chip).
    public Guid ManufacturerId { get; private init; }

    public Manufacturer Manufacturer { get; private init; } = null!;

    public Guid ProcessorId { get; private init; }

    public Processor Processor { get; private init; } = null!;

    public ProductLine ProductLine { get; private init; }

    // e.g. MacBook Pro (14-inch, M3, Nov 2023).
    public string ModelName { get; private init; } = null!;

    public DateOnly ReleaseDate { get; private init; }

    public DateOnly? DiscontinuedDate { get; private init; }

    // Diagonal.
    public decimal ScreenInches { get; private init; }

    public int ResolutionWidth { get; private init; }

    public int ResolutionHeight { get; private init; }

    public decimal WeightKg { get; private init; }

    // Base configuration.
    public int RamMb { get; private init; }

    public int StorageMb { get; private init; }

    public StorageType StorageType { get; private init; }

    // Apple's rated battery life; unknown for most early models.
    public decimal? BatteryHours { get; private init; }

    // Finishes it was sold in, e.g. Silver, Space Gray (PostgreSQL text[]).
    public List<string> Colors { get; private init; } = [];

    public LaptopFeatures Features { get; private init; }
}
