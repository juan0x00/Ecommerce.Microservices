using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.Catalog.Application.Products;
using Ecommerce.Catalog.Domain;
using Ecommerce.SharedKernel;
using Moq;
using Xunit;

namespace Ecommerce.Catalog.UnitTests;

public class ProductTests
{
    [Fact]
    public void Create_ConPrecioInvalido_LanzaExcepcionDeDominio()
    {
        Assert.Throws<DomainException>(() => Product.Create("Teclado", "Mecánico", 0m, 10));
    }

    [Fact]
    public void Reserve_DescuentaElStockDisponible()
    {
        var product = Product.Create("Teclado", "Mecánico", 50m, 10);

        product.Reserve(3);

        Assert.Equal(7, product.Stock);
    }

    [Fact]
    public void Reserve_SinStockSuficiente_LanzaExcepcion()
    {
        var product = Product.Create("Teclado", "Mecánico", 50m, 2);

        Assert.Throws<DomainException>(() => product.Reserve(5));
    }

    [Fact]
    public void Release_DevuelveElStock()
    {
        var product = Product.Create("Teclado", "Mecánico", 50m, 2);

        product.Release(4);

        Assert.Equal(6, product.Stock);
    }
}

public class CatalogHandlersTests
{
    private readonly Mock<IProductRepository> _repository = new();

    [Fact]
    public async Task CreateProduct_GuardaYDevuelveElProducto()
    {
        var handler = new CreateProductHandler(_repository.Object);

        var result = await handler.Handle(new CreateProductCommand("Monitor", "27 pulgadas", 300m, 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Monitor", result.Value.Name);
        _repository.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReserveStock_SinDisponibilidad_DevuelveConflicto()
    {
        var product = Product.Create("Monitor", "27 pulgadas", 300m, 1);
        _repository.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        var handler = new ReserveStockHandler(_repository.Object);

        var result = await handler.Handle(new ReserveStockCommand(product.Id, 5), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Conflict", result.Error.Code);
    }

    [Fact]
    public async Task UpdateProduct_CuandoNoExiste_DevuelveNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);
        var handler = new UpdateProductHandler(_repository.Object);

        var result = await handler.Handle(new UpdateProductCommand(Guid.NewGuid(), "X", "Y", 10m), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NotFound", result.Error.Code);
    }
}
