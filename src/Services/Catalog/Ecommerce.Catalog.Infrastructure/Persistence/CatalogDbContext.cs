using Ecommerce.Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();

        product.ToTable("Products");
        product.HasKey(p => p.Id);
        product.Property(p => p.Name).IsRequired().HasMaxLength(200);
        product.Property(p => p.Description).HasMaxLength(2000);
        product.Property(p => p.Price).HasPrecision(18, 2);
        product.Property(p => p.Stock).IsRequired();
        product.Property(p => p.IsActive).IsRequired();
        product.Property(p => p.CreatedAtUtc).IsRequired();
        product.Property(p => p.UpdatedAtUtc).IsRequired();
        product.HasIndex(p => p.Name);
    }
}
