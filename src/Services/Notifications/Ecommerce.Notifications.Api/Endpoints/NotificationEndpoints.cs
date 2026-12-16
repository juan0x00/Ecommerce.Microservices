using Ecommerce.Notifications.Application.Notifications;
using Ecommerce.SharedKernel.Web;
using MediatR;

namespace Ecommerce.Notifications.Api.Endpoints;

public sealed record TestEmailRequest(string To);

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notificaciones");

        group.MapGet("/", async (int? take, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListRecentNotificationsQuery(take ?? 50), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Lista las notificaciones más recientes");

        group.MapGet("/order/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetNotificationsByOrderQuery(orderId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        })
        .WithSummary("Consulta las notificaciones de un pedido");

        group.MapPost("/test", async (TestEmailRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SendTestEmailCommand(request.To), ct);
            return result.IsSuccess
                ? Results.Ok(new { message = "Correo enviado. Revíselo en MailHog (http://localhost:8025)." })
                : result.ToProblem();
        })
        .WithSummary("Envía un correo de prueba para validar la configuración SMTP");

        return app;
    }
}
