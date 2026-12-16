using Ecommerce.Contracts;
using Ecommerce.Orders.Application.Abstractions;
using Ecommerce.Orders.Application.Orders;
using Ecommerce.Orders.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Ecommerce.Orders.UnitTests;

public class CreateOrderTests
{
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly Mock<ICatalogClient> _catalog = new();
    private readonly Mock<IPaymentGateway> _payment = new();
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly Guid _productId = Guid.NewGuid();

    private CreateOrderHandler CreateHandler() => new(
        _repository.Object,
        _catalog.Object,
        _payment.Object,
        _publisher.Object,
        NullLogger<CreateOrderHandler>.Instance);

    private void SetupRepository()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private void SetupProduct(int stock = 10)
    {
        _catalog
            .Setup(c => c.GetProductAsync(_productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExternalProduct(_productId, "Laptop", 1000m, stock, true));
    }

    [Fact]
    public async Task CrearPedido_ConStockYPagoOk_ConfirmaYPublicaElEvento()
    {
        SetupRepository();
        SetupProduct();
        _catalog.Setup(c => c.TryReserveStockAsync(_productId, 2, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _payment.Setup(p => p.ChargeAsync(It.IsAny<PaymentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PaymentResult.Approved("SIM-001"));

        var result = await CreateHandler().Handle(
            new CreateOrderCommand(Guid.NewGuid(), "juan@correo.com", new[] { new OrderLineRequest(_productId, 2) }),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Confirmed", result.Value.Status);
        Assert.Equal(2000m, result.Value.Total);
        _publisher.Verify(p => p.PublishOrderConfirmedAsync(
            It.Is<OrderConfirmedIntegrationEvent>(e => e.OrderId == result.Value.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearPedido_SinStockSuficiente_NoReservaNiCobra()
    {
        SetupProduct(stock: 1);

        var result = await CreateHandler().Handle(
            new CreateOrderCommand(Guid.NewGuid(), "juan@correo.com", new[] { new OrderLineRequest(_productId, 5) }),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Conflict", result.Error.Code);
        _catalog.Verify(c => c.TryReserveStockAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _payment.Verify(p => p.ChargeAsync(It.IsAny<PaymentRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CrearPedido_ConPagoRechazado_LiberaStockYGuardaPagoFallido()
    {
        SetupRepository();
        SetupProduct();
        _catalog.Setup(c => c.TryReserveStockAsync(_productId, 2, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _payment.Setup(p => p.ChargeAsync(It.IsAny<PaymentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PaymentResult.Rejected("Tarjeta rechazada"));

        var result = await CreateHandler().Handle(
            new CreateOrderCommand(Guid.NewGuid(), "juan@correo.com", new[] { new OrderLineRequest(_productId, 2) }),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        _catalog.Verify(c => c.ReleaseStockAsync(_productId, 2, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.AddAsync(It.Is<Order>(o => o.Status == OrderStatus.PaymentFailed), It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublishOrderConfirmedAsync(It.IsAny<OrderConfirmedIntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CrearPedido_SiLaSegundaReservaFalla_CompensaLaPrimera()
    {
        var secondProductId = Guid.NewGuid();
        _catalog.Setup(c => c.GetProductAsync(_productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExternalProduct(_productId, "Laptop", 1000m, 10, true));
        _catalog.Setup(c => c.GetProductAsync(secondProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExternalProduct(secondProductId, "Mouse", 25m, 10, true));
        _catalog.Setup(c => c.TryReserveStockAsync(_productId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _catalog.Setup(c => c.TryReserveStockAsync(secondProductId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(
            new CreateOrderCommand(Guid.NewGuid(), "juan@correo.com", new[]
            {
                new OrderLineRequest(_productId, 1),
                new OrderLineRequest(secondProductId, 1)
            }),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        _catalog.Verify(c => c.ReleaseStockAsync(_productId, 1, It.IsAny<CancellationToken>()), Times.Once);
        _catalog.Verify(c => c.ReleaseStockAsync(secondProductId, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _payment.Verify(p => p.ChargeAsync(It.IsAny<PaymentRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
