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

    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();

    public DbSet<Processor> Processors => Set<Processor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Product>(product =>
            {
                product.HasIndex(p => p.FriendlyUrl).IsUnique();
                product.Property(p => p.FriendlyUrl).HasMaxLength(200);
                product.Property(p => p.Name).HasMaxLength(200);
                product.Property(p => p.ShortDescription).HasMaxLength(500);
                product.Property(p => p.ProductImage).HasMaxLength(500);
                product.Property(p => p.ImageCredit).HasMaxLength(500);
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
                product.OwnsOne(p => p.Spec, spec =>
                    {
                        spec.ToTable("LaptopSpecs");
                        spec.WithOwner().HasForeignKey("ProductId");
                        spec.HasOne(s => s.Manufacturer).WithMany().HasForeignKey(s => s.ManufacturerId).OnDelete(DeleteBehavior.Restrict);
                        spec.HasOne(s => s.Processor).WithMany().HasForeignKey(s => s.ProcessorId).OnDelete(DeleteBehavior.Restrict);
                        spec.HasIndex(s => s.ProductLine);
                        spec.HasIndex(s => s.ReleaseDate);
                        spec.Property(s => s.ProductLine).HasConversion<string>().HasMaxLength(32);
                        spec.Property(s => s.ModelName).HasMaxLength(200);
                        spec.Property(s => s.ScreenInches).HasPrecision(3, 1);
                        spec.Property(s => s.WeightKg).HasPrecision(4, 2);
                        spec.Property(s => s.StorageType).HasConversion<string>().HasMaxLength(8);
                        spec.Property(s => s.BatteryHours).HasPrecision(4, 1);
                    }
                );
            }
        );

        modelBuilder.Entity<Manufacturer>(manufacturer =>
            {
                manufacturer.HasIndex(m => m.Name).IsUnique();
                manufacturer.Property(m => m.Name).HasMaxLength(100);
                manufacturer.Property(m => m.Country).HasMaxLength(100);
            }
        );

        modelBuilder.Entity<Processor>(processor =>
            {
                processor.HasIndex(p => p.Name).IsUnique();
                processor.Property(p => p.Name).HasMaxLength(100);
                processor.Property(p => p.Family).HasMaxLength(50);
                processor.Property(p => p.Architecture).HasConversion<string>().HasMaxLength(16);
                processor.Property(p => p.ClockGhz).HasPrecision(5, 3);
                processor.HasOne(p => p.Manufacturer).WithMany().HasForeignKey(p => p.ManufacturerId).OnDelete(DeleteBehavior.Restrict);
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
