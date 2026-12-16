using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Catalog.Application.Products;

public sealed record GetProductQuery(Guid Id) : IRequest<Result<ProductDto>>;

public sealed class GetProductHandler(IProductRepository repository)
    : IRequestHandler<GetProductQuery, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        return product is null
            ? Result.Failure<ProductDto>(Error.NotFound($"No existe el producto {request.Id}."))
            : Result.Success(ProductDto.FromDomain(product));
    }
}

public sealed record GetProductsQuery(string? Search, int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedResult<ProductDto>>>;

public sealed class GetProductsHandler(IProductRepository repository)
    : IRequestHandler<GetProductsQuery, Result<PagedResult<ProductDto>>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<ProductDto>>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize is < 1 or > MaxPageSize ? 20 : request.PageSize;

        var (items, total) = await repository.SearchAsync(request.Search, page, pageSize, cancellationToken);

        var dtos = items.Select(ProductDto.FromDomain).ToList();
        return Result.Success(new PagedResult<ProductDto>(dtos, page, pageSize, total));
    }
}
