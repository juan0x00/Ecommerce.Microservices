using Ecommerce.Users.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Users.Infrastructure.Persistence;

public sealed class UsersDbContext(DbContextOptions<UsersDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();

        user.ToTable("Users");
        user.HasKey(u => u.Id);
        user.Property(u => u.FullName).IsRequired().HasMaxLength(200);
        user.Property(u => u.Email).IsRequired().HasMaxLength(256);
        user.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
        user.Property(u => u.Role).IsRequired().HasMaxLength(50);
        user.Property(u => u.CreatedAtUtc).IsRequired();
        user.Property(u => u.UpdatedAtUtc).IsRequired();
        user.HasIndex(u => u.Email).IsUnique();
    }
}
