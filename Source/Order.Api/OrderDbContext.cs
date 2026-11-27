using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Domain;
using Order.Api.Saga;

using Shared.Encryption;

namespace Order.Api;

// Customer details are stored encrypted (IsEncrypted) and found through their blind index hashes, set on save. Never
// filter on an encrypted column. EF builds the model once per process, so the converters keep the first
// FieldEncryptor: it is a singleton. See docs/EncryptAtRest.md.
public class OrderDbContext(DbContextOptions<OrderDbContext> options, FieldEncryptor encryptor, BlindIndex index) : DbContext(options)
{
    public const string EmailHash = "EmailHash";
    public const string PhoneHash = "PhoneHash";
    public const string NameHash = "NameHash";

    public DbSet<Domain.Order> Orders => Set<Domain.Order>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductStock> Stocks => Set<ProductStock>();

    public DbSet<OrderState> OrderStates => Set<OrderState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Order>(order =>
            {
                order.Property(o => o.Subtotal).HasPrecision(18, 2);
                order.Property(o => o.GstTax).HasPrecision(18, 2);
                order.Property(o => o.ShippingFee).HasPrecision(18, 2);
                order.Property(o => o.Total).HasPrecision(18, 2);
                order.Property(o => o.OrderNumber).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 1000);
                order.HasIndex(o => o.OrderNumber).IsUnique();
                order.Property(o => o.TrackingNumber).HasMaxLength(100);
                order.OwnsOne(o => o.Customer, customer =>
                    {
                        customer.Property(c => c.FirstName).IsEncrypted(encryptor);
                        customer.Property(c => c.LastName).IsEncrypted(encryptor);
                        customer.Property(c => c.Phone).IsEncrypted(encryptor);
                        customer.Property(c => c.Email).IsEncrypted(encryptor);
                        customer.Property(c => c.Address).IsEncrypted(encryptor);
                        customer.Property<string>(EmailHash);
                        customer.Property<string>(PhoneHash);
                        customer.Property<string>(NameHash);
                        customer.Property(c => c.Location).HasMaxLength(100);
                        customer.Property(c => c.Country).HasMaxLength(2);
                        customer.Property(c => c.State).HasMaxLength(10);
                        customer.Property(c => c.PostCode).HasMaxLength(10);
                    }
                );
                order.OwnsMany(o => o.Lines, line =>
                    {
                        line.ToTable("OrderLines");
                        line.WithOwner().HasForeignKey("OrderId");
                        line.HasKey("OrderId", nameof(OrderLine.ProductId));
                        line.Property(l => l.Name).HasMaxLength(200);
                        line.Property(l => l.UnitPrice).HasPrecision(18, 2);
                        line.Property(l => l.FriendlyUrl).HasMaxLength(200);
                        line.Property(l => l.ProductImage).HasMaxLength(500);
                    }
                );
            }
        );

        modelBuilder.Entity<Product>(product =>
            {
                product.Property(p => p.Id).ValueGeneratedNever();
                product.Property(p => p.Name).HasMaxLength(200);
                product.Property(p => p.UnitPrice).HasPrecision(18, 2);
                product.Property(p => p.FriendlyUrl).HasMaxLength(200);
                product.Property(p => p.ProductImage).HasMaxLength(500);
            }
        );

        modelBuilder.Entity<OrderState>(state =>
            {
                state.HasKey(s => s.CorrelationId);
                state.Property(s => s.CurrentState).HasMaxLength(64);
                state.Property(s => s.CustomerEmail).IsEncrypted(encryptor);
                state.Property(s => s.Total).HasPrecision(18, 2);
                state.Property(s => s.PaymentUrl).HasMaxLength(2000);
                state.Property(s => s.FailureReason).HasMaxLength(500);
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

    // The parameterless overloads call these two.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetSearchHashes();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetSearchHashes();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // A new order, or a changed shipping address (a new ShippingAddress), gets the hashes admin search matches on.
    private void SetSearchHashes()
    {
        foreach (var entry in ChangeTracker.Entries<ShippingAddress>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            var customer = entry.Entity;
            entry.Property(EmailHash).CurrentValue = index.Email(customer.Email);
            entry.Property(PhoneHash).CurrentValue = index.Phone(customer.Phone);
            entry.Property(NameHash).CurrentValue = index.Name(customer.FullName);
        }
    }
}
