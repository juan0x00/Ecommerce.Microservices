using System.Net;
using System.Net.Http.Json;
using Ecommerce.Orders.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Orders.Infrastructure.Clients;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    public string BaseUrl { get; set; } = "http://catalog-api:8080/";
}

/// <summary>
/// Cliente HTTP hacia el catálogo. La resiliencia (reintentos, circuit breaker y timeout) se configura
/// en el pipeline de Polly registrado en DependencyInjection. Si el catálogo no responde, el fallback
/// evita propagar la excepción: se devuelve null o false y el pedido falla de forma controlada.
/// </summary>
public sealed class CatalogClient(HttpClient httpClient, ILogger<CatalogClient> logger) : ICatalogClient
{
    private sealed record CatalogProductResponse(Guid Id, string Name, decimal Price, int Stock, bool IsActive);

    public async Task<ExternalProduct?> GetProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync($"api/products/{productId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            var product = await response.Content.ReadFromJsonAsync<CatalogProductResponse>(cancellationToken);

            return product is null
                ? null
                : new ExternalProduct(product.Id, product.Name, product.Price, product.Stock, product.IsActive);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Fallback: no se pudo consultar el producto {ProductId} en el catálogo.", productId);
            return null;
        }
    }

    public async Task<bool> TryReserveStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                $"api/products/{productId}/reserve",
                new { quantity },
                cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Fallback: no se pudo reservar stock del producto {ProductId}.", productId);
            return false;
        }
    }

    public async Task ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                $"api/products/{productId}/release",
                new { quantity },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("No se pudo liberar stock del producto {ProductId}: {StatusCode}", productId, response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Fallback: no se pudo liberar stock del producto {ProductId}.", productId);
        }
    }
}
