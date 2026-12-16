using System.Security.Claims;
using Ecommerce.SharedKernel;
using Ecommerce.SharedKernel.Web;
using Ecommerce.Users.Api.Observability;
using Ecommerce.Users.Application.Users;
using MediatR;

namespace Ecommerce.Users.Api.Endpoints;

public sealed record RegisterRequest(string FullName, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record UpdateProfileRequest(string FullName);

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Usuarios");

        group.MapPost("/register", async (RegisterRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RegisterUserCommand(request.FullName, request.Email, request.Password), ct);

            if (result.IsFailure)
            {
                return result.ToProblem();
            }

            UserMetrics.UsersRegistered.Inc();
            return Results.Created($"/api/users/{result.Value}", new { id = result.Value });
        })
        .WithSummary("Registra un usuario nuevo");

        group.MapPost("/login", async (LoginRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new LoginCommand(request.Email, request.Password), ct);

            if (result.IsFailure)
            {
                UserMetrics.LoginFailures.Inc();
                return result.ToProblem();
            }

            return Results.Ok(result.Value);
        })
        .WithSummary("Devuelve un JWT válido por 60 minutos");

        group.MapGet("/me", async (ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new GetUserProfileQuery(userId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .RequireAuthorization()
        .WithSummary("Perfil del usuario autenticado");

        group.MapPut("/me", async (UpdateProfileRequest request, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            if (!principal.TryGetUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new UpdateProfileCommand(userId, request.FullName), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .RequireAuthorization()
        .WithSummary("Actualiza el nombre del usuario autenticado");

        return app;
    }
}
