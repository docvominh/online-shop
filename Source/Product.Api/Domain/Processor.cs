namespace Product.Api.Domain;

public enum CpuArchitecture
{
    M68k,
    PowerPC,
    X86,
    X86_64,
    Arm64
}

// A laptop's CPU, e.g. "Apple M3 Pro (11-core)" or "Intel Core 2 Duo T7200". Read-only lookup, seeded.
public class Processor
{
    private Processor() { } // For EF Core.

    public Processor(Guid id, Guid manufacturerId, string name, string family, CpuArchitecture architecture, int cpuCores, decimal clockGhz)
    {
        Id = id;
        ManufacturerId = manufacturerId;
        Name = name;
        Family = family;
        Architecture = architecture;
        CpuCores = cpuCores;
        ClockGhz = clockGhz;
    }

    public Guid Id { get; private init; }

    public Guid ManufacturerId { get; private init; }

    public Manufacturer Manufacturer { get; private init; } = null!;

    // Unique.
    public string Name { get; private init; } = null!;

    // e.g. M3, Core i7, G4.
    public string Family { get; private init; } = null!;

    public CpuArchitecture Architecture { get; private init; }

    public int CpuCores { get; private init; }

    // Base clock.
    public decimal ClockGhz { get; private init; }
}
