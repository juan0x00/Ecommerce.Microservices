using Ecommerce.SharedKernel;

namespace Ecommerce.Notifications.Domain;

public enum NotificationStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}

/// <summary>Bitácora de un correo enviado (o intentado) a un cliente.</summary>
public class NotificationRecord
{
    private NotificationRecord()
    {
        // Constructor para Entity Framework Core.
    }

    private NotificationRecord(Guid id, Guid orderId, string recipient, string subject, string body)
    {
        Id = id;
        OrderId = orderId;
        Recipient = recipient;
        Subject = subject;
        Body = body;
        Status = NotificationStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string Recipient { get; private set; } = null!;

    public string Subject { get; private set; } = null!;

    public string Body { get; private set; } = null!;

    public NotificationStatus Status { get; private set; }

    public string? Error { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? SentAtUtc { get; private set; }

    public static NotificationRecord Create(Guid orderId, string recipient, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(recipient) || !recipient.Contains('@'))
        {
            throw new DomainException("El destinatario no es un correo válido.");
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new DomainException("El asunto de la notificación es obligatorio.");
        }

        return new NotificationRecord(Guid.NewGuid(), orderId, recipient.Trim().ToLowerInvariant(), subject, body ?? string.Empty);
    }

    public void MarkSent()
    {
        Status = NotificationStatus.Sent;
        SentAtUtc = DateTime.UtcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Status = NotificationStatus.Failed;
        Error = error.Length > 1000 ? error[..1000] : error;
    }
}
