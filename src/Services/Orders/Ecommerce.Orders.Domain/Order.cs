using Ecommerce.SharedKernel;

namespace Ecommerce.Orders.Domain;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    PaymentFailed = 2,
    Cancelled = 3
}

public class OrderItem
{
    private OrderItem()
    {
        // Constructor para Entity Framework Core.
    }

    private OrderItem(Guid id, Guid productId, string productName, decimal unitPrice, int quantity)
    {
        Id = id;
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal Subtotal => UnitPrice * Quantity;

    public static OrderItem Create(Guid productId, string productName, decimal unitPrice, int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("La cantidad de cada línea debe ser mayor que cero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("El precio unitario no puede ser negativo.");
        }

        return new OrderItem(Guid.NewGuid(), productId, productName, unitPrice, quantity);
    }
}

/// <summary>
/// Pedido con máquina de estados explícita: Pending -> Confirmed | PaymentFailed | Cancelled.
/// </summary>
public class Order
{
    private readonly List<OrderItem> _items = new();

    private Order()
    {
        // Constructor para Entity Framework Core.
    }

    private Order(Guid id, Guid userId, string customerEmail)
    {
        Id = id;
        UserId = userId;
        CustomerEmail = customerEmail;
        Status = OrderStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string CustomerEmail { get; private set; } = null!;

    public OrderStatus Status { get; private set; }

    public decimal Total { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items;

    public static Order Create(Guid userId, string customerEmail, IEnumerable<OrderItem> items)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("El pedido debe pertenecer a un usuario.");
        }

        if (string.IsNullOrWhiteSpace(customerEmail) || !customerEmail.Contains('@'))
        {
            throw new DomainException("El correo del cliente no es válido.");
        }

        var order = new Order(Guid.NewGuid(), userId, customerEmail.Trim().ToLowerInvariant());
        order._items.AddRange(items);

        if (order._items.Count == 0)
        {
            throw new DomainException("El pedido debe tener al menos un producto.");
        }

        order.Total = order._items.Sum(i => i.Subtotal);
        return order;
    }

    public void MarkConfirmed()
    {
        EnsureStatus(OrderStatus.Pending, "confirmar");
        Status = OrderStatus.Confirmed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkPaymentFailed()
    {
        EnsureStatus(OrderStatus.Pending, "marcar como pago rechazado");
        Status = OrderStatus.PaymentFailed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Cancelled)
        {
            throw new DomainException("El pedido ya está cancelado.");
        }

        if (Status is OrderStatus.Confirmed)
        {
            throw new DomainException("Un pedido confirmado no se cancela por este flujo; se requiere una devolución.");
        }

        Status = OrderStatus.Cancelled;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private void EnsureStatus(OrderStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new DomainException($"No se puede {action} un pedido en estado {Status}.");
        }
    }
}
