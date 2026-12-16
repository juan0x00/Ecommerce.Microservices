using Prometheus;

namespace Ecommerce.Orders.Api.Observability;

public static class OrderMetrics
{
    public static readonly Counter OrdersCreated = Metrics.CreateCounter(
        "orders_created_total",
        "Pedidos confirmados.");

    public static readonly Counter OrdersFailed = Metrics.CreateCounter(
        "orders_failed_total",
        "Pedidos rechazados por stock insuficiente, catálogo no disponible o pago rechazado.");

    public static readonly Counter OrdersCancelled = Metrics.CreateCounter(
        "orders_cancelled_total",
        "Pedidos cancelados por el usuario.");
}
