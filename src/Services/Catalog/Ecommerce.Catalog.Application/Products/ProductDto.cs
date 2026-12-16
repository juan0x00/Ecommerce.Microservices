using Ecommerce.Catalog.Domain;

namespace Ecommerce.Catalog.Application.Products;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    bool IsActive)
{
    public static ProductDto FromDomain(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Price,
        product.Stock,
        product.IsActive);
}
