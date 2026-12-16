using Ecommerce.Orders.Domain;

namespace Ecommerce.Orders.Application.Orders;

public sealed record OrderItemDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal Subtotal);

public sealed record OrderDto(
    Guid Id,
    Guid UserId,
    string CustomerEmail,
    string Status,
    decimal Total,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto FromDomain(Order order) => new(
        order.Id,
        order.UserId,
        order.CustomerEmail,
        order.Status.ToString(),
        order.Total,
        order.CreatedAtUtc,
        order.Items
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.Subtotal))
            .ToList());
}
