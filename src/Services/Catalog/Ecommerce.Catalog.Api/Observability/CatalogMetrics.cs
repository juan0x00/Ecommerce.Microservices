using Prometheus;

namespace Ecommerce.Catalog.Api.Observability;

/// <summary>
/// Métricas de negocio expuestas en /metrics para que Prometheus las recolecte.
/// Las métricas HTTP (latencia y tasa de errores) las aporta prometheus-net automáticamente.
/// </summary>
public static class CatalogMetrics
{
    public static readonly Counter ProductsCreated = Metrics.CreateCounter(
        "catalog_products_created_total",
        "Cantidad de productos creados.");

    public static readonly Counter StockConflicts = Metrics.CreateCounter(
        "catalog_stock_conflicts_total",
        "Reservas de stock rechazadas por falta de disponibilidad.");
}
