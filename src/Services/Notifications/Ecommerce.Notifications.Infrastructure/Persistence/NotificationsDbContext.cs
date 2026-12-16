using Ecommerce.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Notifications.Infrastructure.Persistence;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<NotificationRecord> Notifications => Set<NotificationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var notification = modelBuilder.Entity<NotificationRecord>();

        notification.ToTable("Notifications");
        notification.HasKey(n => n.Id);
        notification.Property(n => n.Recipient).IsRequired().HasMaxLength(256);
        notification.Property(n => n.Subject).IsRequired().HasMaxLength(300);
        notification.Property(n => n.Body).IsRequired();
        notification.Property(n => n.Status).HasConversion<string>().HasMaxLength(20);
        notification.Property(n => n.Error).HasMaxLength(1000);
        notification.Property(n => n.CreatedAtUtc).IsRequired();
        notification.HasIndex(n => n.OrderId);
    }
}
