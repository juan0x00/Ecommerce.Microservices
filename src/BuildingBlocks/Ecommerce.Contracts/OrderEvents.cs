namespace Ecommerce.Contracts;

/// <summary>
/// Evento publicado por el servicio de pedidos cuando el pago fue aprobado y el stock quedó reservado.
/// Lo consumen otros servicios (por ejemplo, notificaciones) de forma asíncrona.
/// </summary>
public sealed record OrderConfirmedIntegrationEvent(
    Guid OrderId,
    Guid UserId,
    string CustomerEmail,
    decimal Total,
    IReadOnlyList<OrderConfirmedItem> Items,
    DateTime OccurredAtUtc);

public sealed record OrderConfirmedItem(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);
