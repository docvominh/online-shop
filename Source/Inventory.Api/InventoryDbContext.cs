using Inventory.Api.Domain;

using MassTransit;

using Microsoft.EntityFrameworkCore;

namespace Inventory.Api;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<StockItem> StockItems => Set<StockItem>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockItem>(item =>
            {
                item.HasKey(i => i.ProductId);
                item.Property(i => i.RowVersion).IsRowVersion();
                item.Ignore(i => i.Available);
            }
        );

        modelBuilder.Entity<Reservation>(reservation => reservation.HasKey(r => new { r.OrderId, r.ProductId }));

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
