using Ecommerce.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Orders.Infrastructure.Persistence;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();

        order.ToTable("Orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(256);
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);
        order.Property(o => o.Total).HasPrecision(18, 2);
        order.Property(o => o.CreatedAtUtc).IsRequired();
        order.Property(o => o.UpdatedAtUtc).IsRequired();
        order.HasIndex(o => o.UserId);

        order.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        var item = modelBuilder.Entity<OrderItem>();
        item.ToTable("OrderItems");
        item.HasKey(i => i.Id);
        item.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
        item.Property(i => i.UnitPrice).HasPrecision(18, 2);
        item.Ignore(i => i.Subtotal);
    }
}
