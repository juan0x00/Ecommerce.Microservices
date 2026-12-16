using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Catalog.Application.Products;

public sealed record UpdateProductCommand(Guid Id, string Name, string Description, decimal Price)
    : IRequest<Result<ProductDto>>;

public sealed class UpdateProductHandler(IProductRepository repository)
    : IRequestHandler<UpdateProductCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductDto>(Error.NotFound($"No existe el producto {request.Id}."));
        }

        try
        {
            product.UpdateDetails(request.Name, request.Description, request.Price);
        }
        catch (DomainException ex)
        {
            return Result.Failure<ProductDto>(Error.Validation(ex.Message));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(ProductDto.FromDomain(product));
    }
}
