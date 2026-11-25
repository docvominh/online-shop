using MassTransit;

using Microsoft.EntityFrameworkCore;

using Product.Api.Domain;

namespace Product.Api;

public class ProductDbContext(DbContextOptions<ProductDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Product> Products => Set<Domain.Product>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<ProductFile> ProductFiles => Set<ProductFile>();

    public DbSet<ProductStock> Stocks => Set<ProductStock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Product>(product =>
            {
                product.HasIndex(p => p.FriendlyUrl).IsUnique();
                product.Property(p => p.FriendlyUrl).HasMaxLength(200);
                product.Property(p => p.Name).HasMaxLength(200);
                product.Property(p => p.ShortDescription).HasMaxLength(500);
                product.Property(p => p.ProductImage).HasMaxLength(500);
                product.Property(p => p.ProductSize).HasConversion<string>().HasMaxLength(16);
                product.Property(p => p.Price).HasPrecision(18, 2);
                product.Property(p => p.PriceDiscounted).HasPrecision(18, 2);
                product.Property(p => p.PricePartner).HasPrecision(18, 2);
                product.Property(p => p.PublishedBy).HasMaxLength(200);
                product.Property(p => p.CreatedBy).HasMaxLength(200);
                product.Property(p => p.ModifiedBy).HasMaxLength(200);
                product.Ignore(p => p.UnitPrice);
                product.HasMany(p => p.Tags)
                    .WithMany()
                    .UsingEntity(
                        "ProductTags",
                        tag => tag.HasOne(typeof(Tag)).WithMany().HasForeignKey("TagId"),
                        owner => owner.HasOne(typeof(Domain.Product)).WithMany().HasForeignKey("ProductId")
                    );
                product.Navigation(p => p.Tags).AutoInclude();
            }
        );

        modelBuilder.Entity<Tag>(tag =>
            {
                tag.HasIndex(t => t.Name).IsUnique();
                tag.Property(t => t.Name).HasMaxLength(50);
                tag.Property(t => t.Description).HasMaxLength(500);
                tag.Property(t => t.Path).HasMaxLength(200);
            }
        );

        modelBuilder.Entity<ProductFile>(file =>
            {
                file.HasIndex(f => f.ProductId);
                file.Property(f => f.Name).HasMaxLength(255);
                file.Property(f => f.BlobName).HasMaxLength(300);
                file.Property(f => f.Url).HasMaxLength(500);
                file.Property(f => f.ContentType).HasMaxLength(100);
            }
        );

        modelBuilder.Entity<ProductStock>(stock =>
            {
                stock.ToTable("ProductStocks");
                stock.HasKey(s => s.ProductId);
                stock.Property(s => s.ProductId).ValueGeneratedNever();
            }
        );

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
