namespace Product.Api.Domain;

// A company that makes laptops (Apple) or their processors (Apple, Intel, Motorola, IBM). Read-only lookup, seeded.
public class Manufacturer
{
    public Manufacturer(Guid id, string name, string country)
    {
        Id = id;
        Name = name;
        Country = country;
    }

    public Guid Id { get; private init; }

    // Unique.
    public string Name { get; private init; }

    public string Country { get; private init; }
}
