using MassTransit;

using Microsoft.EntityFrameworkCore;

namespace Payment.Api;

public class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Payment> Payments => Set<Domain.Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Payment>(payment =>
            {
                payment.HasKey(p => p.OrderId);
                payment.Property(p => p.SessionId).HasMaxLength(255);
                payment.Property(p => p.Url).HasMaxLength(2000);
                payment.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
                payment.Property(p => p.PaymentIntentId).HasMaxLength(255);
            }
        );

        modelBuilder.AddTransactionalOutboxEntities();
    }
}
