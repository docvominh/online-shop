namespace Product.Api.Domain;

// Groups products; a tag's Name is also the slug of its category page, e.g. fuse-box.
public class Tag
{
    public Tag(Guid id, string name, string? description, string? path)
    {
        Id = id;
        Update(name, description, path);
    }

    public Guid Id { get; private init; }

    // Unique, at most 50 characters.
    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public string? Path { get; private set; }

    public void Update(string name, string? description, string? path)
    {
        Name = name.Trim();
        Description = description;
        Path = path;
    }
}
