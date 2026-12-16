using Ecommerce.SharedKernel;

namespace Ecommerce.Catalog.Domain;

/// <summary>Producto del catálogo. Concentra las reglas de stock para que no vivan en la API.</summary>
public class Product
{
    private Product()
    {
        // Constructor para Entity Framework Core.
    }

    private Product(Guid id, string name, string description, decimal price, int stock)
    {
        Id = id;
        Name = name;
        Description = description;
        Price = price;
        Stock = stock;
        IsActive = true;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string Description { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static Product Create(string name, string description, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre del producto es obligatorio.");
        }

        if (price <= 0)
        {
            throw new DomainException("El precio debe ser mayor que cero.");
        }

        if (stock < 0)
        {
            throw new DomainException("El stock inicial no puede ser negativo.");
        }

        return new Product(Guid.NewGuid(), name.Trim(), description?.Trim() ?? string.Empty, price, stock);
    }

    public void UpdateDetails(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre del producto es obligatorio.");
        }

        if (price <= 0)
        {
            throw new DomainException("El precio debe ser mayor que cero.");
        }

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        Price = price;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Reserve(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("La cantidad a reservar debe ser mayor que cero.");
        }

        if (!IsActive)
        {
            throw new DomainException($"El producto '{Name}' está inactivo y no admite reservas.");
        }

        if (Stock < quantity)
        {
            throw new DomainException($"Stock insuficiente para '{Name}'. Disponible: {Stock}, solicitado: {quantity}.");
        }

        Stock -= quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Release(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("La cantidad a liberar debe ser mayor que cero.");
        }

        Stock += quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
