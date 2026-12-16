using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Catalog.Application.Products;

/// <summary>Usado por el servicio de pedidos antes de cobrar: descuenta stock de forma atómica.</summary>
public sealed record ReserveStockCommand(Guid ProductId, int Quantity) : IRequest<Result<ProductDto>>;

public sealed class ReserveStockHandler(IProductRepository repository)
    : IRequestHandler<ReserveStockCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(ReserveStockCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductDto>(Error.NotFound($"No existe el producto {request.ProductId}."));
        }

        try
        {
            product.Reserve(request.Quantity);
        }
        catch (DomainException ex)
        {
            return Result.Failure<ProductDto>(Error.Conflict(ex.Message));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(ProductDto.FromDomain(product));
    }
}

/// <summary>Compensación: devuelve el stock cuando el pago falla o un pedido se cancela.</summary>
public sealed record ReleaseStockCommand(Guid ProductId, int Quantity) : IRequest<Result<ProductDto>>;

public sealed class ReleaseStockHandler(IProductRepository repository)
    : IRequestHandler<ReleaseStockCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(ReleaseStockCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductDto>(Error.NotFound($"No existe el producto {request.ProductId}."));
        }

        try
        {
            product.Release(request.Quantity);
        }
        catch (DomainException ex)
        {
            return Result.Failure<ProductDto>(Error.Validation(ex.Message));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(ProductDto.FromDomain(product));
    }
}
