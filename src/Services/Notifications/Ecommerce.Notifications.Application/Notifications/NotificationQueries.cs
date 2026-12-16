using Ecommerce.Notifications.Application.Abstractions;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Notifications.Application.Notifications;

public sealed record GetNotificationsByOrderQuery(Guid OrderId) : IRequest<Result<IReadOnlyList<NotificationDto>>>;

public sealed class GetNotificationsByOrderHandler(INotificationRepository repository)
    : IRequestHandler<GetNotificationsByOrderQuery, Result<IReadOnlyList<NotificationDto>>>
{
    public async Task<Result<IReadOnlyList<NotificationDto>>> Handle(GetNotificationsByOrderQuery request, CancellationToken cancellationToken)
    {
        var records = await repository.ListByOrderAsync(request.OrderId, cancellationToken);
        IReadOnlyList<NotificationDto> dtos = records.Select(NotificationDto.FromDomain).ToList();
        return Result.Success(dtos);
    }
}

public sealed record ListRecentNotificationsQuery(int Take) : IRequest<Result<IReadOnlyList<NotificationDto>>>;

public sealed class ListRecentNotificationsHandler(INotificationRepository repository)
    : IRequestHandler<ListRecentNotificationsQuery, Result<IReadOnlyList<NotificationDto>>>
{
    public async Task<Result<IReadOnlyList<NotificationDto>>> Handle(ListRecentNotificationsQuery request, CancellationToken cancellationToken)
    {
        var take = request.Take is < 1 or > 200 ? 50 : request.Take;
        var records = await repository.ListRecentAsync(take, cancellationToken);
        IReadOnlyList<NotificationDto> dtos = records.Select(NotificationDto.FromDomain).ToList();
        return Result.Success(dtos);
    }
}

public sealed record SendTestEmailCommand(string To) : IRequest<Result>;

public sealed class SendTestEmailHandler(IEmailSender emailSender)
    : IRequestHandler<SendTestEmailCommand, Result>
{
    public async Task<Result> Handle(SendTestEmailCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.To) || !request.To.Contains('@'))
        {
            return Result.Failure(Error.Validation("Indique un correo destinatario válido."));
        }

        try
        {
            await emailSender.SendAsync(
                new EmailMessage(request.To, "Correo de prueba - Ecommerce", "<p>El microservicio de notificaciones está operativo.</p>"),
                cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(Error.Unexpected($"No se pudo enviar el correo: {ex.Message}"));
        }
    }
}
