using Ecommerce.Notifications.Domain;

namespace Ecommerce.Notifications.Application.Abstractions;

public sealed record EmailMessage(string To, string Subject, string Body, bool IsHtml = true);

/// <summary>Abstracción del envío de correo: MailKit en producción local (MailHog) y un mock en pruebas.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public interface INotificationRepository
{
    Task<bool> ExistsSentForOrderAsync(Guid orderId, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationRecord>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationRecord>> ListRecentAsync(int take, CancellationToken cancellationToken);

    Task AddAsync(NotificationRecord record, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
