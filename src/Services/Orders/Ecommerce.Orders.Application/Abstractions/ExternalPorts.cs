using Ecommerce.Contracts;

namespace Ecommerce.Orders.Application.Abstractions;

public sealed record ExternalProduct(Guid Id, string Name, decimal Price, int Stock, bool IsActive);

/// <summary>Puerto hacia el microservicio de catálogo. La implementación HTTP aplica Polly.</summary>
public interface ICatalogClient
{
    Task<ExternalProduct?> GetProductAsync(Guid productId, CancellationToken cancellationToken);

    Task<bool> TryReserveStockAsync(Guid productId, int quantity, CancellationToken cancellationToken);

    Task ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken);
}

public sealed record PaymentRequest(Guid OrderId, decimal Amount, string CustomerEmail);

public sealed record PaymentResult(bool Succeeded, string? Reference, string? Error)
{
    public static PaymentResult Approved(string reference) => new(true, reference, null);

    public static PaymentResult Rejected(string error) => new(false, null, error);
}

/// <summary>Sistema de pago simulado: en producción se sustituye por la pasarela real.</summary>
public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken);
}

/// <summary>Publicación de eventos de integración en el broker (RabbitMQ).</summary>
public interface IEventPublisher
{
    Task PublishOrderConfirmedAsync(OrderConfirmedIntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
