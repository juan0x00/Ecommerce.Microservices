using Ecommerce.Orders.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Orders.Application.Orders;

public sealed record GetOrderQuery(Guid OrderId, Guid UserId) : IRequest<Result<OrderDto>>;

public sealed class GetOrderHandler(IOrderRepository repository)
    : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken);

        if (order is null || order.UserId != request.UserId)
        {
            return Result.Failure<OrderDto>(Error.NotFound("Pedido no encontrado."));
        }

        return Result.Success(OrderDto.FromDomain(order));
    }
}

public sealed record ListOrdersQuery(Guid UserId) : IRequest<Result<IReadOnlyList<OrderDto>>>;

public sealed class ListOrdersHandler(IOrderRepository repository)
    : IRequestHandler<ListOrdersQuery, Result<IReadOnlyList<OrderDto>>>
{
    public async Task<Result<IReadOnlyList<OrderDto>>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await repository.ListByUserAsync(request.UserId, cancellationToken);
        IReadOnlyList<OrderDto> dtos = orders.Select(OrderDto.FromDomain).ToList();
        return Result.Success(dtos);
    }
}

public sealed record CancelOrderCommand(Guid OrderId, Guid UserId) : IRequest<Result<OrderDto>>;

public sealed class CancelOrderHandler(IOrderRepository repository, ICatalogClient catalog)
    : IRequestHandler<CancelOrderCommand, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken);

        if (order is null || order.UserId != request.UserId)
        {
            return Result.Failure<OrderDto>(Error.NotFound("Pedido no encontrado."));
        }

        try
        {
            order.Cancel();
        }
        catch (DomainException ex)
        {
            return Result.Failure<OrderDto>(Error.Conflict(ex.Message));
        }

        foreach (var item in order.Items)
        {
            await catalog.ReleaseStockAsync(item.ProductId, item.Quantity, cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(OrderDto.FromDomain(order));
    }
}
