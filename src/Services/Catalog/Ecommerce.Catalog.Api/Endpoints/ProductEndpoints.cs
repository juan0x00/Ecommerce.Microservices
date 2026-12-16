using Ecommerce.Catalog.Application.Products;
using Ecommerce.Catalog.Api.Observability;
using Ecommerce.SharedKernel.Web;
using MediatR;

namespace Ecommerce.Catalog.Api.Endpoints;

public sealed record CreateProductRequest(string Name, string Description, decimal Price, int Stock);

public sealed record UpdateProductRequest(string Name, string Description, decimal Price);

public sealed record StockRequest(int Quantity);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products").WithTags("Productos");

        group.MapGet("/", async (string? search, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetProductsQuery(search, page ?? 1, pageSize ?? 20), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Lista productos activos con búsqueda y paginación");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetProductQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Obtiene un producto por identificador");

        group.MapPost("/", async (CreateProductRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateProductCommand(request.Name, request.Description, request.Price, request.Stock), ct);

            if (result.IsFailure)
            {
                return result.ToProblem();
            }

            CatalogMetrics.ProductsCreated.Inc();
            return Results.Created($"/api/products/{result.Value.Id}", result.Value);
        })
        .WithSummary("Crea un producto");

        group.MapPut("/{id:guid}", async (Guid id, UpdateProductRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new UpdateProductCommand(id, request.Name, request.Description, request.Price), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Actualiza nombre, descripción y precio");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeleteProductCommand(id), ct);
            return result.ToHttpResult();
        })
        .WithSummary("Desactiva un producto (borrado lógico)");

        group.MapPost("/{id:guid}/reserve", async (Guid id, StockRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ReserveStockCommand(id, request.Quantity), ct);

            if (result.IsFailure)
            {
                CatalogMetrics.StockConflicts.Inc();
                return result.ToProblem();
            }

            return Results.Ok(result.Value);
        })
        .WithSummary("Reserva stock. Lo invoca el servicio de pedidos.");

        group.MapPost("/{id:guid}/release", async (Guid id, StockRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ReleaseStockCommand(id, request.Quantity), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Libera stock (compensación cuando el pago falla)");

        return app;
    }
}
