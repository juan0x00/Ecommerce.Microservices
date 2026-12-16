using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.Catalog.Domain;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Catalog.Application.Products;

public sealed record CreateProductCommand(string Name, string Description, decimal Price, int Stock)
    : IRequest<Result<ProductDto>>;

public sealed class CreateProductHandler(IProductRepository repository)
    : IRequestHandler<CreateProductCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var product = Product.Create(request.Name, request.Description, request.Price, request.Stock);
            await repository.AddAsync(product, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            return Result.Success(ProductDto.FromDomain(product));
        }
        catch (DomainException ex)
        {
            return Result.Failure<ProductDto>(Error.Validation(ex.Message));
        }
    }
}
