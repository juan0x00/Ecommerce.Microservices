using Prometheus;

namespace Ecommerce.Notifications.Infrastructure.Observability;

public static class NotificationMetrics
{
    public static readonly Counter NotificationsSent = Metrics.CreateCounter(
        "notifications_sent_total",
        "Correos de confirmación enviados.");

    public static readonly Counter NotificationsFailed = Metrics.CreateCounter(
        "notifications_failed_total",
        "Correos que no pudieron enviarse.");
}
