using Microsoft.EntityFrameworkCore;

using Product.Api.Domain;

namespace Product.Api.Features.Manage;

public interface ITagAdminService
{
    public Task<List<Tag>> GetAllAsync(CancellationToken cancellationToken);

    // Both throw ValidationException when another tag already has the name.
    public Task<Tag> CreateAsync(SaveTagRequest request, CancellationToken cancellationToken);

    // Null when there is no such tag.
    public Task<Tag?> UpdateAsync(Guid id, SaveTagRequest request, CancellationToken cancellationToken);
}

public sealed class TagAdminService(ProductDbContext db) : ITagAdminService
{
    public Task<List<Tag>> GetAllAsync(CancellationToken cancellationToken) =>
        db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public async Task<Tag> CreateAsync(SaveTagRequest request, CancellationToken cancellationToken)
    {
        await EnsureNameIsFreeAsync(null, request.Name, cancellationToken);

        var tag = new Tag(Guid.NewGuid(), request.Name, request.Description, request.Path);
        db.Tags.Add(tag);
        await db.SaveChangesAsync(cancellationToken);

        return tag;
    }

    public async Task<Tag?> UpdateAsync(Guid id, SaveTagRequest request, CancellationToken cancellationToken)
    {
        var tag = await db.Tags.FindAsync([id], cancellationToken);

        if (tag is null)
        {
            return null;
        }

        await EnsureNameIsFreeAsync(id, request.Name, cancellationToken);
        tag.Update(request.Name, request.Description, request.Path);
        await db.SaveChangesAsync(cancellationToken);

        return tag;
    }

    private async Task EnsureNameIsFreeAsync(Guid? tagId, string name, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();

        if (await db.Tags.AnyAsync(t => t.Name == trimmed && t.Id != tagId, cancellationToken))
        {
            throw new ValidationException(nameof(SaveTagRequest.Name), $"A tag named '{trimmed}' already exists.");
        }
    }
}
