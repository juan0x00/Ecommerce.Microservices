using Ecommerce.Contracts;
using Ecommerce.Orders.Application.Abstractions;
using MassTransit;

namespace Ecommerce.Orders.Infrastructure.Messaging;

/// <summary>Publica el evento en RabbitMQ a través del bus de MassTransit.</summary>
public sealed class MassTransitEventPublisher(IPublishEndpoint publishEndpoint) : IEventPublisher
{
    public Task PublishOrderConfirmedAsync(OrderConfirmedIntegrationEvent integrationEvent, CancellationToken cancellationToken) =>
        publishEndpoint.Publish(integrationEvent, cancellationToken);
}
