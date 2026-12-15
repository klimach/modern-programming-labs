using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Infrastructure.Persistence;

public sealed class OnlineStoreDbContext(DbContextOptions<OnlineStoreDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRow>(order =>
        {
            order.ToTable("Orders");
            order.HasKey(row => row.Id);
            order.Property(row => row.CustomerName).HasMaxLength(200).IsRequired();
            order.Property(row => row.Status).HasMaxLength(20).IsRequired();
            order.Property(row => row.PaymentTransactionId).HasMaxLength(100);
            order.Property(row => row.PaymentMethod).HasMaxLength(100);
            order.HasIndex(row => row.Status);
            order.HasMany(row => row.Lines)
                .WithOne()
                .HasForeignKey(line => line.OrderRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLineRow>(line =>
        {
            line.ToTable("OrderLines");
            line.HasKey(row => row.Id);
            line.Property(row => row.ProductName).HasMaxLength(200).IsRequired();
        });
    }
}
