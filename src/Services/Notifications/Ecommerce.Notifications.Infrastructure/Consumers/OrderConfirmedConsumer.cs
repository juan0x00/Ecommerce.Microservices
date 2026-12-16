using Ecommerce.Contracts;
using Ecommerce.Notifications.Application.Notifications;
using Ecommerce.Notifications.Infrastructure.Observability;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Notifications.Infrastructure.Consumers;

/// <summary>
/// Consumidor asíncrono del evento publicado por pedidos. Si el correo falla, MassTransit reintenta
/// tres veces y luego mueve el mensaje a la cola de errores (_error).
/// </summary>
public sealed class OrderConfirmedConsumer(ISender sender, ILogger<OrderConfirmedConsumer> logger)
    : IConsumer<OrderConfirmedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<OrderConfirmedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation("Procesando OrderConfirmed {OrderId} para {Email}", message.OrderId, message.CustomerEmail);

        var items = message.Items
            .Select(i => new OrderLine(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice))
            .ToList();

        var result = await sender.Send(
            new SendOrderConfirmationCommand(message.OrderId, message.CustomerEmail, message.Total, items),
            context.CancellationToken);

        if (result.IsFailure)
        {
            NotificationMetrics.NotificationsFailed.Inc();
            logger.LogError("Falló la notificación del pedido {OrderId}: {Error}", message.OrderId, result.Error.Message);
            throw new InvalidOperationException(result.Error.Message);
        }

        NotificationMetrics.NotificationsSent.Inc();
    }
}
