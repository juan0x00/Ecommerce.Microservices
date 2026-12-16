using Ecommerce.Notifications.Application.Abstractions;
using Ecommerce.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Notifications.Infrastructure.Persistence;

public sealed class NotificationRepository(NotificationsDbContext context) : INotificationRepository
{
    public Task<bool> ExistsSentForOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.Notifications.AnyAsync(n => n.OrderId == orderId && n.Status == NotificationStatus.Sent, cancellationToken);

    public async Task<IReadOnlyList<NotificationRecord>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        await context.Notifications
            .AsNoTracking()
            .Where(n => n.OrderId == orderId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<NotificationRecord>> ListRecentAsync(int take, CancellationToken cancellationToken) =>
        await context.Notifications
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(NotificationRecord record, CancellationToken cancellationToken) =>
        await context.Notifications.AddAsync(record, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
