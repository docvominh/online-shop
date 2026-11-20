using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Domain;
using Order.Api.Saga;

namespace Order.Api;

public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Order> Orders => Set<Domain.Order>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<OrderState> OrderStates => Set<OrderState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Order>(order =>
            {
                order.Property(o => o.CustomerEmail).HasMaxLength(320);
                order.Property(o => o.Total).HasPrecision(18, 2);
                order.OwnsMany(o => o.Lines, line =>
                    {
                        line.ToTable("OrderLines");
                        line.WithOwner().HasForeignKey("OrderId");
                        line.HasKey("OrderId", nameof(OrderLine.ProductId));
                        line.Property(l => l.Name).HasMaxLength(200);
                        line.Property(l => l.UnitPrice).HasPrecision(18, 2);
                    }
                );
            }
        );

        modelBuilder.Entity<Product>(product =>
            {
                product.Property(p => p.Id).ValueGeneratedNever();
                product.Property(p => p.Name).HasMaxLength(200);
                product.Property(p => p.UnitPrice).HasPrecision(18, 2);
            }
        );

        modelBuilder.Entity<OrderState>(state =>
            {
                state.HasKey(s => s.CorrelationId);
                state.Property(s => s.CurrentState).HasMaxLength(64);
                state.Property(s => s.CustomerEmail).HasMaxLength(320);
                state.Property(s => s.Total).HasPrecision(18, 2);
                state.Property(s => s.PaymentUrl).HasMaxLength(2000);
                state.Property(s => s.FailureReason).HasMaxLength(500);
            }
        );

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
