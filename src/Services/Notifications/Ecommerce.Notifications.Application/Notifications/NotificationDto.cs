using Ecommerce.Notifications.Domain;

namespace Ecommerce.Notifications.Application.Notifications;

public sealed record NotificationDto(
    Guid Id,
    Guid OrderId,
    string Recipient,
    string Subject,
    string Status,
    string? Error,
    DateTime CreatedAtUtc,
    DateTime? SentAtUtc)
{
    public static NotificationDto FromDomain(NotificationRecord record) => new(
        record.Id,
        record.OrderId,
        record.Recipient,
        record.Subject,
        record.Status.ToString(),
        record.Error,
        record.CreatedAtUtc,
        record.SentAtUtc);
}
