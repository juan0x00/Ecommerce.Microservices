using Ecommerce.Contracts;
using Ecommerce.Orders.Application.Abstractions;
using Ecommerce.Orders.Domain;
using Ecommerce.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Orders.Application.Orders;

public sealed record OrderLineRequest(Guid ProductId, int Quantity);

public sealed record CreateOrderCommand(Guid UserId, string CustomerEmail, IReadOnlyList<OrderLineRequest> Items)
    : IRequest<Result<OrderDto>>;

/// <summary>
/// Orquesta la creación del pedido: valida catálogo, reserva stock, cobra y publica el evento.
/// Si algo falla, libera el stock reservado (compensación) para no dejar inventario bloqueado.
/// </summary>
public sealed class CreateOrderHandler(
    IOrderRepository repository,
    ICatalogClient catalog,
    IPaymentGateway paymentGateway,
    IEventPublisher eventPublisher,
    ILogger<CreateOrderHandler> logger)
    : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return Result.Failure<OrderDto>(Error.Validation("El pedido debe incluir al menos un producto."));
        }

        var lines = new List<OrderItem>();

        foreach (var line in request.Items)
        {
            if (line.Quantity <= 0)
            {
                return Result.Failure<OrderDto>(Error.Validation("La cantidad de cada línea debe ser mayor que cero."));
            }

            var product = await catalog.GetProductAsync(line.ProductId, cancellationToken);
            if (product is null)
            {
                return Result.Failure<OrderDto>(Error.NotFound($"El producto {line.ProductId} no existe en el catálogo."));
            }

            if (!product.IsActive)
            {
                return Result.Failure<OrderDto>(Error.Conflict($"El producto '{product.Name}' no está disponible."));
            }

            if (product.Stock < line.Quantity)
            {
                return Result.Failure<OrderDto>(Error.Conflict(
                    $"Stock insuficiente para '{product.Name}'. Disponible: {product.Stock}, solicitado: {line.Quantity}."));
            }

            lines.Add(OrderItem.Create(product.Id, product.Name, product.Price, line.Quantity));
        }

        Order order;
        try
        {
            order = Order.Create(request.UserId, request.CustomerEmail, lines);
        }
        catch (DomainException ex)
        {
            return Result.Failure<OrderDto>(Error.Validation(ex.Message));
        }

        var reserved = new List<OrderItem>();

        foreach (var line in lines)
        {
            var reservedOk = await catalog.TryReserveStockAsync(line.ProductId, line.Quantity, cancellationToken);
            if (!reservedOk)
            {
                await ReleaseReservedStockAsync(reserved, cancellationToken);
                return Result.Failure<OrderDto>(Error.Conflict(
                    $"No fue posible reservar stock para '{line.ProductName}'. El pedido no se creó."));
            }

            reserved.Add(line);
        }

        var payment = await paymentGateway.ChargeAsync(
            new PaymentRequest(order.Id, order.Total, order.CustomerEmail),
            cancellationToken);

        if (!payment.Succeeded)
        {
            await ReleaseReservedStockAsync(reserved, cancellationToken);
            order.MarkPaymentFailed();
            await repository.AddAsync(order, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);

            return Result.Failure<OrderDto>(Error.Conflict($"El pago fue rechazado: {payment.Error}"));
        }

        order.MarkConfirmed();
        await repository.AddAsync(order, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        await PublishConfirmedEventAsync(order, cancellationToken);

        return Result.Success(OrderDto.FromDomain(order));
    }

    private async Task ReleaseReservedStockAsync(IEnumerable<OrderItem> reserved, CancellationToken cancellationToken)
    {
        foreach (var line in reserved)
        {
            await catalog.ReleaseStockAsync(line.ProductId, line.Quantity, cancellationToken);
        }
    }

    private async Task PublishConfirmedEventAsync(Order order, CancellationToken cancellationToken)
    {
        var integrationEvent = new OrderConfirmedIntegrationEvent(
            order.Id,
            order.UserId,
            order.CustomerEmail,
            order.Total,
            order.Items
                .Select(i => new OrderConfirmedItem(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice))
                .ToList(),
            DateTime.UtcNow);

        try
        {
            await eventPublisher.PublishOrderConfirmedAsync(integrationEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            // El pedido ya está confirmado: si el broker falla no se revierte la venta.
            // Mejora pendiente: patrón outbox para garantizar la entrega del evento.
            logger.LogError(ex, "No se pudo publicar OrderConfirmed para el pedido {OrderId}", order.Id);
        }
    }
}
