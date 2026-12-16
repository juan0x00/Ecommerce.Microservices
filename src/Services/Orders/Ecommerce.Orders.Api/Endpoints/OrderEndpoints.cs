using System.Security.Claims;
using Ecommerce.Orders.Api.Observability;
using Ecommerce.Orders.Application.Orders;
using Ecommerce.SharedKernel.Web;
using MediatR;

namespace Ecommerce.Orders.Api.Endpoints;

public sealed record CreateOrderRequest(IReadOnlyList<OrderLineRequest> Items);

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Pedidos").RequireAuthorization();

        group.MapPost("/", async (CreateOrderRequest request, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var email = principal.GetEmail();
            if (string.IsNullOrWhiteSpace(email))
            {
                return Results.Problem(title: "Token inválido", detail: "El token no contiene el claim 'email'.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await sender.Send(new CreateOrderCommand(userId, email, request.Items), ct);

            if (result.IsFailure)
            {
                OrderMetrics.OrdersFailed.Inc();
                return result.ToProblem();
            }

            OrderMetrics.OrdersCreated.Inc();
            return Results.Created($"/api/orders/{result.Value.Id}", result.Value);
        })
        .WithSummary("Crea un pedido: valida catálogo, reserva stock, cobra y publica OrderConfirmed");

        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new GetOrderQuery(id, userId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Consulta un pedido del usuario autenticado");

        group.MapGet("/", async (ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new ListOrdersQuery(userId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Lista los pedidos del usuario autenticado");

        group.MapPost("/{id:guid}/cancel", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new CancelOrderCommand(id, userId), ct);

            if (result.IsFailure)
            {
                return result.ToProblem();
            }

            OrderMetrics.OrdersCancelled.Inc();
            return Results.Ok(result.Value);
        })
        .WithSummary("Cancela un pedido pendiente y libera el stock");

        return app;
    }
}
