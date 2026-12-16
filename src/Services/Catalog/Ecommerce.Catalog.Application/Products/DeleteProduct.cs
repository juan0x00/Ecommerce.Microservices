using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Catalog.Application.Products;

public sealed record DeleteProductCommand(Guid Id) : IRequest<Result>;

public sealed class DeleteProductHandler(IProductRepository repository)
    : IRequestHandler<DeleteProductCommand, Result>
{
    public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure(Error.NotFound($"No existe el producto {request.Id}."));
        }

        product.Deactivate();
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
